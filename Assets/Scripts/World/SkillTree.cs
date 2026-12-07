using UnityEngine;

/// <summary>Древо Предков: точка прокачки. При касании открывает панель навыков.</summary>
public class SkillTree : MonoBehaviour
{
    float _cooldown;

    void Awake()
    {
        EnsureBuilt();
    }

    /// <summary>Собрать визуал. Вызывается и в рантайме, и при bake-е сцены-превью.</summary>
    public void EnsureBuilt()
    {
        if (transform.childCount > 0)
            return;
        Build();
    }

    void Build()
    {
        // ствол: три сужающихся сегмента, а не один широкий прямоугольник
        Vis.Sprite(transform, "TrunkLower", ArtLibrary.RoundedRect(64, 18f, 22),
            Palette.Wood, 5, new Vector3(0f, 1.3f, 0f), new Vector2(1.0f, 2.8f), true);
        Vis.Sprite(transform, "TrunkMid", ArtLibrary.RoundedRect(64, 18f, 22),
            Palette.Wood, 5, new Vector3(-0.05f, 3.6f, 0f), new Vector2(0.82f, 2.2f), true);
        Vis.Sprite(transform, "TrunkUpper", ArtLibrary.RoundedRect(64, 18f, 22),
            Palette.Wood, 5, new Vector3(-0.12f, 5.5f, 0f), new Vector2(0.62f, 2.0f), true);

        // светлые полосы коры
        for (int i = 0; i < 4; i++)
        {
            float x = -0.3f + i * 0.18f;
            Vis.Sprite(transform, "Bark", ArtLibrary.RoundedRect(64, 14f, 18),
                Palette.WithAlpha(Palette.TerrainLight, 0.5f), 6,
                new Vector3(x, 2.2f + i * 0.55f, 0f), new Vector2(0.055f, 0.85f), true);
        }

        for (int i = 0; i < 3; i++)
        {
            float side = i == 0 ? -1f : 1f;
            float y = 4.2f + i * 0.8f;
            SpriteRenderer branch = Vis.Sprite(transform, "Branch", ArtLibrary.RoundedRect(64, 14f, 18),
                Palette.Wood, 5, new Vector3(side * (0.65f + i * 0.12f), y, 0f),
                new Vector2(0.24f, 2.1f - i * 0.3f), true);
            branch.transform.localRotation = Quaternion.Euler(0f, 0f, side * (32f + i * 8f));
        }

        // корни-лапы
        Vis.Sprite(transform, "Root", ArtLibrary.RootCluster(3), Palette.TerrainDark, 4,
            new Vector3(0f, 0.5f, 0f), new Vector2(3.2f, 1.3f));
        for (int i = 0; i < 3; i++)
        {
            float side = i == 0 ? -1f : 1f;
            SpriteRenderer root = Vis.Sprite(transform, "RootLeg", ArtLibrary.RoundedRect(64, 14f, 18),
                Palette.Wood, 4, new Vector3(side * (0.55f + i * 0.1f), 0.22f, 0f),
                new Vector2(1.1f - i * 0.15f, 0.28f), true);
            root.transform.localRotation = Quaternion.Euler(0f, 0f, side * (12f + i * 8f));
        }
        Vis.Sprite(transform, "RootSoft", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.TerrainDark, 3, new Vector3(0f, 0.3f, 0f), new Vector2(3.8f, 1.2f));

        // крона: много небольших кластеров вместо одного пятна
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 40f * Mathf.Deg2Rad;
            float radius = 1.15f + (i % 3) * 0.5f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 7.1f + Mathf.Sin(angle) * 0.95f, 0f);
            Color color = i % 3 == 0
                ? Palette.WithAlpha(Palette.MossBright, 0.38f)
                : Palette.WithAlpha(Palette.Moss, 0.48f);
            Vis.Sprite(transform, "Canopy", ArtLibrary.SoftCircle(128, 1.8f),
                color, 3, position, new Vector2(1.7f, 1.35f));
        }

        Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Gold, 0.13f), 6, new Vector3(0f, 6.2f, 0f), new Vector2(2.6f, 2.6f));

        // руны
        for (int i = 0; i < 3; i++)
        {
            float x = -1.2f + i * 1.2f;
            Vis.Sprite(transform, "Rune", ArtLibrary.Diamond(64),
                Palette.WithAlpha(Palette.Accent, 0.75f), 7, new Vector3(x, 4.2f, 0f), new Vector2(0.22f, 0.34f));
        }

        CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
        trigger.radius = 2.4f;
        trigger.isTrigger = true;
        trigger.offset = new Vector2(0f, 1.2f);

        Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
    }

    void Update()
    {
        if (_cooldown > 0f)
            _cooldown -= Time.unscaledDeltaTime;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_cooldown > 0f)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        _cooldown = 2.5f;
        GameManager.Instance.UI?.OpenSkillTree();
    }
}
