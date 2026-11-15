using UnityEngine;

/// <summary>
/// «Отклик» (Bash) — ключевая механика проекта. Захват врага/снаряда, замедление времени,
/// прицеливание и отскок: игрок летит в выбранном направлении, цель — в противоположном.
/// Восстанавливает воздушные заряды (двойной прыжок, рывок), поэтому Bash — «отмычка»
/// для головоломок и связок перемещения.
///
/// Логика: кнопку удерживаем и целимся стиком/клавишами, отпускание — отскок.
/// Без ввода цель летит обратно «от игрока к цели».
/// </summary>
public class BashState : PlayerStateBase
{
    IBashable _target;
    Vector2 _aim;
    float _startRealtime;

    public BashState(PlayerController controller) : base(controller) { }

    public override PlayerStateId Id => PlayerStateId.Bash;

    public override void Enter()
    {
        _target = C.PendingBashTarget;
        C.PendingBashTarget = null;
        C.RaiseGlide(false);

        if (_target == null || !_target.CanBash)
        {
            To(PlayerStateId.Normal);
            return;
        }

        _startRealtime = Time.unscaledTime;
        M.Velocity = Vector2.zero;

        // замедляем мир на время прицеливания
        C.PlaySlowMotion(Cfg.bashSlowMoScale);

        Vector2 away = M.Position - _target.BashPosition;
        _aim = away.sqrMagnitude > 0.001f ? away.normalized : M.Up;

        C.ShowRope(true, M.Position, _target.BashPosition);
        C.ShowAim(true, M.Position, _aim, 3f);
    }

    public override void Exit()
    {
        C.StopSlowMotion();
        C.ShowRope(false, Vector2.zero, Vector2.zero);
        C.ShowAim(false, Vector2.zero, Vector2.zero, 0f);
    }

    public override void FixedTick(float dt)
    {
        // цель исчезла/стала недоступной — аборт
        if (_target == null || !_target.CanBash)
        {
            To(PlayerStateId.Normal);
            return;
        }

        if (C.MoveInput.sqrMagnitude > 0.09f)
        {
            _aim = C.MoveInput.normalized;
            if (Mathf.Abs(_aim.x) > 0.1f)
                C.FacingRight = _aim.x > 0f;
        }

        // игрок «заморожен» на время прицеливания
        M.Velocity = Vector2.zero;

        C.ShowRope(true, M.Position, _target.BashPosition);
        C.ShowAim(true, M.Position, _aim, 3f);

        bool timeIsUp = Time.unscaledTime - _startRealtime > Cfg.bashMaxAimSeconds;
        if (!C.BashHeld || timeIsUp)
            Execute();
    }

    void Execute()
    {
        IBashable target = _target;
        if (target == null)
        {
            To(PlayerStateId.Normal);
            return;
        }

        Vector2 direction = _aim.sqrMagnitude > 0.04f
            ? _aim.normalized
            : (M.Position - target.BashPosition).normalized;

        // игрок — в выбранном направлении
        M.Velocity = direction * Cfg.bashLaunchSpeed;

        // цель — в противоположном
        target.OnBashed(-direction, Cfg.bashThrowSpeed);

        C.RaiseBashed(target, direction);
        C.ResetAirAbilities();
        C.SetInputLock(Cfg.bashRecoverTime);

        if (Mathf.Abs(direction.x) > 0.1f)
            C.FacingRight = direction.x > 0f;

        To(PlayerStateId.Normal);        // Exit вернёт мировое время
        C.PlayHitstop(0.35f, 0.05f);     // короткая «заморозка кадра» после отскока
    }
}
