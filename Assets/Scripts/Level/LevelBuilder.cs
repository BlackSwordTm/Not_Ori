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
/// Вся геометрия и декор создаются кодом — уровень воспроизводим и не зависит от ассетов.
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

    struct EnemySpawn
    {
        public EnemyKind Kind;
        public Vector2 Position;
    }

    public void Build()
    {
        World = new GameObject("Biome_01").transform;
        _content = new GameObject("Content").transform;
        _content.SetParent(World, false);
        _decor = new GameObject("Decor").transform;
        _decor.SetParent(World, false);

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

        AddAmbientTorches();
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
        Ceiling(0f, 5f, 16f);
        Ceiling(9f, 30f, 16f);

        Ledge(11f, 15f, 2.6f);
        Ledge(16f, 21f, 4.5f);
        Ledge(15f, 21f, 6f);
        Ledge(20f, 24f, 9f);
        Ledge(8f, 12f, 11f);
        Ledge(1f, 9f, 13f);
        Ledge(1f, 4f, 14.5f);

        // ступенька к коридору в сердце леса
        Ledge(27f, 30f, 2f);
        Floor(30f, 38f, 4f);
        Ceiling(30f, 38f, 10f);

        AddCheckpoint(4f, 0.2f, "start", "Лесная колыбель");

        AddShrine(10f, 0.9f, PlayerAbility.DoubleJump, "double_jump", "Двойной прыжок");
        AddShrine(2.5f, 14.9f, PlayerAbility.Grapple, "grapple", "Крюк-кошка");

        AddEnemy(EnemyKind.Crawler, new Vector2(24f, 0.45f));

        AddLore(14f, 1.1f, "lore_start",
            "Лес умирает. Ты — последний дух, который ещё помнит его песню.");

        AddTorch(6f, 6.2f);
        AddTorch(26f, 8.2f);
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
        AddTorch(96f, 45f);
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
        Ceiling(38f, 78f, 28f);
        Ceiling(84f, 86f, 28f);
        WallLeft(38f, 10f, 28f);
        WallRight(86f, 4f, 20f);
        WallRight(86f, 26f, 28f);

        Ledge(42f, 47f, 8f);
        Ledge(50f, 56f, 12f);
        Ledge(56f, 62f, 15.5f);
        Ledge(58f, 63f, 8f);
        Ledge(66f, 72f, 13f);
        Ledge(64f, 75f, 20f);
        Ledge(74f, 79f, 9f);
        Ledge(80f, 85f, 17f);
        Ledge(78f, 86f, 20f);
        Ledge(76f, 81f, 24f);
        Ledge(78f, 84f, 27f);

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
        AddTorch(84f, 12f);
    }

    // ------------------------------------------------------------------ ветряная роща

    void BuildWindGrove()
    {
        Floor(86f, 96f, 14f);
        Floor(106f, 112f, 14f);
        Ceiling(86f, 112f, 28f);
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
        AddTorch(128f, 30f);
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
        Ceiling(112f, 144f, 20f);
        WallLeft(112f, 4f, 20f);
        WallRight(144f, 0f, 20f);

        // колонны
        Slab("PillarL", 120f, 3.5f, 1.4f, 7f, PlatformKind.Stone);
        Slab("PillarR", 138f, 3.5f, 1.4f, 7f, PlatformKind.Stone);

        GameObject gate = BuildGate(new Vector2(112.6f, 2f), new Vector2(1.2f, 4f));
        _bossArena = gameObject.AddComponent<BossArena>();
        _bossArena.Setup(new Rect(113f, 0f, 29f, 19f), new Vector2(128f, 2f), gate, GameManager.Instance != null && GameManager.Instance.HasFlag("boss_defeated"));

        if (GameManager.Instance == null || !GameManager.Instance.HasFlag("boss_defeated"))
        {
            AddTorch(118f, 8f);
            AddTorch(140f, 8f);
        }
        else
        {
            AddTorch(118f, 8f);
            AddTorch(140f, 8f);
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

        if (horizontal)
        {
            Vis.Sprite(go.transform, "Top", ArtLibrary.RoundedRect(64, 12f, 18), topColor,
                3, new Vector3(0f, height * 0.5f - 0.09f, 0f), new Vector2(Mathf.Max(0.2f, width - 0.12f), 0.2f), true);
        }
        else
        {
            Vis.Sprite(go.transform, "Edge", ArtLibrary.RoundedRect(64, 12f, 18), Palette.TerrainLight,
                3, new Vector3(-width * 0.5f + 0.06f, 0f, 0f), new Vector2(0.12f, Mathf.Max(0.2f, height - 0.2f)), true);
        }

        if (collider)
        {
            go.layer = LayerMask.NameToLayer("Ground");
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, height);
            if (climbable)
                go.AddComponent<ClimbableSurface>();
        }

        if (decorate)
            Decorate(go, width, height, kind, horizontal);
        return go;
    }

    void Decorate(GameObject go, float width, float height, PlatformKind kind, bool horizontal)
    {
        if (kind == PlatformKind.OneWay)
            return;

        // фиксированное зерно от позиции: один и тот же декор при каждом запуске/бейке
        int seed = Mathf.Abs(Mathf.RoundToInt(go.transform.position.x * 97f + go.transform.position.y * 31f)) + 7;
        System.Random rng = new System.Random(seed);
        float R(float min, float max) => (float)(min + (max - min) * rng.NextDouble());

        int grassCount = horizontal ? Mathf.Clamp(Mathf.RoundToInt(width / 2.2f), 1, 10) : 0;
        for (int i = 0; i < grassCount; i++)
        {
            float x = -width * 0.5f + (i + 0.5f) * (width / grassCount) + R(-0.25f, 0.25f);
            SpriteRenderer grass = Vis.Sprite(go.transform, "Grass", ArtLibrary.Grass(seed + i),
                Color.Lerp(Palette.Moss, Palette.MossBright, R(0f, 0.5f)), 4,
                new Vector3(x, height * 0.5f + 0.02f, 0f), new Vector2(0.55f, 0.28f));
            grass.transform.localRotation = Quaternion.Euler(0f, 0f, R(-6f, 6f));
        }

        if (horizontal && width > 3f)
        {
            if (rng.NextDouble() < 0.7)
            {
                float x = R(-width * 0.42f, -width * 0.2f);
                Vis.Sprite(go.transform, "Fern", ArtLibrary.Fern(seed + 11),
                    Color.Lerp(Palette.Moss, Palette.MossBright, 0.35f), 4,
                    new Vector3(x, height * 0.5f + 0.32f, 0f), new Vector2(0.9f, 0.9f));
            }

            if (rng.NextDouble() < 0.35)
            {
                float x = R(width * 0.15f, width * 0.42f);
                Vis.Sprite(go.transform, "Mushroom", ArtLibrary.Mushroom(seed + 23),
                    Palette.Gold, 4, new Vector3(x, height * 0.5f + 0.18f, 0f), new Vector2(0.36f, 0.36f));
            }

            if (rng.NextDouble() < 0.4)
            {
                float x = R(-width * 0.45f, width * 0.45f);
                Vis.Sprite(go.transform, "Flower", ArtLibrary.SoftCircle(64, 2f),
                    Palette.WithAlpha(Palette.SpiritCyan, 0.35f), 4,
                    new Vector3(x, height * 0.5f + 0.22f, 0f), new Vector2(0.4f, 0.4f));
            }
        }

        int vines = horizontal ? Mathf.Clamp(Mathf.RoundToInt(width / 5f), 0, 3) : 2;
        for (int i = 0; i < vines; i++)
        {
            float x = R(-width * 0.45f, width * 0.45f);
            float length = R(1.0f, 2.2f);
            SpriteRenderer vine = Vis.Sprite(go.transform, "Vine", ArtLibrary.Vine(seed + 31 + i),
                Color.Lerp(Palette.Moss, Palette.TerrainLight, 0.4f), 1,
                new Vector3(x, -height * 0.5f - length * 0.5f, 0f), new Vector2(0.32f, length));
            vine.transform.localRotation = Quaternion.Euler(0f, 0f, R(-4f, 4f));
        }

        if (!horizontal && height > 5f)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = Random.Range(-height * 0.4f, height * 0.4f);
                Vis.Sprite(go.transform, "WallMoss", ArtLibrary.SoftCircle(128, 2.2f),
                    Palette.WithAlpha(Palette.Moss, 0.35f), 4,
                    new Vector3(Random.Range(-0.1f, 0.1f) * width, y, 0f),
                    new Vector2(Random.Range(0.4f, 0.9f), Random.Range(0.6f, 1.4f)));
            }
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

        Vis.Sprite(go.transform, "Field", ArtLibrary.SoftCircle(128, 1.7f),
            Palette.WithAlpha(Palette.Boss, 0.09f), 1, Vector3.zero, size);
        Vis.Sprite(go.transform, "Ring", ArtLibrary.Ring(128, 4f),
            Palette.WithAlpha(Palette.Boss, 0.18f), 2, Vector3.zero, size * 0.9f);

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
            Palette.WithAlpha(Palette.Gold, 0.3f), 5, Vector3.zero, new Vector2(2.2f, 2.2f));
        Vis.Sprite(go.transform, "Flame", ArtLibrary.SoftCircle(128, 1.2f),
            Palette.Gold, 6, Vector3.zero, new Vector2(0.32f, 0.45f));
        Vis.Sprite(go.transform, "Base", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.TerrainDark, 5, new Vector3(0f, -0.35f, 0f), new Vector2(0.35f, 0.4f), true);
    }

    void AddAmbientTorches()
    {
        AddTorch(46f, 12f);
        AddTorch(60f, 31f);
        AddTorch(105f, 46f);
        AddTorch(136f, 14f);
    }
}
