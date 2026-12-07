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
        // ствол
        Vis.Sprite(transform, "Trunk", ArtLibrary.RoundedRect(64, 18f, 22),
            Palette.Wood, 5, new Vector3(0f, 3.2f, 0f), new Vector2(1.5f, 7f), true);
        Vis.Sprite(transform, "Root", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.TerrainDark, 4, new Vector3(0f, 0.4f, 0f), new Vector2(5f, 1.8f));

        // крона
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f;
            float radius = 1.6f + (i % 2) * 0.7f;
            Vector3 position = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * radius, 7.2f + Mathf.Sin(angle * Mathf.Deg2Rad) * 1.1f, 0f);
            Vis.Sprite(transform, "Canopy", ArtLibrary.SoftCircle(128, 1.8f),
                Palette.WithAlpha(Palette.Moss, 0.35f), 3, position, new Vector2(3f, 2.2f));
        }

        Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Gold, 0.2f), 6, new Vector3(0f, 5.2f, 0f), new Vector2(4.5f, 4.5f));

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
