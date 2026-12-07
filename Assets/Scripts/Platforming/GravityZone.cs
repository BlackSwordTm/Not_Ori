using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Антигравитационная зона (элемент платформинга №2): внутри зоны «верх» и «низ» меняются
/// местами. Реф. Ori and the Blind Forest.
///
/// Зоны регистрируются статически, а <see cref="PhysicsWorld.GetGravity(Vector2)"/> возвращает
/// гравитацию с их учётом. Контроллер пересчитывает локальные оси каждый физический шаг,
/// поэтому в зоне автоматически продолжают работать прыжок, рывок, лазание, крюк и Bash.
/// </summary>
[DisallowMultipleComponent]
public class GravityZone : MonoBehaviour
{
    static readonly List<GravityZone> Zones = new List<GravityZone>();

    [Tooltip("Куда направлен НОВЫЙ «верх» в локальных осях зоны. Down = перевёрнутая гравитация.")]
    [SerializeField] Vector2 localUp = Vector2.down;

    [Tooltip("Множитель силы гравитации внутри зоны.")]
    [SerializeField] float gravityScale = 1f;

    Collider2D _collider;

    /// <summary>Настройка из кода (левел-билдер).</summary>
    public void Configure(Vector2 localUpDirection, float scale = 1f)
    {
        localUp = localUpDirection.sqrMagnitude > 0.001f ? localUpDirection.normalized : Vector2.down;
        gravityScale = Mathf.Max(0.01f, scale);
    }

    /// <summary>Вектор гравитации внутри зоны (мировые координаты).</summary>
    public Vector2 GravityVector
    {
        get
        {
            Vector2 up = ((Vector2)transform.TransformDirection(localUp)).normalized;
            if (up.sqrMagnitude < 0.0001f)
                up = Vector2.up;
            return -up * (PhysicsWorld.Gravity.magnitude * gravityScale);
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
        _collider = GetComponent<Collider2D>();
        if (_collider == null && !Application.isPlaying)
        {
            // удобство для редактора: при добавлении компонента сразу создаём бокс
            _collider = gameObject.AddComponent<BoxCollider2D>();
            _collider.isTrigger = true;
            return;
        }

        if (_collider == null)
        {
            Debug.LogError("GravityZone: нужен коллайдер (BoxCollider2D).", this);
            return;
        }

        _collider.isTrigger = true;
    }

    void OnEnable()
    {
        if (!Zones.Contains(this))
            Zones.Add(this);
    }

    void OnDisable()
    {
        Zones.Remove(this);
    }

    public bool Contains(Vector2 worldPosition)
    {
        return _collider != null && _collider.OverlapPoint(worldPosition);
    }

    /// <summary>Гравитация в точке с учётом зон. Вызывается из PhysicsWorld.</summary>
    public static Vector2 Sample(Vector2 worldPosition, Vector2 defaultGravity)
    {
        for (int i = Zones.Count - 1; i >= 0; i--)
        {
            GravityZone zone = Zones[i];
            if (zone == null)
            {
                Zones.RemoveAt(i);
                continue;
            }

            if (!zone.isActiveAndEnabled)
                continue;

            if (zone.Contains(worldPosition))
                return zone.GravityVector;
        }

        return defaultGravity;
    }

    void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        Gizmos.color = new Color(0.6f, 0.4f, 1f, 0.25f);
        Bounds b = col.bounds;
        Gizmos.DrawWireCube(b.center, b.size);

        Vector2 up = ((Vector2)transform.TransformDirection(localUp)).normalized;
        if (up.sqrMagnitude < 0.001f)
            up = Vector2.up;

        Gizmos.color = new Color(0.6f, 0.4f, 1f, 1f);
        Gizmos.DrawLine(b.center, b.center + (Vector3)(up * Mathf.Min(b.size.x, b.size.y) * 0.5f));
    }
}
