using UnityEngine;

/// <summary>
/// Босс биома — Древний Страж. Три фазы: топот с ударными волнами, залпы снарядов,
/// разгон и призыв мотыльков. После топота/разгона открывается окно для урона.
/// Снаряды можно отбить Bash'ем — это главный способ быстро снять здоровье.
/// </summary>
public class AncientGuardian : EnemyBase
{
    enum Mode { Intro, Idle, Slam, Volley, Charge, Summon, Stunned }

    public override bool IsBoss => true;

    Rect _arena = new Rect(112f, 0f, 34f, 24f);
    Mode _mode = Mode.Intro;
    float _timer = 1.4f;
    int _phase = 1;
    int _attacks;
    Vector2 _chargeDirection;

    Transform _core;
    SpriteRenderer _coreRenderer;
    SpriteRenderer _body;
    SpriteRenderer _glow;
    SpriteRenderer[] _eyes;
    Transform _armL;
    Transform _armR;

    protected override void BuildVisual()
    {
        MaxHealth = 55;
        Health = MaxHealth;
        ContactDamage = 2;
        EssenceDrop = 60;

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2.2f),
            Palette.WithAlpha(Palette.Boss, 0.09f), 12, Vector3.zero, new Vector2(4.4f, 4.2f));

        Vis.Sprite(transform, "AuraRing", ArtLibrary.Ring(128, 6f),
            Palette.WithAlpha(Palette.Boss, 0.16f), 13, Vector3.zero, new Vector2(3.5f, 3.5f));

        _body = Vis.Sprite(transform, "Body", ArtLibrary.SoftCircle(128, 1.5f),
            Color.Lerp(Palette.Stone, Palette.TerrainLight, 0.35f), 16, Vector3.zero, new Vector2(2.7f, 2.9f));
        Vis.Sprite(transform, "BodyDark", ArtLibrary.SoftCircle(128, 1.7f),
            Palette.TerrainDark, 17, new Vector3(0f, -0.18f, 0f), new Vector2(1.95f, 2.15f));

        // корни-ноги
        Vis.Sprite(transform, "LegL", ArtLibrary.RoundedRect(64, 14f, 18),
            Palette.Wood, 15, new Vector3(-0.8f, -1.3f, 0f), new Vector2(0.45f, 1.3f), true);
        Vis.Sprite(transform, "LegR", ArtLibrary.RoundedRect(64, 14f, 18),
            Palette.Wood, 15, new Vector3(0.8f, -1.3f, 0f), new Vector2(0.45f, 1.3f), true);

        // тёмная «маска» лица
        Vis.Sprite(transform, "Face", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Ink, 0.9f), 20, new Vector3(0f, 0.58f, 0f), new Vector2(1.25f, 0.58f));

        // каменные пластины
        for (int i = 0; i < 5; i++)
        {
            float a = Mathf.Lerp(-70f, 70f, i / 4f);
            SpriteRenderer plate = Vis.Sprite(transform, "Plate", ArtLibrary.Diamond(64),
                Palette.TerrainLight, 18, Vector3.zero, new Vector2(0.5f, 0.8f));
            plate.transform.localPosition = Quaternion.Euler(0f, 0f, a) * Vector3.up * 0.85f;
            plate.transform.localRotation = Quaternion.Euler(0f, 0f, a);
        }

        // руки-корни
        _armL = Vis.Sprite(transform, "ArmL", ArtLibrary.RoundedRect(64, 16f, 20),
            Palette.Wood, 15, new Vector3(-1.35f, 0.1f, 0f), new Vector2(0.35f, 1.4f), true).transform;
        _armL.localRotation = Quaternion.Euler(0f, 0f, 18f);
        _armR = Vis.Sprite(transform, "ArmR", ArtLibrary.RoundedRect(64, 16f, 20),
            Palette.Wood, 15, new Vector3(1.35f, 0.1f, 0f), new Vector2(0.35f, 1.4f), true).transform;
        _armR.localRotation = Quaternion.Euler(0f, 0f, -18f);

        // рога
        SpriteRenderer hornL = Vis.Sprite(transform, "HornL", ArtLibrary.Triangle(64),
            Palette.Gold, 19, new Vector3(-0.75f, 1.25f, 0f), new Vector2(0.5f, 0.7f));
        hornL.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        SpriteRenderer hornR = Vis.Sprite(transform, "HornR", ArtLibrary.Triangle(64),
            Palette.Gold, 19, new Vector3(0.75f, 1.25f, 0f), new Vector2(0.5f, 0.7f));
        hornR.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);

        // ядро
        _core = Vis.Node("Core", transform, new Vector3(0f, 0.1f, 0f)).transform;
        Vis.Sprite(_core, "CoreGlow", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.Boss, 0.3f), 19, Vector3.zero, new Vector2(2.2f, 2.2f));
        _coreRenderer = Vis.Sprite(_core, "Core", ArtLibrary.SoftCircle(128, 1.2f),
            Palette.Boss, 20, Vector3.zero, new Vector2(0.85f, 0.85f));
        Vis.Sprite(_core, "CoreLight", ArtLibrary.SoftCircle(128, 2.6f),
            Color.Lerp(Palette.Boss, Color.white, 0.6f), 21, Vector3.zero, new Vector2(0.4f, 0.4f));

        // глаза
        _eyes = new SpriteRenderer[3];
        float[] xs = { -0.5f, 0f, 0.5f };
        for (int i = 0; i < 3; i++)
        {
            _eyes[i] = Vis.Sprite(transform, "Eye" + i, ArtLibrary.SoftCircle(64, 1.1f),
                Palette.Gold, 21, new Vector3(xs[i], 0.62f, 0f), new Vector2(0.18f, 0.13f));
        }

        RegisterRenderers(_body, _glow);
    }

    public void SetArena(Rect arena)
    {
        _arena = arena;
    }

    protected override void TickAI(float dt)
    {
        if (Player == null)
            return;

        // не выходим за арену
        if (transform.position.x < _arena.xMin + 1.5f)
            transform.position = new Vector3(_arena.xMin + 1.5f, transform.position.y, transform.position.z);
        else if (transform.position.x > _arena.xMax - 1.5f)
            transform.position = new Vector3(_arena.xMax - 1.5f, transform.position.y, transform.position.z);

        switch (_mode)
        {
            case Mode.Intro:
                _timer -= dt;
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                if (_timer <= 0f)
                    SetMode(Mode.Idle, 0.8f);
                break;

            case Mode.Idle:
                _timer -= dt;
                FaceTowards(Player.transform.position.x - transform.position.x);
                Body.linearVelocity = new Vector2(Mathf.MoveTowards(Body.linearVelocity.x, 0f, 20f * dt), Body.linearVelocity.y);
                if (_timer <= 0f)
                    ChooseAttack();
                break;

            case Mode.Slam:
                _timer -= dt;
                if (_timer > 0.55f)
                    Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                if (_timer <= 0f)
                    DoShockwave();
                break;

            case Mode.Volley:
                _timer -= dt;
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                if (_timer <= 0f)
                    SetMode(Mode.Idle, 0.7f);
                break;

            case Mode.Charge:
                _timer -= dt;
                Body.linearVelocity = new Vector2(_chargeDirection.x * 14f, Body.linearVelocity.y);
                if (_timer <= 0f)
                    SetMode(Mode.Stunned, 0.9f);
                break;

            case Mode.Summon:
                _timer -= dt;
                Body.linearVelocity = new Vector2(0f, Body.linearVelocity.y);
                if (_timer <= 0f)
                    SetMode(Mode.Idle, 0.9f);
                break;

            case Mode.Stunned:
                _timer -= dt;
                Body.linearVelocity = new Vector2(Mathf.MoveTowards(Body.linearVelocity.x, 0f, 16f * dt), Body.linearVelocity.y);
                if (_timer <= 0f)
                    SetMode(Mode.Idle, 0.45f);
                break;
        }
    }

    void ChooseAttack()
    {
        if (_attacks++ % 4 == 3 && _phase >= 2)
        {
            DoSummon();
            return;
        }

        float distance = Mathf.Abs(Player.transform.position.x - transform.position.x);
        float roll = Random.value;

        if (distance > 7f && roll < 0.45f)
        {
            DoVolley();
            return;
        }

        if (distance > 5f && _phase >= 2 && roll < 0.7f)
        {
            DoCharge();
            return;
        }

        DoSlam();
    }

    void DoSlam()
    {
        SetMode(Mode.Slam, 0.85f);
        float dir = Mathf.Sign(Player.transform.position.x - transform.position.x);
        Body.linearVelocity = new Vector2(dir * 3.5f, 13f);
        AudioDirector.Instance?.PlaySfx(Sfx.BossSlam, 0.8f);
    }

    void DoShockwave()
    {
        Body.linearVelocity = new Vector2(0f, 0f);
        Vector2 origin = (Vector2)transform.position + Vector2.down * 1.2f;

        Projectile.Spawn(origin + Vector2.left * 1.5f, Vector2.left, 9f, 2, false, Palette.Boss, 0.5f, 4f);
        Projectile.Spawn(origin + Vector2.right * 1.5f, Vector2.right, 9f, 2, false, Palette.Boss, 0.5f, 4f);

        VfxManager.Instance?.Shockwave(origin, Palette.Boss, 4.5f);
        CameraRig.Instance?.Shake(0.7f, 0.4f);
        AudioDirector.Instance?.PlaySfx(Sfx.BossSlam, 1f);

        SetMode(Mode.Stunned, 1.5f);
    }

    void DoVolley()
    {
        SetMode(Mode.Volley, 0.85f);
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.4f;
        Vector2 baseDirection = ((Vector2)Player.transform.position + Vector2.up * 0.4f - origin).normalized;

        int count = _phase >= 2 ? 4 : 3;
        for (int i = 0; i < count; i++)
        {
            float spread = (i - (count - 1) * 0.5f) * 14f;
            Vector2 direction = Quaternion.Euler(0f, 0f, spread) * baseDirection;
            Projectile.Spawn(origin, direction, 9f, 2, false, Palette.Boss, 0.45f, 5f);
        }

        VfxManager.Instance?.Burst(origin, Palette.Boss, 14, 3f, 0.22f, 0.5f);
        AudioDirector.Instance?.PlaySfx(Sfx.BossRoar, 0.6f, 0.1f);
    }

    void DoCharge()
    {
        SetMode(Mode.Charge, 0.85f);
        _chargeDirection = new Vector2(Mathf.Sign(Player.transform.position.x - transform.position.x), 0f);
        AudioDirector.Instance?.PlaySfx(Sfx.BossRoar, 0.7f, 0.05f);
        CameraRig.Instance?.Shake(0.25f, 0.2f);
    }

    void DoSummon()
    {
        SetMode(Mode.Summon, 0.8f);
        VfxManager.Instance?.Burst(transform.position, Palette.Boss, 26, 4f, 0.26f, 0.8f);

        for (int i = 0; i < 2; i++)
        {
            Vector2 position = (Vector2)transform.position + new Vector2(i == 0 ? -4f : 4f, 2.5f);
            EnemyBase summoned = EnemyFactory.Spawn(EnemyKind.Flyer, position);
            summoned.transform.localScale *= 0.85f;
        }

        AudioDirector.Instance?.PlaySfx(Sfx.Shrine, 0.5f, 0.1f);
    }

    void SetMode(Mode mode, float timer)
    {
        _mode = mode;
        _timer = timer;
    }

    public override void TakeDamage(DamageInfo info)
    {
        float before = Health / (float)MaxHealth;
        base.TakeDamage(info);
        float after = Health / (float)MaxHealth;

        if (before > 0.66f && after <= 0.66f && _phase == 1)
        {
            _phase = 2;
            EnterPhase();
        }
        else if (before > 0.33f && after <= 0.33f && _phase == 2)
        {
            _phase = 3;
            EnterPhase();
        }
    }

    void EnterPhase()
    {
        VfxManager.Instance?.Burst(transform.position, Palette.Boss, 50, 7f, 0.32f, 1.1f);
        VfxManager.Instance?.Ring(transform.position, Palette.Boss, 6f, 0.8f);
        CameraRig.Instance?.Shake(0.6f, 0.4f);
        AudioDirector.Instance?.PlaySfx(Sfx.BossRoar, 1f, 0f);
        SetMode(Mode.Stunned, 0.7f);
    }

    protected override void Animate()
    {
        float t = Time.time;
        if (_core != null)
        {
            float pulse = 1f + Mathf.Sin(t * (_phase >= 2 ? 5f : 3f)) * 0.08f;
            _core.localScale = new Vector3(pulse, pulse, 1f);
        }

        if (_coreRenderer != null)
            _coreRenderer.color = Color.Lerp(Palette.Boss, Palette.Gold, Mathf.PingPong(t * 0.6f, 1f) * 0.35f);

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Boss, (_mode == Mode.Stunned ? 0.1f : 0.22f) + Mathf.Sin(t * 2f) * 0.04f);

        if (_armL != null)
            _armL.localRotation = Quaternion.Euler(0f, 0f, 18f + Mathf.Sin(t * 2f) * 4f);
        if (_armR != null)
            _armR.localRotation = Quaternion.Euler(0f, 0f, -18f - Mathf.Sin(t * 2f + 1f) * 4f);

        if (_body != null)
        {
            float breathe = 1f + Mathf.Sin(t * 1.8f) * 0.015f;
            _body.transform.localScale = new Vector3(2.7f * breathe, 2.9f * breathe, 1f);
        }

        if (_eyes != null)
        {
            for (int i = 0; i < _eyes.Length; i++)
            {
                if (_eyes[i] == null)
                    continue;
                float intensity = _mode == Mode.Stunned ? 0.4f : 1f;
                _eyes[i].color = Color.Lerp(Palette.DangerDark, Palette.Gold, intensity * (0.7f + Mathf.Sin(t * 4f + i) * 0.3f));
            }
        }
    }

    protected override void Die()
    {
        GameManager.Instance?.OnBossDefeated(this);

        VfxManager.Instance?.Burst(transform.position, Palette.Boss, 80, 10f, 0.4f, 1.6f);
        VfxManager.Instance?.Burst(transform.position, Palette.Gold, 40, 6f, 0.3f, 1.2f);
        VfxManager.Instance?.Ring(transform.position, Palette.Boss, 12f, 1.2f);
        CameraRig.Instance?.Shake(1f, 0.9f);
        AudioDirector.Instance?.PlaySfx(Sfx.Victory, 1f);

        base.Die();
    }
}
