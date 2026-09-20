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

    public static void SetWorldTimeScale(float scale)
    {
        WorldTimeScale = Mathf.Clamp(scale, 0.01f, 4f);
    }
}
