using UnityEngine;
/// <summary>
/// Скрипт с основой физики, гравитацией, слоями объектов, обращаться к нему при написании физический объектов. Будет дополняться.
/// </summary>
public class PhysicsWorld
{
    //Глобальные параметры
    public static Vector2 Gravity = new Vector2(0f, -30f);
    public static float MaxFallSpeed = 30f;
    /// <summary>Мировая "шкала медленного времени", для хитстопа, замедления при получении урона и т.п.</summary>
    public static float WorldTimeScale = 1f;

    public static class Layers
    {
        public static int Ground = LayerMask.NameToLayer("Ground");
        public static int Player = LayerMask.NameToLayer("Player");
        public static int Enemy = LayerMask.NameToLayer("Enemy");
    }

    /// <summary>Число физических шагов в секунду, используется телами.</summary>
    public const float FixedDeltaTime = 1f / 60f;

    /// <summary>Единый способ получить направление гравитации для точки мира.</summary>
    public static Vector2 GetGravity()
    {
        return Gravity;        
    }

    /// <summary>
    /// Гравитация в конкретной точке мира. Учитывает антигравитационные зоны
    /// (элемент платформинга №2), которые регистрируются через <see cref="GravityZone"/>.
    /// Если точка не находится ни в одной зоне — возвращает глобальную <see cref="Gravity"/>.
    /// </summary>
    public static Vector2 GetGravity(Vector2 worldPosition)
    {
        return GravityZone.Sample(worldPosition, Gravity);
    }

    /// <summary>
    /// Шаг физики с учётом мировой шкалы времени. Нужен системам, которые интегрируют движение
    /// вручную (контроллер персонажа): при <see cref="WorldTimeScale"/> &lt; 1 их шаг замедляется
    /// вместе с миром. Обычные Rigidbody2D замедляются через Time.timeScale — это отдельный механизм.
    /// </summary>
    public static float GetScaledDeltaTime()
    {
        return FixedDeltaTime * WorldTimeScale;
    }

    public static void SetWorldTimeScale(float scale)
    {
        WorldTimeScale = Mathf.Clamp(scale, 0.01f, 4f);
    }
}
