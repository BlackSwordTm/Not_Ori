using System.Collections;
using UnityEngine;

/// <summary>
/// Разрушаемая стена из корней/терний: перекрывает проход, пока её не разобьют ударами.
/// Состояние запоминается флагом, чтобы после сохранения проход остался открытым.
/// </summary>
public class BreakableWall : MonoBehaviour, IDamageable
{
    public string Id { get; private set; } = "";
    public bool IsAlive => _health > 0;
    public Transform Transform => transform;

    int _health = 3;
    int _maxHealth = 3;
    BoxCollider2D _collider;
    SpriteRenderer[] _parts;
    float _flash;
    bool _broken;

    public static BreakableWall Spawn(Vector2 position, float width, float height, string id, int health = 3, Transform parent = null)
    {
        if (GameManager.Instance != null && GameManager.Instance.HasFlag("wall:" + id))
            return null;

        GameObject go = new GameObject("BreakableWall_" + id);
        go.transform.position = position;
        if (parent != null)
            go.transform.SetParent(parent, true);

        BreakableWall wall = go.AddComponent<BreakableWall>();
        wall.Build(width, height, id, health);
        return wall;
    }

    void Build(float width, float height, string id, int health)
    {
        Id = id;
        _health = Mathf.Max(1, health);
        _maxHealth = _health;

        _collider = gameObject.AddComponent<BoxCollider2D>();
        _collider.size = new Vector2(width, height);

        int count = Mathf.Max(3, Mathf.RoundToInt(width / 0.8f) * Mathf.Max(1, Mathf.RoundToInt(height / 0.8f)));
        _parts = new SpriteRenderer[count];

        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-width * 0.5f, width * 0.5f);
            float y = Random.Range(-height * 0.5f, height * 0.5f);
            bool thorn = i % 3 == 0;

            SpriteRenderer part = Vis.Sprite(transform, "Part",
                thorn ? ArtLibrary.Diamond(64) : ArtLibrary.SoftCircle(96, 2.2f),
                thorn ? Palette.Moss : Palette.TerrainDark, 7,
                new Vector3(x, y, 0f),
                new Vector2(Random.Range(0.45f, 0.9f), Random.Range(0.6f, 1.2f)));
            part.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            _parts[i] = part;
        }
    }

    public void TakeDamage(DamageInfo info)
    {
        if (_broken)
            return;

        _health -= Mathf.Max(1, info.amount);
        _flash = 0.16f;

        VfxManager.Instance?.Burst(info.source == DamageSource.Player
                ? (Vector2)transform.position + info.direction * 0.2f
                : (Vector2)transform.position,
            Palette.Moss, 10, 3.5f, 0.18f, 0.45f);
        CameraRig.Instance?.Shake(0.15f, 0.1f);

        StartCoroutine(ShakeRoutine());

        if (_health <= 0)
            Break();
    }

    IEnumerator ShakeRoutine()
    {
        Vector3 origin = transform.localPosition;
        float t = 0f;
        while (t < 0.18f)
        {
            t += Time.deltaTime;
            transform.localPosition = origin + (Vector3)(Random.insideUnitCircle * 0.08f);
            yield return null;
        }
        transform.localPosition = origin;
    }

    void Break()
    {
        _broken = true;
        GameManager.Instance?.SetFlag("wall:" + Id);

        if (_collider != null)
            _collider.enabled = false;

        VfxManager.Instance?.Burst(transform.position, Palette.Moss, 34, 6.5f, 0.3f, 0.9f);
        VfxManager.Instance?.Burst(transform.position, Palette.Wood, 20, 4f, 0.35f, 0.8f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.9f);
        CameraRig.Instance?.Shake(0.4f, 0.25f);

        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        float t = 0f;
        float duration = 0.45f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float a = 1f - t / duration;
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] == null)
                    continue;
                Color c = _parts[i].color;
                c.a = a;
                _parts[i].color = c;
                _parts[i].transform.localPosition += Vector3.down * (0.3f * Time.deltaTime);
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    void Update()
    {
        if (_flash > 0f)
        {
            _flash -= Time.deltaTime;
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i] != null)
                    _parts[i].color = Color.Lerp(Palette.TerrainDark, Palette.Spirit, Mathf.Clamp01(_flash / 0.16f));
            }
        }
    }
}
