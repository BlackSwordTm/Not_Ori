using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Весь интерфейс: HUD, главное меню, пауза, карта, древо навыков, настройки,
/// экраны смерти и победы. Собирается из кода, чтобы не зависеть от префабов.
/// </summary>
public class UIRoot : MonoBehaviour
{
    Canvas _canvas;
    RectTransform _hud;
    RectTransform _menu;
    RectTransform _pause;
    RectTransform _map;
    RectTransform _skill;
    RectTransform _death;
    RectTransform _victory;
    RectTransform _settings;

    Image _healthFill;
    Image _energyFill;
    Image _bossFill;
    Image _damageFlash;
    Text _healthText;
    Text _energyText;
    Text _essenceText;
    Text _areaText;
    Text _toastText;
    Text _bossName;
    Text _hintText;
    Text _deathStats;
    Text _victoryStats;
    GameObject _bossBar;
    GameObject _toastPanel;
    CanvasGroup _toastGroup;
    CanvasGroup _areaGroup;

    Image[] _abilityIcons;
    Text[] _abilityKeys;
    PlayerAbility _lastAbility = (PlayerAbility)(-1);
    static readonly PlayerAbility[] AbilityOrder =
    {
        PlayerAbility.DoubleJump,
        PlayerAbility.WallClimb,
        PlayerAbility.Dash,
        PlayerAbility.Glide,
        PlayerAbility.Bash,
        PlayerAbility.Grapple
    };
    static readonly string[] AbilityKeys = { "␣␣", "W/S", "⇧", "␣", "F", "E" };
    static readonly string[] AbilityHints =
    {
        "Space в воздухе — двойной прыжок",
        "W/S у мшистой стены — лазание",
        "Shift — рывок",
        "Удерживай Space в падении — парение",
        "F / ЛКМ — Отклик: оттолкнись от врага или снаряда",
        "E — крюк-кошка"
    };

    Button _continueButton;
    Text _continueLabel;
    Text _skillEssence;
    readonly Text[] _upgradeLevels = new Text[4];
    readonly Text[] _upgradeCosts = new Text[4];
    readonly Text[] _settingsValues = new Text[6];
    RectTransform _mapContent;
    RectTransform _playerMarker;
    readonly List<Image> _mapRooms = new List<Image>();
    readonly List<Text> _mapLabels = new List<Text>();
    readonly List<Image> _mapCheckpointIcons = new List<Image>();
    Image _bossMarker;

    readonly List<Button> _navButtons = new List<Button>();
    int _navIndex;
    int _overlay;            // 0 — нет, 1 — пауза, 2 — карта, 3 — древо, 4 — смерть, 5 — победа, 6 — настройки, 7 — меню
    int _previousOverlay;
    bool _resumeAfterOverlay;
    bool _blockInputFrame;

    Coroutine _toastRoutine;
    Coroutine _areaRoutine;
    float _damageAlpha;

    void Awake()
    {
        Build();
    }

    // ------------------------------------------------------------------ сборка

    public void Build()
    {
        if (_canvas != null)
            return;

        EnsureEventSystem();

        GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        _canvas = canvasGo.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // фон для читаемости
        _hud = UITheme.Stretch(canvasGo.transform, "HUD");
        BuildHud();

        _menu = UITheme.Stretch(canvasGo.transform, "Menu");
        BuildMenu();

        _pause = UITheme.Stretch(canvasGo.transform, "Pause");
        BuildPause();

        _map = UITheme.Stretch(canvasGo.transform, "Map");
        BuildMap();

        _skill = UITheme.Stretch(canvasGo.transform, "SkillTree");
        BuildSkillTree();

        _settings = UITheme.Stretch(canvasGo.transform, "Settings");
        BuildSettings();

        _death = UITheme.Stretch(canvasGo.transform, "Death");
        BuildDeath();

        _victory = UITheme.Stretch(canvasGo.transform, "Victory");
        BuildVictory();

        _damageFlash = UITheme.Panel(_hud, "DamageFlash", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2200f, 1300f), new Color(0.8f, 0.1f, 0.1f, 0f));
        _damageFlash.transform.SetAsLastSibling();

        HideAll();
        _hud.gameObject.SetActive(true);
    }

    void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        InputSystemUIInputModule module = go.GetComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
    }

    void HideAll()
    {
        _menu.gameObject.SetActive(false);
        _pause.gameObject.SetActive(false);
        _map.gameObject.SetActive(false);
        _skill.gameObject.SetActive(false);
        _death.gameObject.SetActive(false);
        _victory.gameObject.SetActive(false);
        _settings.gameObject.SetActive(false);
        _overlay = 0;
        _navButtons.Clear();
    }

    // ------------------------------------------------------------------ HUD

    void BuildHud()
    {
        Image vitals = UITheme.Panel(_hud, "Vitals", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(26f, -26f), new Vector2(390f, 116f), UITheme.PanelColor);
        vitals.raycastTarget = false;

        Sprite heart = ArtLibrary.Heart(64);
        Image heartImage = UITheme.Panel(vitals.transform, "HeartIcon", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -18f), new Vector2(34f, 34f), Palette.Life);
        heartImage.sprite = heart;
        heartImage.type = Image.Type.Simple;

        UITheme.Bar(vitals.transform, "HealthBar", new Vector2(64f, -16f), new Vector2(296f, 26f),
            Palette.Life, out _healthFill);

        _healthText = UITheme.Label(vitals.transform, "5 / 5", 17, Palette.Text, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(64f, -16f), new Vector2(296f, 26f));

        UITheme.Bar(vitals.transform, "EnergyBar", new Vector2(64f, -50f), new Vector2(250f, 14f),
            Palette.Energy, out _energyFill);
        _energyText = UITheme.Label(vitals.transform, "100", 13, Palette.TextDim, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(322f, -50f), new Vector2(60f, 14f));

        Image essenceIcon = UITheme.Panel(vitals.transform, "EssenceIcon", new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(64f, -74f), new Vector2(20f, 20f), Palette.Gold);
        essenceIcon.sprite = ArtLibrary.Star(64);
        essenceIcon.type = Image.Type.Simple;

        _essenceText = UITheme.Label(vitals.transform, "0", 20, Palette.Gold, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(92f, -82f), new Vector2(200f, 28f));

        // способности
        Image abilities = UITheme.Panel(_hud, "Abilities", new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-26f, -26f), new Vector2(374f, 92f), UITheme.PanelColor);
        abilities.raycastTarget = false;

        _abilityIcons = new Image[AbilityOrder.Length];
        _abilityKeys = new Text[AbilityOrder.Length];
        for (int i = 0; i < AbilityOrder.Length; i++)
        {
            float x = 16f + i * 60f;
            Image slot = UITheme.Panel(abilities.transform, "Slot" + i, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, -14f), new Vector2(48f, 48f), new Color(0.02f, 0.05f, 0.05f, 0.85f));
            slot.raycastTarget = false;

            Image icon = UITheme.Panel(slot.transform, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 2f), new Vector2(30f, 30f), AbilityColor(i));
            icon.sprite = AbilityIcon(i);
            icon.type = Image.Type.Simple;
            icon.raycastTarget = false;
            _abilityIcons[i] = icon;

            _abilityKeys[i] = UITheme.Label(slot.transform, AbilityKeys[i], 11, Palette.TextDim,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(46f, 16f));
        }

        // название зоны
        _areaGroup = new GameObject("AreaGroup", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
        _areaGroup.transform.SetParent(_hud, false);
        RectTransform areaRect = (RectTransform)_areaGroup.transform;
        areaRect.anchorMin = new Vector2(0.5f, 1f);
        areaRect.anchorMax = new Vector2(0.5f, 1f);
        areaRect.pivot = new Vector2(0.5f, 1f);
        areaRect.anchoredPosition = new Vector2(0f, -196f);
        areaRect.sizeDelta = new Vector2(1100f, 80f);
        _areaText = UITheme.Label(areaRect, "Лесная колыбель", 42, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 80f));
        _areaGroup.alpha = 0f;

        // полоса босса
        _bossBar = UITheme.Panel(_hud, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -112f), new Vector2(780f, 62f), UITheme.PanelColor).gameObject;
        _bossName = UITheme.Label(_bossBar.transform, "ДРЕВНИЙ СТРАЖ", 20, Palette.Boss, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(22f, -8f), new Vector2(500f, 26f));
        UITheme.Bar(_bossBar.transform, "BossFill", new Vector2(20f, -36f), new Vector2(740f, 16f),
            Palette.Boss, out _bossFill);
        _bossBar.SetActive(false);

        // тост
        _toastPanel = UITheme.Panel(_hud, "Toast", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 96f), new Vector2(900f, 58f), UITheme.PanelLight).gameObject;
        _toastGroup = _toastPanel.AddComponent<CanvasGroup>();
        _toastGroup.alpha = 0f;
        _toastText = UITheme.Label(_toastPanel.transform, "", 22, Palette.Text, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(870f, 50f));
        _toastPanel.SetActive(false);

        _hintText = UITheme.Label(_hud, "A/D — движение   Space — прыжок   J — удар   Shift — рывок\nF — Отклик   E — крюк   Q — лечение   Esc — пауза   M — карта",
            17, Palette.TextDim, TextAnchor.LowerLeft,
            new Vector2(0f, 0f), new Vector2(26f, 22f), new Vector2(900f, 56f));
    }

    static Sprite AbilityIcon(int index)
    {
        switch (index)
        {
            case 0: return ArtLibrary.Diamond(64);
            case 1: return ArtLibrary.Cross(64, 0.18f);
            case 2: return ArtLibrary.Triangle(64);
            case 3: return ArtLibrary.VerticalFade(64, 1f);
            case 4: return ArtLibrary.Star(64);
            default: return ArtLibrary.Ring(64, 7f);
        }
    }

    static Color AbilityColor(int index)
    {
        switch (index)
        {
            case 0: return Palette.SpiritCyan;
            case 1: return Palette.MossBright;
            case 2: return Palette.Danger;
            case 3: return Palette.Energy;
            case 4: return Palette.Gold;
            default: return Palette.Boss;
        }
    }

    // ------------------------------------------------------------------ меню

    void BuildMenu()
    {
        Image bg = UITheme.Panel(_menu, "Background", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.015f, 0.04f, 0.045f, 0.72f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Label(_menu, "NOT ORI", 104, Palette.Spirit, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 258f), new Vector2(1000f, 120f));

        UITheme.Label(_menu, "Д У Х   Л Е С А", 30, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 184f), new Vector2(900f, 50f));

        UITheme.Label(_menu, "метроидвания о духе, который возвращает жизнь умирающему лесу",
            20, Palette.TextDim, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1100f, 40f));

        _continueButton = UITheme.Button(_menu, "Продолжить", new Vector2(0f, 40f), new Vector2(360f, 58f),
            () => GameManager.Instance.ContinueGame(), 26);
        _continueLabel = _continueButton.GetComponentInChildren<Text>();

        UITheme.Button(_menu, "Новая игра", new Vector2(0f, -30f), new Vector2(360f, 58f),
            () => GameManager.Instance.StartNewGame(), 26);

        UITheme.Button(_menu, "Настройки", new Vector2(0f, -100f), new Vector2(360f, 58f),
            () => OpenSettings(true), 26);

        UITheme.Button(_menu, "Выход", new Vector2(0f, -170f), new Vector2(360f, 58f),
            () => GameManager.Instance.QuitGame(), 26);

        UITheme.Label(_menu, "WASD — движение   Space — прыжок   J — удар   Shift — рывок   F — Отклик   E — крюк",
            18, Palette.TextDim, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1400f, 30f));

        UITheme.Label(_menu, "MCP-команда: Громов, Заречнев, Иргит, Нагорнов · 231-339 · 2026",
            15, new Color(0.45f, 0.58f, 0.55f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1400f, 24f));
    }

    public void ShowMainMenu(bool hasSave)
    {
        HideAll();
        _menu.gameObject.SetActive(true);
        _overlay = 7;
        _continueButton.interactable = hasSave;
        _continueLabel.text = "Продолжить";
        SetNav(new List<Button> { _continueButton, _menu.Find("Button_Новая игра").GetComponent<Button>(),
            _menu.Find("Button_Настройки").GetComponent<Button>(), _menu.Find("Button_Выход").GetComponent<Button>() }, hasSave ? 0 : 1);
        _hud.gameObject.SetActive(false);
    }

    public void HideMenu()
    {
        _menu.gameObject.SetActive(false);
        _overlay = 0;
        _navButtons.Clear();
    }

    // ------------------------------------------------------------------ пауза

    void BuildPause()
    {
        Image bg = UITheme.Panel(_pause, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.01f, 0.03f, 0.035f, 0.7f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Panel(_pause, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(560f, 600f), UITheme.PanelColor);

        UITheme.Label(_pause, "ПАУЗА", 44, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 236f), new Vector2(520f, 60f));

        UITheme.Button(_pause, "Продолжить", new Vector2(0f, 140f), new Vector2(380f, 56f),
            () => GameManager.Instance.Resume(), 25);
        UITheme.Button(_pause, "Карта", new Vector2(0f, 72f), new Vector2(380f, 56f), OpenMap, 25);
        UITheme.Button(_pause, "Древо навыков", new Vector2(0f, 4f), new Vector2(380f, 56f), OpenSkillTree, 25);
        UITheme.Button(_pause, "Настройки", new Vector2(0f, -64f), new Vector2(380f, 56f),
            () => OpenSettings(false), 25);
        UITheme.Button(_pause, "Сохранить и в меню", new Vector2(0f, -132f), new Vector2(380f, 56f),
            () =>
            {
                GameManager.Instance.SaveNow();
                GameManager.Instance.ReturnToMenu();
            }, 23);
        UITheme.Button(_pause, "Выход из игры", new Vector2(0f, -200f), new Vector2(380f, 56f),
            () => GameManager.Instance.QuitGame(), 25);
    }

    public void ShowPause()
    {
        HideAll();
        _pause.gameObject.SetActive(true);
        _overlay = 1;
        SetNav(new List<Button>
        {
            _pause.Find("Button_Продолжить").GetComponent<Button>(),
            _pause.Find("Button_Карта").GetComponent<Button>(),
            _pause.Find("Button_Древо навыков").GetComponent<Button>(),
            _pause.Find("Button_Настройки").GetComponent<Button>(),
            _pause.Find("Button_Сохранить и в меню").GetComponent<Button>(),
            _pause.Find("Button_Выход из игры").GetComponent<Button>()
        }, 0);
    }

    public void HidePause()
    {
        _pause.gameObject.SetActive(false);
        _overlay = 0;
        _navButtons.Clear();
    }

    // ------------------------------------------------------------------ карта

    void BuildMap()
    {
        Image bg = UITheme.Panel(_map, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.01f, 0.03f, 0.035f, 0.82f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Panel(_map, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1360f, 800f), new Color(0.018f, 0.045f, 0.05f, 0.985f));
        UITheme.Label(_map, "КАРТА БИОМА", 38, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 340f), new Vector2(700f, 50f));

        _mapContent = UITheme.Rect(_map, "MapContent", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 0f), new Vector2(1200f, 580f));

        UITheme.Label(_map, "◆ вы здесь      ◆ колодец      ■ исследовано      ■ не открыто      ✦ босс",
            16, Palette.TextDim, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1100f, 26f));

        UITheme.Button(_map, "Закрыть", new Vector2(0f, -356f), new Vector2(300f, 52f), CloseOverlay, 24);
    }

    public void OpenMap()
    {
        if (GameManager.Instance == null || _overlay == 2 || _overlay == 3)
            return;

        _previousOverlay = _overlay;
        bool wasPlaying = GameManager.Instance.State == GameState.Playing;
        _resumeAfterOverlay = wasPlaying;
        if (wasPlaying)
            GameManager.Instance.SetUiPause(true);

        _pause.gameObject.SetActive(false);
        _skill.gameObject.SetActive(false);
        _settings.gameObject.SetActive(false);
        _map.gameObject.SetActive(true);
        _overlay = 2;
        SetHudVisible(false);

        RefreshMap();
        SetNav(new List<Button> { _map.Find("Button_Закрыть").GetComponent<Button>() }, 0);
    }

    void RefreshMap()
    {
        if (GameManager.Instance == null || GameManager.Instance.Level == null)
            return;

        LevelBuilder level = GameManager.Instance.Level;
        Vector2 contentSize = _mapContent.sizeDelta;

        // карта строится по реальным границам комнат, а не по всему миру —
        // иначе половина панели уходит в пустоту
        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i < level.Rooms.Count; i++)
        {
            Rect r = level.Rooms[i].Bounds;
            minX = Mathf.Min(minX, r.xMin);
            minY = Mathf.Min(minY, r.yMin);
            maxX = Mathf.Max(maxX, r.xMax);
            maxY = Mathf.Max(maxY, r.yMax);
        }
        Rect bounds = new Rect(minX - 2f, minY - 2f, (maxX - minX) + 4f, (maxY - minY) + 4f);
        float scale = Mathf.Min(contentSize.x / bounds.width, contentSize.y / bounds.height) * 0.9f;

        if (_mapRooms.Count == 0)
        {
            for (int i = 0; i < level.Rooms.Count; i++)
            {
                RoomDef room = level.Rooms[i];
                Image image = UITheme.Panel(_mapContent, "Room_" + room.Id, new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(room.Bounds.width * scale - 4f, room.Bounds.height * scale - 4f),
                    new Color(0.1f, 0.2f, 0.19f, 1f));
                image.sprite = ArtLibrary.White;
                image.type = Image.Type.Sliced;
                _mapRooms.Add(image);

                Text label = UITheme.Label(image.transform, room.Title, 13, Palette.TextDim,
                    TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero,
                    new Vector2(Mathf.Max(60f, image.rectTransform.sizeDelta.x), 40f));
                _mapLabels.Add(label);
            }

            for (int i = 0; i < level.Checkpoints.Count; i++)
            {
                Image icon = UITheme.Panel(_mapContent, "Checkpoint", new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f), Palette.SpiritCyan);
                icon.sprite = ArtLibrary.Diamond(64);
                icon.type = Image.Type.Simple;
                icon.raycastTarget = false;
                _mapCheckpointIcons.Add(icon);
            }

            _bossMarker = UITheme.Panel(_mapContent, "Boss", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f), Palette.Danger);
            _bossMarker.sprite = ArtLibrary.Diamond(64);
            _bossMarker.type = Image.Type.Simple;
            _bossMarker.raycastTarget = false;

            _playerMarker = UITheme.Rect(_mapContent, "Player", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(22f, 22f));
            Image marker = _playerMarker.gameObject.AddComponent<Image>();
            marker.sprite = ArtLibrary.Diamond(64);
            marker.color = Palette.Gold;
            marker.raycastTarget = false;
            _playerMarker.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        Vector2 offset = new Vector2(
            -(bounds.x + bounds.width * 0.5f) * scale,
            -(bounds.y + bounds.height * 0.5f) * scale);

        for (int i = 0; i < level.Rooms.Count && i < _mapRooms.Count; i++)
        {
            RoomDef room = level.Rooms[i];
            RectTransform rect = _mapRooms[i].rectTransform;
            Vector2 center = new Vector2(room.Bounds.x + room.Bounds.width * 0.5f,
                room.Bounds.y + room.Bounds.height * 0.5f);
            rect.anchoredPosition = center * scale + offset;
            rect.sizeDelta = new Vector2(Mathf.Max(18f, room.Bounds.width * scale - 6f),
                Mathf.Max(18f, room.Bounds.height * scale - 6f));

            bool discovered = GameManager.Instance.Progress.HasRoom(room.Id);
            bool current = GameManager.Instance.CurrentRoom == room;
            Color color = current ? new Color(0.22f, 0.62f, 0.5f, 1f)
                : discovered ? new Color(0.12f, 0.3f, 0.27f, 1f)
                : new Color(0.05f, 0.09f, 0.09f, 0.85f);
            _mapRooms[i].color = color;
            _mapLabels[i].text = discovered ? room.Title : "?";
            _mapLabels[i].color = discovered ? Palette.Text : Palette.TextDim;
            _mapLabels[i].rectTransform.sizeDelta = new Vector2(Mathf.Max(60f, rect.sizeDelta.x), 40f);
        }

        for (int i = 0; i < level.Checkpoints.Count && i < _mapCheckpointIcons.Count; i++)
        {
            SoulLink link = level.Checkpoints[i];
            if (link == null)
                continue;

            bool active = GameManager.Instance.Progress.HasFlag("checkpoint:" + link.Id);
            _mapCheckpointIcons[i].rectTransform.anchoredPosition =
                (Vector2)link.transform.position * scale + offset;
            _mapCheckpointIcons[i].color = active
                ? Palette.SpiritCyan
                : Palette.WithAlpha(Palette.TextDim, 0.45f);
        }

        if (_bossMarker != null)
        {
            RoomDef bossRoom = null;
            for (int i = 0; i < level.Rooms.Count; i++)
                if (level.Rooms[i].Id == "boss")
                    bossRoom = level.Rooms[i];

            if (bossRoom != null)
            {
                bool seen = GameManager.Instance.Progress.HasRoom(bossRoom.Id);
                Vector2 bossPosition = bossRoom.Bounds.center +
                    new Vector2(bossRoom.Bounds.width * 0.32f, -bossRoom.Bounds.height * 0.32f);
                _bossMarker.rectTransform.anchoredPosition = bossPosition * scale + offset;
                _bossMarker.color = seen ? Palette.Danger : Palette.WithAlpha(Palette.Danger, 0.35f);
            }
        }

        if (_playerMarker != null && GameManager.Instance.Player != null)
        {
            Vector2 position = GameManager.Instance.Player.transform.position;
            _playerMarker.anchoredPosition = position * scale + offset;
        }
    }

    // ------------------------------------------------------------------ древо навыков

    void BuildSkillTree()
    {
        Image bg = UITheme.Panel(_skill, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.01f, 0.03f, 0.035f, 0.82f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Panel(_skill, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1000f, 700f), new Color(0.018f, 0.045f, 0.05f, 0.985f));

        UITheme.Label(_skill, "ДРЕВО ПРЕДКОВ", 38, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(800f, 50f));
        _skillEssence = UITheme.Label(_skill, "Сущность: 0", 22, Palette.Gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 258f), new Vector2(600f, 34f));

        string[] names = { "Живучесть  (+1 сердце)", "Поток  (+20 энергии)", "Острота  (+1 урон)", "Сосредоточенность  (Bash)" };
        for (int i = 0; i < 4; i++)
        {
            float y = 160f - i * 96f;

            UITheme.Panel(_skill, "Row" + i, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(860f, 76f), new Color(0.055f, 0.13f, 0.13f, 0.9f));

            UITheme.Label(_skill, names[i], 24, Palette.Text, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(-150f, y + 10f), new Vector2(560f, 28f));

            _upgradeLevels[i] = UITheme.Label(_skill, "ур. 0", 17, Palette.TextDim, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(-150f, y - 16f), new Vector2(400f, 22f));

            _upgradeCosts[i] = UITheme.Label(_skill, "", 17, Palette.Gold, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(160f, y - 16f), new Vector2(240f, 22f));

            int index = i;
            Button buy = UITheme.Button(_skill, "Купить", new Vector2(310f, y), new Vector2(170f, 52f),
                () =>
                {
                    GameManager.Instance.BuyUpgrade((UpgradeType)index);
                    RefreshSkillTree();
                }, 21);
            buy.name = "Buy" + i;
        }

        UITheme.Button(_skill, "Закрыть", new Vector2(0f, -290f), new Vector2(280f, 52f), CloseOverlay, 24);
    }

    public void OpenSkillTree()
    {
        if (GameManager.Instance == null || _overlay == 3)
            return;

        bool wasPlaying = GameManager.Instance.State == GameState.Playing;
        _resumeAfterOverlay = wasPlaying;
        if (wasPlaying)
            GameManager.Instance.SetUiPause(true);

        _pause.gameObject.SetActive(false);
        _map.gameObject.SetActive(false);
        _skill.gameObject.SetActive(true);
        _overlay = 3;
        SetHudVisible(false);

        RefreshSkillTree();
        List<Button> buttons = new List<Button>();
        for (int i = 0; i < 4; i++)
            buttons.Add(_skill.Find("Buy" + i).GetComponent<Button>());
        buttons.Add(_skill.Find("Button_Закрыть").GetComponent<Button>());
        SetNav(buttons, 0);
    }

    void RefreshSkillTree()
    {
        if (GameManager.Instance == null)
            return;

        _skillEssence.text = "Сущность: " + GameManager.Instance.Progress.essence;

        for (int i = 0; i < 4; i++)
        {
            UpgradeType type = (UpgradeType)i;
            int level = GameManager.Instance.UpgradeLevel(type);
            int max = GameManager.Instance.UpgradeMaxLevel(type);
            _upgradeLevels[i].text = "уровень " + level + " / " + max;

            bool canBuy = GameManager.Instance.CanBuyUpgrade(type);
            _upgradeCosts[i].text = level >= max ? "максимум" : GameManager.Instance.UpgradeCost(type) + " сущности";
            _upgradeCosts[i].color = canBuy ? Palette.Gold : Palette.TextDim;
            _skill.Find("Buy" + i).GetComponent<Button>().interactable = canBuy;
        }
    }

    // ------------------------------------------------------------------ настройки

    void BuildSettings()
    {
        Image bg = UITheme.Panel(_settings, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.01f, 0.03f, 0.035f, 0.86f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Panel(_settings, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(820f, 660f), new Color(0.018f, 0.045f, 0.05f, 0.985f));

        UITheme.Label(_settings, "НАСТРОЙКИ", 38, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 272f), new Vector2(600f, 50f));

        string[] names = { "Общая громкость", "Музыка", "Звуки", "Полный экран", "Тряска камеры", "Подсказки" };
        for (int i = 0; i < 6; i++)
        {
            float y = 180f - i * 72f;

            UITheme.Label(_settings, names[i], 24, Palette.Text, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(-170f, y), new Vector2(380f, 34f));

            Vector2 valuePosition = i < 3 ? new Vector2(180f, y) : new Vector2(95f, y);
            _settingsValues[i] = UITheme.Label(_settings, "", 22, Palette.Accent, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), valuePosition, new Vector2(150f, 34f));

            if (i < 3)
            {
                int index = i;
                UITheme.Button(_settings, "−", new Vector2(70f, y), new Vector2(56f, 46f),
                    () => AdjustVolume(index, -0.1f), 26);
                UITheme.Button(_settings, "+", new Vector2(290f, y), new Vector2(56f, 46f),
                    () => AdjustVolume(index, 0.1f), 26);
            }
            else
            {
                int index = i;
                UITheme.Button(_settings, "Переключить", new Vector2(250f, y), new Vector2(220f, 46f),
                    () => ToggleSetting(index), 20);
            }
        }

        UITheme.Button(_settings, "Назад", new Vector2(0f, -262f), new Vector2(280f, 52f), CloseSettings, 24);
        RefreshSettings();
    }

    void RefreshSettings()
    {
        if (_settingsValues[0] == null)
            return;

        _settingsValues[0].text = Mathf.RoundToInt(SettingsStore.MasterVolume * 100f) + "%";
        _settingsValues[1].text = Mathf.RoundToInt(SettingsStore.MusicVolume * 100f) + "%";
        _settingsValues[2].text = Mathf.RoundToInt(SettingsStore.SfxVolume * 100f) + "%";
        _settingsValues[3].text = SettingsStore.Fullscreen ? "Вкл" : "Выкл";
        _settingsValues[4].text = SettingsStore.CameraShake ? "Вкл" : "Выкл";
        _settingsValues[5].text = SettingsStore.ShowHints ? "Вкл" : "Выкл";
    }

    void AdjustVolume(int index, float delta)
    {
        if (index == 0) SettingsStore.SetMaster(SettingsStore.MasterVolume + delta);
        else if (index == 1) SettingsStore.SetMusic(SettingsStore.MusicVolume + delta);
        else SettingsStore.SetSfx(SettingsStore.SfxVolume + delta);
        RefreshSettings();
        AudioDirector.Instance?.PlaySfx(Sfx.MenuClick, 0.5f);
    }

    void ToggleSetting(int index)
    {
        if (index == 3) SettingsStore.SetFullscreen(!SettingsStore.Fullscreen);
        else if (index == 4) SettingsStore.SetCameraShake(!SettingsStore.CameraShake);
        else SettingsStore.SetHints(!SettingsStore.ShowHints);
        RefreshSettings();
        AudioDirector.Instance?.PlaySfx(Sfx.MenuClick, 0.5f);
    }

    void OpenSettings(bool fromMenu)
    {
        _previousOverlay = _overlay;
        _settings.gameObject.SetActive(true);
        _menu.gameObject.SetActive(false);
        _pause.gameObject.SetActive(false);
        _overlay = 6;
        SetHudVisible(false);
        RefreshSettings();

        List<Button> buttons = new List<Button>();
        foreach (Button button in _settings.GetComponentsInChildren<Button>(true))
            buttons.Add(button);
        SetNav(buttons, 0);
    }

    void CloseSettings()
    {
        _settings.gameObject.SetActive(false);

        if (_previousOverlay == 7)
        {
            _menu.gameObject.SetActive(true);
            _overlay = 7;
            SetNav(new List<Button> { _continueButton, _menu.Find("Button_Новая игра").GetComponent<Button>(),
                _menu.Find("Button_Настройки").GetComponent<Button>(), _menu.Find("Button_Выход").GetComponent<Button>() }, 0);
        }
        else if (_previousOverlay == 1)
        {
            _pause.gameObject.SetActive(true);
            _overlay = 1;
            ShowPause();
            SetHudVisible(true);
        }
        else
        {
            _overlay = 0;
            _navButtons.Clear();
            SetHudVisible(GameManager.Instance != null && GameManager.Instance.State == GameState.Playing);
        }
    }

    // ------------------------------------------------------------------ смерть и победа

    void BuildDeath()
    {
        Image bg = UITheme.Panel(_death, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.02f, 0.01f, 0.01f, 0.82f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Panel(_death, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(980f, 480f), new Color(0.04f, 0.02f, 0.025f, 0.97f));

        UITheme.Label(_death, "ДУХ РАССЕЯЛСЯ", 58, Palette.Danger, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1000f, 80f));

        _deathStats = UITheme.Label(_death, "", 22, Palette.TextDim, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(900f, 40f));

        UITheme.Button(_death, "Возродиться у колодца", new Vector2(0f, -40f), new Vector2(420f, 58f),
            () => GameManager.Instance.RespawnAfterDeath(), 24);
        UITheme.Button(_death, "В главное меню", new Vector2(0f, -112f), new Vector2(420f, 58f),
            () => GameManager.Instance.ReturnToMenu(), 24);
    }

    public void ShowDeath()
    {
        HideAll();
        _hud.gameObject.SetActive(false);
        _death.gameObject.SetActive(true);
        _overlay = 4;
        _deathStats.text = "Лес ждёт. Колодец сохранил твой прогресс.";
        SetNav(new List<Button>
        {
            _death.Find("Button_Возродиться у колодца").GetComponent<Button>(),
            _death.Find("Button_В главное меню").GetComponent<Button>()
        }, 0);
    }

    public void HideDeath()
    {
        _death.gameObject.SetActive(false);
        _hud.gameObject.SetActive(true);
        _overlay = 0;
        _navButtons.Clear();
    }

    void BuildVictory()
    {
        Image bg = UITheme.Panel(_victory, "Dim", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(2400f, 1400f), new Color(0.02f, 0.05f, 0.04f, 0.86f), true);
        bg.sprite = ArtLibrary.White;
        bg.type = Image.Type.Simple;

        UITheme.Panel(_victory, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(1100f, 560f), new Color(0.02f, 0.06f, 0.055f, 0.97f));

        UITheme.Label(_victory, "ЛЕС СПАСЁН", 64, Palette.Spirit, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(1100f, 90f));

        _victoryStats = UITheme.Label(_victory, "", 24, Palette.Accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 76f), new Vector2(1000f, 120f));

        UITheme.Label(_victory, "Древний Страж отпустил корни. Песня леса снова звучит.",
            20, Palette.TextDim, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(1000f, 34f));

        UITheme.Button(_victory, "В главное меню", new Vector2(0f, -110f), new Vector2(360f, 56f),
            () => GameManager.Instance.ReturnToMenu(), 24);
    }

    public void ShowVictory(SaveData progress, EnemyBase boss)
    {
        HideAll();
        _hud.gameObject.SetActive(false);
        _victory.gameObject.SetActive(true);
        _overlay = 5;

        int minutes = Mathf.FloorToInt(progress.playTime / 60f);
        int seconds = Mathf.FloorToInt(progress.playTime % 60f);
        _victoryStats.text = "Время: " + minutes.ToString("00") + ":" + seconds.ToString("00")
            + "    Комнаты: " + progress.rooms.Count + "/10"
            + "    Сущность: " + progress.essence;

        SetNav(new List<Button> { _victory.Find("Button_В главное меню").GetComponent<Button>() }, 0);
    }

    // ------------------------------------------------------------------ HUD-API

    public void SetHudVisible(bool visible)
    {
        if (_hud != null)
            _hud.gameObject.SetActive(visible);
    }

    public void SetHealth(int current, int max)
    {
        if (_healthFill == null)
            return;

        _healthFill.fillAmount = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;
        _healthText.text = current + " / " + max;
        _damageAlpha = Mathf.Max(_damageAlpha, 0.3f);
    }

    public void SetEnergy(float current, float max)
    {
        if (_energyFill == null)
            return;
        _energyFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        _energyText.text = Mathf.RoundToInt(current).ToString();
    }

    public void SetEssence(int value)
    {
        if (_essenceText != null)
            _essenceText.text = value.ToString();
    }

    public void ShowAreaTitle(string title)
    {
        if (_areaText == null)
            return;

        _areaText.text = title;
        if (_areaRoutine != null)
            StopCoroutine(_areaRoutine);
        _areaRoutine = StartCoroutine(AreaRoutine());
    }

    IEnumerator AreaRoutine()
    {
        _areaGroup.alpha = 0f;
        for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
        {
            _areaGroup.alpha = t / 0.45f;
            yield return null;
        }
        _areaGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.1f);
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            _areaGroup.alpha = 1f - t / 0.7f;
            yield return null;
        }
        _areaGroup.alpha = 0f;
    }

    public void ShowToast(string message, Color color, float duration = 2.6f)
    {
        if (_toastPanel == null)
            return;

        _toastText.text = message;
        _toastText.color = color;
        _toastPanel.SetActive(true);

        if (_toastRoutine != null)
            StopCoroutine(_toastRoutine);
        _toastRoutine = StartCoroutine(ToastRoutine(duration));
    }

    IEnumerator ToastRoutine(float duration)
    {
        _toastGroup.alpha = 0f;
        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
        {
            _toastGroup.alpha = t / 0.2f;
            yield return null;
        }
        _toastGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(duration);
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            _toastGroup.alpha = 1f - t / 0.35f;
            yield return null;
        }
        _toastGroup.alpha = 0f;
        _toastPanel.SetActive(false);
    }

    public void ShowAbilityToast(string title, PlayerAbility ability)
    {
        int index = System.Array.IndexOf(AbilityOrder, ability);
        string hint = index >= 0 ? AbilityHints[index] : "";
        ShowToast("Новая способность: " + title + "  ·  " + hint, Palette.Accent, 4.2f);
        VfxManager.Instance?.Burst(GameManager.Instance.Player.transform.position, Palette.Accent, 20, 3f, 0.22f, 0.8f);
    }

    public void ShowBossBar(EnemyBase boss)
    {
        if (_bossBar == null)
            return;
        _bossBar.SetActive(true);
        _bossName.text = "ДРЕВНИЙ СТРАЖ";
        _bossFill.fillAmount = 1f;
    }

    public void SetBossHealth(int current, int max)
    {
        if (_bossFill == null)
            return;
        _bossFill.fillAmount = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;
    }

    public void HideBossBar()
    {
        if (_bossBar != null)
            _bossBar.SetActive(false);
    }

    // ------------------------------------------------------------------ ввод и навигация

    void Update()
    {
        UpdateAbilityIcons();

        if (_damageFlash != null && _damageAlpha > 0.0001f)
        {
            _damageAlpha = Mathf.MoveTowards(_damageAlpha, 0f, Time.unscaledDeltaTime * 1.6f);
            Color c = _damageFlash.color;
            c.a = _damageAlpha;
            _damageFlash.color = c;
        }

        if (GameManager.Instance == null || _canvas == null)
            return;

        HandleKeyboard();
        HandleNavigation();
    }

    void UpdateAbilityIcons()
    {
        if (_abilityIcons == null || GameManager.Instance == null || GameManager.Instance.Player == null)
            return;

        PlayerAbility unlocked = GameManager.Instance.Player.Unlocked;
        if (unlocked == _lastAbility)
            return;

        _lastAbility = unlocked;
        for (int i = 0; i < _abilityIcons.Length; i++)
        {
            if (_abilityIcons[i] == null)
                continue;

            bool has = (unlocked & AbilityOrder[i]) == AbilityOrder[i];
            Color color = AbilityColor(i);
            color.a = has ? 1f : 0.16f;
            _abilityIcons[i].color = color;
            _abilityKeys[i].color = has ? Palette.TextDim : new Color(0.4f, 0.5f, 0.48f, 0.5f);
        }
    }

    void HandleKeyboard()
    {
        GameState state = GameManager.Instance.State;
        bool escape = KeyPressed(Key.Escape) || PadStart();
        bool mapKey = KeyPressed(Key.M);

        if (state == GameState.Playing)
        {
            if (escape)
                GameManager.Instance.Pause();
            else if (mapKey)
                OpenMap();
        }
        else if (state == GameState.Paused)
        {
            if (escape)
            {
                if (_overlay == 6) CloseSettings();
                else if (_overlay == 2 || _overlay == 3) CloseOverlay();
                else GameManager.Instance.Resume();
            }
            else if (mapKey)
            {
                if (_overlay == 2) CloseOverlay();
                else OpenMap();
            }
        }
        else if (state == GameState.Dead)
        {
            if (KeyPressed(Key.Enter) || PadSouth())
                GameManager.Instance.RespawnAfterDeath();
        }
        else if (state == GameState.Victory)
        {
            if (KeyPressed(Key.Enter) || PadSouth())
                GameManager.Instance.ReturnToMenu();
        }
    }

    void HandleNavigation()
    {
        if (_navButtons.Count == 0)
            return;

        bool down = KeyPressed(Key.DownArrow) || KeyPressed(Key.S) || PadDown();
        bool up = KeyPressed(Key.UpArrow) || KeyPressed(Key.W) || PadUp();
        bool submit = KeyPressed(Key.Enter) || KeyPressed(Key.Space) || PadSouth();

        if (down)
        {
            _navIndex = (_navIndex + 1) % _navButtons.Count;
            SelectCurrent();
        }
        else if (up)
        {
            _navIndex = (_navIndex - 1 + _navButtons.Count) % _navButtons.Count;
            SelectCurrent();
        }
        else if (submit && _navButtons.Count > 0)
        {
            Button button = _navButtons[_navIndex];
            if (button != null && button.interactable)
                button.onClick.Invoke();
        }
    }

    void SetNav(List<Button> buttons, int index)
    {
        _navButtons.Clear();
        _navButtons.AddRange(buttons);
        _navIndex = Mathf.Clamp(index, 0, Mathf.Max(0, _navButtons.Count - 1));
        SelectCurrent();
    }

    void SelectCurrent()
    {
        if (_navButtons.Count == 0)
            return;

        Button button = _navButtons[Mathf.Clamp(_navIndex, 0, _navButtons.Count - 1)];
        if (button == null)
            return;

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    void CloseOverlay()
    {
        _map.gameObject.SetActive(false);
        _skill.gameObject.SetActive(false);
        _overlay = 0;
        _navButtons.Clear();

        if (_resumeAfterOverlay && GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
        {
            GameManager.Instance.SetUiPause(false);
            _resumeAfterOverlay = false;
            SetHudVisible(true);
        }
        else if (_previousOverlay == 1)
        {
            ShowPause();
            SetHudVisible(true);
        }
        else
        {
            SetHudVisible(GameManager.Instance != null && GameManager.Instance.State == GameState.Playing);
        }
    }

    static bool KeyPressed(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }

    static bool PadStart()
    {
        return Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
    }

    static bool PadSouth()
    {
        return Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
    }

    static bool PadUp()
    {
        return Gamepad.current != null &&
               (Gamepad.current.dpad.up.wasPressedThisFrame || Gamepad.current.leftStick.up.wasPressedThisFrame);
    }

    static bool PadDown()
    {
        return Gamepad.current != null &&
               (Gamepad.current.dpad.down.wasPressedThisFrame || Gamepad.current.leftStick.down.wasPressedThisFrame);
    }
}
