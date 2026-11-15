using UnityEngine;

/// <summary>
/// Обычное состояние: бег, прыжок, двойной прыжок, парение, а также точки входа
/// в остальные механики (рывок, крюк, отклик, стена).
/// </summary>
public class NormalState : PlayerStateBase
{
    public NormalState(PlayerController controller) : base(controller) { }

    public override PlayerStateId Id => PlayerStateId.Normal;

    public override void Enter()
    {
        C.RaiseGlide(false);
    }

    public override void FixedTick(float dt)
    {
        // InputLocked = сразу после прыжка со стены/лазания или внешнего запуска:
        // управление не читаем, но и НЕ тормозим — иначе скорость отталкивания съедается
        // воздушным торможением за время блокировки.
        // HasMomentum = фаза инерции (прокид крюком): торможение тоже не применяем.
        bool locked = C.InputLocked;
        bool keepMomentum = C.HasMomentum;
        float moveX = locked ? 0f : Vector2.Dot(C.MoveInput, M.Right);

        HandleJump();
        HandleVariableJumpHeight();

        bool gliding = !locked && HandleGlide(moveX, dt);
        if (!gliding)
        {
            if (!locked && !keepMomentum)
                ApplyHorizontalMovement(moveX, dt);

            if (M.IsGrounded)
            {
                // стоим на земле — гасим остаточное падение, чтобы не «дрожать» на коллайдере
                if (M.VerticalVelocity < 0f)
                    M.SetVerticalVelocity(0f);
            }
            else
            {
                M.ApplyGravity(dt);
            }
        }

        // ----- переходы в другие механики -----
        if (TryEnterWall())
            return;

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
            return;
        }
    }

    // ------------------------------------------------------------------ движение

    void ApplyHorizontalMovement(float moveX, float dt)
    {
        if (M.IsGrounded)
        {
            SurfaceModifier surface = M.Ground.Modifier;
            float traction = surface != null ? surface.Traction : 1f;
            float maxSpeed = Cfg.runSpeed * (surface != null ? surface.MaxSpeedMultiplier : 1f);
            float target = moveX * maxSpeed;
            float acceleration = Mathf.Abs(target) < 0.01f ? Cfg.groundDeceleration : Cfg.groundAcceleration;
            M.MoveHorizontalTowards(target, acceleration * traction, dt);
        }
        else
        {
            float target = moveX * Cfg.runSpeed;
            float acceleration = Mathf.Abs(target) < 0.01f ? Cfg.airDeceleration : Cfg.airAcceleration;
            M.MoveHorizontalTowards(target, acceleration, dt);
        }
    }

    // ------------------------------------------------------------------ прыжок

    void HandleJump()
    {
        if (!C.JumpBufferActive)
            return;

        bool grounded = M.IsGrounded || C.CoyoteTimer > 0f;
        if (grounded)
        {
            float multiplier = M.IsGrounded && M.Ground.Modifier != null ? M.Ground.Modifier.JumpMultiplier : 1f;
            DoJump(Cfg.jumpHeight * multiplier, true);
            return;
        }

        if (C.Has(PlayerAbility.DoubleJump) && !C.AirJumpUsed)
        {
            C.AirJumpUsed = true;
            DoJump(Cfg.jumpHeight * Cfg.doubleJumpHeightFactor, false);
        }
    }

    void DoJump(float height, bool fromGround)
    {
        C.ConsumeJumpBuffer();
        C.ResetCoyote();
        C.RaiseGlide(false);
        M.SetVerticalVelocity(PlayerMovementConfig.VelocityForHeight(height, M.GravityMagnitude));
        C.RaiseJumped(fromGround);
    }

    /// <summary>Variable jump height: отпустил кнопку — прыжок ниже (как в Ori).</summary>
    void HandleVariableJumpHeight()
    {
        if (C.JumpHeld || M.IsGrounded)
            return;
        if (M.VerticalVelocity <= 0f)
            return;

        float cutVelocity = PlayerMovementConfig.VelocityForHeight(
            Cfg.jumpHeight * Cfg.jumpReleaseHeightFactor, M.GravityMagnitude);

        if (M.VerticalVelocity > cutVelocity)
            M.SetVerticalVelocity(cutVelocity);
    }

    // ------------------------------------------------------------------ парение

    bool HandleGlide(float moveX, float dt)
    {
        if (!C.Has(PlayerAbility.Glide) || M.IsGrounded || C.InputLocked)
        {
            C.RaiseGlide(false);
            return false;
        }

        bool falling = M.VerticalVelocity < -Cfg.glideMinFallSpeed;
        bool active = C.JumpHeld && (C.IsGliding || falling);
        C.RaiseGlide(active);

        if (!active)
            return false;

        M.SetHorizontalVelocity(Mathf.MoveTowards(
            M.HorizontalVelocity, moveX * Cfg.glideHorizontalSpeed, Cfg.glideAcceleration * dt));

        // плавно подтягиваем скорость падения к скорости парения
        M.SetVerticalVelocity(Mathf.MoveTowards(
            M.VerticalVelocity, -Cfg.glideFallSpeed, Mathf.Max(1f, Cfg.glideFallSpeed * 6f) * dt));

        return true;
    }

    // ------------------------------------------------------------------ стена

    bool TryEnterWall()
    {
        if (M.IsGrounded || C.IsGliding || C.InputLocked)
            return false;

        float towards = Vector2.Dot(C.MoveInput, M.Right);

        int side;
        PlayerMotor.SurfaceInfo wall;

        if (M.WallRight.Hit && (towards > 0.3f || !Cfg.wallSlideRequiresHold))
        {
            side = 1;
            wall = M.WallRight;
        }
        else if (M.WallLeft.Hit && (towards < -0.3f || !Cfg.wallSlideRequiresHold))
        {
            side = -1;
            wall = M.WallLeft;
        }
        else
        {
            return false;
        }

        C.WallSide = side;

        if (wall.Climbable != null && C.Has(PlayerAbility.WallClimb))
        {
            To(PlayerStateId.Climb);
            return true;
        }

        To(PlayerStateId.WallSlide);
        return true;
    }
}
