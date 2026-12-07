using UnityEngine;

/// <summary>
/// Визуал лесного духа: строится из процедурных спрайтов (свечение, тело, глаза, листья, шлейф).
/// Никаких анимационных клипов — всё «дышит» процедурно, поэтому персонаж живой даже
/// без художника и легко заменяется на спрайт-листы позже.
/// </summary>
public class PlayerVisual : MonoBehaviour
{
    public Transform Root { get; private set; }

    PlayerController _controller;
    PlayerMotor _motor;

    Transform _bodyRoot;
    SpriteRenderer _shadow;
    SpriteRenderer _glow;
    SpriteRenderer _capeA;
    SpriteRenderer _capeB;
    SpriteRenderer _body;
    SpriteRenderer _inner;
    SpriteRenderer _head;
    SpriteRenderer _eyeL;
    SpriteRenderer _eyeR;
    SpriteRenderer _tuftA;
    SpriteRenderer _tuftB;
    TrailRenderer _trail;

    SpriteRenderer[] _tintables;
    Color[] _baseColors;

    float _flashTimer;
    Color _flashColor;
    float _squash;
    bool _wasGrounded;
    float _lastVerticalSpeed;
    float _blinkTimer = 2.5f;
    float _blink;
    bool _dead;
    bool _invulnerableBlink;

    void Awake()
    {
        Build();
    }

    void Start()
    {
        _controller = GetComponent<PlayerController>();
        _motor = GetComponent<PlayerMotor>();
        _wasGrounded = _motor != null && _motor.IsGrounded;
    }

    void Build()
    {
        Root = Vis.Node("Visual", transform, Vector3.zero).transform;

        _shadow = Vis.Sprite(Root, "Shadow", ArtLibrary.SoftCircle(128, 2.4f),
            Palette.WithAlpha(Palette.Ink, 0.5f), 12, new Vector3(0f, -0.62f, 0f), new Vector2(1.05f, 0.34f));

        _glow = Vis.Sprite(Root, "Aura", ArtLibrary.SoftCircle(128, 1.9f),
            Palette.WithAlpha(Palette.SpiritGlow, 0.13f), 13, Vector3.zero, new Vector2(2.1f, 2.1f));

        GameObject trailGo = Vis.Node("Trail", Root, new Vector3(0f, -0.1f, 0f));
        _trail = trailGo.AddComponent<TrailRenderer>();
        _trail.time = 0.26f;
        _trail.startWidth = 0.32f;
        _trail.endWidth = 0f;
        _trail.numCapVertices = 2;
        _trail.minVertexDistance = 0.05f;
        _trail.sortingOrder = 19;
        _trail.material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Palette.SpiritCyan, 0f), new GradientColorKey(Palette.SpiritDeep, 1f) },
            new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
        _trail.colorGradient = gradient;

        _bodyRoot = Vis.Node("Body", Root, Vector3.zero).transform;

        _capeA = Vis.Sprite(_bodyRoot, "CapeA", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.SpiritDeep, 0.28f), 18, new Vector3(-0.22f, -0.12f, 0f), new Vector2(0.5f, 0.7f));
        _capeB = Vis.Sprite(_bodyRoot, "CapeB", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.22f), 18, new Vector3(0.2f, -0.16f, 0f), new Vector2(0.42f, 0.6f));

        _body = Vis.Sprite(_bodyRoot, "Body", ArtLibrary.SoftCircle(128, 2.2f),
            Palette.Spirit, 20, Vector3.zero, new Vector2(0.66f, 0.9f));
        Vis.Sprite(_bodyRoot, "Outline", ArtLibrary.SoftCircle(128, 2.4f),
            Palette.WithAlpha(Palette.TerrainDark, 0.55f), 19, Vector3.zero, new Vector2(0.74f, 0.98f));
        _inner = Vis.Sprite(_bodyRoot, "Inner", ArtLibrary.SoftCircle(128, 1.9f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.85f), 20, new Vector3(0f, -0.06f, 0f), new Vector2(0.4f, 0.54f));

        Vis.Sprite(_bodyRoot, "Wisp", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.55f), 18, new Vector3(0f, -0.52f, 0f), new Vector2(0.3f, 0.52f));

        _head = Vis.Sprite(_bodyRoot, "Head", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.Spirit, 21, new Vector3(0f, 0.4f, 0f), new Vector2(0.55f, 0.52f));

        Vis.Sprite(_bodyRoot, "Face", ArtLibrary.SoftCircle(128, 1.9f),
            Palette.WithAlpha(Palette.Ink, 0.92f), 22, new Vector3(0f, 0.41f, 0f), new Vector2(0.42f, 0.34f));

        _eyeL = Vis.Sprite(_bodyRoot, "EyeL", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.SpiritCyan, 23, new Vector3(-0.11f, 0.43f, 0f), new Vector2(0.09f, 0.12f));
        _eyeR = Vis.Sprite(_bodyRoot, "EyeR", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.SpiritCyan, 23, new Vector3(0.11f, 0.43f, 0f), new Vector2(0.09f, 0.12f));

        _tuftA = Vis.Sprite(_bodyRoot, "TuftA", ArtLibrary.Diamond(64),
            Palette.MossBright, 21, new Vector3(-0.13f, 0.7f, 0f), new Vector2(0.16f, 0.26f));
        _tuftA.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
        _tuftB = Vis.Sprite(_bodyRoot, "TuftB", ArtLibrary.Diamond(64),
            Palette.Moss, 21, new Vector3(0.09f, 0.74f, 0f), new Vector2(0.12f, 0.2f));
        _tuftB.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);

        _tintables = new[]
        {
            _shadow, _glow, _capeA, _capeB, _body, _inner, _head, _eyeL, _eyeR, _tuftA, _tuftB
        };

        _baseColors = new Color[_tintables.Length];
        for (int i = 0; i < _tintables.Length; i++)
            _baseColors[i] = _tintables[i].color;
    }

    void Update()
    {
        if (_controller == null || _motor == null)
            return;

        float dt = Time.deltaTime;
        float speed = Mathf.Abs(_motor.HorizontalVelocity);

        // --- дыхание и наклон ---
        float bob = _motor.IsGrounded
            ? Mathf.Sin(Time.time * 3.4f) * 0.035f * (1f - Mathf.Clamp01(speed / 8f))
            : 0f;

        _bodyRoot.localPosition = new Vector3(0f, bob, 0f);
        float tilt = Mathf.Clamp(-_motor.HorizontalVelocity * 1.1f, -13f, 13f);
        _bodyRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);

        // --- сжатие/растяжение ---
        if (_motor.IsGrounded && !_wasGrounded && _lastVerticalSpeed < -5f)
        {
            _squash = 0.38f;
            VfxManager.Instance?.Burst(transform.position + Vector3.down * 0.55f, Palette.Moss, 7, 1.8f, 0.14f, 0.35f, 0.1f, 30);
        }

        _wasGrounded = _motor.IsGrounded;
        _lastVerticalSpeed = _motor.VerticalVelocity;

        _squash = Mathf.MoveTowards(_squash, 0f, dt * 4f);
        float stretch = _motor.IsGrounded ? 0f : Mathf.Clamp(_motor.VerticalVelocity * 0.007f, -0.1f, 0.14f);
        _bodyRoot.localScale = new Vector3(1f - _squash * 0.28f, 1f + _squash * 0.22f + stretch, 1f);

        // --- шлейф и аура ---
        bool fast = speed > 6f || !_motor.IsGrounded ||
                    (_controller.StateId != PlayerStateId.Normal);
        _trail.emitting = fast && !_dead;
        _trail.time = _controller.StateId == PlayerStateId.Dash ? 0.38f : 0.24f;

        float aura = 0.16f + Mathf.Sin(Time.time * 2.2f) * 0.035f;
        if (_controller.IsGliding)
            aura += 0.1f;
        Color glowColor = Palette.WithAlpha(Palette.SpiritGlow, aura);
        _glow.color = glowColor;

        // --- парение: «крылья» из плаща ---
        float capeSpread = _controller.IsGliding ? 1.9f : 1f;
        _capeA.transform.localScale = new Vector3(0.5f * capeSpread, 0.72f, 1f);
        _capeB.transform.localScale = new Vector3(0.42f * capeSpread, 0.62f, 1f);

        // --- моргание ---
        _blinkTimer -= dt;
        if (_blinkTimer <= 0f)
        {
            _blinkTimer = 2.2f + Random.value * 2.5f;
            _blink = 1f;
        }

        _blink = Mathf.MoveTowards(_blink, 0f, dt * 10f);
        float eyeY = Mathf.Lerp(0.12f, 0.015f, _blink);
        _eyeL.transform.localScale = new Vector3(0.09f, eyeY, 1f);
        _eyeR.transform.localScale = new Vector3(0.09f, eyeY, 1f);

        // --- вспышка урона ---
        if (_flashTimer > 0f)
        {
            _flashTimer -= dt;
            float k = Mathf.Clamp01(_flashTimer / 0.18f);
            for (int i = 0; i < _tintables.Length; i++)
            {
                if (_tintables[i] == null)
                    continue;
                _tintables[i].color = Color.Lerp(_baseColors[i], _flashColor, k);
            }
        }
        else
        {
            for (int i = 0; i < _tintables.Length; i++)
            {
                if (_tintables[i] == null)
                    continue;
                Color target = _baseColors[i];

                if (_invulnerableBlink && (i >= 4 && i <= 9))
                    target.a *= 0.45f + Mathf.PingPong(Time.time * 18f, 0.55f);

                if (_dead)
                    target.a *= 0.15f;

                _tintables[i].color = target;
            }
        }
    }

    public void Flash(Color color, float duration = 0.14f)
    {
        _flashColor = color;
        _flashTimer = duration;
    }

    public void SetInvulnerableBlink(bool active) => _invulnerableBlink = active;

    public void SetDead(bool dead)
    {
        _dead = dead;
        if (_trail != null)
            _trail.emitting = false;
    }
}
