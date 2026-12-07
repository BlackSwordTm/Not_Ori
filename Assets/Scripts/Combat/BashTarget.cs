using System;
using UnityEngine;

/// <summary>
/// Готовая реализация <see cref="IBashable"/> для врагов и снарядов.
/// Достаточно повесить компонент: он сам регистрируется в реестре Bash.
///
/// Для снаряда: Rigidbody2D + destroyOnBash = true.
/// Для врага: Rigidbody2D + destroyOnBash = false (враг просто получает импульс/стан).
///
/// ИИ врагов — задача другого участника (T9), этот компонент только предоставляет
/// точку отталкивания и принимает импульс.
/// </summary>
[DisallowMultipleComponent]
public class BashTarget : MonoBehaviour, IBashable
{
    [Header("Поведение при отскоке")]
    [Tooltip("Уничтожить объект после отскока (для снарядов).")]
    [SerializeField] bool destroyOnBash = false;
    [Tooltip("Задержка перед уничтожением, сек.")]
    [SerializeField] float destroyDelay = 0.05f;
    [Tooltip("Импульс добавлять к текущей скорости, а не заменять её.")]
    [SerializeField] bool addToVelocity = false;
    [Tooltip("Выключить коллайдеры после отскока (снаряд перестаёт ранить).")]
    [SerializeField] bool disableCollidersOnBash = false;

    Rigidbody2D _body;

    public Vector2 BashPosition => transform.position;
    public bool CanBash => isActiveAndEnabled;

    /// <summary>Был ли объект уже оттолкнут (снаряды используют это, чтобы сменить владельца).</summary>
    public bool WasBashed { get; private set; }

    /// <summary>Уведомление для снарядов/ИИ: объект оттолкнули в направлении direction.</summary>
    public event Action<Vector2> Bashed;

    void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
    }

    void OnEnable()
    {
        BashRegistry.Register(this);
    }

    void OnDisable()
    {
        BashRegistry.Unregister(this);
    }

    public void OnBashed(Vector2 direction, float force)
    {
        WasBashed = true;
        Vector2 normalized = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        Vector2 impulse = normalized * force;

        if (_body != null)
        {
            _body.linearVelocity = addToVelocity ? _body.linearVelocity + impulse : impulse;
        }
        else
        {
            // без физики — хотя бы визуально сдвигаем
            transform.position += (Vector3)(impulse.normalized * 0.15f);
        }

        if (disableCollidersOnBash)
        {
            Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < colliders.Length; i++)
                colliders[i].enabled = false;
        }

        if (destroyOnBash)
            Destroy(gameObject, destroyDelay);

        Bashed?.Invoke(normalized);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, 0.35f);
    }
}
