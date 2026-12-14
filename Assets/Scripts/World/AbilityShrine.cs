using UnityEngine;

/// <summary>
/// Святыня способности: при касании дух получает новую механику перемещения.
/// Это и есть метроидвания-прогресс: без способности часть биома недоступна.
/// </summary>
public class AbilityShrine : MonoBehaviour
{
    public PlayerAbility Ability { get; private set; }
    public string Id { get; private set; } = "";
    public string Title { get; private set; } = "";

    Transform _iconRoot;
    SpriteRenderer _icon;
    SpriteRenderer _glow;
    SpriteRenderer _ring;
    bool _used;
    float _phase;

    public static AbilityShrine Spawn(Vector2 position, PlayerAbility ability, string id, string title, Transform parent = null)
    {
        if (GameManager.Instance != null && GameManager.Instance.HasFlag("shrine:" + id))
            return null;

        GameObject go = new GameObject("Shrine_" + id);
        go.transform.position = position;
        if (parent != null)
            go.transform.SetParent(parent, true);

        AbilityShrine shrine = go.AddComponent<AbilityShrine>();
        shrine.Build(ability, id, title);
        return shrine;
    }

    void Build(PlayerAbility ability, string id, string title)
    {
        Ability = ability;
        Id = id;
        Title = title;
        _phase = Random.value * 6f;

        Sprite iconSprite = IconFor(ability);
        Color color = ColorFor(ability);

        Vis.Sprite(transform, "Pedestal", ArtLibrary.RoundedRect(64, 16f, 20),
            Palette.Stone, 8, new Vector3(0f, 0.3f, 0f), new Vector2(1.5f, 0.65f), true);
        Vis.Sprite(transform, "PedestalTop", ArtLibrary.RoundedRect(64, 14f, 20),
            Palette.TerrainLight, 9, new Vector3(0f, 0.55f, 0f), new Vector2(1.3f, 0.22f), true);

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(color, 0.32f), 10, new Vector3(0f, 1.25f, 0f), new Vector2(2.1f, 2.1f));

        _ring = Vis.Sprite(transform, "Ring", ArtLibrary.Ring(128, 3f),
            Palette.WithAlpha(color, 0.55f), 11, new Vector3(0f, 0.7f, 0f), new Vector2(1.5f, 0.42f));

        _iconRoot = Vis.Node("Icon", transform, new Vector3(0f, 1.25f, 0f)).transform;
        _icon = Vis.Sprite(_iconRoot, "Icon", iconSprite, color, 12, Vector3.zero, new Vector2(0.65f, 0.65f));

        CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
        trigger.radius = 1.5f;
        trigger.isTrigger = true;

        Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;

        // уже разблокировано (например, загрузили сохранение) — святыня погашена
        if (GameManager.Instance != null && GameManager.Instance.Player != null &&
            GameManager.Instance.Player.Has(ability))
            MarkUsed();
    }

    void Update()
    {
        float t = Time.time + _phase;

        if (_iconRoot != null)
        {
            _iconRoot.localPosition = new Vector3(0f, 1.25f + Mathf.Sin(t * 1.8f) * 0.14f, 0f);
            _iconRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 8f);
        }

        if (_glow != null)
            _glow.color = Palette.WithAlpha(ColorFor(Ability), _used ? 0.08f : 0.28f + Mathf.Sin(t * 2.2f) * 0.06f);

        if (_ring != null)
            _ring.color = Palette.WithAlpha(ColorFor(Ability), _used ? 0.12f : 0.4f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_used)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null)
            return;

        _used = true;
        GameManager.Instance?.GrantAbility(Ability, Id, Title);
        VfxManager.Instance?.Burst(transform.position + Vector3.up * 1.2f, ColorFor(Ability), 30, 4f, 0.28f, 1f, -0.1f);
        VfxManager.Instance?.Ring(transform.position + Vector3.up * 1.1f, ColorFor(Ability), 3f, 0.7f);
        AudioDirector.Instance?.PlaySfx(Sfx.Shrine, 1f);
        MarkUsed();
    }

    void MarkUsed()
    {
        _used = true;
        if (_icon != null)
            _icon.color = Palette.WithAlpha(ColorFor(Ability), 0.35f);
        if (_glow != null)
            _glow.color = Palette.WithAlpha(ColorFor(Ability), 0.08f);
        if (_ring != null)
            _ring.color = Palette.WithAlpha(ColorFor(Ability), 0.12f);
    }

    /// <summary>Восстановить данные святыни, собранной в сцене-превью.</summary>
    public void Adopt(PlayerAbility ability, string id, string title)
    {
        Ability = ability;
        Id = id ?? "";
        Title = title ?? "";
        if (!string.IsNullOrEmpty(Id))
            name = "Shrine_" + Id;
        _phase = Random.value * 6f;

        _glow = FindRenderer("Glow");
        _ring = FindRenderer("Ring");
        _iconRoot = transform.Find("Icon");
        _icon = _iconRoot != null ? _iconRoot.Find("Icon")?.GetComponent<SpriteRenderer>() : null;

        if (GameManager.Instance != null && GameManager.Instance.HasFlag("shrine:" + Id))
            MarkUsed();
    }

    SpriteRenderer FindRenderer(string childName)
    {
        Transform child = transform.Find(childName);
        return child != null ? child.GetComponent<SpriteRenderer>() : null;
    }

    public static Color ColorFor(PlayerAbility ability)
    {
        if ((ability & PlayerAbility.Bash) != 0) return Palette.Gold;
        if ((ability & PlayerAbility.Dash) != 0) return Palette.Danger;
        if ((ability & PlayerAbility.Glide) != 0) return Palette.Energy;
        if ((ability & PlayerAbility.WallClimb) != 0) return Palette.MossBright;
        if ((ability & PlayerAbility.Grapple) != 0) return Palette.Boss;
        return Palette.SpiritCyan;
    }

    public static Sprite IconFor(PlayerAbility ability)
    {
        if ((ability & PlayerAbility.Bash) != 0) return ArtLibrary.Star(64);
        if ((ability & PlayerAbility.Dash) != 0) return ArtLibrary.Triangle(64);
        if ((ability & PlayerAbility.Glide) != 0) return ArtLibrary.Diamond(64);
        if ((ability & PlayerAbility.WallClimb) != 0) return ArtLibrary.Cross(64, 0.18f);
        if ((ability & PlayerAbility.Grapple) != 0) return ArtLibrary.Ring(64, 7f);
        return ArtLibrary.Diamond(64);
    }
}
