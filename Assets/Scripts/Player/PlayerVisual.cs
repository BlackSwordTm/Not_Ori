using UnityEngine;

/// <summary>
/// Визуал лесного духа: многослойный силуэт с плащом, шарфом, руками, лапами,
/// листьями-ушами и светящимся ядром. Всё анимируется процедурно, без клипов.
/// </summary>
public class PlayerVisual : MonoBehaviour
{
    public Transform Root { get; private set; }

    PlayerController _controller;
    PlayerMotor _motor;

    Transform _bodyRoot;
    Transform _headRoot;
    Transform _armL;
    Transform _armR;
    Transform _legL;
    Transform _legR;
    Transform _scarfRoot;
    SpriteRenderer _shadow;
    SpriteRenderer _aura;
    SpriteRenderer _cloak;
    SpriteRenderer _cloakTrim;
    SpriteRenderer _body;
    SpriteRenderer _inner;
    SpriteRenderer _belly;
    SpriteRenderer _head;
    SpriteRenderer _face;
    SpriteRenderer _eyeL;
    SpriteRenderer _eyeR;
    SpriteRenderer _earL;
    SpriteRenderer _earR;
    SpriteRenderer _crownA;
    SpriteRenderer _crownB;
    SpriteRenderer _handL;
    SpriteRenderer _handR;
    SpriteRenderer _footL;
    SpriteRenderer _footR;
    SpriteRenderer _armBodyL;
    SpriteRenderer _armBodyR;
    SpriteRenderer _legBodyL;
    SpriteRenderer _legBodyR;
    SpriteRenderer _gem;
    SpriteRenderer _scarfA;
    SpriteRenderer _scarfB;
    SpriteRenderer _scarfC;
    TrailRenderer _trail;
    ForestSpiritPlayerAppearance _appearance;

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
        EnsureBuilt();
    }

    /// <summary>Собрать визуал. Нужно и в рантайме, и для статической сцены-превью.</summary>
    public void EnsureBuilt()
    {
        if (Root == null)
            Build();
    }

    void Start()
    {
        _controller = GetComponent<PlayerController>();
        _motor = GetComponent<PlayerMotor>();
        _wasGrounded = _motor != null && _motor.IsGrounded;
        if (_controller != null)
        {
            _appearance = gameObject.AddComponent<ForestSpiritPlayerAppearance>();
            if (_appearance.Initialize(_controller))
                _bodyRoot.gameObject.SetActive(false);
            else
            {
                Destroy(_appearance);
                _appearance = null;
                Debug.LogWarning("Forest Spirit art is missing; using the original player appearance.", this);
            }
        }
    }

    void Build()
    {
        Root = Vis.Node("Visual", transform, Vector3.zero).transform;

        _shadow = Vis.Sprite(Root, "Shadow", ArtLibrary.SoftCircle(128, 2.4f),
            Palette.WithAlpha(Palette.Ink, 0.55f), 12, new Vector3(0f, -0.62f, 0f), new Vector2(1.12f, 0.34f));

        _aura = Vis.Sprite(Root, "Aura", ArtLibrary.SoftCircle(128, 1.9f),
            Palette.WithAlpha(Palette.SpiritGlow, 0.07f), 13, Vector3.zero, new Vector2(1.9f, 1.9f));

        GameObject trailGo = Vis.Node("Trail", Root, new Vector3(0f, -0.1f, 0f));
        _trail = trailGo.AddComponent<TrailRenderer>();
        _trail.time = 0.26f;
        _trail.startWidth = 0.3f;
        _trail.endWidth = 0f;
        _trail.numCapVertices = 2;
        _trail.minVertexDistance = 0.05f;
        _trail.sortingOrder = 14;
        Shader trailShader = Shader.Find("Sprites/Default");
        if (trailShader != null)
            _trail.material = new Material(trailShader) { hideFlags = HideFlags.DontSave };
        _trail.emitting = Application.isPlaying;
        if (!Application.isPlaying)
        {
            _trail.Clear();
            _trail.enabled = false;
        }
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Palette.SpiritCyan, 0f), new GradientColorKey(Palette.SpiritDeep, 1f) },
            new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
        _trail.colorGradient = gradient;

        _bodyRoot = Vis.Node("Body", Root, Vector3.zero).transform;

        // плащ-мантия
        _cloak = Vis.Sprite(_bodyRoot, "Cloak", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.SpiritDeep, 0.42f), 16, new Vector3(0f, -0.1f, 0f), new Vector2(1.02f, 1.16f));
        _cloakTrim = Vis.Sprite(_bodyRoot, "CloakTrim", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.TerrainDark, 0.55f), 15, new Vector3(0f, -0.12f, 0f), new Vector2(1.1f, 1.2f));
        Vis.Sprite(_bodyRoot, "CloakL", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.SpiritDeep, 0.3f), 16, new Vector3(-0.34f, -0.12f, 0f), new Vector2(0.34f, 0.72f));
        Vis.Sprite(_bodyRoot, "CloakR", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.SpiritDeep, 0.3f), 16, new Vector3(0.34f, -0.12f, 0f), new Vector2(0.34f, 0.72f));
        Vis.Sprite(_bodyRoot, "Rim", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.1f), 17, new Vector3(0f, 0f, 0f), new Vector2(0.8f, 1.04f));

        // шарф
        _scarfRoot = Vis.Node("Scarf", _bodyRoot, new Vector3(-0.12f, 0.16f, 0f)).transform;
        _scarfA = Vis.Sprite(_scarfRoot, "ScarfA", ArtLibrary.Leaf(11),
            Palette.WithAlpha(Palette.SpiritCyan, 0.8f), 15, new Vector3(0f, -0.16f, 0f), new Vector2(0.16f, 0.5f));
        _scarfA.transform.localRotation = Quaternion.Euler(0f, 0f, 150f);
        _scarfB = Vis.Sprite(_scarfRoot, "ScarfB", ArtLibrary.Leaf(12),
            Palette.WithAlpha(Palette.SpiritDeep, 0.65f), 14, new Vector3(-0.08f, -0.22f, 0f), new Vector2(0.13f, 0.42f));
        _scarfB.transform.localRotation = Quaternion.Euler(0f, 0f, 162f);
        _scarfC = Vis.Sprite(_scarfRoot, "ScarfC", ArtLibrary.Leaf(13),
            Palette.WithAlpha(Palette.Spirit, 0.42f), 14, new Vector3(-0.15f, -0.28f, 0f), new Vector2(0.1f, 0.34f));
        _scarfC.transform.localRotation = Quaternion.Euler(0f, 0f, 175f);

        // ноги-лапы
        _legBodyL = Vis.Sprite(_bodyRoot, "LegL", ArtLibrary.RoundedRect(64, 10f, 18),
            Palette.WithAlpha(Palette.SpiritDeep, 0.9f), 18, new Vector3(-0.16f, -0.52f, 0f), new Vector2(0.14f, 0.34f));
        _legL = _legBodyL.transform;
        _legBodyR = Vis.Sprite(_bodyRoot, "LegR", ArtLibrary.RoundedRect(64, 10f, 18),
            Palette.WithAlpha(Palette.SpiritDeep, 0.9f), 18, new Vector3(0.16f, -0.52f, 0f), new Vector2(0.14f, 0.34f));
        _legR = _legBodyR.transform;
        _footL = Vis.Sprite(_legL, "FootL", ArtLibrary.SoftCircle(64, 1.6f),
            Palette.SpiritCyan, 18, new Vector3(0f, -0.16f, 0f), new Vector2(1.15f, 0.24f));
        _footR = Vis.Sprite(_legR, "FootR", ArtLibrary.SoftCircle(64, 1.6f),
            Palette.SpiritCyan, 18, new Vector3(0f, -0.16f, 0f), new Vector2(1.15f, 0.24f));

        // руки
        _armBodyL = Vis.Sprite(_bodyRoot, "ArmL", ArtLibrary.RoundedRect(64, 10f, 18),
            Palette.WithAlpha(Palette.Spirit, 0.92f), 19, new Vector3(-0.4f, 0.02f, 0f), new Vector2(0.1f, 0.4f));
        _armL = _armBodyL.transform;
        _armBodyR = Vis.Sprite(_bodyRoot, "ArmR", ArtLibrary.RoundedRect(64, 10f, 18),
            Palette.WithAlpha(Palette.Spirit, 0.92f), 19, new Vector3(0.4f, 0.02f, 0f), new Vector2(0.1f, 0.4f));
        _armR = _armBodyR.transform;
        _handL = Vis.Sprite(_armL, "HandL", ArtLibrary.SoftCircle(64, 1.5f),
            Palette.SpiritCyan, 19, new Vector3(0f, -0.22f, 0f), new Vector2(1.2f, 0.24f));
        _handR = Vis.Sprite(_armR, "HandR", ArtLibrary.SoftCircle(64, 1.5f),
            Palette.SpiritCyan, 19, new Vector3(0f, -0.22f, 0f), new Vector2(1.2f, 0.24f));

        // тело
        Vis.Sprite(_bodyRoot, "Outline", ArtLibrary.SoftCircle(128, 0.55f),
            Palette.WithAlpha(Palette.TerrainDark, 0.7f), 17, Vector3.zero, new Vector2(0.72f, 0.98f));
        _body = Vis.Sprite(_bodyRoot, "Body", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.Spirit, 18, Vector3.zero, new Vector2(0.72f, 0.9f));
        _inner = Vis.Sprite(_bodyRoot, "Inner", ArtLibrary.SoftCircle(128, 0.55f),
            Palette.WithAlpha(Palette.SpiritCyan, 0.88f), 19, new Vector3(0f, -0.04f, 0f), new Vector2(0.44f, 0.54f));
        _belly = Vis.Sprite(_bodyRoot, "Belly", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.SpiritDeep, 0.55f), 18, new Vector3(0f, -0.28f, 0f), new Vector2(0.44f, 0.32f));

        // голова
        _headRoot = Vis.Node("Head", _bodyRoot, new Vector3(0f, 0.4f, 0f)).transform;
        Vis.Sprite(_headRoot, "HeadOutline", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.WithAlpha(Palette.TerrainDark, 0.9f), 19, new Vector3(0f, -0.01f, 0f), new Vector2(0.66f, 0.59f));
        _head = Vis.Sprite(_headRoot, "Head", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.Spirit, 20, Vector3.zero, new Vector2(0.6f, 0.54f));
        _face = Vis.Sprite(_headRoot, "Face", ArtLibrary.RoundedRect(64, 16f, 20),
            Palette.Ink, 30000, new Vector3(0f, 0f, -0.2f), new Vector2(0.75f, 0.5f));

        _eyeL = Vis.Sprite(_headRoot, "EyeL", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.SpiritCyan, 30001, new Vector3(-0.13f, 0.02f, -0.3f), new Vector2(0.1f, 0.13f));
        _eyeR = Vis.Sprite(_headRoot, "EyeR", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.SpiritCyan, 30001, new Vector3(0.13f, 0.02f, -0.3f), new Vector2(0.1f, 0.13f));

        _earL = Vis.Sprite(_headRoot, "EarL", ArtLibrary.Leaf(2),
            Palette.WithAlpha(Palette.Spirit, 0.95f), 21, new Vector3(-0.2f, 0.2f, 0f), new Vector2(0.16f, 0.36f));
        _earL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);
        _earR = Vis.Sprite(_headRoot, "EarR", ArtLibrary.Leaf(3),
            Palette.WithAlpha(Palette.Spirit, 0.95f), 21, new Vector3(0.2f, 0.2f, 0f), new Vector2(0.15f, 0.34f));
        _earR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f);

        _crownA = Vis.Sprite(_headRoot, "CrownA", ArtLibrary.Leaf(4),
            Palette.MossBright, 22, new Vector3(-0.08f, 0.3f, 0f), new Vector2(0.1f, 0.24f));
        _crownA.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
        _crownB = Vis.Sprite(_headRoot, "CrownB", ArtLibrary.Leaf(5),
            Palette.Moss, 22, new Vector3(0.06f, 0.32f, 0f), new Vector2(0.08f, 0.2f));
        _crownB.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);

        _gem = Vis.Sprite(_bodyRoot, "Gem", ArtLibrary.Diamond(64),
            Palette.Gold, 22, new Vector3(0f, 0.04f, 0f), new Vector2(0.14f, 0.19f));

        _tintables = new[]
        {
            _shadow, _aura, _cloak, _cloakTrim, _scarfA, _scarfB, _scarfC,
            _legBodyL, _legBodyR, _armBodyL, _armBodyR, _body, _inner, _belly, _head, _face,
            _eyeL, _eyeR, _earL, _earR, _crownA, _crownB, _gem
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
        float run = Mathf.Clamp01(speed / 7f);
        float t = Time.time;

        // дыхание и наклон корпуса
        float bob = _motor.IsGrounded
            ? Mathf.Sin(t * 3.4f) * 0.035f * (1f - run)
            : 0f;

        _bodyRoot.localPosition = new Vector3(0f, bob, 0f);
        float tilt = Mathf.Clamp(-_motor.HorizontalVelocity * 1.1f, -13f, 13f);
        _bodyRoot.localRotation = Quaternion.Euler(0f, 0f, tilt);

        // голова чуть отстаёт от корпуса, уши и листья качаются
        if (_headRoot != null)
        {
            _headRoot.localRotation = Quaternion.Euler(0f, 0f, -tilt * 0.28f + Mathf.Sin(t * 2.6f) * 1.5f);
            _headRoot.localPosition = new Vector3(0f, 0.4f + Mathf.Sin(t * 3.4f) * 0.008f, 0f);
        }

        if (_earL != null)
            _earL.transform.localRotation = Quaternion.Euler(0f, 0f, 24f + Mathf.Sin(t * 4f) * 4f + speed * 1.4f);
        if (_earR != null)
            _earR.transform.localRotation = Quaternion.Euler(0f, 0f, -24f - Mathf.Sin(t * 4f + 1f) * 4f - speed * 1.4f);

        // сжатие/растяжение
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

        // руки и ноги
        float swing = Mathf.Sin(t * (8f + run * 5f)) * (8f + run * 18f) * (_motor.IsGrounded ? 1f : 0.25f);
        if (_armL != null)
            _armL.localRotation = Quaternion.Euler(0f, 0f, 10f + swing + (_controller.IsGliding ? 45f : 0f));
        if (_armR != null)
            _armR.localRotation = Quaternion.Euler(0f, 0f, -10f - swing - (_controller.IsGliding ? 45f : 0f));

        if (_legL != null)
            _legL.localRotation = Quaternion.Euler(0f, 0f, -swing * 0.7f);
        if (_legR != null)
            _legR.localRotation = Quaternion.Euler(0f, 0f, swing * 0.7f);

        // шарф тянется против движения
        if (_scarfRoot != null)
        {
            float trail = Mathf.Clamp(_motor.HorizontalVelocity * 0.022f, -0.18f, 0.18f);
            _scarfRoot.localPosition = new Vector3(-0.12f - trail, 0.16f + Mathf.Sin(t * 5f) * 0.02f, 0f);
            _scarfRoot.localRotation = Quaternion.Euler(0f, 0f, -tilt * 0.8f + Mathf.Sin(t * 3.8f) * 4f);
            if (_scarfA != null)
                _scarfA.transform.localRotation = Quaternion.Euler(0f, 0f, 150f + Mathf.Sin(t * 6f) * 7f);
            if (_scarfB != null)
                _scarfB.transform.localRotation = Quaternion.Euler(0f, 0f, 162f + Mathf.Sin(t * 5.4f + 1f) * 9f);
            if (_scarfC != null)
                _scarfC.transform.localRotation = Quaternion.Euler(0f, 0f, 175f + Mathf.Sin(t * 4.8f + 2f) * 10f);
        }

        // шлейф и аура
        bool fast = speed > 6f || !_motor.IsGrounded || _controller.StateId != PlayerStateId.Normal;
        _trail.emitting = fast && !_dead;
        _trail.time = _controller.StateId == PlayerStateId.Dash ? 0.38f : 0.24f;

        float aura = 0.15f + Mathf.Sin(t * 2.2f) * 0.035f;
        if (_controller.IsGliding)
            aura += 0.1f;
        _aura.color = Palette.WithAlpha(Palette.SpiritGlow, aura);

        // плащ раскрывается в парении
        float spread = _controller.IsGliding ? 1.65f : 1f;
        _cloak.transform.localScale = new Vector3(1.02f * spread, 1.16f + (spread - 1f) * 0.2f, 1f);
        _cloakTrim.transform.localScale = new Vector3(1.1f * spread, 1.2f + (spread - 1f) * 0.18f, 1f);

        // моргание
        _blinkTimer -= dt;
        if (_blinkTimer <= 0f)
        {
            _blinkTimer = 2.2f + Random.value * 2.5f;
            _blink = 1f;
        }

        _blink = Mathf.MoveTowards(_blink, 0f, dt * 10f);
        float eyeY = Mathf.Lerp(0.11f, 0.014f, _blink);
        _eyeL.transform.localScale = new Vector3(0.085f, eyeY, 1f);
        _eyeR.transform.localScale = new Vector3(0.085f, eyeY, 1f);

        // вспышка урона
        if (_appearance != null)
        {
            float strength = Mathf.Clamp01(_flashTimer / .18f);
            float alpha = _dead ? .15f : _invulnerableBlink ? .45f + Mathf.PingPong(t * 18f, .55f) : 1f;
            _appearance.SetFeedback(_flashColor, strength, alpha);
        }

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

                if (_invulnerableBlink && i >= 7)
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
