using UnityEngine;

/// <summary>
/// Полноценное лазание. Работает только по поверхностям с компонентом ClimbableSurface
/// (мох, лианы, «липкие» стены). Управление: вертикаль — вверх/вниз по стене,
/// направление от стены — отпустить, прыжок — отпрыгнуть.
/// </summary>
public class ClimbState : PlayerStateBase
{
    public ClimbState(PlayerController controller) : base(controller) { }

    public override PlayerStateId Id => PlayerStateId.Climb;

    public override void Enter()
    {
        C.RaiseGlide(false);
        // зацепились — гасим вертикальную скорость, чтобы повиснуть на стене
        M.Velocity = Vector2.zero;
    }

    // ВАЖНО: Exit НЕ обнуляет скорость. Иначе прыжок с лазания (ClimbJump) задаёт скорость,
    // а сразу следующий Exit её стирает — персонаж просто падал вниз вместо отпрыгивания.

    public override void FixedTick(float dt)
    {
        PlayerMotor.SurfaceInfo wall = C.CurrentWall;

        // стена кончилась, поверхность больше не лазаемая или приземлились
        if (!wall.Hit || wall.Climbable == null || M.IsGrounded)
        {
            To(PlayerStateId.Normal);
            return;
        }

        float towards = Vector2.Dot(C.MoveInput, M.Right) * C.WallSide;

        // отвёл направление от стены — отпускаем
        if (towards < -0.3f)
        {
            To(PlayerStateId.Normal);
            return;
        }

        if (C.JumpBufferActive)
        {
            ClimbJump();
            return;
        }

        // ----- само лазание -----
        float climbMultiplier = wall.Climbable.ClimbSpeedMultiplier;
        if (wall.Modifier != null)
            climbMultiplier *= wall.Modifier.ClimbSpeedMultiplier;

        float verticalInput = Vector2.Dot(C.MoveInput, M.Up);
        float climbSpeed = Cfg.climbSpeed * climbMultiplier;

        Vector2 velocity = M.Up * (verticalInput * climbSpeed);

        // прижимаемся к стене, чтобы не оторваться
        velocity += M.Right * (C.WallSide * Cfg.climbStickSpeed);

        M.Velocity = velocity;

        // карабкаясь, восстанавливаем воздушный прыжок
        if (Cfg.wallJumpRefillsAirJump && M.VerticalVelocity <= 0.1f)
            C.AirJumpUsed = false;

        if (C.CanDash && C.DashPressed)
        {
            To(PlayerStateId.Dash);
            return;
        }

        if (C.CanGrapple && C.GrapplePressed &&
            GrappleAnchor.TryFindNearest(M.Position, Cfg.grappleRange, out GrappleAnchor anchor, PlayerLayers.GroundMask))
        {
            C.PendingAnchor = anchor;
            To(PlayerStateId.Grapple);
            return;
        }

        if (C.CanBash && C.BashPressed &&
            BashRegistry.TryFindNearest(M.Position, Cfg.bashRange, out IBashable target))
        {
            C.PendingBashTarget = target;
            To(PlayerStateId.Bash);
        }
    }

    void ClimbJump()
    {
        C.ConsumeJumpBuffer();
        C.ResetCoyote();

        int away = -C.WallSide;
        Vector2 velocity =
            M.Right * (away * Cfg.wallJumpSideSpeed * 0.6f) +
            M.Up * PlayerMovementConfig.VelocityForHeight(Cfg.climbJumpHeight, M.GravityMagnitude);

        M.Velocity = velocity;

        if (Cfg.wallJumpRefillsAirJump)
            C.AirJumpUsed = false;

        C.SetInputLock(Cfg.wallJumpLockTime);
        C.FacingRight = away > 0;
        C.RaiseJumped(false);

        To(PlayerStateId.Normal);
    }
}
