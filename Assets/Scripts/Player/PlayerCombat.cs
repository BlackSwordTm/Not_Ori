using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ближний бой духа: дуговой удар перед собой, отбрасывающий врагов.
/// Работает и в воздухе; попадание в воздухе даёт небольшой «подскок» (как в Ori).
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerCombat : MonoBehaviour
{
    [SerializeField] float attackCooldown = 0.3f;
    [SerializeField] float attackRadius = 1.35f;
    [SerializeField] float attackReach = 0.95f;
    [SerializeField] int baseDamage = 1;

    PlayerController _controller;
    PlayerInputReader _input;
    PlayerHealth _health;
    float _cooldown;
    int _combo;

    readonly Collider2D[] _hits = new Collider2D[16];
    readonly HashSet<IDamageable> _unique = new HashSet<IDamageable>();
    ContactFilter2D _filter = new ContactFilter2D { useTriggers = false };

    // Presentation hooks fire only when the corresponding action succeeds.
    public event System.Action<bool> Attacked;
    public event System.Action FocusHealed;

    public float CooldownNormalized => Mathf.Clamp01(_cooldown / Mathf.Max(0.01f, attackCooldown));

    void Awake()
    {
        _controller = GetComponent<PlayerController>();
        _input = GetComponent<PlayerInputReader>();
        _health = GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing)
            return;

        _cooldown -= Time.deltaTime;

        if (_input == null)
            return;

        if (_input.ConsumeHealPress() && _health != null && _health.TryFocusHeal())
            FocusHealed?.Invoke();

        if (_input.ConsumeAttackPress() && _cooldown <= 0f)
            Attack();
    }

    void Attack()
    {
        _cooldown = attackCooldown;
        _combo++;

        int damage = baseDamage + (_health != null ? _health.AttackBonus : 0);
        bool facingRight = _controller.FacingRight;
        Vector2 origin = (Vector2)transform.position + new Vector2((facingRight ? 1f : -1f) * attackReach, 0.12f);

        _unique.Clear();
        _filter.SetLayerMask(PlayerLayers.EnemyMask);
        int count = Physics2D.OverlapCircle(origin, attackRadius, _filter, _hits);

        bool hitSomething = false;
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = _hits[i];
            if (hit == null || hit.isTrigger)
                continue;

            IDamageable target = hit.GetComponentInParent<IDamageable>();
            if (target == null || !target.IsAlive || !_unique.Add(target))
                continue;

            Vector2 direction = ((Vector2)target.Transform.position - (Vector2)transform.position).normalized;
            if (direction.sqrMagnitude < 0.01f)
                direction = facingRight ? Vector2.right : Vector2.left;

            target.TakeDamage(new DamageInfo(damage, direction, 7f, DamageSource.Player, gameObject));
            hitSomething = true;
        }

        VfxManager.Instance?.Slash(
            (Vector2)transform.position + new Vector2((facingRight ? 0.35f : -0.35f), 0.1f),
            facingRight, Palette.SpiritCyan, attackRadius + 0.35f);

        AudioDirector.Instance?.PlaySfx(Sfx.Slash, 0.55f, 0.12f);
        Attacked?.Invoke(facingRight);

        if (!hitSomething)
            return;

        CameraRig.Instance?.Shake(0.16f, 0.12f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hit, 0.8f, 0.15f);
        _controller.PlayHitstop(0.75f, 0.025f);

        // «пого-прыжок»: удар в воздухе слегка подбрасывает духа
        if (!_controller.Motor.IsGrounded)
        {
            Vector2 velocity = _controller.Motor.Velocity;
            _controller.Motor.Velocity = new Vector2(velocity.x, Mathf.Max(velocity.y, 5.5f));
        }
    }
}
