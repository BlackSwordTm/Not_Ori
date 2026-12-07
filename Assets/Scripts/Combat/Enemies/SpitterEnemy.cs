using UnityEngine;

/// <summary>Плевун: сидит на месте и стреляет снарядами, которые можно отбить Bash'ем.</summary>
public class SpitterEnemy : EnemyBase
{
    float _shootTimer = 1.6f;
    Transform _bulb;
    SpriteRenderer _bulbRenderer;
    SpriteRenderer _eye;
    SpriteRenderer _glow;

    protected override void BuildVisual()
    {
        MaxHealth = 3;
        ContactDamage = 1;
        EssenceDrop = 6;

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Danger, 0.12f), 13, new Vector3(0f, 0.4f, 0f), new Vector2(2.2f, 2.2f));

        Vis.Sprite(transform, "Stem", ArtLibrary.RoundedRect(64, 14f, 20),
            Palette.TerrainDark, 15, new Vector3(0f, -0.25f, 0f), new Vector2(0.22f, 1.15f), true);
        Vis.Sprite(transform, "LeafL", ArtLibrary.Diamond(64),
            Palette.Moss, 15, new Vector3(-0.3f, -0.5f, 0f), new Vector2(0.4f, 0.16f));
        Vis.Sprite(transform, "LeafR", ArtLibrary.Diamond(64),
            Palette.Moss, 15, new Vector3(0.3f, -0.65f, 0f), new Vector2(0.34f, 0.14f));

        _bulb = Vis.Node("Bulb", transform, new Vector3(0f, 0.55f, 0f)).transform;

        _bulbRenderer = Vis.Sprite(_bulb, "Bulb", ArtLibrary.SoftCircle(128, 1.5f),
            Palette.DangerDark, 17, Vector3.zero, new Vector2(0.75f, 0.72f));

        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f;
            SpriteRenderer petal = Vis.Sprite(_bulb, "Petal", ArtLibrary.Diamond(64),
                Palette.BossDeep, 16, Vector3.zero, new Vector2(0.22f, 0.5f));
            petal.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            petal.transform.localPosition = Quaternion.Euler(0f, 0f, angle) * Vector3.up * 0.28f;
        }

        _eye = Vis.Sprite(_bulb, "Eye", ArtLibrary.SoftCircle(64, 1.1f),
            Palette.Gold, 18, new Vector3(0f, 0.02f, 0f), new Vector2(0.2f, 0.2f));

        RegisterRenderers(_bulbRenderer, _eye, _glow);
    }

    protected override void TickAI(float dt)
    {
        if (Player == null)
            return;

        float distance = Vector2.Distance(transform.position, Player.transform.position);
        if (distance > 14f)
            return;

        _shootTimer -= dt;
        Vector2 toPlayer = ((Vector2)Player.transform.position - (Vector2)transform.position).normalized;
        float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg - 90f;
        _bulb.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(_bulb.localRotation.eulerAngles.z, angle, dt * 4f));

        if (_shootTimer > 0f)
            return;

        _shootTimer = 2.6f;

        if (!SeePlayer(15f))
            return;

        Vector2 spawn = (Vector2)_bulb.position + toPlayer * 0.45f;
        Projectile.Spawn(spawn, toPlayer, 7.5f, 1, false, Palette.Boss, 0.3f, 6f);

        VfxManager.Instance?.Burst(spawn, Palette.Boss, 8, 2.4f, 0.16f, 0.35f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.35f);
    }

    protected override void Animate()
    {
        if (_bulbRenderer == null)
            return;

        float pulse = 1f + Mathf.Sin(Time.time * 2.4f) * 0.05f;
        _bulbRenderer.transform.localScale = new Vector3(0.75f * pulse, 0.72f * pulse, 1f);

        if (_eye != null)
            _eye.color = Color.Lerp(Palette.Gold, Palette.Danger, 0.4f + Mathf.Sin(Time.time * 3f) * 0.2f);

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Boss, 0.1f + Mathf.Sin(Time.time * 2f) * 0.03f);
    }
}
