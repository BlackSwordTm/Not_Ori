using System;

/// <summary>
/// Разблокируемые способности персонажа. Набор нужен для метроидвании: новые способности
/// открывают доступ к ранее недоступным областям. В инспекторе <see cref="PlayerController"/>
/// по умолчанию включены все — так удобнее тестировать связки механик.
/// </summary>
[Flags]
public enum PlayerAbility
{
    None = 0,
    /// <summary>Двойной прыжок.</summary>
    DoubleJump = 1 << 0,
    /// <summary>Рывок (2 заряда, как в Ori).</summary>
    Dash = 1 << 1,
    /// <summary>Полноценное лазание по помеченным поверхностям (ClimbableSurface).</summary>
    WallClimb = 1 << 2,
    /// <summary>Крюк-кошка: катание (Swing) и подтягивание (Pull).</summary>
    Grapple = 1 << 3,
    /// <summary>Отклик (Bash) — отскок от врагов и снарядов.</summary>
    Bash = 1 << 4,
    /// <summary>Парение (Glide) — удержание прыжка в падении.</summary>
    Glide = 1 << 5,

    All = ~0
}
