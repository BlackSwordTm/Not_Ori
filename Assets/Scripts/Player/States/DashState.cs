using UnityEngine;

/// <summary>
/// Рывок (как в Ori): 2 заряда, отмена гравитации на время рывка, короткий выбег после.
/// Направление берётся из ввода (8 направлений по клавишам, любое — по стику),
/// без ввода — вперёд по взгляду. Заряды восстанавливаются на земле.
/// </summary>
public class DashState : PlayerStateBase
{
    Vector2 _direction;
    float _timer;

    public DashState(PlayerController controller) : base(controller) { }

    public override PlayerStateId Id => PlayerStateId.Dash;

    public override void Enter()
    {
        Vector2 input = C.MoveInput;
        _direction = input.sqrMagnitude > 0.09f ? input.normalized : M.Right * C.FacingSign;
        _timer = 0f;

        C.ConsumeDashCharge();
        C.RaiseGlide(false);

        if (Mathf.Abs(_direction.x) > 0.1f)
            C.FacingRight = _direction.x > 0f;

        M.Velocity = _direction * Cfg.dashSpeed;
        C.RaiseDashed(_direction);
    }

    public override void FixedTick(float dt)
    {
        _timer += dt;

        // в воздухе рывок держит высоту: гравитация отключена (множитель 0)
        if (Cfg.dashGravityMultiplier > 0f)
            M.ApplyGravity(dt, Cfg.dashGravityMultiplier);

        M.Velocity = _direction * Cfg.dashSpeed;

        // врезались в стену — рывок заканчивается досрочно
        bool blocked =
            (M.WallRight.Hit && Vector2.Dot(_direction, M.Right) > 0.6f) ||
            (M.WallLeft.Hit && Vector2.Dot(_direction, M.Right) < -0.6f);

        if (blocked || _timer >= Cfg.dashDuration)
            End();
    }

    public override void Exit()
    {
        // если состояние прервано извне, всё равно оставляем «выбег»
        if (M.Velocity.magnitude > Cfg.dashSpeed * 1.5f)
            M.Velocity = _direction * (Cfg.dashSpeed * Cfg.dashExitSpeedMultiplier);
    }

    void End()
    {
        M.Velocity = _direction * (Cfg.dashSpeed * Cfg.dashExitSpeedMultiplier);
        To(PlayerStateId.Normal);
    }
}
