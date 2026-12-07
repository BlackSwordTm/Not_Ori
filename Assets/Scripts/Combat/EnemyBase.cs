using System;
using UnityEngine;

public enum EnemyKind
{
    Crawler,
    Spitter,
    Charger,
    Flyer,
    Boss
}

/// <summary>
/// База для всех врагов: здоровье, вспышка урона, контактный урон, стан от Bash,
/// смерть с выпадением сущности. Конкретное поведение — в TickAI наследников.
/// </summary>
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    public virtual bool IsBoss => false;

    public int MaxHealth { get; protected set; } = 3;
    public int Health { get; protected set; }
    public bool IsAlive => Health > 0 && !_dying;
    public Transform Transform => transform;

    public event Action<EnemyBase> Died;

    protected Rigidbody2D Body;
    protected SpriteRenderer[] Renderers = Array.Empty<SpriteRenderer>();
    protected Color[] BaseColors = Array.Empty<Color>();
    protected PlayerController Player;
    protected PlayerHealth PlayerHealth;
    protected float StunTimer;
    protected float FlashTimer;

    protected int ContactDamage = 1;
    protected float ContactCooldown;
    protected int EssenceDrop = 4;

    bool _dying;
    Vector2 _spawnPosition;

    protected virtual void Awake()
    {
        Body = GetComponent<Rigidbody2D>();
        _spawnPosition = transform.position;

        BashTarget bash = GetComponent<BashTarget>();
        if (bash != null)
            bash.Bashed += OnBashed;
    }

    protected virtual void Start()
    {
        Player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        PlayerHealth = Player != null ? Player.GetComponent<PlayerHealth>() : null;
        BuildVisual();
        Health = MaxHealth;
    }

    /// <summary>Создать визуал и зарегистрировать окрашиваемые спрайты.</summary>
    protected virtual void BuildVisual() { }

    protected void RegisterRenderers(params SpriteRenderer[] renderers)
    {
        Renderers = renderers;
        BaseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                BaseColors[i] = renderers[i].color;
        }
    }

    protected virtual void FixedUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            return;

        float dt = Time.fixedDeltaTime;

        if (StunTimer > 0f)
        {
            StunTimer -= dt;
            return;
        }

        if (Player == null && GameManager.Instance != null)
            Player = GameManager.Instance.Player;

        TickAI(dt);
    }

    protected abstract void TickAI(float dt);

    protected virtual void Update()
    {
        if (FlashTimer > 0f)
        {
            FlashTimer -= Time.deltaTime;
            float k = Mathf.Clamp01(FlashTimer / 0.14f);
            for (int i = 0; i < Renderers.Length; i++)
            {
                if (Renderers[i] != null)
                    Renderers[i].color = Color.Lerp(BaseColors[i], Color.white, k);
            }
        }

        if (ContactCooldown > 0f)
            ContactCooldown -= Time.deltaTime;

        Animate();
    }

    protected virtual void Animate() { }

    public virtual void TakeDamage(DamageInfo info)
    {
        if (!IsAlive)
            return;

        Health -= Mathf.Max(1, info.amount);
        FlashTimer = 0.14f;

        if (Body != null && info.knockback > 0f)
        {
            Vector2 direction = info.direction.sqrMagnitude > 0.01f ? info.direction.normalized : Vector2.up;
            if (Body.bodyType == RigidbodyType2D.Dynamic)
                Body.linearVelocity = direction * info.knockback + Vector2.up * 1.5f;
        }

        if (IsBoss)
            GameManager.Instance?.OnBossDamaged(this);

        if (Health <= 0)
            Die();
    }

    protected virtual void Die()
    {
        if (_dying)
            return;
        _dying = true;

        Died?.Invoke(this);
        GameManager.Instance?.OnEnemyKilled(this);

        int drops = Mathf.Clamp(Mathf.CeilToInt(EssenceDrop / 4f), 1, 6);
        for (int i = 0; i < drops; i++)
        {
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 0.5f;
            PickupOrb.Spawn((Vector2)transform.position + offset + Vector2.up * 0.3f,
                OrbKind.Essence, Mathf.Max(1, EssenceDrop / drops), "", null, false);
        }

        VfxManager.Instance?.Burst(transform.position, Palette.Danger, 24, 5.5f, 0.28f, 0.75f);
        VfxManager.Instance?.Burst(transform.position, Palette.SpiritDeep, 10, 3f, 0.22f, 0.6f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.7f);

        Destroy(gameObject);
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
    }

    protected virtual void OnCollisionStay2D(Collision2D collision)
    {
        if (ContactCooldown > 0f || !IsAlive)
            return;

        PlayerHealth player = collision.collider.GetComponentInParent<PlayerHealth>();
        if (player == null || !player.IsAlive)
            return;

        Vector2 direction = ((Vector2)player.transform.position - (Vector2)transform.position);
        if (direction.sqrMagnitude < 0.01f)
            direction = Vector2.up;

        player.TakeDamage(new DamageInfo(ContactDamage, direction.normalized, 9f, DamageSource.Enemy, gameObject));
        ContactCooldown = 0.9f;
    }

    protected void OnBashed(Vector2 direction)
    {
        StunTimer = Mathf.Max(StunTimer, 0.9f);
        FlashTimer = 0.12f;
    }

    protected bool PlayerInRange(float range, float heightTolerance = 3f)
    {
        if (Player == null)
            return false;

        Vector2 delta = (Vector2)Player.transform.position - (Vector2)transform.position;
        return Mathf.Abs(delta.x) <= range && Mathf.Abs(delta.y) <= heightTolerance;
    }

    protected bool SeePlayer(float range)
    {
        if (Player == null)
            return false;

        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.3f;
        Vector2 target = (Vector2)Player.transform.position + Vector2.up * 0.2f;

        if (Vector2.Distance(origin, target) > range)
            return false;

        RaycastHit2D hit = Physics2D.Linecast(origin, target, PlayerLayers.GroundMask);
        return hit.collider == null;
    }

    protected void FaceTowards(float x)
    {
        if (Mathf.Abs(x) < 0.01f)
            return;

        Vector3 scale = transform.localScale;
        float sign = Mathf.Sign(Mathf.Abs(scale.x));
        scale.x = Mathf.Abs(scale.x) * (x > 0f ? 1f : -1f) * sign;
        transform.localScale = scale;
    }

    protected void ClampToSpawn(float maxDistance)
    {
        if (Mathf.Abs(transform.position.x - _spawnPosition.x) > maxDistance)
        {
            Vector3 p = transform.position;
            p.x = Mathf.MoveTowards(p.x, _spawnPosition.x, 0.01f);
            transform.position = p;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = IsBoss ? Palette.Boss : Palette.Danger;
        Gizmos.DrawWireSphere(transform.position, 1f);
    }
}
