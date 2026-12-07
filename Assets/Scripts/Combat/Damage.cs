using UnityEngine;

/// <summary>Всё, что может получить урон от игрока, врага или ловушки.</summary>
public interface IDamageable
{
    bool IsAlive { get; }
    Transform Transform { get; }
    void TakeDamage(DamageInfo info);
}

/// <summary>Параметры одного попадания.</summary>
public struct DamageInfo
{
    public int amount;
    public Vector2 direction;
    public float knockback;
    public DamageSource source;
    public GameObject attacker;

    public DamageInfo(int amount, Vector2 direction, float knockback, DamageSource source, GameObject attacker = null)
    {
        this.amount = amount;
        this.direction = direction;
        this.knockback = knockback;
        this.source = source;
        this.attacker = attacker;
    }
}
