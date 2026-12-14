using UnityEngine;

/// <summary>
/// Сфера жизни/энергии/сущности. Лежит в мире, качается, собирается при касании.
/// Уникальные сферы запоминаются флагом в сохранении и не появляются после перезапуска.
/// </summary>
public class PickupOrb : MonoBehaviour
{
    OrbKind _kind;
    int _value;
    string _uniqueId = "";
    bool _collected;
    Transform _visual;
    SpriteRenderer _glow;
    SpriteRenderer _icon;
    float _phase;

    public static PickupOrb Spawn(Vector2 position, OrbKind kind, int value, string uniqueId = "", Transform parent = null, bool big = true)
    {
        if (!string.IsNullOrEmpty(uniqueId) && GameManager.Instance != null && GameManager.Instance.HasFlag("orb:" + uniqueId))
            return null;

        GameObject go = new GameObject("Orb_" + kind + "_" + uniqueId);
        go.transform.position = position;
        if (parent != null)
            go.transform.SetParent(parent, true);

        PickupOrb orb = go.AddComponent<PickupOrb>();
        orb.Build(kind, value, uniqueId, big);
        return orb;
    }

    void Build(OrbKind kind, int value, string uniqueId, bool big)
    {
        _kind = kind;
        _value = value;
        _uniqueId = uniqueId;
        _phase = Random.value * 6f;

        Color color = KindColor(kind);
        float scale = big ? 1f : 0.7f;

        _visual = Vis.Node("Visual", transform, Vector3.zero).transform;

        _glow = Vis.Sprite(_visual, "Glow", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(color, 0.38f), 31, Vector3.zero, new Vector2(1.9f, 1.9f) * scale);

        SpriteRenderer core = Vis.Sprite(_visual, "Core", ArtLibrary.SoftCircle(128, 1.1f),
            Color.Lerp(color, Color.white, 0.35f), 32, Vector3.zero, new Vector2(0.5f, 0.5f) * scale);

        Sprite icon = kind == OrbKind.Life ? ArtLibrary.Heart(64)
            : kind == OrbKind.Energy ? ArtLibrary.Diamond(64)
            : ArtLibrary.Star(64);

        _icon = Vis.Sprite(_visual, "Icon", icon, Palette.Ink, 33, Vector3.zero, new Vector2(0.24f, 0.24f) * scale);
        core.color = color;

        CircleCollider2D collider = gameObject.AddComponent<CircleCollider2D>();
        collider.radius = 0.75f * scale;
        collider.isTrigger = true;

        Rigidbody2D body = gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
    }

    void Update()
    {
        if (_visual == null)
            return;

        float t = Time.time + _phase;
        _visual.localPosition = new Vector3(0f, Mathf.Sin(t * 2.1f) * 0.16f, 0f);
        _visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * 8f);

        float pulse = 0.32f + Mathf.Sin(t * 3f) * 0.08f;
        if (_glow != null)
            _glow.color = Palette.WithAlpha(KindColor(_kind), pulse);
    }

    /// <summary>Восстановить сферу, собранную в сцене-превью.</summary>
    public void Adopt(OrbKind kind, int value, string uniqueId)
    {
        _kind = kind;
        _value = value;
        _uniqueId = uniqueId ?? "";
        _collected = false;
        _phase = Random.value * 6f;

        _visual = transform.Find("Visual");
        _glow = _visual != null ? _visual.Find("Glow")?.GetComponent<SpriteRenderer>() : null;
        _icon = _visual != null ? _visual.Find("Icon")?.GetComponent<SpriteRenderer>() : null;

        if (!string.IsNullOrEmpty(_uniqueId) && GameManager.Instance != null &&
            GameManager.Instance.HasFlag("orb:" + _uniqueId))
        {
            _collected = true;
            gameObject.SetActive(false);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_collected)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null)
            return;

        Collect(player);
    }

    void Collect(PlayerHealth player)
    {
        _collected = true;

        switch (_kind)
        {
            case OrbKind.Life:
                player.AddMaxHealth(_value);
                player.RestoreFull(false);
                GameManager.Instance?.Notify("Сфера жизни: +" + _value + " к максимуму здоровья", Palette.Life);
                break;
            case OrbKind.Energy:
                player.AddMaxEnergy(_value);
                GameManager.Instance?.Notify("Сфера энергии: +" + _value + " к максимуму энергии", Palette.Energy);
                break;
            case OrbKind.Essence:
                GameManager.Instance?.AddEssence(_value);
                break;
        }

        if (!string.IsNullOrEmpty(_uniqueId))
            GameManager.Instance?.SetFlag("orb:" + _uniqueId);

        VfxManager.Instance?.Burst(transform.position, KindColor(_kind), 18, 3.5f, 0.26f, 0.7f, -0.2f);
        AudioDirector.Instance?.PlaySfx(Sfx.Pickup, 0.9f);
        Destroy(gameObject);
    }

    static Color KindColor(OrbKind kind)
    {
        switch (kind)
        {
            case OrbKind.Life: return Palette.Life;
            case OrbKind.Energy: return Palette.Energy;
            default: return Palette.Gold;
        }
    }
}
