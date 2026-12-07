using UnityEngine;

/// <summary>
/// Процедурные эффекты: искры, вспышки, кольца, дуги удара. Все объекты временные
/// и удаляются сами, поэтому пул не нужен.
/// </summary>
public class VfxManager : MonoBehaviour
{
    public static VfxManager Instance { get; private set; }

    Material _particleMaterial;
    Material _lineMaterial;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Shader spriteShader = Shader.Find("Sprites/Default");
        _particleMaterial = new Material(spriteShader);
        _particleMaterial.mainTexture = ArtLibrary.SoftCircle(64).texture;
        _particleMaterial.hideFlags = HideFlags.DontSave;

        _lineMaterial = new Material(spriteShader);
        _lineMaterial.hideFlags = HideFlags.DontSave;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Burst(Vector3 position, Color color, int count = 14, float speed = 4f,
        float size = 0.22f, float lifetime = 0.5f, float gravity = 0.2f, int order = 40)
    {
        GameObject go = new GameObject("fx_burst");
        go.transform.position = position;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 0.05f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.45f, size);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(8, count * 2);
        main.gravityModifier = gravity;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.06f;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = _particleMaterial;
        renderer.sortingOrder = order;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        ps.Emit(count);
        Destroy(go, lifetime + 0.8f);
    }

    public void HitSpark(Vector3 position, Vector2 normal, Color color)
    {
        Burst(position, color, 12, 6f, 0.17f, 0.32f, 0.35f, 44);
        Ring(position, color, 1.1f, 0.22f);
    }

    public void Ring(Vector3 position, Color color, float radius, float duration = 0.35f, float startScale = 0.15f)
    {
        GameObject go = new GameObject("fx_ring");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArtLibrary.Ring(128, 5f);
        sr.color = color;
        sr.sortingOrder = 42;

        float scale = radius * 2f / 1.28f;
        float start = startScale * scale;
        go.transform.localScale = new Vector3(start, start, 1f);

        FxSpriteFade fade = go.AddComponent<FxSpriteFade>();
        fade.Init(sr, duration, new Vector3(start, start, 1f), new Vector3(scale, scale, 1f));
    }

    public void Slash(Vector3 position, bool facing, Color color, float radius = 1.55f)
    {
        GameObject go = new GameObject("fx_slash");
        go.transform.position = position;

        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.material = _lineMaterial;
        line.startColor = color;
        line.endColor = Palette.WithAlpha(color, 0f);
        line.startWidth = 0.2f;
        line.endWidth = 0.02f;
        line.numCapVertices = 3;
        line.sortingOrder = 46;
        line.positionCount = 11;

        float sign = facing ? 1f : -1f;
        for (int i = 0; i < line.positionCount; i++)
        {
            float t = i / (float)(line.positionCount - 1);
            float angle = Mathf.Lerp(-1.15f, 1.15f, t);
            float r = Mathf.Lerp(radius * 0.75f, radius, Mathf.Sin(t * Mathf.PI));
            line.SetPosition(i, new Vector3(Mathf.Cos(angle) * r * sign, Mathf.Sin(angle) * r, 0f));
        }

        FxLineFade fade = go.AddComponent<FxLineFade>();
        fade.Init(line, 0.2f, color);
    }

    public void HealBurst(Vector3 position)
    {
        Burst(position + Vector3.up * 0.3f, Palette.Life, 18, 2.2f, 0.24f, 0.9f, -0.6f, 44);
        Ring(position + Vector3.up * 0.3f, Palette.Life, 1.8f, 0.6f);
    }

    public void Shockwave(Vector3 position, Color color, float radius = 3f)
    {
        Ring(position, color, radius, 0.45f, 0.05f);
        Burst(position, color, 20, 7f, 0.28f, 0.5f, 0.1f, 40);
    }
}

/// <summary>Плавно увеличивает и растворяет спрайт.</summary>
public class FxSpriteFade : MonoBehaviour
{
    SpriteRenderer _renderer;
    float _duration;
    float _time;
    Vector3 _start;
    Vector3 _end;
    Color _color;

    public void Init(SpriteRenderer renderer, float duration, Vector3 start, Vector3 end)
    {
        _renderer = renderer;
        _duration = Mathf.Max(0.01f, duration);
        _start = start;
        _end = end;
        _color = renderer.color;
    }

    void Update()
    {
        _time += Time.deltaTime;
        float k = Mathf.Clamp01(_time / _duration);
        transform.localScale = Vector3.Lerp(_start, _end, 1f - (1f - k) * (1f - k));
        if (_renderer != null)
        {
            Color c = _color;
            c.a = _color.a * (1f - k);
            _renderer.color = c;
        }
        if (k >= 1f)
            Destroy(gameObject);
    }
}

/// <summary>Растворяет дугу удара.</summary>
public class FxLineFade : MonoBehaviour
{
    LineRenderer _line;
    float _duration;
    float _time;
    Color _color;

    public void Init(LineRenderer line, float duration, Color color)
    {
        _line = line;
        _duration = Mathf.Max(0.01f, duration);
        _color = color;
    }

    void Update()
    {
        _time += Time.deltaTime;
        float k = Mathf.Clamp01(_time / _duration);
        if (_line != null)
        {
            Color c = _color;
            c.a = _color.a * (1f - k);
            _line.startColor = c;
            _line.endColor = Palette.WithAlpha(c, 0f);
            _line.widthMultiplier = 1f - k * 0.8f;
        }
        if (k >= 1f)
            Destroy(gameObject);
    }
}
