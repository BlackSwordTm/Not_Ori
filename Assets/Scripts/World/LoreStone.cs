using UnityEngine;

/// <summary>Камень с записью лора: одноразовая реплика при касании.</summary>
public class LoreStone : MonoBehaviour
{
    string _id = "";
    string _text = "";
    bool _read;
    SpriteRenderer _glow;

    public void Configure(string id, string text)
    {
        _id = id;
        _text = text;

        Vis.Sprite(transform, "Stone", ArtLibrary.RoundedRect(64, 16f, 20),
            Palette.Stone, 5, new Vector3(0f, 0.35f, 0f), new Vector2(0.9f, 1.2f), true);
        Vis.Sprite(transform, "Rune", ArtLibrary.Diamond(64),
            Palette.Accent, 6, new Vector3(0f, 0.45f, 0f), new Vector2(0.16f, 0.26f));
        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Accent, 0.22f), 4, new Vector3(0f, 0.45f, 0f), new Vector2(1.8f, 1.8f));

        CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
        trigger.radius = 1.7f;
        trigger.isTrigger = true;
        trigger.offset = new Vector2(0f, 0.4f);

        Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
    }

    void Update()
    {
        if (_glow != null)
        {
            float a = _read ? 0.06f : 0.18f + Mathf.Sin(Time.time * 1.8f) * 0.05f;
            _glow.color = Palette.WithAlpha(Palette.Accent, a);
        }
    }

    /// <summary>Восстановить текст/флаг камня, собранного в сцене-превью.</summary>
    public void Adopt(string id, string text)
    {
        _id = id ?? "";
        _text = text ?? "";
        Transform glow = transform.Find("Glow");
        _glow = glow != null ? glow.GetComponent<SpriteRenderer>() : null;
        _read = GameManager.Instance != null && GameManager.Instance.HasFlag("lore:" + _id);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_read)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || GameManager.Instance == null)
            return;

        if (GameManager.Instance.HasFlag("lore:" + _id))
        {
            _read = true;
            return;
        }

        _read = true;
        GameManager.Instance.SetFlag("lore:" + _id);
        GameManager.Instance.Notify(_text, Palette.Accent, 6f);
        VfxManager.Instance?.Burst(transform.position + Vector3.up * 0.5f, Palette.Accent, 12, 2f, 0.18f, 0.6f);
    }
}
