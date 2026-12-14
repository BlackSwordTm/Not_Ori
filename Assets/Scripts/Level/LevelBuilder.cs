using System.Collections.Generic;
using UnityEngine;

/// <summary>Комната биома: прямоугольник для карты, камеры и определения текущей зоны.</summary>
public class RoomDef
{
    public string Id;
    public string Title;
    public Rect Bounds;
    public bool Secret;

    public RoomDef(string id, string title, Rect bounds, bool secret = false)
    {
        Id = id;
        Title = title;
        Bounds = bounds;
        Secret = secret;
    }

    public bool Contains(Vector2 point) => Bounds.Contains(point);
}

/// <summary>
/// Строит первый биом по схеме: стартовая роща, колодец-шахта, верхние ветви, башня,
/// центральное сердце леса, ветряная роща, алтарь Отклика, корни и арена Стража.
/// Если в сцене уже есть Biome_01 (после синхронизации с превью), билдер принимает его
/// и восстанавливает несериализуемые данные компонентов. Если нет — строит биом кодом.
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    public Transform World { get; private set; }
    public Vector2 StartPosition { get; private set; } = new Vector2(8f, 2.0f);
    public Vector2 MenuViewPosition { get; private set; } = new Vector2(12f, 7f);
    public Rect WorldBounds { get; private set; } = new Rect(-6f, -10f, 158f, 72f);

    public IReadOnlyList<RoomDef> Rooms => _rooms;
    public IReadOnlyList<SoulLink> Checkpoints => _checkpointList;

    readonly List<RoomDef> _rooms = new List<RoomDef>();
    readonly List<EnemySpawn> _enemySpawns = new List<EnemySpawn>();
    readonly List<GameObject> _enemyObjects = new List<GameObject>();
    readonly Dictionary<string, SoulLink> _links = new Dictionary<string, SoulLink>();
    readonly List<SoulLink> _checkpointList = new List<SoulLink>();
    BossArena _bossArena;
    Transform _decor;
    Transform _content;
    Transform _backdrop;
    Transform _foreground;

    struct EnemySpawn
    {
        public EnemyKind Kind;
        public Vector2 Position;
    }

    public void Build()
    {
        // Forest может содержать уже собранный биом (синхронизированный с превью).
        // В этом случае не строим второй мир, а восстанавливаем данные компонентов.
        GameObject prebuilt = GameObject.Find("Biome_01");
        if (prebuilt != null)
        {
            AdoptExisting(prebuilt.transform);
            return;
        }

        World = new GameObject("Biome_01").transform;

        _backdrop = new GameObject("Backdrop").transform;
        _backdrop.SetParent(World, false);

        _content = new GameObject("Content").transform;
        _content.SetParent(World, false);
        _decor = new GameObject("Decor").transform;
        _decor.SetParent(World, false);
        _foreground = new GameObject("Foreground").transform;
        _foreground.SetParent(World, false);

        AddRooms();
        BuildStartGrove();
        BuildShaft();
        BuildBranchRoom();
        BuildCanopy();
        BuildTower();
        BuildHub();
        BuildWindGrove();
        BuildShrineRoom();
        BuildRoots();
        BuildBossArena();

        BuildBackdrops();
        AddAmbientTorches();        AddAmbientMotes();
    }

    /// <summary>
    /// Принять мир, собранный в BiomePreview и перенесённый в Forest. Геометрия и визуал
    /// остаются как в сцене; данные, которые Unity не сериализует из приватных полей
    /// (id святынь, колодцев, сфер, тексты лора, пути движущихся платформ), восстанавливаются здесь.
    /// </summary>
    void AdoptExisting(Transform world)
    {
        World = world;
        _backdrop = world.Find("Backdrop");
        _content = world.Find("Content");
        _decor = world.Find("Decor");
        _foreground = world.Find("Foreground");
        if (_content == null)
            _content = world;

        _rooms.Clear();
        _enemySpawns.Clear();
        _enemyObjects.Clear();
        _checkpointList.Clear();
        _links.Clear();
        AddRooms();

        // Враги пересоздаются фабрикой: их приватные поля и визуал не сериализуются.
        EnemyBase[] enemies = _content.GetComponentsInChildren<EnemyBase>(true);
        foreach (EnemyBase enemy in enemies)
        {
            if (enemy == null)
                continue;
            _enemySpawns.Add(new EnemySpawn { Kind = EnemyKindOf(enemy), Position = enemy.transform.position });
            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }

        foreach (SoulLink link in _content.GetComponentsInChildren<SoulLink>(true))
        {
            string id = link.name.StartsWith("SoulLink_") ? link.name.Substring("SoulLink_".Length) : link.name;
            link.Adopt(id, CheckpointTitle(id));
            if (!_links.ContainsKey(id))
                _links.Add(id, link);
        }
        foreach (string id in new[] { "start", "hub", "wind" })
        {
            if (_links.TryGetValue(id, out SoulLink link) && link != null)
                _checkpointList.Add(link);
        }

        foreach (AbilityShrine shrine in _content.GetComponentsInChildren<AbilityShrine>(true))
        {
            string id = shrine.name.StartsWith("Shrine_") ? shrine.name.Substring("Shrine_".Length) : shrine.name;
            if (TryGetShrine(id, out PlayerAbility ability, out string title))
                shrine.Adopt(ability, id, title);
        }

        foreach (PickupOrb orb in _content.GetComponentsInChildren<PickupOrb>(true))
        {
            if (TryParseOrb(orb.name, out OrbKind kind, out int value, out string id))
                orb.Adopt(kind, value, id);
        }

        foreach (LoreStone lore in _content.GetComponentsInChildren<LoreStone>(true))
        {
            string id = lore.name.StartsWith("Lore_") ? lore.name.Substring("Lore_".Length) : lore.name;
            lore.Adopt(id, LoreText(id));
        }

        foreach (MovingPlatform platform in _content.GetComponentsInChildren<MovingPlatform>(true))
        {
            Vector2 origin = platform.transform.position;
            platform.Adopt(origin, origin + new Vector2(6f, 0f), 3.2f);
        }

        foreach (WindCurrent wind in _content.GetComponentsInChildren<WindCurrent>(true))
            wind.Adopt();

        GameObject gate = _content.Find("BossGate")?.gameObject;
        _bossArena = gameObject.AddComponent<BossArena>();
        _bossArena.Setup(new Rect(113f, 0f, 29f, 19f), new Vector2(128f, 2f), gate,
            GameManager.Instance != null && GameManager.Instance.HasFlag("boss_defeated"));

        ResetEnemies();
    }

    static EnemyKind EnemyKindOf(EnemyBase enemy)
    {
        if (enemy is SpitterEnemy) return EnemyKind.Spitter;
        if (enemy is ChargerEnemy) return EnemyKind.Charger;
        if (enemy is FlyerEnemy) return EnemyKind.Flyer;
        if (enemy is AncientGuardian) return EnemyKind.Boss;
        return EnemyKind.Crawler;
    }

    static string CheckpointTitle(string id)
    {
        switch (id)
        {
            case "hub": return "Сердце леса";
            case "wind": return "Затонувшая роща";
            default: return "Лесная колыбель";
        }
    }

    static bool TryGetShrine(string id, out PlayerAbility ability, out string title)
    {
        switch (id)
        {
            case "double_jump": ability = PlayerAbility.DoubleJump; title = "Двойной прыжок"; return true;
            case "wall_climb": ability = PlayerAbility.WallClimb; title = "Лазание по мху"; return true;
            case "dash": ability = PlayerAbility.Dash; title = "Рывок"; return true;
            case "glide": ability = PlayerAbility.Glide; title = "Парение"; return true;
            case "bash": ability = PlayerAbility.Bash; title = "Отклик (Bash)"; return true;
            case "grapple": ability = PlayerAbility.Grapple; title = "Крюк-кошка"; return true;
            default: ability = PlayerAbility.None; title = ""; return false;
        }
    }

    static bool TryParseOrb(string name, out OrbKind kind, out int value, out string id)
    {
        kind = OrbKind.Essence;
        value = 1;
        id = "";
        if (!name.StartsWith("Orb_"))
            return false;

        string[] parts = name.Split('_');
        if (parts.Length < 3)
            return false;

        switch (parts[1])
        {
            case "Life": kind = OrbKind.Life; value = 1; break;
            case "Energy": kind = OrbKind.Energy; value = 20; break;
            case "Essence": kind = OrbKind.Essence; value = 10; break;
            default: return false;
        }
        id = string.Join("_", parts, 2, parts.Length - 2);
        return true;
    }

    static string LoreText(string id)
    {
        switch (id)
        {
            case "lore_start": return "Лес умирает. Ты — последний дух, который ещё помнит его песню.";
            case "lore_shaft": return "Мох хранит память корней. Держись за него — он не подведёт.";
            case "lore_hub": return "Сердце леса ещё бьётся. Древо Предков помнит всех, кто ушёл в корни.";
            case "lore_wind": return "Ветер здесь помнит крылья. Оттолкнись от него — и он понесёт тебя.";
            case "lore_bash": return "Отклик — не оружие. Это просьба, с которой лес отвечает ударом.";
            case "lore_roots": return "Здесь корни держат камень. Дальше — тот, кто не хочет отпускать лес.";
            default: return "";
        }
    }

    // ------------------------------------------------------------------ комнаты

    void AddRooms()
    {
        _rooms.Add(new RoomDef("start", "Лесная колыбель", new Rect(0f, 0f, 38f, 16f)));
        _rooms.Add(new RoomDef("shaft", "Мшистый колодец", new Rect(2f, 16f, 12f, 32f)));
        _rooms.Add(new RoomDef("branch", "Кривой сук", new Rect(14f, 38f, 28f, 12f)));
        _rooms.Add(new RoomDef("canopy", "Ветви-мосты", new Rect(42f, 44f, 68f, 10f)));
        _rooms.Add(new RoomDef("tower", "Древо-хранитель", new Rect(72f, 28f, 18f, 16f)));
        _rooms.Add(new RoomDef("hub", "Сердце леса", new Rect(38f, 4f, 48f, 24f)));
        _rooms.Add(new RoomDef("wind", "Затонувшая роща", new Rect(86f, 14f, 26f, 14f)));
        _rooms.Add(new RoomDef("shrine", "Терновый алтарь", new Rect(112f, 20f, 18f, 16f)));
        _rooms.Add(new RoomDef("roots", "Корни", new Rect(80f, 0f, 32f, 4f), true));
        _rooms.Add(new RoomDef("boss", "Логово Древнего Стража", new Rect(112f, 0f, 32f, 20f)));
    }

    public RoomDef RoomAt(Vector2 point)
    {
        for (int i = 0; i < _rooms.Count; i++)
            if (_rooms[i].Contains(point))
                return _rooms[i];
        return null;
    }

    public string GetRoomTitle(Vector2 point)
    {
        RoomDef room = RoomAt(point);
        return room != null ? room.Title : "Лес";
    }

    public void MarkCheckpoint(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        if (_links.TryGetValue(id, out SoulLink link) && link != null)
            link.SetActivatedSilent();
    }

    public void ResetEnemies()
    {
        for (int i = 0; i < _enemyObjects.Count; i++)
        {
            if (_enemyObjects[i] != null)
                Destroy(_enemyObjects[i]);
        }
        _enemyObjects.Clear();

        for (int i = 0; i < _enemySpawns.Count; i++)
        {
            EnemySpawn spawn = _enemySpawns[i];
            EnemyBase enemy = EnemyFactory.Spawn(spawn.Kind, spawn.Position, _content);
            if (enemy != null)
                _enemyObjects.Add(enemy.gameObject);
        }
    }

    public void ResetBossFight() => _bossArena?.ResetFight();

    // ------------------------------------------------------------------ стартовая роща

    void BuildStartGrove()
    {
        Floor(0f, 30f, 0f);
        WallLeft(0f, 0f, 16f);
        WallRight(30f, 0f, 4f);
        WallRight(30f, 10f, 16f);
        Ceiling(0f, 2f, 16f);
        Ceiling(14f, 30f, 16f);

        Ledge(11f, 15f, 2.6f);
        Ledge(15f, 21f, 6f);
        Ledge(20f, 24f, 9f);
        Ledge(8f, 12f, 11f);
        Ledge(1f, 9f, 13f);
        Ledge(5f, 8f, 15.6f, PlatformKind.OneWay);
        Ledge(12f, 17f, 8f, PlatformKind.OneWay);

        // ступенька к коридору в сердце леса
        Ledge(27f, 30f, 2f);
        Floor(30f, 38f, 4f);
        Ceiling(30f, 38f, 10f);

        AddCheckpoint(4f, 0.2f, "start", "Лесная колыбель");

        AddShrine(10f, 0.9f, PlayerAbility.DoubleJump, "double_jump", "Двойной прыжок");
        AddShrine(6.5f, 16f, PlayerAbility.Grapple, "grapple", "Крюк-кошка");

        AddEnemy(EnemyKind.Crawler, new Vector2(24f, 0.45f));

        AddLore(14f, 1.1f, "lore_start",
            "Лес умирает. Ты — последний дух, который ещё помнит его песню.");

        AddTorch(6f, 6.2f);
    }

    // ------------------------------------------------------------------ шахта

    void BuildShaft()
    {
        Floor(2f, 5f, 16f);
        Floor(9f, 14f, 16f);
        WallLeft(2f, 16f, 48f, true);
        WallRight(14f, 16f, 38f);
        Ceiling(2f, 14f, 48f);

        Ledge(4f, 8f, 21f);
        Ledge(9f, 13f, 25f);
        Ledge(4f, 9f, 30f);
        Ledge(8f, 12f, 35f);
        Ledge(5f, 10f, 40f);
        Ledge(9f, 13f, 44f);
        Ledge(9f, 13f, 28f, PlatformKind.OneWay);
        Ledge(4f, 8f, 37f, PlatformKind.OneWay);

        AddShrine(3.6f, 16.3f, PlayerAbility.WallClimb, "wall_climb", "Лазание по мху");
        AddEnemy(EnemyKind.Flyer, new Vector2(10f, 27f));
        AddEnemy(EnemyKind.Spitter, new Vector2(11f, 44.85f));
        AddOrb(6f, 42.5f, OrbKind.Life, 1, "shaft_life");

        AddLore(12.5f, 17.2f, "lore_shaft",
            "Мох хранит память корней. Держись за него — он не подведёт.");
    }

    // ------------------------------------------------------------------ кривой сук

    void BuildBranchRoom()
    {
        Floor(14f, 24f, 38f);
        Floor(28f, 42f, 38f);
        WallLeft(14f, 38f, 44f);
        WallLeft(14f, 46f, 50f);
        WallRight(42f, 38f, 42f);
        WallRight(42f, 46f, 50f);
        Ceiling(14f, 42f, 50f);

        Ledge(14f, 20f, 44f);
        Ledge(20f, 25f, 41f);
        Ledge(29f, 34f, 44f);
        Ledge(35f, 41f, 41f);

        AddWind(new Vector2(26f, 41.5f), new Vector2(5f, 6f), Vector2.right, 14f, true, "wind_branch");
        AddEnemy(EnemyKind.Spitter, new Vector2(18f, 38.85f));
        AddEnemy(EnemyKind.Crawler, new Vector2(33f, 38.45f));
        AddOrb(31f, 45.6f, OrbKind.Energy, 20, "branch_energy");
        AddTorch(16f, 45f);
    }

    // ------------------------------------------------------------------ ветви-мосты

    void BuildCanopy()
    {
        Floor(42f, 56f, 44f);
        Floor(62f, 78f, 45f);
        Floor(84f, 98f, 43f);
        Floor(104f, 110f, 44f);
        Ceiling(42f, 110f, 54f);
        WallLeft(42f, 46f, 54f);
        WallRight(110f, 42f, 54f);

        Ledge(78f, 84f, 48f);
        Ledge(98f, 104f, 46f);
        Ledge(70f, 75f, 50f, PlatformKind.OneWay);

        FadingLedge(56f, 61f, 47f);
        SurfacePatch(86f, 94f, 43f, SurfaceType.Ice);
        BouncePad(new Vector2(49f, 44.3f), Vector2.up, 26f);

        MovingPlatform.Spawn(new Vector2(78f, 45f), new Vector2(84f, 45f), 2.6f, 3.2f, _content);

        AddWind(new Vector2(59f, 45.5f), new Vector2(6f, 5.5f), Vector2.right, 16f, true, "wind_canopy");

        AddShrine(68f, 45.6f, PlayerAbility.Glide, "glide", "Парение");
        AddEnemy(EnemyKind.Flyer, new Vector2(60f, 50f));
        AddEnemy(EnemyKind.Flyer, new Vector2(90f, 50f));
        AddEnemy(EnemyKind.Spitter, new Vector2(87f, 43.85f));

        AddGrapple(new Vector2(58f, 52f), GrappleAnchorMode.Swing);
        AddGrapple(new Vector2(82f, 52f), GrappleAnchorMode.Swing);
        AddGrapple(new Vector2(102f, 52f), GrappleAnchorMode.Pull);

        AddOrb(107f, 48.5f, OrbKind.Life, 1, "canopy_life");
        AddTorch(46f, 46f);
    }

    // ------------------------------------------------------------------ башня

    void BuildTower()
    {
        Floor(72f, 78f, 28f);
        Floor(84f, 90f, 28f);
        Ceiling(72f, 78f, 44f);
        Ceiling(84f, 90f, 44f);
        WallLeft(72f, 28f, 44f);
        WallRight(90f, 28f, 44f, true);

        Ledge(74f, 80f, 32f);
        Ledge(84f, 89f, 36f);
        Ledge(84f, 89f, 31f, PlatformKind.OneWay);

        AddShrine(77f, 32.4f, PlayerAbility.Dash, "dash", "Рывок");
        AddEnemy(EnemyKind.Spitter, new Vector2(86f, 36.85f));
        AddEnemy(EnemyKind.Crawler, new Vector2(75f, 28.45f));
        AddOrb(86f, 41f, OrbKind.Life, 1, "tower_life");

        GravityField(new Vector2(75.5f, 39f), new Vector2(5f, 10f));
        AddOrb(76f, 43.2f, OrbKind.Energy, 20, "tower_gravity");
        SurfacePatch(84.2f, 88.8f, 36f, SurfaceType.Honey);
    }

    // ------------------------------------------------------------------ сердце леса

    void BuildHub()
    {
        Floor(38f, 82f, 4f);
        Ceiling(38f, 72f, 28f);
        WallLeft(38f, 10f, 28f);
        WallRight(86f, 4f, 20f);
        WallRight(86f, 26f, 28f);

        Ledge(42f, 47f, 8f);
        Ledge(50f, 56f, 12f);
        Ledge(56f, 62f, 13.5f);
        Ledge(58f, 63f, 8f);
        Ledge(66f, 72f, 13f);
        Ledge(64f, 75f, 20f);
        Ledge(74f, 79f, 9f);
        Ledge(80f, 85f, 17f);
        Ledge(78f, 86f, 20f);
        Ledge(76f, 81f, 24f);
        Ledge(78f, 84f, 27f);
        Ledge(46f, 52f, 10f, PlatformKind.OneWay);

        AddCheckpoint(41f, 4.2f, "hub", "Сердце леса");

        GameObject tree = new GameObject("AncestorTree");
        tree.transform.SetParent(_content, false);
        tree.transform.position = new Vector3(73f, 4f, 0f);
        tree.AddComponent<SkillTree>();

        AddEnemy(EnemyKind.Crawler, new Vector2(55f, 4.45f));
        AddEnemy(EnemyKind.Charger, new Vector2(66f, 4.5f));
        AddEnemy(EnemyKind.Spitter, new Vector2(45f, 4.85f));

        AddOrb(60f, 17.8f, OrbKind.Life, 1, "hub_life");
        AddOrb(52f, 13.6f, OrbKind.Energy, 20, "hub_energy");

        FadingLedge(58f, 62f, 16.5f);
        BouncePad(new Vector2(58f, 4.3f), Vector2.up, 26f);
        SurfacePatch(66.5f, 71.5f, 13f, SurfaceType.Honey);

        // терновая стена в корни (нужна для босса)
        BreakableWall.Spawn(new Vector2(84f, 2f), 4f, 4f, "boss_gate", 6, _content);

        AddLore(48f, 5.2f, "lore_hub",
            "Сердце леса ещё бьётся. Древо Предков помнит всех, кто ушёл в корни.");

        AddTorch(40f, 7f);
    }

    // ------------------------------------------------------------------ ветряная роща

    void BuildWindGrove()
    {
        Floor(86f, 96f, 14f);
        Floor(106f, 112f, 14f);
        Ceiling(90f, 112f, 28f);
        WallLeft(86f, 14f, 20f);
        WallLeft(86f, 26f, 28f);
        WallRight(112f, 14f, 20f);
        WallRight(112f, 24f, 28f);

        Ledge(90f, 95f, 18f);
        Ledge(98f, 103f, 22f);
        Ledge(107f, 111f, 18f);

        AddWind(new Vector2(100f, 23.5f), new Vector2(22f, 7f), Vector2.right, 20f, true, "wind_grove");

        AddCheckpoint(91f, 14.2f, "wind", "Затонувшая роща");

        AddEnemy(EnemyKind.Flyer, new Vector2(101f, 24f));
        AddOrb(98f, 20f, OrbKind.Life, 1, "wind_life");
        AddOrb(104f, 25f, OrbKind.Life, 1, "wind_life_2");

        AddLore(89f, 15.2f, "lore_wind",
            "Ветер здесь помнит крылья. Оттолкнись от него — и он понесёт тебя.");
    }

    // ------------------------------------------------------------------ алтарь

    void BuildShrineRoom()
    {
        Floor(112f, 130f, 20f);
        Ceiling(112f, 130f, 36f);
        WallLeft(112f, 24f, 36f);
        WallRight(130f, 20f, 36f);

        AddShrine(118f, 20.9f, PlayerAbility.Bash, "bash", "Отклик (Bash)");
        AddEnemy(EnemyKind.Spitter, new Vector2(126f, 20.85f));
        AddOrb(116f, 27.5f, OrbKind.Energy, 20, "shrine_energy");

        AddLore(122f, 21.2f, "lore_bash",
            "Отклик — не оружие. Это просьба, с которой лес отвечает ударом.");

        AddGrapple(new Vector2(121f, 33f), GrappleAnchorMode.Pull);
        AddTorch(114f, 22f);
    }

    // ------------------------------------------------------------------ корни

    void BuildRoots()
    {
        Floor(80f, 112f, 0f);
        Ceiling(80f, 82f, 4f);
        Ceiling(86f, 112f, 4f);
        WallLeft(80f, 0f, 4f);

        Ledge(85f, 88f, 2f);

        AddEnemy(EnemyKind.Crawler, new Vector2(94f, 0.45f));
        AddEnemy(EnemyKind.Charger, new Vector2(102f, 0.5f));

        AddLore(107f, 1.1f, "lore_roots",
            "Здесь корни держат камень. Дальше — тот, кто не хочет отпускать лес.");
    }

    // ------------------------------------------------------------------ арена босса

    void BuildBossArena()
    {
        Floor(112f, 144f, 0f);
        Ceiling(130f, 144f, 20f);
        WallLeft(112f, 4f, 20f);
        WallRight(144f, 0f, 20f);

        // колонны
        Slab("PillarL", 120f, 2f, 1.4f, 4f, PlatformKind.Stone);
        Slab("PillarR", 138f, 2f, 1.4f, 4f, PlatformKind.Stone);
        Ledge(118f, 123f, 5.5f, PlatformKind.Stone);
        Ledge(135f, 140f, 10f, PlatformKind.Stone);

        GameObject gate = BuildGate(new Vector2(112.6f, 2f), new Vector2(1.2f, 4f));
        _bossArena = gameObject.AddComponent<BossArena>();
        _bossArena.Setup(new Rect(113f, 0f, 29f, 19f), new Vector2(128f, 2f), gate, GameManager.Instance != null && GameManager.Instance.HasFlag("boss_defeated"));

        if (GameManager.Instance == null || !GameManager.Instance.HasFlag("boss_defeated"))
        {
            AddTorch(118f, 8f);
        }
    }

    GameObject BuildGate(Vector2 position, Vector2 size)
    {
        GameObject gate = new GameObject("BossGate");
        gate.transform.SetParent(_content, false);
        gate.transform.position = position;

        Vis.Sprite(gate.transform, "Gate", ArtLibrary.RoundedRect(64, 14f, 20),
            Palette.Stone, 6, Vector3.zero, size, true);
        Vis.Sprite(gate.transform, "GateGlow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Boss, 0.25f), 5, Vector3.zero, new Vector2(size.x * 2.5f, size.y * 1.3f));

        BoxCollider2D collider = gate.AddComponent<BoxCollider2D>();
        collider.size = size;
        gate.layer = LayerMask.NameToLayer("Ground");

        return gate;
    }

    // ------------------------------------------------------------------ геометрия

    void Floor(float x1, float x2, float top, PlatformKind kind = PlatformKind.Moss)
    {
        Slab("Floor", (x1 + x2) * 0.5f, top - 0.6f, x2 - x1, 1.2f, kind);
    }

    void Ceiling(float x1, float x2, float bottom, PlatformKind kind = PlatformKind.Stone)
    {
        Slab("Ceiling", (x1 + x2) * 0.5f, bottom + 0.6f, x2 - x1, 1.2f, kind);
    }

    void WallLeft(float x, float y1, float y2, bool climbable = false)
    {
        Slab("WallLeft", x - 0.6f, (y1 + y2) * 0.5f, 1.2f, y2 - y1, PlatformKind.Stone, true, climbable);
    }

    void WallRight(float x, float y1, float y2, bool climbable = false)
    {
        Slab("WallRight", x + 0.6f, (y1 + y2) * 0.5f, 1.2f, y2 - y1, PlatformKind.Stone, true, climbable);
    }

    void Ledge(float x1, float x2, float top, PlatformKind kind = PlatformKind.Moss)
    {
        Slab("Ledge", (x1 + x2) * 0.5f, top - 0.5f, x2 - x1, 1.0f, kind);
    }

    GameObject Slab(string name, float cx, float cy, float width, float height, PlatformKind kind,
        bool collider = true, bool climbable = false, bool decorate = true)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(_content, false);
        go.transform.position = new Vector3(cx, cy, 0f);

        Color baseColor;
        Color topColor;
        switch (kind)
        {
            case PlatformKind.Stone:
                baseColor = Palette.Stone;
                topColor = Palette.TerrainLight;
                break;
            case PlatformKind.Wood:
                baseColor = Palette.Wood;
                topColor = Palette.Gold;
                break;
            case PlatformKind.OneWay:
                baseColor = Palette.TerrainDark;
                topColor = Palette.Moss;
                break;
            default:
                baseColor = Palette.Terrain;
                topColor = Palette.Moss;
                break;
        }

        SpriteRenderer body = go.AddComponent<SpriteRenderer>();
        body.sprite = ArtLibrary.RoundedRect(64, 16f, 20);
        body.drawMode = SpriteDrawMode.Sliced;
        body.size = new Vector2(width, height);
        body.color = baseColor;
        body.sortingOrder = 2;

        bool horizontal = width >= height * 1.2f;
        int seed = Mathf.Abs(Mathf.RoundToInt(cx * 97f + cy * 31f)) + 7;
        System.Random rng = new System.Random(seed);
        float R(float min, float max) => (float)(min + (max - min) * rng.NextDouble());

        if (horizontal)
        {
            // тёмная «юбка» под платформой — камень уходит в глубину
            Vis.Sprite(go.transform, "Underside", ArtLibrary.VerticalFade(64, 1.7f),
                Palette.WithAlpha(Palette.TerrainDark, 0.9f), 1,
                new Vector3(0f, -height * 0.5f - height * 0.55f, 0f),
                new Vector2(width * 0.96f, height * 1.1f));

            // тонкая яркая кромка и живая шапка мха
            Vis.Sprite(go.transform, "Top", ArtLibrary.RoundedRect(64, 12f, 18), Palette.MossBright,
                3, new Vector3(0f, height * 0.5f - 0.08f, 0f), new Vector2(Mathf.Max(0.2f, width - 0.12f), 0.12f), true);

            if (kind != PlatformKind.Wood)
            {
                Vis.Sprite(go.transform, "MossCap", ArtLibrary.MossCap(128, 32, seed % 5), topColor,
                    4, new Vector3(0f, height * 0.5f + 0.1f, 0f), new Vector2(width, 0.4f), true);
            }

            if (width > 2f)
            {
                float rockSize = Mathf.Clamp(width * 0.12f, 0.45f, 1.1f);
                Vis.Sprite(go.transform, "RockL", ArtLibrary.Rock((seed + 3) % 7), Palette.TerrainDark,
                    3, new Vector3(-width * 0.5f + 0.2f, -height * 0.5f + 0.05f, 0f),
                    new Vector2(rockSize, rockSize * 0.85f));
                Vis.Sprite(go.transform, "RockR", ArtLibrary.Rock((seed + 9) % 7), Palette.Terrain,
                    3, new Vector3(width * 0.5f - 0.2f, -height * 0.5f + 0.05f, 0f),
                    new Vector2(rockSize, rockSize * 0.85f));
            }

            if (width > 3.5f)
            {
                Vis.Sprite(go.transform, "MossPatch", ArtLibrary.MossPatch((seed + 21) % 8),
                    Palette.WithAlpha(Palette.Moss, 0.4f), 3,
                    new Vector3(R(-width * 0.35f, width * 0.35f), -height * 0.1f, 0f),
                    new Vector2(R(0.7f, 1.1f), R(0.3f, 0.45f)));
            }
        }
        else
        {
            Vis.Sprite(go.transform, "Edge", ArtLibrary.RoundedRect(64, 12f, 18), Palette.TerrainLight,
                3, new Vector3(-width * 0.5f + 0.06f, 0f, 0f), new Vector2(0.12f, Mathf.Max(0.2f, height - 0.2f)), true);

            // корни и мох на стене
            for (int i = 0; i < 2; i++)
            {
                float y = R(-height * 0.42f, height * 0.42f);
                Vis.Sprite(go.transform, "WallMoss", ArtLibrary.MossPatch((seed + 30 + i) % 8),
                    Palette.WithAlpha(Palette.Moss, 0.32f), 3,
                    new Vector3(R(-0.08f, 0.08f) * width, y, 0f),
                    new Vector2(R(0.5f, 0.8f), R(0.6f, 1.0f)));
            }
        }

        if (collider)
        {
            go.layer = LayerMask.NameToLayer("Ground");
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            if (climbable)
                go.AddComponent<ClimbableSurface>();

            if (kind == PlatformKind.OneWay)
            {
                PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 165f;
                box.usedByEffector = true;
            }
        }

        if (decorate)
            Decorate(go, width, height, kind, horizontal);
        return go;
    }

    void Decorate(GameObject go, float width, float height, PlatformKind kind, bool horizontal)
    {
        // фиксированное зерно от позиции: один и тот же декор при каждом запуске/бейке
        int seed = Mathf.Abs(Mathf.RoundToInt(go.transform.position.x * 97f + go.transform.position.y * 31f)) + 7;
        System.Random rng = new System.Random(seed);
        float R(float min, float max) => (float)(min + (max - min) * rng.NextDouble());

        int grassCount = horizontal ? Mathf.Clamp(Mathf.RoundToInt(width / 3.2f), 1, 6) : 0;
        for (int i = 0; i < grassCount; i++)
        {
            float x = -width * 0.5f + (i + 0.5f) * (width / grassCount) + R(-0.22f, 0.22f);
            SpriteRenderer grass = Vis.Sprite(go.transform, "Grass", ArtLibrary.Grass((seed + i) % 8),
                Color.Lerp(Palette.Moss, Palette.MossBright, R(0f, 0.4f)), 4,
                new Vector3(x, height * 0.5f + 0.02f, 0f), new Vector2(0.45f, 0.22f));
            grass.transform.localRotation = Quaternion.Euler(0f, 0f, R(-6f, 6f));
        }

        if (horizontal && width > 3f)
        {
            if (rng.NextDouble() < 0.55)
            {
                float x = R(-width * 0.42f, -width * 0.2f);
                Vis.Sprite(go.transform, "Fern", ArtLibrary.Fern((seed + 11) % 6),
                    Color.Lerp(Palette.Moss, Palette.MossBright, 0.3f), 4,
                    new Vector3(x, height * 0.5f + 0.26f, 0f), new Vector2(0.75f, 0.75f));
            }

            if (rng.NextDouble() < 0.28)
            {
                float x = R(width * 0.15f, width * 0.42f);
                Vis.Sprite(go.transform, "Mushroom", ArtLibrary.Mushroom((seed + 23) % 5),
                    Palette.Gold, 4, new Vector3(x, height * 0.5f + 0.14f, 0f), new Vector2(0.28f, 0.28f));
            }

            if (rng.NextDouble() < 0.3)
            {
                float x = R(-width * 0.45f, width * 0.45f);
                Vis.Sprite(go.transform, "Flower", ArtLibrary.SoftCircle(64, 2f),
                    Palette.WithAlpha(Palette.SpiritCyan, 0.3f), 4,
                    new Vector3(x, height * 0.5f + 0.18f, 0f), new Vector2(0.3f, 0.3f));
            }
        }

        if (horizontal && width > 9f)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -width * 0.4f + i * (width * 0.8f / 3f) + R(-0.5f, 0.5f);
                Vis.Sprite(go.transform, "Stone", ArtLibrary.Rock((seed + 50 + i) % 7),
                    i % 2 == 0 ? Palette.Stone : Palette.Terrain, 4,
                    new Vector3(x, height * 0.5f + 0.08f, 0f),
                    new Vector2(R(0.36f, 0.62f), R(0.26f, 0.44f)));
            }

            if (rng.NextDouble() < 0.7)
            {
                float x = R(-width * 0.4f, width * 0.4f);
                Vis.Sprite(go.transform, "Bush", ArtLibrary.Bush((seed + 60) % 5),
                    Palette.WithAlpha(Palette.Terrain, 0.6f), 3,
                    new Vector3(x, height * 0.5f + 0.1f, 0f),
                    new Vector2(R(1.3f, 2.0f), R(0.7f, 1.05f)));
            }
        }

        if (!horizontal && height > 8f)
        {
            int roots = Mathf.Clamp(Mathf.RoundToInt(height / 9f), 1, 3);
            for (int i = 0; i < roots; i++)
            {
                float y = -height * 0.35f + i * (height * 0.7f / Mathf.Max(1, roots - 1));
                Vis.Sprite(go.transform, "WallRoots", ArtLibrary.RootCluster((seed + 70 + i) % 6),
                    Palette.WithAlpha(Palette.TerrainDark, 0.8f), 1,
                    new Vector3(width * 0.5f - 0.08f, y, 0f),
                    new Vector2(0.55f, R(1.2f, 2.2f)));
            }
        }

        int vines = horizontal ? Mathf.Clamp(Mathf.RoundToInt(width / 9f), 0, 2) : 1;
        for (int i = 0; i < vines; i++)
        {
            float x = R(-width * 0.45f, width * 0.45f);
            float length = R(0.8f, 1.5f);
            SpriteRenderer vine = Vis.Sprite(go.transform, "Vine", ArtLibrary.Vine((seed + 31 + i) % 6),
                Color.Lerp(Palette.Moss, Palette.TerrainLight, 0.35f), 1,
                new Vector3(x, -height * 0.5f - length * 0.5f, 0f), new Vector2(0.24f, length));
            vine.transform.localRotation = Quaternion.Euler(0f, 0f, R(-4f, 4f));
        }
    }

    // ------------------------------------------------------------------ наполнение

    void AddCheckpoint(float x, float y, string id, string title)
    {
        SoulLink link = SoulLink.Spawn(new Vector2(x, y), id, title, _content);
        _links[id] = link;
        _checkpointList.Add(link);
    }

    void AddShrine(float x, float y, PlayerAbility ability, string id, string title)
    {
        AbilityShrine.Spawn(new Vector2(x, y), ability, id, title, _content);
    }

    void AddEnemy(EnemyKind kind, Vector2 position)
    {
        _enemySpawns.Add(new EnemySpawn { Kind = kind, Position = position });
        EnemyBase enemy = EnemyFactory.Spawn(kind, position, _content);
        if (enemy != null)
            _enemyObjects.Add(enemy.gameObject);
    }

    void AddOrb(float x, float y, OrbKind kind, int value, string id)
    {
        PickupOrb.Spawn(new Vector2(x, y), kind, value, id, _content);
    }

    void AddWind(Vector2 center, Vector2 size, Vector2 direction, float speed, bool continuous, string id)
    {
        WindCurrent.Spawn(center, size, direction, speed, continuous, _content);
    }

    /// <summary>Пропадающая платформа (элемент платформинга №1).</summary>
    void FadingLedge(float x1, float x2, float top)
    {
        float width = x2 - x1;
        GameObject go = Slab("FadingPlatform", (x1 + x2) * 0.5f, top - 0.5f, width, 1f, PlatformKind.Moss);

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;

        FadingPlatform platform = go.AddComponent<FadingPlatform>();
        platform.Configure(1.1f, 4f);

        Vis.Sprite(go.transform, "WarningGlow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Gold, 0.16f), 8, new Vector3(0f, 0.1f, 0f),
            new Vector2(width * 1.08f, 0.9f));
    }

    /// <summary>Лёд или мёд (элемент платформинга №4).</summary>
    void SurfacePatch(float x1, float x2, float top, SurfaceType type)
    {
        float width = x2 - x1;
        GameObject go = Slab("Surface_" + type, (x1 + x2) * 0.5f, top + 0.1f,
            width, 0.2f, PlatformKind.Stone, true, false, false);

        SurfaceModifier modifier = go.AddComponent<SurfaceModifier>();
        modifier.Configure(type);

        Color color = type == SurfaceType.Ice ? Palette.Energy : Palette.Gold;
        color.a = 0.5f;
        Vis.Sprite(go.transform, "SurfaceTint", ArtLibrary.RoundedRect(64, 10f, 20), color,
            8, new Vector3(0f, 0.06f, 0f), new Vector2(width, 0.17f), true);
    }

    /// <summary>Батут (импульсный режим элемента №3; потоки — в WindCurrent).</summary>
    void BouncePad(Vector2 position, Vector2 direction, float speed)
    {
        GameObject go = new GameObject("BouncePad");
        go.transform.SetParent(_content, false);
        go.transform.position = position;

        BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
        trigger.size = new Vector2(2.2f, 0.8f);
        trigger.isTrigger = true;

        Launcher launcher = go.AddComponent<Launcher>();
        launcher.Configure(direction, speed, false, 0f, 0.25f);

        Vis.Sprite(go.transform, "Glow", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Gold, 0.22f), 4, Vector3.zero, new Vector2(3.2f, 1.6f));
        Vis.Sprite(go.transform, "Pad", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.Wood, 6, new Vector3(0f, 0.05f, 0f), new Vector2(2f, 0.28f), true);
        Vis.Sprite(go.transform, "Spring", ArtLibrary.SoftCircle(128, 1.5f),
            Palette.Gold, 7, new Vector3(0f, 0.32f, 0f), new Vector2(0.65f, 0.45f));

        for (int i = -1; i <= 1; i += 2)
        {
            SpriteRenderer arrow = Vis.Sprite(go.transform, "Arrow", ArtLibrary.Triangle(64),
                Palette.WithAlpha(Palette.Gold, 0.7f), 7,
                new Vector3(i * 0.55f, 0.55f, 0f), new Vector2(0.22f, 0.3f));
            arrow.transform.localRotation = Quaternion.Euler(0f, 0f, -direction.x * 90f);
        }
    }

    /// <summary>Антигравитационная зона (элемент платформинга №2).</summary>
    void GravityField(Vector2 center, Vector2 size)
    {
        GameObject go = new GameObject("GravityZone");
        go.transform.SetParent(_content, false);
        go.transform.position = center;

        BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
        trigger.size = size;
        trigger.isTrigger = true;

        GravityZone zone = go.AddComponent<GravityZone>();
        zone.Configure(Vector2.down);

        SpriteRenderer field = Vis.Sprite(go.transform, "Field", ArtLibrary.SoftCircle(128, 1.7f),
            Palette.WithAlpha(Palette.Boss, 0.05f), 1, Vector3.zero);
        SetWorldSize(field, size);

        SpriteRenderer ring = Vis.Sprite(go.transform, "Ring", ArtLibrary.Ring(128, 4f),
            Palette.WithAlpha(Palette.Boss, 0.12f), 2, Vector3.zero);
        SetWorldSize(ring, size * 0.9f);

        for (int i = 0; i < 4; i++)
        {
            float x = -size.x * 0.3f + i * (size.x * 0.2f);
            Vis.Sprite(go.transform, "UpArrow", ArtLibrary.Triangle(64),
                Palette.WithAlpha(Palette.Boss, 0.45f), 3,
                new Vector3(x, 0f, 0f), new Vector2(0.3f, 0.42f));
        }
    }

    void AddGrapple(Vector2 position, GrappleAnchorMode mode)
    {
        GameObject go = new GameObject("GrappleAnchor");
        go.transform.SetParent(_content, false);
        go.transform.position = position;
        GrappleAnchor anchor = go.AddComponent<GrappleAnchor>();
        Vis.Sprite(go.transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.2f), 8, Vector3.zero, new Vector2(0.9f, 0.9f));
        Vis.Sprite(go.transform, "Core", ArtLibrary.Ring(64, 6f), Palette.SpiritCyan, 9, Vector3.zero, new Vector2(0.3f, 0.3f));
        anchor.Configure(mode);
    }

    void AddLore(float x, float y, string id, string text)
    {
        GameObject go = new GameObject("Lore_" + id);
        go.transform.SetParent(_content, false);
        go.transform.position = new Vector3(x, y, 0f);
        LoreStone stone = go.AddComponent<LoreStone>();
        stone.Configure(id, text);
    }

    void AddTorch(float x, float y)
    {
        GameObject go = new GameObject("Torch");
        go.transform.SetParent(_decor, false);
        go.transform.position = new Vector3(x, y, 0f);

        Vis.Sprite(go.transform, "Glow", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.Gold, 0.2f), 5, Vector3.zero, new Vector2(1.3f, 1.3f));
        Vis.Sprite(go.transform, "Flame", ArtLibrary.SoftCircle(128, 1.2f),
            Palette.Gold, 6, Vector3.zero, new Vector2(0.22f, 0.32f));
        Vis.Sprite(go.transform, "Base", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.TerrainDark, 5, new Vector3(0f, -0.35f, 0f), new Vector2(0.35f, 0.4f), true);
    }

    // ------------------------------------------------------------------ фоновые слои и атмосфера

    void Backdrop(string name, Sprite sprite, Color color, int order, Vector2 position, Vector2 size, float rotation = 0f)
    {
        SpriteRenderer renderer = Vis.Sprite(_backdrop, name, sprite, color, order, position);
        SetWorldSize(renderer, size);
        renderer.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
    }

    void Foreground(string name, Sprite sprite, Color color, Vector2 position, Vector2 size, float rotation = 0f)
    {
        SpriteRenderer renderer = Vis.Sprite(_foreground, name, sprite, color, 60, position);
        SetWorldSize(renderer, size);
        renderer.transform.localRotation = Quaternion.Euler(0f, 0f, rotation);
    }

    static void SetWorldSize(SpriteRenderer renderer, Vector2 size)
    {
        if (renderer == null || renderer.sprite == null)
            return;

        Vector2 native = renderer.sprite.bounds.size;
        if (native.x <= 0.0001f || native.y <= 0.0001f)
            return;

        renderer.transform.localScale = new Vector3(size.x / native.x, size.y / native.y, 1f);
    }

    void BuildBackdrops()
    {
        Color silhouette = Palette.WithAlpha(Palette.Ink, 0.34f);
        Color mist = Palette.WithAlpha(Palette.Fog, 0.06f);
        Color beam = Palette.WithAlpha(Palette.SpiritCyan, 0.035f);

        // старт: старое дерево и светящийся пруд у колодца
        Backdrop("Tree_Start", ArtLibrary.Tree(201), silhouette, -45, new Vector2(2f, 6f), new Vector2(3.2f, 12f));
        Backdrop("Pond_Start", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.07f), -7, new Vector2(4f, 0.7f), new Vector2(9f, 2.2f));

        // шахта: узкий ствол и столб света
        Backdrop("Tree_Shaft", ArtLibrary.Tree(203), silhouette, -45, new Vector2(2f, 30f), new Vector2(2.6f, 14f));
        Backdrop("Beam_Shaft", ArtLibrary.VerticalFade(64, 1.7f), beam, -12,
            new Vector2(8f, 29f), new Vector2(2.2f, 18f), 7f);

        // кривой сук: наклонный столб света сквозь ветви
        Backdrop("Beam_Branch", ArtLibrary.VerticalFade(64, 1.7f), beam, -12,
            new Vector2(26f, 42f), new Vector2(2.6f, 12f), -24f);

        // ветви-мосты: свисающие лианы и три столба света
        for (int i = 0; i < 6; i++)
        {
            float x = 48f + i * 10f;
            Backdrop("CanopyVine", ArtLibrary.Vine(210 + i),
                Palette.WithAlpha(Palette.Moss, 0.26f), -2,
                new Vector2(x, 51.5f - Random.Range(0f, 1.2f)),
                new Vector2(0.3f, Random.Range(2.4f, 4.2f)));
        }

        Backdrop("Beam_CanopyL", ArtLibrary.VerticalFade(64, 1.7f),
            Palette.WithAlpha(Palette.Gold, 0.03f), -12, new Vector2(58f, 47f), new Vector2(2.4f, 13f), 14f);
        Backdrop("Beam_CanopyR", ArtLibrary.VerticalFade(64, 1.7f),
            Palette.WithAlpha(Palette.Gold, 0.025f), -12, new Vector2(92f, 47f), new Vector2(2.2f, 13f), -12f);

        // башня: ствол Древа-хранителя
        Backdrop("Tower_Trunk", ArtLibrary.Tree(208), silhouette, -40, new Vector2(81f, 30f), new Vector2(3f, 14f));
        Backdrop("Tower_Beam", ArtLibrary.VerticalFade(64, 1.7f),
            Palette.WithAlpha(Palette.Gold, 0.03f), -12, new Vector2(77f, 36f), new Vector2(2f, 12f), 4f);

        // сердце леса: ствол Древа Предков и мягкое свечение
        Backdrop("Hub_Trunk", ArtLibrary.Tree(210), silhouette, -42, new Vector2(73f, 8f), new Vector2(3f, 13f));
        Backdrop("Hub_Glow", ArtLibrary.SoftCircle(128, 1.7f),
            Palette.WithAlpha(Palette.Gold, 0.03f), -10, new Vector2(73f, 12f), new Vector2(6f, 5f));

        // затонувшая роща: камыш по краям
        for (int i = 0; i < 6; i++)
        {
            float x = 88f + i * 4f;
            Backdrop("Reed", ArtLibrary.Grass(300 + i),
                Palette.WithAlpha(Palette.Moss, 0.24f), -4,
                new Vector2(x, 14f), new Vector2(0.65f, Random.Range(1.8f, 2.8f)));
        }
        Backdrop("Beam_Wind", ArtLibrary.VerticalFade(64, 1.7f), beam, -12,
            new Vector2(101f, 21f), new Vector2(2.8f, 12f), -8f);

        // терновый алтарь: небольшая арка из корней и руна
        Backdrop("Shrine_Arch", ArtLibrary.RootCluster(214), Palette.WithAlpha(Palette.TerrainDark, 0.28f),
            -3, new Vector2(121f, 25f), new Vector2(4.5f, 3f));
        Backdrop("Shrine_Rune", ArtLibrary.Ring(128, 4f), Palette.WithAlpha(Palette.Boss, 0.15f),
            -6, new Vector2(121f, 24f), new Vector2(1.6f, 1.6f));

        // корни: низкий свод
        for (int i = 0; i < 4; i++)
        {
            float x = 86f + i * 6f;
            Backdrop("CaveRoot", ArtLibrary.RootCluster(220 + i),
                Palette.WithAlpha(Palette.TerrainDark, 0.22f), -3, new Vector2(x, 4f),
                new Vector2(2.2f, 1.6f), 180f);
        }

        // арена: узкие корни по краям, руны и туман
        Backdrop("Boss_RootL", ArtLibrary.RootCluster(230), Palette.WithAlpha(Palette.TerrainDark, 0.26f),
            -2, new Vector2(116f, 2f), new Vector2(4f, 8f));
        Backdrop("Boss_RootR", ArtLibrary.RootCluster(231), Palette.WithAlpha(Palette.TerrainDark, 0.26f),
            -2, new Vector2(142f, 2f), new Vector2(4f, 8f));
        Backdrop("Boss_Rune", ArtLibrary.Ring(128, 4f), Palette.WithAlpha(Palette.Boss, 0.18f),
            -6, new Vector2(128f, 10f), new Vector2(2.6f, 2.6f));
        Backdrop("Boss_Fog", ArtLibrary.Fog(256, 96, 7), mist,
            -8, new Vector2(128f, 1.2f), new Vector2(26f, 4f));
    }

    void BuildForeground()
    {
        for (int i = 0; i < _rooms.Count; i++)
        {
            RoomDef room = _rooms[i];
            if (room.Bounds.width < 10f)
                continue;

            Color color = Palette.WithAlpha(Palette.Ink, 0.28f);
            Foreground("FG_Left", ArtLibrary.Fern(400 + i), color,
                new Vector2(room.Bounds.xMin + 0.8f, room.Bounds.yMin + 0.4f), new Vector2(1.5f, 1.5f));
            Foreground("FG_Right", ArtLibrary.Fern(430 + i), color,
                new Vector2(room.Bounds.xMax - 0.8f, room.Bounds.yMin + 0.4f), new Vector2(1.4f, 1.4f),
                180f);
        }
    }

    void AddAmbientMotes()
    {
        System.Random rnd = new System.Random(909);
        for (int i = 0; i < _rooms.Count; i++)
        {
            RoomDef room = _rooms[i];
            int count = Mathf.Clamp(Mathf.RoundToInt(room.Bounds.width * room.Bounds.height / 180f), 2, 5);

            for (int m = 0; m < count; m++)
            {
                float x = (float)(room.Bounds.xMin + 2f + rnd.NextDouble() * (room.Bounds.width - 4f));
                float y = (float)(room.Bounds.yMin + 2f + rnd.NextDouble() * (room.Bounds.height - 3f));
                bool gold = rnd.NextDouble() < 0.45;
                Color color = gold ? Palette.Gold : Palette.SpiritCyan;
                color.a = (float)(0.28 + rnd.NextDouble() * 0.25);

                SpriteRenderer mote = Vis.Sprite(_decor, "Mote", ArtLibrary.SoftCircle(64, 1.8f),
                    color, 9, new Vector3(x, y, 0f), new Vector2(0.16f, 0.16f));

                FloatingMote floating = mote.gameObject.AddComponent<FloatingMote>();
                floating.Configure(color, (float)(0.4 + rnd.NextDouble() * 0.8),
                    (float)(0.3 + rnd.NextDouble() * 0.5), (float)(rnd.NextDouble() * 6.0));
            }
        }
    }

    void AddAmbientTorches()
    {
        AddTorch(46f, 12f);
        AddTorch(60f, 31f);
        AddTorch(105f, 46f);
        AddTorch(136f, 14f);
    }
}
