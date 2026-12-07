using UnityEngine;

/// <summary>Летающий враг: порхает вокруг дома, замечает духа и преследует его.</summary>
public class FlyerEnemy : EnemyBase
{
    Vector2 _home;
    float _phase;
    Transform _wingL;
    Transform _wingR;
    SpriteRenderer _body;
    SpriteRenderer _glow;

    protected override void BuildVisual()
    {
        MaxHealth = 2;
        ContactDamage = 1;
        EssenceDrop = 5;
        _home = transform.position;
        _phase = Random.value * 6f;

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Boss, 0.18f), 14, Vector3.zero, new Vector2(1.9f, 1.9f));

        _wingL = Vis.Sprite(transform, "WingL", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.Boss, 0.55f), 15, new Vector3(-0.38f, 0.05f, 0f), new Vector2(0.75f, 0.35f)).transform;
        _wingR = Vis.Sprite(transform, "WingR", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.WithAlpha(Palette.Boss, 0.55f), 15, new Vector3(0.38f, 0.05f, 0f), new Vector2(0.75f, 0.35f)).transform;

        _body = Vis.Sprite(transform, "Body", ArtLibrary.SoftCircle(128, 1.4f),
            Palette.BossDeep, 17, Vector3.zero, new Vector2(0.55f, 0.5f));
        Vis.Sprite(transform, "EyeL", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.Gold, 18, new Vector3(-0.12f, 0.06f, 0f), new Vector2(0.1f, 0.1f));
        Vis.Sprite(transform, "EyeR", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.Gold, 18, new Vector3(0.12f, 0.06f, 0f), new Vector2(0.1f, 0.1f));
        Vis.Sprite(transform, "Antenna", ArtLibrary.White,
            Palette.Boss, 18, new Vector3(0f, 0.3f, 0f), new Vector2(0.03f, 0.25f));

        RegisterRenderers(_body, _glow);
    }

    protected override void TickAI(float dt)
    {
        if (Body == null)
            return;

        Vector3 target;
        bool chasing = Player != null && Vector2.Distance(transform.position, Player.transform.position) < 12f;

        if (chasing)
        {
            target = Player.transform.position + Vector3.up * 0.6f;
        }
        else
        {
            float t = Time.time + _phase;
            target = (Vector3)_home + new Vector3(Mathf.Sin(t * 0.9f) * 2.2f, Mathf.Sin(t * 1.7f) * 1.1f, 0f);
        }

        Vector2 delta = target - transform.position;
        Vector2 desired = delta.sqrMagnitude > 0.04f
            ? delta.normalized * (chasing ? 3.8f : 2.2f)
            : Vector2.zero;

        Vector2 bob = new Vector2(0f, Mathf.Sin(Time.time * 5f + _phase) * 0.4f);
        Body.linearVelocity = Vector2.Lerp(Body.linearVelocity, desired + bob, 1f - Mathf.Exp(-4f * dt));

        if (Mathf.Abs(delta.x) > 0.05f)
            FaceTowards(delta.x);
    }

    protected override void Animate()
    {
        float flap = Mathf.Sin(Time.time * 16f + _phase);
        if (_wingL != null)
            _wingL.localScale = new Vector3(0.75f, 0.35f + flap * 0.16f, 1f);
        if (_wingR != null)
            _wingR.localScale = new Vector3(0.75f, 0.35f - flap * 0.16f, 1f);

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Boss, 0.14f + Mathf.Sin(Time.time * 4f) * 0.05f);
    }
}
