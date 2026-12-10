using UnityEngine;

/// <summary>Рогач: патрулирует, замечает игрока, делает разгон и оглушается о стену.</summary>
public class ChargerEnemy : EnemyBase
{
    enum Mode { Patrol, Telegraph, Charge, Stunned }

    Mode _mode = Mode.Patrol;
    int _direction = -1;
    float _timer;
    float _cooldown;
    float _chargeDirection;

    Transform _bodyRoot;
    Transform _headRoot;
    Transform _tail;
    SpriteRenderer _body;
    SpriteRenderer _plate;
    SpriteRenderer _snout;
    SpriteRenderer _eyeL;
    SpriteRenderer _eyeR;
    SpriteRenderer _glow;
    SpriteRenderer _hornL;
    SpriteRenderer _hornR;
    Transform[] _feet;

    protected override void BuildVisual()
    {
        MaxHealth = 5;
        ContactDamage = 2;
        EssenceDrop = 9;

        Vis.Sprite(transform, "Shadow", ArtLibrary.SoftCircle(128, 2.2f),
            Palette.WithAlpha(Palette.Ink, 0.52f), 12, new Vector3(0f, -0.48f, 0f), new Vector2(1.55f, 0.32f));

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Danger, 0.06f), 13, Vector3.zero, new Vector2(1.8f, 1.4f));

        Vis.Sprite(transform, "Rim", ArtLibrary.SoftCircle(128, 0.55f),
            Palette.WithAlpha(Palette.Gold, 0.14f), 14, Vector3.zero, new Vector2(2.0f, 1.25f));

        _bodyRoot = Vis.Node("BodyRoot", transform, Vector3.zero).transform;

        Vis.Sprite(_bodyRoot, "Outline", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.Ink, 0.9f), 15, new Vector3(-0.1f, 0.02f, 0f), new Vector2(1.6f, 1.02f));

        _body = Vis.Sprite(_bodyRoot, "Body", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Terrain, 16, Vector3.zero, new Vector2(1.42f, 0.88f));
        Vis.Sprite(_bodyRoot, "Rump", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.TerrainLight, 17, new Vector3(-0.52f, 0.02f, 0f), new Vector2(0.5f, 0.68f));

        // каменные пластины на спине
        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer plate = Vis.Sprite(_bodyRoot, "Plate", ArtLibrary.Diamond(64),
                i == 1 ? Palette.TerrainLight : Palette.Stone, 18,
                new Vector3(-0.42f + i * 0.4f, 0.28f, 0f), new Vector2(0.28f, 0.38f));
            plate.transform.localRotation = Quaternion.Euler(0f, 0f, -12f + i * 12f);
            if (i == 1)
                _plate = plate;
        }

        // моховая грива
        for (int i = 0; i < 4; i++)
        {
            Vis.Sprite(_bodyRoot, "Mane", ArtLibrary.SoftCircle(128, 1.8f),
                Palette.WithAlpha(i % 2 == 0 ? Palette.Moss : Palette.MossBright, 0.62f), 19,
                new Vector3(-0.3f + i * 0.2f, 0.34f + (i % 2) * 0.05f, 0f), new Vector2(0.28f, 0.16f));
        }

        // голова и морда
        _headRoot = Vis.Node("HeadRoot", _bodyRoot, new Vector3(0.62f, -0.02f, 0f)).transform;
        Vis.Sprite(_headRoot, "Head", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Stone, 19, Vector3.zero, new Vector2(0.55f, 0.46f));
        _snout = Vis.Sprite(_headRoot, "Snout", ArtLibrary.RoundedRect(64, 14f, 18),
            Palette.Ink, 20, new Vector3(0.22f, -0.08f, 0f), new Vector2(0.34f, 0.24f), true);
        Vis.Sprite(_headRoot, "Nostril", ArtLibrary.SoftCircle(64, 1.4f),
            Palette.Ink, 21, new Vector3(0.38f, -0.04f, 0f), new Vector2(0.05f, 0.04f));

        _eyeL = Vis.Sprite(_headRoot, "EyeL", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 21, new Vector3(0.02f, 0.1f, 0f), new Vector2(0.12f, 0.09f));
        _eyeR = Vis.Sprite(_headRoot, "EyeR", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 21, new Vector3(-0.14f, 0.13f, 0f), new Vector2(0.08f, 0.07f));

        // рога
        _hornL = Vis.Sprite(_headRoot, "HornL", ArtLibrary.Triangle(64),
            Palette.Gold, 22, new Vector3(0.04f, 0.34f, 0f), new Vector2(0.2f, 0.42f));
        _hornL.transform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        _hornR = Vis.Sprite(_headRoot, "HornR", ArtLibrary.Triangle(64),
            Palette.Gold, 22, new Vector3(-0.16f, 0.36f, 0f), new Vector2(0.16f, 0.34f));
        _hornR.transform.localRotation = Quaternion.Euler(0f, 0f, 24f);

        // четыре ноги
        _feet = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            float x = -0.5f + i * 0.33f;
            Transform leg = Vis.Node("Leg" + i, _bodyRoot, new Vector3(x, -0.34f, 0f)).transform;
            Vis.Sprite(leg, "Leg", ArtLibrary.RoundedRect(64, 10f, 16),
                Palette.TerrainDark, 15, new Vector3(0f, -0.1f, 0f), new Vector2(0.09f, 0.3f));
            Vis.Sprite(leg, "Hoof", ArtLibrary.RoundedRect(64, 8f, 14),
                Palette.Stone, 15, new Vector3(0f, -0.27f, 0f), new Vector2(0.12f, 0.08f));
            _feet[i] = leg;
        }

        _tail = Vis.Node("Tail", _bodyRoot, new Vector3(-0.78f, 0.12f, 0f)).transform;
        Vis.Sprite(_tail, "TailStem", ArtLibrary.RoundedRect(64, 8f, 14),
            Palette.TerrainDark, 15, new Vector3(0f, -0.12f, 0f), new Vector2(0.05f, 0.3f));
        Vis.Sprite(_tail, "TailTuft", ArtLibrary.SoftCircle(64, 1.8f),
            Palette.Moss, 16, new Vector3(0f, -0.3f, 0f), new Vector2(0.18f, 0.14f));

        RegisterRenderers(_body, _plate, _snout, _eyeL, _eyeR, _glow, _hornL, _hornR);
    }

    protected override void TickAI(float dt)
    {
        _cooldown = Mathf.Max(0f, _cooldown - dt);

        switch (_mode)
        {
            case Mode.Patrol:
                Patrol(dt);
                break;
            case Mode.Telegraph:
                _timer -= dt;
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                if (_timer <= 0f)
                {
                    _mode = Mode.Charge;
                    _timer = 1.1f;
                    _chargeDirection = _direction;
                    AudioDirector.Instance?.PlaySfx(Sfx.BossRoar, 0.35f, 0.1f);
                }
                break;
            case Mode.Charge:
                _timer -= dt;
                Body.linearVelocity = new Vector2(_chargeDirection * 15f, Body.linearVelocity.y);
                if (_timer <= 0f)
                    StopCharge(0.55f);
                break;
            case Mode.Stunned:
                _timer -= dt;
                Body.linearVelocity = new Vector2(Mathf.MoveTowards(Body.linearVelocity.x, 0f, 20f * dt), Body.linearVelocity.y);
                if (_timer <= 0f)
                {
                    _mode = Mode.Patrol;
                    _cooldown = 1.2f;
                }
                break;
        }
    }

    void Patrol(float dt)
    {
        if (PlayerInRange(9f, 2.6f) && SeePlayer(11f) && _cooldown <= 0f)
        {
            _direction = Player.transform.position.x > transform.position.x ? 1 : -1;
            FaceTowards(_direction);
            _mode = Mode.Telegraph;
            _timer = 0.6f;
            Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
            VfxManager.Instance?.Burst(transform.position + Vector3.up * 0.8f, Palette.Danger, 8, 2f, 0.2f, 0.4f);
            return;
        }

        bool wall = Physics2D.Raycast((Vector2)transform.position + Vector2.right * _direction * 0.85f,
            Vector2.right * _direction, 0.3f, PlayerLayers.GroundMask).collider != null;
        bool ground = Physics2D.Raycast((Vector2)transform.position + Vector2.right * _direction * 0.8f + Vector2.down * 0.3f,
            Vector2.down, 0.9f, PlayerLayers.GroundMask).collider != null;

        if (wall || !ground)
        {
            _direction *= -1;
            FaceTowards(_direction);
        }

        Body.linearVelocity = new Vector2(_direction * 1.3f, Body.linearVelocity.y);
    }

    protected override void OnCollisionEnter2D(Collision2D collision)
    {
        if (_mode != Mode.Charge)
            return;

        if (((1 << collision.gameObject.layer) & PlayerLayers.GroundMask) != 0)
        {
            _mode = Mode.Stunned;
            _timer = 1.1f;
            Body.linearVelocity = new Vector2(-_chargeDirection * 3f, Body.linearVelocity.y);
            VfxManager.Instance?.Burst(transform.position, Palette.Gold, 18, 4f, 0.24f, 0.6f);
            CameraRig.Instance?.Shake(0.35f, 0.2f);
            AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.8f);
        }
    }

    void StopCharge(float stunTime)
    {
        _mode = Mode.Stunned;
        _timer = stunTime;
        _cooldown = 1.2f;
    }

    protected override void Animate()
    {
        float t = Time.time;
        bool aggressive = _mode == Mode.Telegraph || _mode == Mode.Charge;

        if (_eyeL != null)
        {
            float intensity = aggressive ? 1f : 0.55f;
            _eyeL.color = Color.Lerp(Palette.DangerDark, Palette.Danger, intensity);
            _eyeR.color = _eyeL.color;
        }

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Danger, aggressive ? 0.34f : 0.1f);

        if (_feet != null)
        {
            float speed = _mode == Mode.Charge ? 26f : 8f;
            for (int i = 0; i < _feet.Length; i++)
            {
                if (_feet[i] == null)
                    continue;
                float angle = Mathf.Sin(t * speed + i * 1.4f) * (aggressive ? 32f : 12f);
                _feet[i].localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        if (_bodyRoot != null)
        {
            float lean = _mode == Mode.Telegraph ? Mathf.Sin(t * 30f) * 3f : 0f;
            if (_mode == Mode.Charge)
                lean = -_chargeDirection * 7f;
            _bodyRoot.localRotation = Quaternion.Euler(0f, 0f, lean);
            float stomp = _mode == Mode.Charge ? Mathf.Sin(t * 26f) * 0.025f : Mathf.Sin(t * 5f) * 0.012f;
            _bodyRoot.localPosition = new Vector3(0f, stomp, 0f);
        }

        if (_headRoot != null)
            _headRoot.localRotation = Quaternion.Euler(0f, 0f, aggressive ? Mathf.Sin(t * 24f) * 4f : 0f);

        if (_tail != null)
            _tail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3.2f) * 12f - 20f);

        if (_hornL != null)
            _hornL.transform.localRotation = Quaternion.Euler(0f, 0f, -28f + Mathf.Sin(t * 4f) * 4f);
        if (_hornR != null)
            _hornR.transform.localRotation = Quaternion.Euler(0f, 0f, 24f - Mathf.Sin(t * 4f + 1f) * 4f);
    }
}
