using UnityEngine;

/// <summary>
/// Скольжение по стене. Работает по ЛЮБОЙ вертикальной поверхности, но не даёт
/// полноценного лазания — для этого нужна помеченная ClimbableSurface.
/// Прыжок от стены («wall jump») отталкивает от неё и восстанавливает двойной прыжок.
/// </summary>
public class WallSlideState : PlayerStateBase
{
    public WallSlideState(PlayerController controller) : base(controller) { }

    public override PlayerStateId Id => PlayerStateId.WallSlide;

    public override void Enter()
    {
        C.RaiseGlide(false);
    }

    public override void FixedTick(float dt)
    {
        PlayerMotor.SurfaceInfo wall = C.CurrentWall;

        // стена пропала (пропадающая платформа, выход из зоны) или приземлились
        if (!wall.Hit || M.IsGrounded)
        {
            To(PlayerStateId.Normal);
            return;
        }

        float towards = Vector2.Dot(C.MoveInput, M.Right) * C.WallSide;

        // игрок отвёл направление от стены — отпускаем
        if (!C.InputLocked && Cfg.wallSlideRequiresHold && towards < -0.2f)
        {
            To(PlayerStateId.Normal);
            return;
        }

        // полноценное лазание, если поверхность помечена
        if (wall.Climbable != null && C.Has(PlayerAbility.WallClimb) && towards > 0.2f)
        {
            To(PlayerStateId.Climb);
            return;
        }

        if (C.JumpBufferActive)
        {
            WallJump();
            return;
        }

        // собственно скольжение
        float slideSpeed = Cfg.wallSlideSpeed;
        if (wall.Modifier != null)
            slideSpeed *= wall.Modifier.WallSlideMultiplier;

        if (M.VerticalVelocity < -slideSpeed)
            M.SetVerticalVelocity(-slideSpeed);

        // прижимаемся к стене, чтобы не «отваливаться»
        M.SetHorizontalVelocity(C.WallSide * 0.5f);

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

    void WallJump()
    {
        C.ConsumeJumpBuffer();
        C.ResetCoyote();

        int away = -C.WallSide;
        Vector2 velocity =
            M.Right * (away * Cfg.wallJumpSideSpeed) +
            M.Up * PlayerMovementConfig.VelocityForHeight(Cfg.wallJumpHeight, M.GravityMagnitude);

        M.Velocity = velocity;

        if (Cfg.wallJumpRefillsAirJump)
            C.AirJumpUsed = false;

        C.SetInputLock(Cfg.wallJumpLockTime);
        C.FacingRight = away > 0;
        C.RaiseJumped(false);

        To(PlayerStateId.Normal);
    }
}
