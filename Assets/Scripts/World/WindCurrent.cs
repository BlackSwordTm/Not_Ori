using System.Collections.Generic;
using UnityEngine;

/// <summary>Ветряной поток: визуальные полосы + Launcher, который несёт духа вперёд.</summary>
public class WindCurrent : MonoBehaviour
{
    Vector2 _size;
    Vector2 _direction;
    float _speed;
    Transform[] _streaks;
    SpriteRenderer[] _streakRenderers;
    float[] _offsets;

    public static WindCurrent Spawn(Vector2 center, Vector2 size, Vector2 direction, float speed,
        bool continuous, Transform parent)
    {
        GameObject go = new GameObject("WindCurrent");
        go.transform.position = center;
        if (parent != null)
            go.transform.SetParent(parent, true);

        BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
        trigger.size = size;
        trigger.isTrigger = true;

        Launcher launcher = go.AddComponent<Launcher>();
        launcher.Configure(direction, speed, continuous, 90f, 0.3f);

        WindCurrent wind = go.AddComponent<WindCurrent>();
        wind.Build(size, direction, speed);
        return wind;
    }

    void Build(Vector2 size, Vector2 direction, float speed)
    {
        _size = size;
        _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        _speed = speed;

        ImageSoft(transform, size);

        int count = Mathf.Clamp(Mathf.RoundToInt(size.x / 2f), 4, 16);
        _streaks = new Transform[count];
        _streakRenderers = new SpriteRenderer[count];
        _offsets = new float[count];

        float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;

        for (int i = 0; i < count; i++)
        {
            float x = Random.Range(-size.x * 0.5f, size.x * 0.5f);
            float y = Random.Range(-size.y * 0.5f, size.y * 0.5f);

            SpriteRenderer streak = Vis.Sprite(transform, "Streak",
                ArtLibrary.RoundedRect(64, 4f, 26), Palette.WithAlpha(Palette.SpiritCyan, 0.22f), 3,
                new Vector3(x, y, 0f), new Vector2(Random.Range(0.8f, 2.2f), 0.05f), true);
            streak.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            _streaks[i] = streak.transform;
            _streakRenderers[i] = streak;
            _offsets[i] = Random.value;
        }
    }

    static void ImageSoft(Transform parent, Vector2 size)
    {
        SpriteRenderer soft = Vis.Sprite(parent, "Haze", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.06f), 2, Vector3.zero, size);
        soft.transform.localScale = new Vector3(size.x, size.y, 1f);
    }

    /// <summary>Восстановить анимацию полос после загрузки из сцены-превью.</summary>
    public void Adopt()
    {
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        _size = box != null ? box.size : new Vector2(4f, 2f);

        Launcher launcher = GetComponent<Launcher>();
        if (launcher != null)
        {
            Vector3 world = transform.TransformDirection(launcher.ConfiguredDirection);
            _direction = world.sqrMagnitude > 0.0001f ? new Vector2(world.x, world.y).normalized : Vector2.right;
            _speed = launcher.ConfiguredSpeed;
        }

        var streaks = new List<Transform>();
        var renderers = new List<SpriteRenderer>();
        foreach (Transform child in transform)
        {
            if (!child.name.StartsWith("Streak"))
                continue;
            streaks.Add(child);
            SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderers.Add(renderer);
        }

        _streaks = streaks.ToArray();
        _streakRenderers = renderers.ToArray();
        _offsets = new float[_streaks.Length];
        for (int i = 0; i < _offsets.Length; i++)
            _offsets[i] = (i * 0.37f) % 1f;
    }

    void Update()
    {
        if (_streaks == null)
            return;

        float dt = Time.deltaTime;
        float length = Mathf.Max(_size.x, _size.y);

        for (int i = 0; i < _streaks.Length; i++)
        {
            if (_streaks[i] == null)
                continue;

            Vector3 position = _streaks[i].localPosition;
            position += (Vector3)(_direction * (_speed * 0.55f * dt));
            position += (Vector3)(_direction * (length * 0.08f));

            if (Vector2.Dot(position, _direction) > length * 0.5f)
                position -= (Vector3)(_direction * length);

            _streaks[i].localPosition = position;

            Color color = Palette.WithAlpha(Palette.SpiritCyan, 0.12f + Mathf.Sin(Time.time * 3f + i) * 0.06f);
            if (_streakRenderers[i] != null)
                _streakRenderers[i].color = color;
        }
    }
}
