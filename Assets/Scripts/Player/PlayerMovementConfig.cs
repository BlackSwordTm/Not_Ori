using UnityEngine;

/// <summary>
/// Все настройки перемещения персонажа в одном ассете. Числа настраиваются геймдизайнером без кода.
/// Высота прыжка задаётся В ЮНИТАХ (а не «скоростью»), поэтому левел-дизайнер может точно
/// проектировать проходимые платформы. Скорость выводится из физики: v = sqrt(2 * g * h).
/// </summary>
[CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Not Ori/Player Movement Config", order = 0)]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("Бег и воздух")]
    [Tooltip("Максимальная скорость бега, юнитов/сек.")]
    public float runSpeed = 8f;
    [Tooltip("Ускорение на земле, юнитов/сек^2.")]
    public float groundAcceleration = 90f;
    [Tooltip("Торможение на земле, юнитов/сек^2.")]
    public float groundDeceleration = 110f;
    [Tooltip("Ускорение в воздухе, юнитов/сек^2.")]
    public float airAcceleration = 55f;
    [Tooltip("Торможение в воздухе, юнитов/сек^2.")]
    public float airDeceleration = 30f;
    [Tooltip("Предельная скорость падения, если не используется PhysicsWorld.MaxFallSpeed.")]
    public float maxFallSpeed = 30f;
    [Tooltip("Брать предельную скорость падения из PhysicsWorld.MaxFallSpeed (единый источник правды).")]
    public bool usePhysicsWorldMaxFallSpeed = true;

    [Header("Пробы (сенсоры)")]
    [Tooltip("Насколько далеко вниз проверяем землю, юнитов.")]
    public float groundProbeDistance = 0.08f;
    [Tooltip("Насколько далеко в стороны проверяем стены, юнитов.")]
    public float wallProbeDistance = 0.06f;
    [Tooltip("Сколько секунд после схода с края можно прыгнуть (coyote time).")]
    public float coyoteTime = 0.1f;
    [Tooltip("Сколько секунд запоминается нажатие прыжка до приземления (jump buffer).")]
    public float jumpBufferTime = 0.12f;

    [Header("Прыжок")]
    [Tooltip("Высота обычного прыжка в юнитах.")]
    public float jumpHeight = 3.2f;
    [Tooltip("Множитель высоты двойного прыжка.")]
    public float doubleJumpHeightFactor = 0.85f;
    [Tooltip("Доля высоты, которая остаётся, если отпустить кнопку прыжка сразу (variable jump height).")]
    [Range(0f, 1f)] public float jumpReleaseHeightFactor = 0.45f;

    [Header("Рывок")]
    [Tooltip("Количество зарядов рывка (как в Ori: 2).")]
    public int maxDashCharges = 2;
    [Tooltip("Скорость рывка, юнитов/сек.")]
    public float dashSpeed = 24f;
    [Tooltip("Длительность рывка, сек.")]
    public float dashDuration = 0.16f;
    [Tooltip("Минимальная пауза между рывками, сек.")]
    public float dashCooldown = 0.08f;
    [Tooltip("Какая доля скорости рывка остаётся после его окончания.")]
    public float dashExitSpeedMultiplier = 0.7f;
    [Tooltip("Множитель гравитации во время рывка (0 — рывок отменяет гравитацию).")]
    public float dashGravityMultiplier = 0f;

    [Header("Стена и лазание")]
    [Tooltip("Скорость скольжения по стене, юнитов/сек.")]
    public float wallSlideSpeed = 6.5f;
    [Tooltip("Скользить только если игрок держит направление в стену.")]
    public bool wallSlideRequiresHold = true;
    [Tooltip("Высота прыжка от стены в юнитах.")]
    public float wallJumpHeight = 3.4f;
    [Tooltip("Горизонтальная скорость отталкивания от стены, юнитов/сек.")]
    public float wallJumpSideSpeed = 9f;
    [Tooltip("Сколько секунд после прыжка со стены игнорировать ввод по горизонтали.")]
    public float wallJumpLockTime = 0.12f;
    [Tooltip("При прыжке от стены восстанавливать двойной прыжок (по умолчанию выключено, чтобы нельзя было бесконечно забираться по одной стене).")]
    public bool wallJumpRefillsAirJump = false;
    [Tooltip("Скорость лазания по помеченной поверхности, юнитов/сек.")]
    public float climbSpeed = 4f;
    [Tooltip("С какой силой прижиматься к стене при лазании.")]
    public float climbStickSpeed = 1.5f;
    [Tooltip("Высота прыжка с лазаемой поверхности в юнитах.")]
    public float climbJumpHeight = 3.4f;

    [Header("Парение")]
    [Tooltip("Скорость падения при парении, юнитов/сек.")]
    public float glideFallSpeed = 5f;
    [Tooltip("Максимальная горизонтальная скорость при парении.")]
    public float glideHorizontalSpeed = 6.5f;
    [Tooltip("Ускорение по горизонтали при парении.")]
    public float glideAcceleration = 30f;
    [Tooltip("Минимальная скорость падения, при которой включается парение.")]
    public float glideMinFallSpeed = 1.5f;

    [Header("Крюк-кошка")]
    [Tooltip("Дальность поиска точки зацепа, юнитов.")]
    public float grappleRange = 12f;
    [Tooltip("Максимальная длина троса, юнитов.")]
    public float ropeMaxLength = 14f;
    [Tooltip("Ускорение раскачки от ввода, юнитов/сек^2.")]
    public float swingPumpAcceleration = 26f;
    [Tooltip("Множитель гравитации на тросе (1 — обычная).")]
    public float swingGravityMultiplier = 1f;
    [Tooltip("Затухание скорости при раскачке (0 — нет).")]
    [Range(0f, 1f)] public float swingDamping = 0.1f;
    [Tooltip("Множитель скорости после отпускания крюка (отцепление от раскачки).")]
    public float swingReleaseBoost = 1.08f;
    [Tooltip("Предельная скорость на тросе, юнитов/сек.")]
    public float swingMaxSpeed = 28f;
    [Tooltip("Скорость подтягивания к точке, юнитов/сек.")]
    public float pullSpeed = 20f;
    [Tooltip("Расстояние до точки, на котором трос не останавливает игрока, а протаскивает дальше (прокид).")]
    public float pullPassDistance = 0.4f;
    [Tooltip("Какая доля скорости подтягивания остаётся после прокида. 1.0 — без потери скорости (мощный выброс), 0.7 — спокойнее.")]
    public float pullExitSpeedMultiplier = 1f;
    [Tooltip("Дополнительный «подкидывающий» импульс при прокиде, юнитов/сек (0 — только направление троса).")]
    public float pullExitUpBoost = 0f;
    [Tooltip("Сколько секунд после прокида игрок летит по инерции: воздушное торможение не гасит скорость (рывок и прыжок при этом доступны).")]
    public float pullExitMomentum = 0.25f;
    [Tooltip("Если игрок перестал приближаться к точке (упёрся в геометрию) дольше этого времени — прокид всё равно срабатывает, сек.")]
    public float pullStallTime = 0.15f;
    [Tooltip("Максимальная длительность подтягивания: страховка от «висения» на крюке, сек.")]
    public float pullMaxDuration = 1.2f;
    [Tooltip("Высота подъёма при досрочном прыжке с троса, юнитов.")]
    public float pullJumpHeight = 3f;
    [Tooltip("Толщина троса (визуал).")]
    public float ropeWidth = 0.06f;
    [Tooltip("Пауза между использованиями крюка, сек.")]
    public float grappleCooldown = 0.15f;

    [Header("Отклик (Bash)")]
    [Tooltip("Радиус захвата цели для отскока, юнитов.")]
    public float bashRange = 7f;
    [Tooltip("Скорость отскока игрока, юнитов/сек.")]
    public float bashLaunchSpeed = 22f;
    [Tooltip("Скорость, с которой отлетает цель, юнитов/сек.")]
    public float bashThrowSpeed = 14f;
    [Tooltip("Масштаб времени мира во время прицеливания.")]
    [Range(0.01f, 1f)] public float bashSlowMoScale = 0.08f;
    [Tooltip("Скорость поворота прицела, градусов/сек. Стрелка «крутится» плавно, а не прыгает по 8 направлениям.")]
    public float bashAimRotateSpeed = 720f;
    [Tooltip("Разрешить прицеливание мышью: направление отскока — на курсор.")]
    public bool bashAimUseMouse = true;
    [Tooltip("На сколько пикселей нужно сдвинуть мышь, чтобы переключиться на прицел мышью.")]
    public float bashAimMouseDeadPixels = 3f;
    [Tooltip("Сколько реальных секунд можно целиться, прежде чем отскок сработает сам.")]
    public float bashMaxAimSeconds = 4f;
    [Tooltip("Сколько секунд после отскока игнорировать горизонтальный ввод.")]
    public float bashRecoverTime = 0.06f;

    [Header("Отладка")]
    [Tooltip("Рисовать сенсоры и состояние контроллера в Scene view.")]
    public bool drawGizmos = true;

    /// <summary>Предельная скорость падения с учётом глобальных настроек физики.</summary>
    public float ResolvedMaxFallSpeed => usePhysicsWorldMaxFallSpeed ? PhysicsWorld.MaxFallSpeed : maxFallSpeed;

    /// <summary>Скорость, нужная для прыжка на заданную высоту при данной гравитации.</summary>
    public static float VelocityForHeight(float height, float gravityMagnitude)
    {
        float g = Mathf.Max(0.001f, gravityMagnitude);
        return Mathf.Sqrt(2f * g * Mathf.Max(0f, height));
    }
}
