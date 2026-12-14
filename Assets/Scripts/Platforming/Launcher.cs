using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Восходящий поток / батут (элемент платформинга №3). Реф. Hollow Knight.
/// Направление задаётся в локальных осях и может быть любым (вверх, вбок, под углом).
///
/// Два режима:
///  • Импульс (continuous = false) — как батут: разовый запуск при входе в триггер.
///  • Поток (continuous = true) — как восходящий поток: постоянно разгоняет игрока,
///    пока он внутри.
///
/// Запуск идёт через PlayerController.ApplyLaunch, который восстанавливает воздушные
/// заряды и ненадолго блокирует управление, чтобы импульс не «съедался» контроллером.
/// </summary>
[DisallowMultipleComponent]
public class Launcher : MonoBehaviour
{
    [Header("Направление и сила")]
    [Tooltip("Направление запуска в локальных осях объекта (можно вбок или под углом).")]
    [SerializeField] Vector2 localDirection = Vector2.up;
    [Tooltip("Скорость, которую получает игрок, юнитов/сек.")]
    [SerializeField] float launchSpeed = 24f;
    [Tooltip("Пауза между срабатываниями для одного игрока, сек.")]
    [SerializeField] float cooldown = 0.4f;
    [Tooltip("Сколько секунд после запуска игнорировать управление.")]
    [SerializeField] float controlLock = 0.12f;

    [Header("Режим")]
    [Tooltip("true — постоянный поток; false — разовый батут.")]
    [SerializeField] bool continuous = false;
    [Tooltip("Ускорение в режиме потока, юнитов/сек^2.")]
    [SerializeField] float continuousAcceleration = 80f;

    readonly Dictionary<PlayerController, float> _lastUse = new Dictionary<PlayerController, float>();

    /// <summary>Настройка из кода (левел-билдер).</summary>
    public void Configure(Vector2 direction, float speed, bool isContinuous, float acceleration, float useCooldown = 0.35f)
    {
        localDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
        launchSpeed = Mathf.Max(0.1f, speed);
        continuous = isContinuous;
        continuousAcceleration = Mathf.Max(1f, acceleration);
        cooldown = Mathf.Max(0.05f, useCooldown);
    }

    public Vector2 ConfiguredDirection => localDirection;
    public float ConfiguredSpeed => launchSpeed;

    Vector2 WorldDirection
    {
        get
        {
            Vector2 direction = (Vector2)transform.TransformDirection(localDirection);
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        }
    }

    void Reset()
    {
        EnsureTriggerCollider();
    }

    void Awake()
    {
        EnsureTriggerCollider();
    }

    void EnsureTriggerCollider()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null && !Application.isPlaying)
        {
            // удобство для редактора: при добавлении компонента сразу создаём бокс
            col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            return;
        }

        if (col == null)
        {
            Debug.LogError("Launcher: нужен коллайдер-триггер (BoxCollider2D).", this);
            return;
        }

        col.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (continuous)
            return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
            Trigger(player, false);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!continuous)
            return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
            Trigger(player, true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player != null)
            _lastUse.Remove(player);
    }

    void Trigger(PlayerController player, bool push)
    {
        Vector2 direction = WorldDirection;

        // ---- режим потока: разгон каждый физический шаг, заряды обновляем по кулдауну ----
        if (push)
        {
            PlayerMotor motor = player.Motor;
            float along = Vector2.Dot(motor.Velocity, direction);
            if (along < launchSpeed)
                motor.Velocity += direction * (continuousAcceleration * PhysicsWorld.FixedDeltaTime);

            if (!_lastUse.TryGetValue(player, out float lastAbilityReset) ||
                Time.time - lastAbilityReset >= cooldown)
            {
                _lastUse[player] = Time.time;
                player.ResetAirAbilities();
            }

            return;
        }

        // ---- режим батута: разовый запуск ----
        if (_lastUse.TryGetValue(player, out float lastUse) && Time.time - lastUse < cooldown)
            return;

        _lastUse[player] = Time.time;
        player.ApplyLaunch(direction * launchSpeed, controlLock);
    }

    void OnDrawGizmos()
    {
        Vector2 direction = WorldDirection;
        Gizmos.color = new Color(1f, 0.85f, 0.3f, 1f);
        Gizmos.DrawRay(transform.position, direction * 1.5f);

        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        Vector3 tip = transform.position + (Vector3)(direction * 1.5f);
        Gizmos.DrawLine(tip, tip - (Vector3)(direction * 0.35f) + (Vector3)(perpendicular * 0.2f));
        Gizmos.DrawLine(tip, tip - (Vector3)(direction * 0.35f) - (Vector3)(perpendicular * 0.2f));
    }
}
