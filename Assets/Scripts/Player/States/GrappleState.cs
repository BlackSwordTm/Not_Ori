using UnityEngine;

/// <summary>
/// Крюк-кошка — одна механика с двумя режимами, режим задаёт сама точка зацепа:
///
///  • Swing — зацеп и катание на тросе (маятник, «раскачка» вводом). Работает ПО УДЕРЖАНИЮ:
///    держим кнопку — висим/качаемся, отпустили — отцепились с разгоном.
///    Это элемент платформинга «точки для крюка-кошки» (реф. DDrace Network).
///
///  • Pull — подтягивание с ПРОКИДОМ. Работает ПО НАЖАТИЮ: трос втягивает игрока к точке
///    и на подходе протаскивает его за крюк (как Grapple в Ori), кнопку держать не нужно.
///    Висения у точки нет — игрок пролетает дальше и продолжает полёт под гравитацией.
///
/// Трос реализован как жёсткое ограничение расстояния + тангенциальное ускорение от ввода,
/// поэтому ощущение «живого» маятника сохраняется и не зависит от настроек джойнтов.
/// </summary>
public class GrappleState : PlayerStateBase
{
    GrappleAnchor _anchor;
    bool _pulling;
    float _ropeLength;
    float _attachTime;

    // статистика подтягивания (для «прокида»)
    float _pullTime;
    float _pullStallTime;
    float _pullLastDistance = float.MaxValue;

    public GrappleState(PlayerController controller) : base(controller) { }

    public override PlayerStateId Id => PlayerStateId.Grapple;

    public override void Enter()
    {
        _anchor = C.PendingAnchor;
        C.PendingAnchor = null;
        C.RaiseGlide(false);

        if (_anchor == null || !_anchor.IsAvailable)
        {
            To(PlayerStateId.Normal);
            return;
        }

        _pulling = _anchor.Mode == GrappleAnchorMode.Pull;
        _attachTime = Time.time;

        _pullTime = 0f;
        _pullStallTime = 0f;
        _pullLastDistance = float.MaxValue;

        float distance = Vector2.Distance(M.Position, _anchor.Position);
        _ropeLength = Mathf.Clamp(distance, 1f, Cfg.ropeMaxLength);

        if (_pulling)
            M.Velocity = Vector2.zero;

        C.RaiseGrappleAttached(_anchor);
    }

    public override void Exit()
    {
        C.ShowRope(false, Vector2.zero, Vector2.zero);
        C.StartGrappleCooldown();
        _anchor = null;
    }

    public override void FixedTick(float dt)
    {
        if (_anchor == null || !_anchor.IsAvailable)
        {
            To(PlayerStateId.Normal);
            return;
        }

        if (_pulling)
        {
            // ПОДТЯЖКА работает ПО НАЖАТИЮ: трос тянет сам, кнопку можно отпускать.
            // Повторное нажатие — досрочно отменить подтяжку.
            if (C.GrapplePressed && Time.time - _attachTime > 0.1f)
            {
                Release();
                return;
            }
        }
        else
        {
            // РАСКАЧКА работает ПО УДЕРЖАНИЮ: держим кнопку — висим на тросе,
            // отпустили — отцепились с разгоном (как было изначально).
            if (!C.GrappleHeld && Time.time - _attachTime > 0.05f)
            {
                Release();
                return;
            }
        }

        Vector2 anchorPosition = _anchor.Position;
        Vector2 toAnchor = anchorPosition - M.Position;
        float distance = Mathf.Max(0.3f, toAnchor.magnitude);
        Vector2 directionToAnchor = toAnchor / distance;

        if (_pulling)
            UpdatePull(directionToAnchor, distance, dt);
        else
            UpdateSwing(directionToAnchor, distance, dt);

        // UpdatePull мог «прокинуть» игрока и выйти из состояния — дальше код этого шага не нужен
        if (C.StateId != PlayerStateId.Grapple)
            return;

        C.ShowRope(true, M.Position, anchorPosition);

        // ----- выходы -----
        // Прыжок во время подтяжки — досрочный подскок к точке (у раскачки прыжка нет).
        if (_pulling && C.JumpBufferActive)
        {
            PullJump(directionToAnchor);
            return;
        }

        if (C.CanDash && C.DashPressed)
        {
            To(PlayerStateId.Dash);
            return;
        }

        if (C.CanBash && C.BashPressed &&
            BashRegistry.TryFindNearest(M.Position, Cfg.bashRange, out IBashable target))
        {
            C.PendingBashTarget = target;
            To(PlayerStateId.Bash);
        }
    }

    // ------------------------------------------------------------------ режимы

    void UpdateSwing(Vector2 directionToAnchor, float distance, float dt)
    {
        // раскачка: ускорение по касательной к окружности
        Vector2 tangent = new Vector2(-directionToAnchor.y, directionToAnchor.x);
        float pump = Vector2.Dot(C.MoveInput, tangent);
        M.Velocity += tangent * (pump * Cfg.swingPumpAcceleration * dt);

        M.ApplyGravity(dt, Cfg.swingGravityMultiplier);

        if (Cfg.swingDamping > 0f)
            M.Velocity *= 1f - Mathf.Clamp01(Cfg.swingDamping * dt);

        // жёсткое ограничение длины троса
        if (distance > _ropeLength)
        {
            Vector2 constrainedPosition = _anchor.Position - directionToAnchor * _ropeLength;

            // подтягиваем позицию плавно, без телепорта (если трос «натянулся» рывком)
            M.Body.position = Vector2.MoveTowards(M.Body.position, constrainedPosition, Cfg.pullSpeed * dt);

            // гасим скорость «наружу» от точки зацепа
            float outward = Vector2.Dot(M.Velocity, -directionToAnchor);
            if (outward > 0f)
                M.Velocity -= (-directionToAnchor) * outward;
        }

        // ограничение максимальной скорости на тросе
        if (M.Velocity.magnitude > Cfg.swingMaxSpeed)
            M.Velocity = M.Velocity.normalized * Cfg.swingMaxSpeed;
    }

    void UpdatePull(Vector2 directionToAnchor, float distance, float dt)
    {
        _pullTime += dt;

        // трос тянет игрока к точке на постоянной скорости
        M.Velocity = directionToAnchor * Cfg.pullSpeed;

        // Прокид: трос НЕ тормозит и не держит игрока у точки, а протаскивает его дальше.
        // Срабатывает в трёх случаях, чтобы «висения на кнопке» не было никогда:
        //   1) дотянулись до точки;
        //   2) упёрлись в геометрию и перестали приближаться (крюк на потолке/стене);
        //   3) истекло максимальное время подтягивания (страховка).
        bool reached = distance <= Cfg.pullPassDistance;
        bool stalled = distance > _pullLastDistance - 0.005f;
        _pullStallTime = stalled ? _pullStallTime + dt : 0f;
        _pullLastDistance = distance;

        if (reached || _pullStallTime > Cfg.pullStallTime || _pullTime > Cfg.pullMaxDuration)
            PassThrough(directionToAnchor);
    }

    /// <summary>Прокид через точку зацепа: сохраняем направление троса и часть скорости.</summary>
    void PassThrough(Vector2 directionToAnchor)
    {
        Vector2 exitVelocity =
            directionToAnchor * (Cfg.pullSpeed * Cfg.pullExitSpeedMultiplier) +
            M.Up * Cfg.pullExitUpBoost;

        M.Velocity = exitVelocity;

        // фаза инерции: скорость не гасится воздушным торможением, но рывок/прыжок доступны
        C.SetMomentum(Cfg.pullExitMomentum);

        To(PlayerStateId.Normal);
    }

    // ------------------------------------------------------------------ выходы

    void Release()
    {
        if (!_pulling)
            M.Velocity *= Cfg.swingReleaseBoost;

        To(PlayerStateId.Normal);
    }

    /// <summary>Досрочный выход из подтяжки: подскок вверх + остаток тяги к точке.</summary>
    void PullJump(Vector2 directionToAnchor)
    {
        C.ConsumeJumpBuffer();
        C.ResetCoyote();

        M.Velocity =
            M.Up * PlayerMovementConfig.VelocityForHeight(Cfg.pullJumpHeight, M.GravityMagnitude) +
            directionToAnchor * (Cfg.pullSpeed * 0.35f);

        C.AirJumpUsed = false;
        C.RaiseJumped(false);
        To(PlayerStateId.Normal);
    }
}
