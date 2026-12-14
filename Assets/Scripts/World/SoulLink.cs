using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// «Духовный Колодец» — точка сохранения, лечения и возрождения (аналог Soul Link).
/// Активируется при касании: запоминает позицию, лечит, сохраняет прогресс на диск.
/// </summary>
public class SoulLink : MonoBehaviour
{
    public string Id { get; private set; } = "soul_0";
    public string Title { get; private set; } = "Духовный Колодец";
    public bool Activated { get; private set; }
    public Vector2 RespawnPosition => (Vector2)transform.position + new Vector2(0f, 0.7f);

    Transform _visual;
    SpriteRenderer _water;
    SpriteRenderer _beam;
    SpriteRenderer _ring;
    SpriteRenderer _runeA;
    SpriteRenderer _runeB;
    float _cooldown;
    float _phase;

    public static SoulLink Spawn(Vector2 position, string id, string title, Transform parent = null)
    {
        GameObject go = new GameObject("SoulLink_" + id);
        go.transform.position = position;
        if (parent != null)
            go.transform.SetParent(parent, true);

        SoulLink link = go.AddComponent<SoulLink>();
        link.Build(id, title);
        return link;
    }

    void Build(string id, string title)
    {
        Id = id;
        Title = title;
        _phase = Random.value * 6f;
        name = "SoulLink_" + id;

        _visual = Vis.Node("Visual", transform, Vector3.zero).transform;

        // каменная чаша
        Vis.Sprite(_visual, "Base", ArtLibrary.RoundedRect(64, 18f, 22),
            Palette.TerrainDark, 8, new Vector3(0f, 0.15f, 0f), new Vector2(2.4f, 0.7f), true);
        Vis.Sprite(_visual, "BaseTop", ArtLibrary.RoundedRect(64, 16f, 22),
            Palette.TerrainLight, 9, new Vector3(0f, 0.45f, 0f), new Vector2(2.15f, 0.28f), true);

        _water = Vis.Sprite(_visual, "Water", ArtLibrary.SoftCircle(128, 1.4f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.85f), 10, new Vector3(0f, 0.58f, 0f), new Vector2(1.55f, 0.42f));

        _beam = Vis.Sprite(_visual, "Beam", ArtLibrary.VerticalFade(128, 2.2f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.18f), 7, new Vector3(0f, 2.1f, 0f), new Vector2(1.2f, 3.4f));

        _ring = Vis.Sprite(_visual, "Ring", ArtLibrary.Ring(128, 3f),
            Palette.WithAlpha(Palette.SpiritCyan, 0f), 12, new Vector3(0f, 0.75f, 0f), new Vector2(1.9f, 0.7f));

        _runeA = Vis.Sprite(_visual, "RuneA", ArtLibrary.Diamond(64),
            Palette.WithAlpha(Palette.SpiritCyan, 0f), 13, new Vector3(-0.7f, 1.1f, 0f), new Vector2(0.16f, 0.24f));
        _runeB = Vis.Sprite(_visual, "RuneB", ArtLibrary.Diamond(64),
            Palette.WithAlpha(Palette.SpiritCyan, 0f), 13, new Vector3(0.7f, 1.25f, 0f), new Vector2(0.12f, 0.18f));

        CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
        trigger.radius = 1.9f;
        trigger.isTrigger = true;

        Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
    }

    void Update()
    {
        if (_cooldown > 0f)
            _cooldown -= Time.deltaTime;

        float t = Time.time + _phase;

        if (_water != null)
        {
            float pulse = Activated ? 0.9f : 0.55f;
            _water.color = Palette.WithAlpha(Palette.SpiritCyan, pulse + Mathf.Sin(t * 2.4f) * 0.12f);
            _water.transform.localScale = new Vector3(1.55f + Mathf.Sin(t * 1.7f) * 0.06f, 0.42f, 1f);
        }

        if (_beam != null)
            _beam.color = Palette.WithAlpha(Palette.SpiritCyan, Activated ? 0.2f : 0.09f);

        if (_ring != null)
        {
            _ring.color = Palette.WithAlpha(Palette.SpiritCyan, Activated ? 0.5f : 0.2f);
            _ring.transform.localScale = new Vector3(1.9f + Mathf.Sin(t * 2f) * 0.12f, 0.7f, 1f);
        }

        if (_runeA != null)
        {
            float a = Activated ? 0.8f : 0.25f;
            _runeA.color = Palette.WithAlpha(Palette.SpiritCyan, a);
            _runeB.color = Palette.WithAlpha(Palette.SpiritCyan, a * 0.8f);
            _runeA.transform.localPosition = new Vector3(-0.7f, 1.1f + Mathf.Sin(t * 1.6f) * 0.12f, 0f);
            _runeB.transform.localPosition = new Vector3(0.7f, 1.25f + Mathf.Cos(t * 1.4f) * 0.12f, 0f);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_cooldown > 0f)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || !player.IsAlive)
            return;

        _cooldown = 1.5f;
        GameManager.Instance?.ActivateCheckpoint(this, player);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        if (Keyboard.current == null || !Keyboard.current.tKey.wasPressedThisFrame)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || !player.IsAlive)
            return;

        GameManager.Instance.TeleportToNextCheckpoint(Id);
    }

    public void MarkActivated()
    {
        Activated = true;
        VfxManager.Instance?.Burst(transform.position + Vector3.up * 0.8f, Palette.SpiritCyan, 26, 3.4f, 0.24f, 0.9f, -0.15f);
        VfxManager.Instance?.Ring(transform.position + Vector3.up * 0.5f, Palette.SpiritCyan, 2.6f, 0.6f);
        AudioDirector.Instance?.PlaySfx(Sfx.Checkpoint, 0.9f);
    }

    /// <summary>Пометить колодец активным без эффектов (загрузка сохранения).</summary>
    public void SetActivatedSilent() => Activated = true;

    /// <summary>
    /// Принять колодец, уже собранный в сцене (Forest): восстановить id/title и ссылки на визуал,
    /// потому что эти поля не сериализуются в сцену-превью.
    /// </summary>
    public void Adopt(string id, string title)
    {
        Id = string.IsNullOrEmpty(id) ? "soul_0" : id;
        Title = string.IsNullOrEmpty(title) ? "Духовный Колодец" : title;
        name = "SoulLink_" + Id;
        _phase = Random.value * 6f;

        _visual = transform.Find("Visual");
        if (_visual != null)
        {
            _water = FindRenderer("Water");
            _beam = FindRenderer("Beam");
            _ring = FindRenderer("Ring");
            _runeA = FindRenderer("RuneA");
            _runeB = FindRenderer("RuneB");
        }

        if (GameManager.Instance != null && GameManager.Instance.HasFlag("checkpoint:" + Id))
            SetActivatedSilent();
    }

    SpriteRenderer FindRenderer(string childName)
    {
        Transform child = _visual != null ? _visual.Find(childName) : null;
        return child != null ? child.GetComponent<SpriteRenderer>() : null;
    }
}
