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
    SpriteRenderer _body;
    SpriteRenderer _horn;
    SpriteRenderer _eyeL;
    SpriteRenderer _eyeR;
    SpriteRenderer _glow;
    Transform[] _feet;

    protected override void BuildVisual()
    {
        MaxHealth = 5;
        ContactDamage = 2;
        EssenceDrop = 9;

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Danger, 0.12f), 14, Vector3.zero, new Vector2(2.4f, 1.8f));

        _body = Vis.Sprite(transform, "Body", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.Wood, 16, Vector3.zero, new Vector2(1.5f, 0.9f));
        Vis.Sprite(transform, "Plate", ArtLibrary.SoftCircle(128, 1.7f),
            Palette.TerrainDark, 17, new Vector3(0f, 0.08f, 0f), new Vector2(1.1f, 0.55f));
        Vis.Sprite(transform, "Moss", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Moss, 0.45f), 17, new Vector3(-0.2f, 0.25f, 0f), new Vector2(0.6f, 0.25f));

        _horn = Vis.Sprite(transform, "Horn", ArtLibrary.Triangle(64),
            Palette.Gold, 18, new Vector3(0.62f, 0.28f, 0f), new Vector2(0.45f, 0.45f));
        _horn.transform.localRotation = Quaternion.Euler(0f, 0f, -55f);

        _eyeL = Vis.Sprite(transform, "EyeL", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 19, new Vector3(0.42f, 0.16f, 0f), new Vector2(0.14f, 0.1f));
        _eyeR = Vis.Sprite(transform, "EyeR", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 19, new Vector3(0.22f, 0.2f, 0f), new Vector2(0.1f, 0.08f));

        _feet = new Transform[4];
        for (int i = 0; i < _feet.Length; i++)
        {
            float x = -0.45f + i * 0.3f;
            SpriteRenderer foot = Vis.Sprite(transform, "Foot", ArtLibrary.RoundedRect(64, 12f, 18),
                Palette.TerrainDark, 15, new Vector3(x, -0.42f, 0f), new Vector2(0.16f, 0.3f), true);
            _feet[i] = foot.transform;
        }

        RegisterRenderers(_body, _horn, _eyeL, _eyeR, _glow);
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
            _glow.color = Palette.WithAlpha(Palette.Danger, aggressive ? 0.35f : 0.1f);

        if (_feet != null)
        {
            float speed = _mode == Mode.Charge ? 24f : 8f;
            for (int i = 0; i < _feet.Length; i++)
            {
                if (_feet[i] == null)
                    continue;
                float angle = Mathf.Sin(t * speed + i * 1.4f) * (aggressive ? 30f : 12f);
                _feet[i].localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        if (_body != null)
        {
            float lean = _mode == Mode.Telegraph ? Mathf.Sin(t * 30f) * 2.5f : 0f;
            _body.transform.localRotation = Quaternion.Euler(0f, 0f, lean);
        }
    }
}
