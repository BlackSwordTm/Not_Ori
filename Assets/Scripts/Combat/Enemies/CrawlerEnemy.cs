using UnityEngine;

/// <summary>Мшистый жук: патрулирует платформу, разворачивается у края и стены.</summary>
public class CrawlerEnemy : EnemyBase
{
    int _direction = 1;
    float _speed = 2.4f;
    float _homeX;
    const float PatrolRange = 4.5f;
    SpriteRenderer _shell;
    SpriteRenderer _eye;
    SpriteRenderer _glow;
    Transform[] _legs;

    protected override void BuildVisual()
    {
        MaxHealth = 2;
        ContactDamage = 1;
        EssenceDrop = 4;
        _homeX = transform.position.x;

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2f),
            Palette.WithAlpha(Palette.Danger, 0.16f), 14, Vector3.zero, new Vector2(1.8f, 1.2f));

        _shell = Vis.Sprite(transform, "Shell", ArtLibrary.SoftCircle(128, 1.5f),
            Palette.TerrainDark, 16, Vector3.zero, new Vector2(1.1f, 0.62f));
        Vis.Sprite(transform, "ShellTop", ArtLibrary.SoftCircle(128, 1.6f),
            Palette.TerrainLight, 17, new Vector3(0f, 0.05f, 0f), new Vector2(0.82f, 0.4f));
        Vis.Sprite(transform, "Moss", ArtLibrary.SoftCircle(128, 1.8f),
            Palette.WithAlpha(Palette.Moss, 0.5f), 17, new Vector3(-0.1f, 0.16f, 0f), new Vector2(0.5f, 0.22f));

        _eye = Vis.Sprite(transform, "Eye", ArtLibrary.SoftCircle(64, 1.2f),
            Palette.Danger, 19, new Vector3(0.38f, 0.12f, 0f), new Vector2(0.15f, 0.11f));

        _legs = new Transform[6];
        for (int i = 0; i < _legs.Length; i++)
        {
            float x = -0.38f + i * 0.15f;
            SpriteRenderer leg = Vis.Sprite(transform, "Leg", ArtLibrary.White,
                Palette.TerrainLight, 15, new Vector3(x, -0.28f, 0f), new Vector2(0.05f, 0.22f));
            _legs[i] = leg.transform;
        }

        RegisterRenderers(_shell, _eye, _glow);
    }

    protected override void TickAI(float dt)
    {
        if (Body == null)
            return;

        bool wallAhead = Physics2D.Raycast(
            (Vector2)transform.position + Vector2.right * _direction * 0.6f,
            Vector2.right * _direction, 0.35f, PlayerLayers.GroundMask).collider != null;

        bool groundAhead = Physics2D.Raycast(
            (Vector2)transform.position + Vector2.right * _direction * 0.55f + Vector2.down * 0.2f,
            Vector2.down, 0.7f, PlayerLayers.GroundMask).collider != null;

        if (wallAhead || !groundAhead ||
            (transform.position.x > _homeX + PatrolRange && _direction > 0) ||
            (transform.position.x < _homeX - PatrolRange && _direction < 0))
        {
            _direction *= -1;
            FaceTowards(_direction);
        }

        Body.linearVelocity = new Vector2(_direction * _speed, Body.linearVelocity.y);
    }

    protected override void Animate()
    {
        if (_legs == null)
            return;

        float t = Time.time * 10f;
        for (int i = 0; i < _legs.Length; i++)
        {
            if (_legs[i] == null)
                continue;
            float angle = Mathf.Sin(t + i * 0.9f) * 18f;
            _legs[i].localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        if (_shell != null)
        {
            float breathe = 1f + Mathf.Sin(Time.time * 4f) * 0.02f;
            _shell.transform.localScale = new Vector3(1.1f * breathe, 0.62f, 1f);
        }

        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.Danger, 0.12f + Mathf.Sin(Time.time * 3f) * 0.04f);
    }
}
