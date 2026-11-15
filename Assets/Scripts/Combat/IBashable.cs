using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Всё, от чего можно оттолкнуться механикой «Отклик» (Bash): враги, снаряды, разрушаемые объекты.
/// Реализуется на стороне AI/снарядов; персонаж ничего не знает про их внутреннее устройство.
///
/// Регистрация в <see cref="BashRegistry"/> — забота объекта (см. готовый <see cref="BashTarget"/>).
/// </summary>
public interface IBashable
{
    /// <summary>Мировая позиция цели (центр, по которому строится линия захвата).</summary>
    Vector2 BashPosition { get; }

    /// <summary>Можно ли сейчас оттолкнуться от цели.</summary>
    bool CanBash { get; }

    /// <summary>Цель получила импульс в заданном направлении.</summary>
    void OnBashed(Vector2 direction, float force);
}

/// <summary>
/// Реестр «отталкиваемых» объектов. Статический список вместо Physics2D-запросов:
/// не зависит от слоёв и не требует коллайдеров у снарядов.
/// </summary>
public static class BashRegistry
{
    static readonly List<IBashable> Items = new List<IBashable>();

    public static void Register(IBashable item)
    {
        if (item != null && !Items.Contains(item))
            Items.Add(item);
    }

    public static void Unregister(IBashable item)
    {
        if (item != null)
            Items.Remove(item);
    }

    /// <summary>Ближайшая доступная цель в радиусе.</summary>
    public static bool TryFindNearest(Vector2 from, float range, out IBashable best)
    {
        best = null;
        float bestDistance = float.MaxValue;

        for (int i = Items.Count - 1; i >= 0; i--)
        {
            IBashable item = Items[i];

            // уничтоженные UnityEngine-объекты нужно вычищать из реестра
            if (item is Object unityObject && unityObject == null)
            {
                Items.RemoveAt(i);
                continue;
            }

            if (!item.CanBash)
                continue;

            float distance = Vector2.Distance(from, item.BashPosition);
            if (distance > range || distance >= bestDistance)
                continue;

            bestDistance = distance;
            best = item;
        }

        return best != null;
    }
}
