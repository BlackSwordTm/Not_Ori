using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// «Отклик» (Bash) — ключевая механика проекта. Захват врага/снаряда, замедление времени,
/// прицеливание и отскок: игрок летит в выбранном направлении, цель — в противоположном.
/// Восстанавливает воздушные заряды (двойной прыжок, рывок), поэтому Bash — «отмычка»
/// для головоломок и связок перемещения.
///
/// Управление: кнопку удерживаем — время замедляется, прицел можно КРУТИТЬ
/// (мышью по курсору или стиком/WASD), отпускание — отскок.
/// Прицел поворачивается плавно (bashAimRotateSpeed), поэтому направление можно
/// подкрутить в любой угол, а не только в 8 сторон.
/// Без ввода прицел остаётся там, куда его повернули (по умолчанию — «от цели к игроку»).
/// </summary>
public class BashState : PlayerStateBase
{
    IBashable _target;
    Vector2 _aim;
    float _aimAngleDeg;
    float _startRealtime;

    bool _mouseAiming;
    Vector2 _mouseStart;
    Camera _camera;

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

        // стартовое направление — от цели к игроку (как в Ori)
        Vector2 away = M.Position - _target.BashPosition;
        _aim = away.sqrMagnitude > 0.001f ? away.normalized : M.Up;
        _aimAngleDeg = DirectionToAngle(_aim);

        // прицел мышью включается только если игрок реально шевельнул курсором
        _mouseAiming = false;
        _mouseStart = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        _camera = Camera.main;

        C.ShowRope(true, M.Position, _target.BashPosition);
        C.ShowAim(true, M.Position, _aim, 3.5f);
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

        // ----- «крутим» прицел -----
        float desiredAngle = ResolveDesiredAngle(out bool instant);

        if (instant)
        {
            // мышь — абсолютное указание: доводим стрелку точно на курсор без лага
            _aimAngleDeg = desiredAngle;
        }
        else
        {
            // стик/клавиши — плавный поворот: стрелка «крутится», угол можно подобрать точнее,
            // чем 8 направлений (короткое нажатие = небольшой поворот).
            _aimAngleDeg = Mathf.MoveTowardsAngle(
                _aimAngleDeg, desiredAngle, Cfg.bashAimRotateSpeed * Time.unscaledDeltaTime);
        }

        _aim = AngleToDirection(_aimAngleDeg);

        if (Mathf.Abs(_aim.x) > 0.1f)
            C.FacingRight = _aim.x > 0f;

        // игрок «заморожен» на время прицеливания
        M.Velocity = Vector2.zero;

        C.ShowRope(true, M.Position, _target.BashPosition);
        C.ShowAim(true, M.Position, _aim, 3.5f);

        bool timeIsUp = Time.unscaledTime - _startRealtime > Cfg.bashMaxAimSeconds;
        if (!C.BashHeld || timeIsUp)
            Execute();
    }

    /// <summary>Куда игрок хочет направить отскок прямо сейчас.</summary>
    /// <param name="instant">true — угол нужно применить сразу (мышь), false — плавно довернуть.</param>
    float ResolveDesiredAngle(out bool instant)
    {
        instant = false;

        // 1) мышь: целимся в мировую точку курсора
        if (Cfg.bashAimUseMouse)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 mousePosition = mouse.position.ReadValue();

                if (!_mouseAiming)
                {
                    float deadPixels = Cfg.bashAimMouseDeadPixels;
                    if ((mousePosition - _mouseStart).sqrMagnitude > deadPixels * deadPixels)
                        _mouseAiming = true;
                }

                if (_mouseAiming)
                {
                    if (_camera == null)
                        _camera = Camera.main;

                    if (_camera != null)
                    {
                        Vector3 screenPoint = new Vector3(mousePosition.x, mousePosition.y, -_camera.transform.position.z);
                        Vector2 worldPoint = _camera.ScreenToWorldPoint(screenPoint);
                        Vector2 direction = worldPoint - M.Position;

                        if (direction.sqrMagnitude > 0.25f)   // курсор ближе 0.5 юнита — игнорируем
                        {
                            instant = true;
                            return DirectionToAngle(direction);
                        }
                    }
                }
            }
        }

        // 2) стик / WASD
        if (C.MoveInput.sqrMagnitude > 0.09f)
            return DirectionToAngle(C.MoveInput);

        // 3) ввода нет — прицел держится на месте
        return _aimAngleDeg;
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

        if (C.Health != null)
            C.Health.SpendEnergy(C.Health.BashCost);

        C.RaiseBashed(target, direction);
        C.ResetAirAbilities();
        C.SetInputLock(Cfg.bashRecoverTime);

        if (Mathf.Abs(direction.x) > 0.1f)
            C.FacingRight = direction.x > 0f;

        To(PlayerStateId.Normal);        // Exit вернёт мировое время
        C.PlayHitstop(0.35f, 0.05f);     // короткая «заморозка кадра» после отскока
    }

    static float DirectionToAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    static Vector2 AngleToDirection(float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
    }
}
