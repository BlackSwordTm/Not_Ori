using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum UpgradeType
{
    Vitality,
    Flow,
    Attack,
    Focus
}

/// <summary>
/// Центр игры: состояния, прогресс, сохранения, пауза, смерть, босс и переходы между сценами.
/// Сцена перезагружается при «Новой игре»/«Продолжить», а прогресс передаётся через
/// статическое поле PendingLoad — так мир всегда собирается уже с нужными флагами.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static SaveData PendingLoad;
    public static bool PendingNewGame;

    public GameState State { get; private set; } = GameState.MainMenu;
    public SaveData Progress { get; private set; }

    public PlayerController Player { get; private set; }
    public PlayerHealth PlayerHealth { get; private set; }
    public CameraRig CameraRig { get; private set; }
    public LevelBuilder Level { get; private set; }
    public UIRoot UI { get; private set; }

    public bool InGameplay => State == GameState.Playing;
    public bool HasSave => SaveSystem.HasSave;
    public Vector2 SpawnPosition => Progress != null && Progress.hasCheckpoint
        ? new Vector2(Progress.spawnX, Progress.spawnY)
        : (Level != null ? Level.StartPosition : Vector2.zero);

    bool _bootFromSave;
    bool _bootNewGame;
    float _roomCheckTimer;
    RoomDef _currentRoom;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SettingsStore.Load();

        _bootFromSave = PendingLoad != null;
        _bootNewGame = PendingNewGame;
        PendingLoad = null;
        PendingNewGame = false;

        Progress = _bootFromSave ? SaveSystem.Load() : null;
        if (Progress == null)
            Progress = CreateDefaultProgress();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Bind(PlayerController player, PlayerHealth health, CameraRig cameraRig, LevelBuilder level, UIRoot ui)
    {
        Player = player;
        PlayerHealth = health;
        CameraRig = cameraRig;
        Level = level;
        UI = ui;

        if (PlayerHealth != null)
        {
            PlayerHealth.HealthChanged += OnHealthChanged;
            PlayerHealth.EnergyChanged += OnEnergyChanged;
        }
    }

    public void Boot()
    {
        if (_bootFromSave || _bootNewGame)
            StartGameplay(_bootFromSave);
        else
            ShowMainMenu();
    }

    static SaveData CreateDefaultProgress()
    {
        SaveData data = new SaveData
        {
            maxHealth = 5,
            health = 5,
            maxEnergy = 100f,
            energy = 100f,
            abilities = 0,
            essence = 0
        };
        return data;
    }

    // ------------------------------------------------------------------ меню и запуск

    public void ShowMainMenu()
    {
        State = GameState.MainMenu;
        Time.timeScale = 1f;
        PhysicsWorld.SetWorldTimeScale(1f);

        if (Player != null)
            Player.gameObject.SetActive(false);

        if (CameraRig != null)
        {
            CameraRig.SetFollowing(false);
            CameraRig.SnapTo(Level != null ? Level.MenuViewPosition : Vector2.zero);
        }

        if (UI != null)
        {
            UI.ShowMainMenu(HasSave);
            UI.SetHudVisible(false);
        }

        if (AudioDirector.Instance != null)
        {
            AudioDirector.Instance.PlayExploreMusic(0.6f);
            AudioDirector.Instance.StartAmbience();
        }
    }

    public void StartNewGame()
    {
        PendingLoad = null;
        PendingNewGame = true;
        ReloadScene();
    }

    public void ContinueGame()
    {
        SaveData data = SaveSystem.Load();
        if (data == null)
            return;

        PendingLoad = data;
        PendingNewGame = false;
        ReloadScene();
    }

    public void ReturnToMenu()
    {
        PendingLoad = null;
        PendingNewGame = false;
        ReloadScene();
    }

    public void QuitGame()
    {
        SettingsStore.SaveAll();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ReloadScene()
    {
        Time.timeScale = 1f;
        PhysicsWorld.SetWorldTimeScale(1f);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void StartGameplay(bool fromSave)
    {
        if (!fromSave)
            Progress = CreateDefaultProgress();

        Vector2 spawn = SpawnPosition;

        if (Player != null)
        {
            Player.gameObject.SetActive(true);
            Player.SetAbilities((PlayerAbility)Progress.abilities);
            Player.SetSpawnPoint(spawn);
            Player.TeleportAndReset(spawn);
        }

        if (PlayerHealth != null)
        {
            PlayerHealth.ApplySave(Progress, true);
            PlayerHealth.SetInvulnerable(1.2f);
        }

        if (CameraRig != null)
        {
            CameraRig.Follow(Player != null ? Player.transform : null);
            CameraRig.SnapTo(spawn);
        }

        if (Level != null)
        {
            Level.MarkCheckpoint(Progress.checkpointId);
            Level.ResetEnemies();
        }

        if (UI != null)
        {
            UI.HideMenu();
            UI.SetHudVisible(true);
            UI.SetEssence(Progress.essence);
            UI.ShowAreaTitle(Level != null ? Level.GetRoomTitle(spawn) : "Лес");
        }

        State = GameState.Playing;
        Time.timeScale = 1f;

        if (AudioDirector.Instance != null)
        {
            AudioDirector.Instance.PlayExploreMusic();
            AudioDirector.Instance.StartAmbience();
        }
    }

    // ------------------------------------------------------------------ кадр

    void Update()
    {
        if (State == GameState.Playing)
        {
            Progress.playTime += Time.unscaledDeltaTime;

            _roomCheckTimer -= Time.unscaledDeltaTime;
            if (_roomCheckTimer <= 0f)
            {
                _roomCheckTimer = 0.3f;
                CheckRoom();
            }
        }
    }

    void CheckRoom()
    {
        if (Level == null || Player == null)
            return;

        Vector2 position = Player.transform.position;
        RoomDef room = Level.RoomAt(position);
        if (room == null || room == _currentRoom)
            return;

        _currentRoom = room;
        if (!Progress.HasRoom(room.Id))
        {
            Progress.DiscoverRoom(room.Id);
            UI?.ShowAreaTitle(room.Title);
        }
    }

    // ------------------------------------------------------------------ здоровье и энергия

    void OnHealthChanged(int current, int max) => UI?.SetHealth(current, max);
    void OnEnergyChanged(float current, float max) => UI?.SetEnergy(current, max);

    // ------------------------------------------------------------------ чекпоинты

    public void ActivateCheckpoint(SoulLink link, PlayerHealth health)
    {
        if (State != GameState.Playing || link == null || health == null)
            return;

        Vector2 spawn = link.RespawnPosition;
        Progress.hasCheckpoint = true;
        Progress.spawnX = spawn.x;
        Progress.spawnY = spawn.y;
        Progress.checkpointId = link.Id;
        Progress.health = health.MaxHealth;
        Progress.maxHealth = health.MaxHealth;
        Progress.energy = health.MaxEnergy;
        Progress.maxEnergy = health.MaxEnergy;
        Progress.abilities = (int)Player.Unlocked;
        Progress.upgradeAttack = health.AttackBonus;
        Progress.upgradeFocus = health.FocusLevel;

        Player.SetSpawnPoint(spawn);
        health.RestoreFull();
        link.MarkActivated();
        SetFlag("checkpoint:" + link.Id);
        SaveSystem.Save(Progress);

        UI?.ShowAreaTitle(Level != null ? Level.GetRoomTitle(spawn) : "Духовный Колодец");
        Notify("Прогресс сохранён. Духовный Колодец восстановлен.", Palette.SpiritCyan, 3f);
    }

    public void SaveNow()
    {
        if (State != GameState.Playing || Progress == null)
            return;

        Progress.health = PlayerHealth.Health;
        Progress.maxHealth = PlayerHealth.MaxHealth;
        Progress.energy = PlayerHealth.Energy;
        Progress.maxEnergy = PlayerHealth.MaxEnergy;
        Progress.abilities = (int)Player.Unlocked;
        SaveSystem.Save(Progress);
    }

    /// <summary>Быстрое перемещение между уже открытыми Духовными Колодцами (клавиша T у колодца).</summary>
    public void TeleportToNextCheckpoint(string currentId)
    {
        if (State != GameState.Playing || Level == null || Player == null)
            return;

        IReadOnlyList<SoulLink> links = Level.Checkpoints;
        int current = -1;
        for (int i = 0; i < links.Count; i++)
        {
            if (links[i] != null && links[i].Id == currentId)
            {
                current = i;
                break;
            }
        }

        for (int step = 1; step <= links.Count; step++)
        {
            SoulLink link = links[(current + step + links.Count) % links.Count];
            if (link == null || link.Id == currentId)
                continue;

            if (!Progress.HasFlag("checkpoint:" + link.Id))
                continue;

            Vector2 position = link.RespawnPosition;
            Player.TeleportAndReset(position);
            PlayerHealth?.SetInvulnerable(1.4f);
            CameraRig?.SnapTo(position);
            VfxManager.Instance?.Burst(position, Palette.SpiritCyan, 26, 3f, 0.26f, 0.9f);
            AudioDirector.Instance?.PlaySfx(Sfx.Checkpoint, 0.8f);
            Notify("Перемещение к колодцу «" + link.Title + "»", Palette.SpiritCyan);
            return;
        }

        Notify("Других открытых Духовных Колодцев пока нет", Palette.TextDim);
    }

    // ------------------------------------------------------------------ способности

    public void GrantAbility(PlayerAbility ability, string shrineId, string title)
    {
        if (Player == null || Player.Has(ability))
            return;

        Player.Unlock(ability);
        Progress.abilities = (int)Player.Unlocked;
        SetFlag("shrine:" + shrineId);
        SaveSystem.Save(Progress);

        UI?.ShowAbilityToast(title, ability);
        AudioDirector.Instance?.PlaySfx(Sfx.Unlock, 1f);
    }

    // ------------------------------------------------------------------ флаги и сущность

    public bool HasFlag(string id) => Progress != null && Progress.HasFlag(id);

    public void SetFlag(string id)
    {
        if (Progress == null || string.IsNullOrEmpty(id))
            return;
        Progress.SetFlag(id);
    }

    public void AddEssence(int amount)
    {
        if (Progress == null || amount == 0)
            return;

        Progress.essence = Mathf.Max(0, Progress.essence + amount);
        UI?.SetEssence(Progress.essence);
        if (amount > 0)
            AudioDirector.Instance?.PlaySfx(Sfx.Pickup, 0.45f, 0.2f);
    }

    public bool SpendEssence(int cost)
    {
        if (Progress == null || Progress.essence < cost)
            return false;

        Progress.essence -= cost;
        UI?.SetEssence(Progress.essence);
        return true;
    }

    public void Notify(string message, Color color, float duration = 2.6f)
    {
        UI?.ShowToast(message, color, duration);
    }

    // ------------------------------------------------------------------ древо навыков

    public int UpgradeLevel(UpgradeType type)
    {
        if (Progress == null)
            return 0;

        switch (type)
        {
            case UpgradeType.Vitality: return Progress.upgradeVitality;
            case UpgradeType.Flow: return Progress.upgradeFlow;
            case UpgradeType.Attack: return Progress.upgradeAttack;
            default: return Progress.upgradeFocus;
        }
    }

    public int UpgradeMaxLevel(UpgradeType type) => type == UpgradeType.Focus ? 1 : 3;

    public int UpgradeCost(UpgradeType type)
    {
        int level = UpgradeLevel(type);
        switch (type)
        {
            case UpgradeType.Vitality: return 30 + level * 25;
            case UpgradeType.Flow: return 25 + level * 20;
            case UpgradeType.Attack: return 40 + level * 30;
            default: return 25;
        }
    }

    public bool CanBuyUpgrade(UpgradeType type) =>
        UpgradeLevel(type) < UpgradeMaxLevel(type) && Progress.essence >= UpgradeCost(type);

    public bool BuyUpgrade(UpgradeType type)
    {
        if (!CanBuyUpgrade(type))
        {
            AudioDirector.Instance?.PlaySfx(Sfx.MenuClick, 0.4f);
            return false;
        }

        int cost = UpgradeCost(type);
        if (!SpendEssence(cost))
            return false;

        switch (type)
        {
            case UpgradeType.Vitality:
                Progress.upgradeVitality++;
                PlayerHealth?.AddMaxHealth(1);
                Notify("Живучесть +1 сердце", Palette.Life);
                break;
            case UpgradeType.Flow:
                Progress.upgradeFlow++;
                PlayerHealth?.AddMaxEnergy(20f);
                Notify("Поток +20 энергии", Palette.Energy);
                break;
            case UpgradeType.Attack:
                Progress.upgradeAttack++;
                PlayerHealth?.AddAttackBonus(1);
                Notify("Острота +1 урон", Palette.Gold);
                break;
            case UpgradeType.Focus:
                Progress.upgradeFocus++;
                PlayerHealth?.AddFocusLevel(1);
                Notify("Сосредоточенность: Bash дешевле", Palette.SpiritCyan);
                break;
        }

        SaveNow();
        AudioDirector.Instance?.PlaySfx(Sfx.Unlock, 0.8f);
        return true;
    }

    // ------------------------------------------------------------------ смерть и возрождение

    public void OnPlayerDied()
    {
        if (State != GameState.Playing)
            return;

        State = GameState.Dead;
        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        yield return new WaitForSecondsRealtime(1.1f);
        Time.timeScale = 0f;
        UI?.ShowDeath();
    }

    public void RespawnAfterDeath()
    {
        Time.timeScale = 1f;
        PhysicsWorld.SetWorldTimeScale(1f);

        Vector2 spawn = SpawnPosition;
        PlayerHealth?.Revive(spawn);
        Player?.TeleportAndReset(spawn);
        Level?.ResetEnemies();
        Level?.ResetBossFight();
        CameraRig?.SnapTo(spawn);
        UI?.HideDeath();

        State = GameState.Playing;
        AudioDirector.Instance?.PlayExploreMusic();

        if (Level != null)
        {
            _currentRoom = Level.RoomAt(spawn);
            UI?.ShowAreaTitle(Level.GetRoomTitle(spawn));
        }
    }

    public void OnPlayerFell()
    {
        if (State != GameState.Playing)
            return;

        PlayerHealth?.TakeDamage(new DamageInfo(1, Vector2.up, 0f, DamageSource.Hazard));
        if (PlayerHealth != null && PlayerHealth.IsAlive)
        {
            Vector2 spawn = SpawnPosition;
            Player?.TeleportAndReset(spawn);
            PlayerHealth.SetInvulnerable(1.5f);
            CameraRig?.SnapTo(spawn);
            Notify("Дух вернулся к последнему колодцу", Palette.SpiritCyan);
        }
    }

    // ------------------------------------------------------------------ пауза

    public void TogglePause()
    {
        if (State == GameState.Playing)
            Pause();
        else if (State == GameState.Paused)
            Resume();
    }

    public void Pause()
    {
        if (State != GameState.Playing)
            return;

        State = GameState.Paused;
        Time.timeScale = 0f;
        UI?.ShowPause();
    }

    public void Resume()
    {
        if (State != GameState.Paused)
            return;

        State = GameState.Playing;
        Time.timeScale = 1f;
        UI?.HidePause();
    }

    /// <summary>Пауза для оверлеев (карта, древо навыков) без показа меню паузы.</summary>
    public void SetUiPause(bool paused)
    {
        if (paused && State == GameState.Playing)
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
        }
        else if (!paused && State == GameState.Paused)
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
        }
    }

    // ------------------------------------------------------------------ босс

    public void BossStarted(EnemyBase boss)
    {
        UI?.ShowBossBar(boss);
        AudioDirector.Instance?.PlayBossMusic();
        Notify("Древний Страж пробудился", Palette.Boss, 3f);
    }

    public void OnBossDamaged(EnemyBase boss)
    {
        UI?.SetBossHealth(boss.Health, boss.MaxHealth);
    }

    public void OnBossDefeated(EnemyBase boss)
    {
        SetFlag("boss_defeated");
        Progress.finished = true;
        UI?.HideBossBar();
        AudioDirector.Instance?.PlayExploreMusic(1.5f);
        SaveNow();
        StartCoroutine(VictoryRoutine(boss));
    }

    IEnumerator VictoryRoutine(EnemyBase boss)
    {
        yield return new WaitForSecondsRealtime(2.4f);
        State = GameState.Victory;
        Time.timeScale = 0f;
        UI?.ShowVictory(Progress, boss);
    }

    public void OnEnemyKilled(EnemyBase enemy)
    {
        // статистика не ведётся, крючок оставлен для будущих ачивок
    }

    // ------------------------------------------------------------------ прочее

    public void DiscoverRoom(RoomDef room)
    {
        if (room == null || Progress == null)
            return;
        Progress.DiscoverRoom(room.Id);
    }

    public RoomDef CurrentRoom => _currentRoom;
}
