using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ввод персонажа на новом Input System (в проекте включён режим «Input System Package»).
/// Действия создаются кодом, поэтому дополнительный .inputactions-ассет не требуется
/// и мерж-конфликтов с общим InputSystem_Actions.inputactions не будет.
///
/// Раскладка по умолчанию:
///   Движение — WASD / стрелки / левый стик
///   Прыжок   — Space / A (gamepad South)
///   Рывок    — Left Shift / B (gamepad East)
///   Крюк     — E / RB
///   Отклик   — F / ЛКМ / Y (gamepad North)
///   Атака    — J / X (gamepad West)
///   Лечение  — Q / LB
///   Респавн  — R (отладка)
///
/// Нажатия «защёлкиваются» в Update и забираются в FixedUpdate один раз,
/// иначе при нескольких физических шагах за кадр прыжок срабатывал бы дважды.
/// </summary>
public class PlayerInputReader : MonoBehaviour
{
    InputAction _move;
    InputAction _jump;
    InputAction _dash;
    InputAction _grapple;
    InputAction _bash;
    InputAction _attack;
    InputAction _heal;
    InputAction _respawn;

    bool _jumpLatch;
    bool _dashLatch;
    bool _grappleLatch;
    bool _bashLatch;
    bool _attackLatch;
    bool _healLatch;
    bool _respawnLatch;

    /// <summary>Направление движения в мировых координатах (нормализовано, с мёртвой зоной).</summary>
    public Vector2 Move { get; private set; }

    public bool JumpHeld => IsHeld(_jump);
    public bool DashHeld => IsHeld(_dash);
    public bool GrappleHeld => IsHeld(_grapple);
    public bool BashHeld => IsHeld(_bash);
    public bool HealHeld => IsHeld(_heal);

    void Awake()
    {
        BuildActions();
    }

    void OnEnable()
    {
        _move?.Enable();
        _jump?.Enable();
        _dash?.Enable();
        _grapple?.Enable();
        _bash?.Enable();
        _attack?.Enable();
        _heal?.Enable();
        _respawn?.Enable();
    }

    void OnDisable()
    {
        _move?.Disable();
        _jump?.Disable();
        _dash?.Disable();
        _grapple?.Disable();
        _bash?.Disable();
        _attack?.Disable();
        _heal?.Disable();
        _respawn?.Disable();
    }

    void OnDestroy()
    {
        _move?.Dispose();
        _jump?.Dispose();
        _dash?.Dispose();
        _grapple?.Dispose();
        _bash?.Dispose();
        _attack?.Dispose();
        _heal?.Dispose();
        _respawn?.Dispose();
    }

    void Update()
    {
        // --- движение ---
        Vector2 raw = _move.ReadValue<Vector2>();
        Move = ApplyDeadZone(raw);

        // --- защёлкивание нажатий ---
        _jumpLatch |= Pressed(_jump);
        _dashLatch |= Pressed(_dash);
        _grappleLatch |= Pressed(_grapple);
        _bashLatch |= Pressed(_bash);
        _attackLatch |= Pressed(_attack);
        _healLatch |= Pressed(_heal);
        _respawnLatch |= Pressed(_respawn);
    }

    public bool ConsumeJumpPress() => Consume(ref _jumpLatch);
    public bool ConsumeDashPress() => Consume(ref _dashLatch);
    public bool ConsumeGrapplePress() => Consume(ref _grappleLatch);
    public bool ConsumeBashPress() => Consume(ref _bashLatch);
    public bool ConsumeAttackPress() => Consume(ref _attackLatch);
    public bool ConsumeHealPress() => Consume(ref _healLatch);
    public bool ConsumeRespawnPress() => Consume(ref _respawnLatch);

    static bool Consume(ref bool latch)
    {
        if (!latch)
            return false;
        latch = false;
        return true;
    }

    static bool Pressed(InputAction action)
    {
        return action != null && action.enabled && action.WasPressedThisFrame();
    }

    static bool IsHeld(InputAction action)
    {
        return action != null && action.enabled && action.IsPressed();
    }

    /// <summary>Мёртвая зона стика + ограничение длины вектора до 1.</summary>
    static Vector2 ApplyDeadZone(Vector2 raw)
    {
        const float deadZone = 0.2f;
        float magnitude = raw.magnitude;
        if (magnitude <= deadZone)
            return Vector2.zero;

        // плавное «перемапливание» за пределами мёртвой зоны
        float remapped = Mathf.InverseLerp(deadZone, 1f, Mathf.Min(magnitude, 1f));
        return raw.normalized * remapped;
    }

    void BuildActions()
    {
        // ---------- Движение ----------
        _move = new InputAction("Move", InputActionType.Value);
        _move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        _move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        _move.AddBinding("<Gamepad>/leftStick").WithProcessor("stickDeadzone");

        // ---------- Прыжок ----------
        _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        _jump.AddBinding("<Gamepad>/buttonSouth");

        // ---------- Рывок ----------
        _dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
        _dash.AddBinding("<Keyboard>/rightShift");
        _dash.AddBinding("<Gamepad>/buttonEast");

        // ---------- Крюк-кошка ----------
        _grapple = new InputAction("Grapple", InputActionType.Button, "<Keyboard>/e");
        _grapple.AddBinding("<Gamepad>/rightShoulder");

        // ---------- Отклик (Bash) ----------
        _bash = new InputAction("Bash", InputActionType.Button, "<Keyboard>/f");
        _bash.AddBinding("<Mouse>/leftButton");
        _bash.AddBinding("<Gamepad>/buttonNorth");

        // ---------- Атака ----------
        _attack = new InputAction("Attack", InputActionType.Button, "<Keyboard>/j");
        _attack.AddBinding("<Gamepad>/buttonWest");

        // ---------- Лечение ----------
        _heal = new InputAction("Heal", InputActionType.Button, "<Keyboard>/q");
        _heal.AddBinding("<Gamepad>/leftShoulder");

        // ---------- Отладка ----------
        _respawn = new InputAction("Respawn", InputActionType.Button, "<Keyboard>/r");
    }
}
