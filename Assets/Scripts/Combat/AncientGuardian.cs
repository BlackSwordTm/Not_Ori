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
    Transform _bodyRoot;
    Transform _antlerL;
    Transform _antlerR;
    Transform _clawL;
    Transform _clawR;
    SpriteRenderer _coreRenderer;
    SpriteRenderer _body;
    SpriteRenderer _bark;
    SpriteRenderer _glow;
    SpriteRenderer[] _eyes;
    SpriteRenderer[] _cracks;
    Transform _armL;
    Transform _armR;

    protected override void BuildVisual()
    {
        MaxHealth = 55;
        Health = MaxHealth;
        ContactDamage = 2;
        EssenceDrop = 60;

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2.2f),
            Palette.WithAlpha(Palette.Boss, 0.12f), 12, Vector3.zero, new Vector2(3.6f, 3.6f));
        Vis.Sprite(transform, "AuraRing", ArtLibrary.Ring(128, 6f),
            Palette.WithAlpha(Palette.Boss, 0.15f), 13, Vector3.zero, new Vector2(2.8f, 2.8f));
        Vis.Sprite(transform, "RootAura", ArtLibrary.RootCluster(77),
            Palette.WithAlpha(Palette.TerrainDark, 0.7f), 11, new Vector3(0f, -1.55f, 0f), new Vector2(5.6f, 2.6f));
        Vis.Sprite(transform, "MossMantle", ArtLibrary.SoftCircle(128, 1.7f),
            Palette.WithAlpha(Palette.Moss, 0.22f), 14, new Vector3(0f, 1.35f, 0f), new Vector2(4.2f, 1.6f));

        _bodyRoot = Vis.Node("GuardianBody", transform, Vector3.zero).transform;

        // мощный ствол
        Vis.Sprite(_bodyRoot, "TrunkBack", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.TerrainDark, 15, new Vector3(0f, -0.12f, 0f), new Vector2(3.1f, 3.55f));
        _body = Vis.Sprite(_bodyRoot, "Trunk", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.Stone, 16, Vector3.zero, new Vector2(2.8f, 3.2f));
        Vis.Sprite(_bodyRoot, "TrunkLight", ArtLibrary.SoftCircle(128, 0.45f),
            Palette.TerrainLight, 17, new Vector3(-0.12f, 0.22f, 0f), new Vector2(2.1f, 2.65f));

        // корьевые пласты
        for (int i = 0; i < 4; i++)
        {
            float x = -0.9f + i * 0.6f;
            SpriteRenderer bark = Vis.Sprite(_bodyRoot, "Bark", ArtLibrary.RoundedRect(64, 14f, 20),
                i % 2 == 0 ? Palette.Wood : Palette.TerrainDark, 18,
                new Vector3(x, -0.1f, 0f), new Vector2(0.24f, 2.7f), true);
            bark.transform.localRotation = Quaternion.Euler(0f, 0f, -5f + i * 3f);
            if (i == 1)
                _bark = bark;
        }

        // каменная грудь
        Vis.Sprite(_bodyRoot, "Chest", ArtLibrary.RoundedRect(64, 18f, 20),
            Palette.Stone, 18, new Vector3(0f, 0.55f, 0f), new Vector2(1.65f, 1.15f), true);
        Vis.Sprite(_bodyRoot, "ChestMoss", ArtLibrary.MossPatch(9),
            Palette.WithAlpha(Palette.Moss, 0.85f), 19, new Vector3(-0.52f, 1.0f, 0f), new Vector2(0.62f, 0.28f));

        // плечи
        for (int side = -1; side <= 1; side += 2)
        {
            Vis.Sprite(_bodyRoot, "Shoulder", ArtLibrary.SoftCircle(128, 0.45f),
                Palette.TerrainLight, 18, new Vector3(side * 1.08f, 1.0f, 0f), new Vector2(1.05f, 0.85f));
            Vis.Sprite(_bodyRoot, "ShoulderMoss", ArtLibrary.SoftCircle(128, 1.8f),
                Palette.WithAlpha(Palette.MossBright, 0.5f), 19, new Vector3(side * 1.12f, 1.18f, 0f), new Vector2(0.62f, 0.3f));
        }

        // голова-маска
        Vis.Sprite(_bodyRoot, "Mask", ArtLibrary.SoftCircle(128, 0.5f),
            Palette.WithAlpha(Palette.Ink, 0.95f), 20, new Vector3(0f, 1.52f, 0f), new Vector2(1.35f, 0.82f));
        Vis.Sprite(_bodyRoot, "Brow", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.TerrainDark, 21, new Vector3(0f, 1.84f, 0f), new Vector2(1.15f, 0.16f), true);
        Vis.Sprite(_bodyRoot, "CrownMoss", ArtLibrary.MossPatch(14),
            Palette.MossBright, 21, new Vector3(0f, 1.98f, 0f), new Vector2(0.9f, 0.3f));

        _eyes = new SpriteRenderer[3];
        float[] xs = { -0.48f, 0f, 0.48f };
        for (int i = 0; i < 3; i++)
        {
            _eyes[i] = Vis.Sprite(_bodyRoot, "Eye" + i, ArtLibrary.SoftCircle(64, 1.1f),
                Palette.Gold, 22, new Vector3(xs[i], 1.53f + (i == 1 ? 0.1f : 0f), 0f),
                new Vector2(i == 1 ? 0.22f : 0.16f, i == 1 ? 0.16f : 0.11f));
        }

        // рога-ветви
        _antlerL = Vis.Node("AntlerL", _bodyRoot, new Vector3(-0.62f, 1.9f, 0f)).transform;
        _antlerR = Vis.Node("AntlerR", _bodyRoot, new Vector3(0.62f, 1.9f, 0f)).transform;
        BuildAntler(_antlerL, -1f);
        BuildAntler(_antlerR, 1f);

        // руки-корни
        _armL = BuildArm("ArmL", -1.28f, -1f);
        _armR = BuildArm("ArmR", 1.28f, 1f);

        // ноги-корни
        for (int side = -1; side <= 1; side += 2)
        {
            Vis.Sprite(_bodyRoot, "Leg", ArtLibrary.RoundedRect(64, 14f, 18),
                Palette.Wood, 15, new Vector3(side * 0.72f, -1.55f, 0f), new Vector2(0.68f, 2.25f), true);
            Vis.Sprite(_bodyRoot, "LegRoot", ArtLibrary.RootCluster(side < 0 ? 4 : 5),
                Palette.TerrainDark, 14, new Vector3(side * 0.85f, -2.35f, 0f), new Vector2(1.4f, 0.8f));
        }

        // ядро
        _core = Vis.Node("Core", _bodyRoot, new Vector3(0f, 0.55f, 0f)).transform;
        Vis.Sprite(_core, "CoreGlow", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.Boss, 0.3f), 19, Vector3.zero, new Vector2(2.0f, 2.0f));
        _coreRenderer = Vis.Sprite(_core, "Core", ArtLibrary.SoftCircle(128, 1.2f),
            Palette.Boss, 20, Vector3.zero, new Vector2(0.85f, 0.85f));
        Vis.Sprite(_core, "CoreLight", ArtLibrary.SoftCircle(128, 2.6f),
            Color.Lerp(Palette.Boss, Color.white, 0.65f), 21, Vector3.zero, new Vector2(0.4f, 0.4f));
        Vis.Sprite(_core, "CoreRing", ArtLibrary.Ring(128, 4f),
            Palette.WithAlpha(Palette.Gold, 0.55f), 20, Vector3.zero, new Vector2(1.1f, 1.1f));

        // трещины
        _cracks = new SpriteRenderer[3];
        for (int i = 0; i < _cracks.Length; i++)
        {
            _cracks[i] = Vis.Sprite(_bodyRoot, "Crack", ArtLibrary.Diamond(64),
                Palette.WithAlpha(Palette.Boss, 0f), 19,
                new Vector3(-0.6f + i * 0.6f, 0.2f + (i % 2) * 0.9f, 0f),
                new Vector2(0.12f, 0.75f));
            _cracks[i].transform.localRotation = Quaternion.Euler(0f, 0f, -22f + i * 20f);
        }

        RegisterRenderers(_body, _glow, _bark);
    }

    void BuildAntler(Transform root, float side)
    {
        SpriteRenderer main = Vis.Sprite(root, "Main", ArtLibrary.RoundedRect(64, 10f, 16),
            Palette.Gold, 19, new Vector3(0f, 0.65f, 0f), new Vector2(0.22f, 1.5f), true);
        main.transform.localRotation = Quaternion.Euler(0f, 0f, side * 22f);

        SpriteRenderer branch = Vis.Sprite(root, "Branch", ArtLibrary.RoundedRect(64, 8f, 14),
            Palette.Gold, 19, new Vector3(side * 0.45f, 1.0f, 0f), new Vector2(0.15f, 1.0f), true);
        branch.transform.localRotation = Quaternion.Euler(0f, 0f, side * 58f);

        SpriteRenderer tip = Vis.Sprite(root, "Tip", ArtLibrary.Leaf(51 + (int)side),
            Palette.MossBright, 20, new Vector3(side * 0.12f, 1.35f, 0f), new Vector2(0.22f, 0.42f));
        tip.transform.localRotation = Quaternion.Euler(0f, 0f, side * -18f);
    }

    Transform BuildArm(string name, float x, float side)
    {
        Transform root = Vis.Node(name, _bodyRoot, new Vector3(x, 0.85f, 0f)).transform;
        SpriteRenderer upper = Vis.Sprite(root, "Upper", ArtLibrary.RoundedRect(64, 12f, 18),
            Palette.Wood, 17, new Vector3(0f, -0.5f, 0f), new Vector2(0.5f, 1.45f), true);
        upper.transform.localRotation = Quaternion.Euler(0f, 0f, side * 8f);

        SpriteRenderer lower = Vis.Sprite(root, "Lower", ArtLibrary.RoundedRect(64, 10f, 16),
            Palette.TerrainDark, 17, new Vector3(side * 0.18f, -1.35f, 0f), new Vector2(0.4f, 1.15f), true);
        lower.transform.localRotation = Quaternion.Euler(0f, 0f, side * -6f);

        Transform clawRoot = Vis.Node("Claw", root, new Vector3(side * 0.28f, -1.9f, 0f)).transform;
        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer claw = Vis.Sprite(clawRoot, "Claw", ArtLibrary.Triangle(64),
                Palette.Gold, 18, new Vector3((i - 1) * 0.14f, -0.08f, 0f), new Vector2(0.12f, 0.34f));
            claw.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 16f + side * 8f);
        }

        if (side < 0)
            _clawL = clawRoot;
        else
            _clawR = clawRoot;
        return root;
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

        if (_bodyRoot != null)
        {
            _bodyRoot.localPosition = new Vector3(0f, Mathf.Sin(t * 1.4f) * 0.02f, 0f);
            _bodyRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 1.2f);
        }

        if (_body != null)
        {
            float breathe = 1f + Mathf.Sin(t * 1.8f) * 0.015f;
            _body.transform.localScale = new Vector3(2.8f * breathe, 3.2f * breathe, 1f);
        }

        // руки поднимаются перед топотом и опускаются при оглушении
        float raise = _mode == Mode.Slam && _timer > 0.55f ? 58f : 0f;
        if (_mode == Mode.Stunned)
            raise = -18f;
        if (_armL != null)
            _armL.localRotation = Quaternion.Euler(0f, 0f, 12f + raise + Mathf.Sin(t * 2f) * 4f);
        if (_armR != null)
            _armR.localRotation = Quaternion.Euler(0f, 0f, -12f - raise - Mathf.Sin(t * 2f + 1f) * 4f);

        if (_clawL != null)
            _clawL.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3f) * 6f);
        if (_clawR != null)
            _clawR.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(t * 3f + 1f) * 6f);

        if (_antlerL != null)
            _antlerL.localRotation = Quaternion.Euler(0f, 0f, -4f + Mathf.Sin(t * 1.7f) * 3f);
        if (_antlerR != null)
            _antlerR.localRotation = Quaternion.Euler(0f, 0f, 4f - Mathf.Sin(t * 1.7f + 1f) * 3f);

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

        if (_cracks != null)
        {
            float crack = _phase >= 3 ? 0.75f : _phase >= 2 ? 0.42f : 0.08f;
            for (int i = 0; i < _cracks.Length; i++)
            {
                if (_cracks[i] == null)
                    continue;
                Color color = Palette.Boss;
                color.a = crack * (0.65f + Mathf.Sin(t * 2.3f + i) * 0.35f);
                _cracks[i].color = color;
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
