using UnityEngine;

/// <summary>
/// Снаряд врага или игрока. Ключевая особенность: его можно оттолкнуть механикой Bash —
/// тогда он меняет владельца, ускоряется и начинает ранить врагов. Это ядро босс-файта.
/// </summary>
public class Projectile : MonoBehaviour
{
    public bool FromPlayer { get; private set; }

    Vector2 _direction;
    float _speed;
    int _damage;
    float _life;
    Rigidbody2D _body;
    SpriteRenderer _core;
    SpriteRenderer _glow;
    TrailRenderer _trail;
    BashTarget _bashTarget;
    Color _color;

    public static Projectile Spawn(Vector2 position, Vector2 direction, float speed, int damage,
        bool fromPlayer, Color color, float size = 0.34f, float lifetime = 5f)
    {
        GameObject go = new GameObject(fromPlayer ? "PlayerProjectile" : "EnemyProjectile");
        go.transform.position = position;
        go.layer = fromPlayer ? LayerMask.NameToLayer("Player") : LayerMask.NameToLayer("Enemy");

        Projectile projectile = go.AddComponent<Projectile>();
        projectile.Build(direction, speed, damage, fromPlayer, color, size, lifetime);
        return projectile;
    }

    void Build(Vector2 direction, float speed, int damage, bool fromPlayer, Color color, float size, float lifetime)
    {
        _direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        _speed = speed;
        _damage = damage;
        FromPlayer = fromPlayer;
        _color = color;
        _life = lifetime;

        transform.localScale = new Vector3(size, size, 1f);

        _glow = Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 1.9f),
            Palette.WithAlpha(color, 0.4f), 35, Vector3.zero, new Vector2(2.4f, 2.4f));
        _core = Vis.Sprite(transform, "Core", ArtLibrary.SoftCircle(128, 1.2f),
            Color.Lerp(color, Color.white, 0.55f), 36, Vector3.zero, Vector2.one);

        GameObject trailGo = Vis.Node("Trail", transform, Vector3.zero);
        _trail = trailGo.AddComponent<TrailRenderer>();
        _trail.time = 0.18f;
        _trail.startWidth = 0.45f;
        _trail.endWidth = 0f;
        _trail.minVertexDistance = 0.04f;
        _trail.sortingOrder = 34;
        _trail.material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) });
        _trail.colorGradient = gradient;

        _body = gameObject.AddComponent<Rigidbody2D>();
        _body.gravityScale = 0f;
        _body.freezeRotation = true;
        _body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _body.interpolation = RigidbodyInterpolation2D.Interpolate;
        _body.linearVelocity = _direction * _speed;

        CircleCollider2D collider = gameObject.AddComponent<CircleCollider2D>();
        collider.radius = 0.5f;
        collider.isTrigger = true;

        _bashTarget = gameObject.AddComponent<BashTarget>();
        _bashTarget.Bashed += OnBashed;
    }

    void OnDestroy()
    {
        if (_bashTarget != null)
            _bashTarget.Bashed -= OnBashed;
    }

    void FixedUpdate()
    {
        if (_body == null)
            return;

        _life -= Time.fixedDeltaTime;
        if (_life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // держим постоянную скорость: снаряд не должен тормозить о трение
        _body.linearVelocity = _direction * _speed;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
    }

    void OnBashed(Vector2 direction)
    {
        // BashTarget уже задал скорость; подхватываем её и меняем владельца
        if (_body != null)
        {
            _speed = Mathf.Max(12f, _body.linearVelocity.magnitude);
            if (_body.linearVelocity.sqrMagnitude > 0.01f)
                _direction = _body.linearVelocity.normalized;
        }

        FromPlayer = true;
        _damage = Mathf.Max(2, _damage);
        _life = Mathf.Max(_life, 3.5f);

        if (_trail != null)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Palette.SpiritCyan, 0f), new GradientColorKey(Palette.SpiritDeep, 1f) },
                new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
            _trail.colorGradient = gradient;
        }

        if (_core != null)
            _core.color = Palette.Spirit;
        if (_glow != null)
            _glow.color = Palette.WithAlpha(Palette.SpiritCyan, 0.55f);

        transform.localScale *= 1.25f;
        AudioDirector.Instance?.PlaySfx(Sfx.Bash, 0.7f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null)
            return;

        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player != null)
        {
            if (!FromPlayer)
            {
                Vector2 direction = ((Vector2)player.transform.position - (Vector2)transform.position).normalized;
                player.TakeDamage(new DamageInfo(_damage, direction, 8f, DamageSource.Enemy, gameObject));
                Explode();
            }
            return;
        }

        IDamageable damageable = other.GetComponentInParent<IDamageable>();
        if (damageable != null)
        {
            if (FromPlayer && damageable.IsAlive)
            {
                damageable.TakeDamage(new DamageInfo(_damage, _direction, 8f, DamageSource.Player, gameObject));
                Explode();
            }
            return;
        }

        // геометрия
        if (((1 << other.gameObject.layer) & PlayerLayers.GroundMask) != 0)
            Explode();
    }

    void Explode()
    {
        VfxManager.Instance?.Burst(transform.position, FromPlayer ? Palette.SpiritCyan : _color,
            12, 4.5f, 0.18f, 0.35f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.35f);
        Destroy(gameObject);
    }
}
