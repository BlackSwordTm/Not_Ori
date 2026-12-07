using System.Collections.Generic;
using UnityEngine;

/// <summary>Режим точки зацепа.</summary>
public enum GrappleAnchorMode
{
    /// <summary>Катание на крюке: зацеп, маятник, отпускание с разгоном (реф. DDrace Network).</summary>
    Swing,
    /// <summary>Подтягивание: трос втягивает игрока к точке, у точки можно висеть и отпрыгнуть.</summary>
    Pull
}

/// <summary>
/// Точка зацепа для крюка-кошки (элемент платформинга №5).
/// Тип точки определяет режим крюка: Swing — катание, Pull — подтягивание.
///
/// Ищется без Physics2D-запросов (статический реестр), поэтому не зависит от слоёв
/// и не конфликтует с коллайдерами платформ.
/// </summary>
[DisallowMultipleComponent]
public class GrappleAnchor : MonoBehaviour
{
    static readonly List<GrappleAnchor> All = new List<GrappleAnchor>();

    [Header("Режим")]
    [SerializeField] GrappleAnchorMode mode = GrappleAnchorMode.Swing;

    [Header("Ограничения")]
    [Tooltip("Максимальная дистанция зацепа именно для этой точки. 0 — использовать дальность из конфига игрока.")]
    [SerializeField] float maxRange = 0f;
    [Tooltip("Требовать прямую видимость (точку не должно закрывать геометрией).")]
    [SerializeField] bool requireLineOfSight = false;

    [Header("Отображение")]
    [SerializeField] float gizmoRadius = 0.25f;

    public GrappleAnchorMode Mode => mode;
    public Vector2 Position => transform.position;
    public bool IsAvailable => isActiveAndEnabled;
    public float Range => maxRange > 0f ? maxRange : float.PositiveInfinity;

    /// <summary>Настройка из кода (левел-билдер).</summary>
    public void Configure(GrappleAnchorMode anchorMode, float range = 0f, bool lineOfSight = false)
    {
        mode = anchorMode;
        maxRange = Mathf.Max(0f, range);
        requireLineOfSight = lineOfSight;
    }

    void OnEnable()
    {
        if (!All.Contains(this))
            All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    /// <summary>Найти ближайшую доступную точку зацепа в радиусе.</summary>
    /// <param name="from">Позиция игрока.</param>
    /// <param name="range">Дальность крюка из конфига.</param>
    /// <param name="best">Найденная точка (null, если ничего нет).</param>
    /// <param name="blockMask">Маска геометрии для проверки видимости. 0 — не проверять.</param>
    public static bool TryFindNearest(Vector2 from, float range, out GrappleAnchor best, int blockMask = 0)
    {
        best = null;
        float bestDistance = float.MaxValue;

        for (int i = All.Count - 1; i >= 0; i--)
        {
            GrappleAnchor anchor = All[i];
            if (anchor == null)
            {
                All.RemoveAt(i);
                continue;
            }

            if (!anchor.IsAvailable)
                continue;

            float distance = Vector2.Distance(from, anchor.Position);
            if (distance > Mathf.Min(range, anchor.Range))
                continue;

            if (distance >= bestDistance)
                continue;

            if (anchor.requireLineOfSight && blockMask != 0 && IsBlocked(from, anchor, blockMask))
                continue;

            bestDistance = distance;
            best = anchor;
        }

        return best != null;
    }

    static bool IsBlocked(Vector2 from, GrappleAnchor anchor, int blockMask)
    {
        Vector2 target = anchor.Position;
        RaycastHit2D hit = Physics2D.Linecast(from, target, blockMask);
        if (hit.collider == null)
            return false;

        // собственные коллайдеры точки не считаем препятствием
        return !hit.collider.transform.IsChildOf(anchor.transform);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = mode == GrappleAnchorMode.Swing
            ? new Color(0.45f, 0.9f, 1f, 0.9f)
            : new Color(1f, 0.7f, 0.35f, 0.9f);

        Gizmos.DrawWireSphere(transform.position, gizmoRadius);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * gizmoRadius * 1.6f);

        if (mode == GrappleAnchorMode.Pull)
            Gizmos.DrawLine(transform.position - Vector3.right * gizmoRadius,
                            transform.position + Vector3.right * gizmoRadius);
    }
}
