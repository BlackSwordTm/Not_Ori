using System;
using UnityEngine;

/// <summary>
/// Здоровье и энергия духа. Отдельный компонент, чтобы контроллер движения оставался
/// независимым: он только спрашивает «хватает ли энергии на Bash».
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public int MaxHealth { get; private set; } = 5;
    public int Health { get; private set; } = 5;
    public float MaxEnergy { get; private set; } = 100f;
    public float Energy { get; private set; } = 100f;

    public int AttackBonus { get; private set; }
    public int FocusLevel { get; private set; }

    /// <summary>Стоимость «Отклика»: 15, снижается древом навыков.</summary>
    public float BashCost => Mathf.Max(4f, 15f - FocusLevel * 5f);

    public bool IsAlive => Health > 0 && !_dead;
    public Transform Transform => transform;
    public bool IsDead => _dead;

    public event Action<int, int> HealthChanged;
    public event Action<float, float> EnergyChanged;
    public event Action Died;

    PlayerController _controller;
    PlayerVisual _visual;
    float _invulnerableTimer;
    float _regenDelay;
    float _healCooldown;
    bool _dead;

    public float HealCooldown => _healCooldown;

    void Awake()
    {
        _controller = GetComponent<PlayerController>();
        _controller.Health = this;
        _visual = GetComponentInChildren<PlayerVisual>();

        Health = MaxHealth;
        Energy = MaxEnergy;
    }

    public void ApplySave(SaveData data, bool fullRestore)
    {
        if (data == null)
            return;

        MaxHealth = Mathf.Max(1, data.maxHealth);
        Health = fullRestore ? MaxHealth : Mathf.Clamp(data.health, 1, MaxHealth);
        MaxEnergy = Mathf.Max(20f, data.maxEnergy);
        Energy = fullRestore ? MaxEnergy : Mathf.Clamp(data.energy, 0f, MaxEnergy);
        AttackBonus = Mathf.Max(0, data.upgradeAttack);
        FocusLevel = Mathf.Max(0, data.upgradeFocus);

        _dead = false;
        HealthChanged?.Invoke(Health, MaxHealth);
        EnergyChanged?.Invoke(Energy, MaxEnergy);
    }

    void Update()
    {
        if (_dead)
            return;

        float dt = Time.deltaTime;

        if (_invulnerableTimer > 0f)
            _invulnerableTimer -= dt;

        if (_healCooldown > 0f)
            _healCooldown -= dt;

        if (_regenDelay > 0f)
            _regenDelay -= dt;
        else if (Energy < MaxEnergy)
        {
            Energy = Mathf.Min(MaxEnergy, Energy + 7f * dt);
            EnergyChanged?.Invoke(Energy, MaxEnergy);
        }

        if (_visual != null)
            _visual.SetInvulnerableBlink(_invulnerableTimer > 0.35f);
    }

    // ------------------------------------------------------------------ урон

    public void TakeDamage(DamageInfo info)
    {
        if (!IsAlive || _invulnerableTimer > 0f)
            return;

        Health = Mathf.Max(0, Health - Mathf.Max(1, info.amount));
        _invulnerableTimer = 1.05f;
        _regenDelay = 1.8f;
        HealthChanged?.Invoke(Health, MaxHealth);

        Vector2 direction = info.direction.sqrMagnitude > 0.001f ? info.direction.normalized : Vector2.up;
        if (direction.y < 0.2f)
            direction = (direction + Vector2.up * 0.55f).normalized;

        _controller.ApplyLaunch(direction * Mathf.Max(7f, info.knockback), 0.18f);

        if (_visual != null)
            _visual.Flash(Palette.Danger, 0.18f);

        VfxManager.Instance?.Burst(transform.position, Palette.Danger, 16, 5.5f, 0.24f, 0.55f);
        CameraRig.Instance?.Shake(0.4f, 0.22f);
        AudioDirector.Instance?.PlaySfx(Sfx.Hurt, 0.9f);

        if (Health <= 0)
            Die();
    }

    void Die()
    {
        if (_dead)
            return;

        _dead = true;
        _controller.SetInputLock(999f);
        _controller.Motor.Velocity = Vector2.zero;

        if (_visual != null)
        {
            _visual.SetDead(true);
            _visual.Flash(Palette.Danger, 0.5f);
        }

        VfxManager.Instance?.Burst(transform.position, Palette.SpiritCyan, 40, 7f, 0.3f, 1.2f);
        VfxManager.Instance?.Ring(transform.position, Palette.Danger, 3.5f, 0.7f);
        AudioDirector.Instance?.PlaySfx(Sfx.Die, 1f);

        Died?.Invoke();
        GameManager.Instance?.OnPlayerDied();
    }

    /// <summary>Мгновенное лечение (сфера или навык).</summary>
    public bool Heal(int amount)
    {
        if (!IsAlive || Health >= MaxHealth)
            return false;

        Health = Mathf.Min(MaxHealth, Health + amount);
        HealthChanged?.Invoke(Health, MaxHealth);
        VfxManager.Instance?.HealBurst(transform.position);
        AudioDirector.Instance?.PlaySfx(Sfx.Heal, 0.8f);
        return true;
    }

    /// <summary>Лечение за энергию (клавиша Q): 1 сердце за 30 энергии.</summary>
    public bool TryFocusHeal(float cost = 30f, int amount = 1)
    {
        if (!IsAlive || Health >= MaxHealth || _healCooldown > 0f || Energy < cost)
            return false;

        Energy -= cost;
        _regenDelay = 1.6f;
        _healCooldown = 0.8f;
        EnergyChanged?.Invoke(Energy, MaxEnergy);
        Heal(amount);
        return true;
    }

    public void Revive(Vector2 position, bool restoreEnergy = true)
    {
        _dead = false;
        Health = MaxHealth;
        if (restoreEnergy)
            Energy = MaxEnergy;

        _invulnerableTimer = 1.4f;
        _controller.TeleportAndReset(position);
        _controller.ClearInputLock();

        if (_visual != null)
        {
            _visual.SetDead(false);
            _visual.SetInvulnerableBlink(false);
        }

        HealthChanged?.Invoke(Health, MaxHealth);
        EnergyChanged?.Invoke(Energy, MaxEnergy);
    }

    public void RestoreFull(bool restoreEnergy = true)
    {
        Health = MaxHealth;
        if (restoreEnergy)
            Energy = MaxEnergy;
        HealthChanged?.Invoke(Health, MaxHealth);
        EnergyChanged?.Invoke(Energy, MaxEnergy);
    }

    // ------------------------------------------------------------------ энергия

    public bool HasEnergy(float amount) => Energy + 0.001f >= amount;
    public bool CanAffordBash => HasEnergy(BashCost);

    public bool SpendEnergy(float amount)
    {
        if (!HasEnergy(amount))
            return false;

        Energy = Mathf.Max(0f, Energy - amount);
        _regenDelay = 1.5f;
        EnergyChanged?.Invoke(Energy, MaxEnergy);
        return true;
    }

    public void AddEnergy(float amount)
    {
        Energy = Mathf.Clamp(Energy + amount, 0f, MaxEnergy);
        EnergyChanged?.Invoke(Energy, MaxEnergy);
    }

    // ------------------------------------------------------------------ прокачка

    public void AddMaxHealth(int delta, bool healNew = true)
    {
        MaxHealth = Mathf.Max(1, MaxHealth + delta);
        if (healNew)
            Health = Mathf.Min(MaxHealth, Health + Mathf.Max(0, delta));
        HealthChanged?.Invoke(Health, MaxHealth);
    }

    public void AddMaxEnergy(float delta)
    {
        MaxEnergy = Mathf.Max(20f, MaxEnergy + delta);
        Energy = Mathf.Min(MaxEnergy, Energy + delta);
        EnergyChanged?.Invoke(Energy, MaxEnergy);
    }

    public void AddAttackBonus(int delta) => AttackBonus = Mathf.Max(0, AttackBonus + delta);
    public void AddFocusLevel(int delta) => FocusLevel = Mathf.Max(0, FocusLevel + delta);

    public void SetInvulnerable(float seconds) => _invulnerableTimer = Mathf.Max(_invulnerableTimer, seconds);
}
