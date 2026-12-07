using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Идентификатор состояния контроллера персонажа.</summary>
public enum PlayerStateId
{
    Normal,
    WallSlide,
    Climb,
    Dash,
    Grapple,
    Bash
}

/// <summary>
/// Оркестратор персонажа: собирает ввод, мотор и состояния, хранит заряды/таймеры
/// способностей и предоставляет публичный API для остальной команды
/// (анимации, звук, уровни, AI).
///
/// Минимальная настройка: на объект игрока добавить только этот компонент —
/// Rigidbody2D, BoxCollider2D, PlayerMotor и PlayerInputReader создаются автоматически.
/// </summary>
[RequireComponent(typeof(PlayerMotor))]
public class PlayerController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] PlayerMovementConfig config;
    [Tooltip("Опционально: корень визуала (спрайт/скелет). Поворачивается вслед за гравитацией.")]
    [SerializeField] Transform visualRoot = null;
    [Tooltip("Опционально: точка респавна. Если пусто — используется стартовая позиция игрока.")]
    [SerializeField] Transform spawnPoint = null;

    [Header("Прогресс")]
    [Tooltip("Разблокированные способности. По умолчанию все — так удобнее тестировать.")]
    [SerializeField] PlayerAbility unlocked = PlayerAbility.All;
    [SerializeField] bool startFacingRight = true;

    // ------------------------------------------------------------------ публичные свойства

    public PlayerMotor Motor { get; private set; }
    public PlayerInputReader InputReader { get; private set; }
    public PlayerMovementConfig Config => config;
    public PlayerAbility Unlocked => unlocked;

    /// <summary>Здоровье/энергия. Назначается компонентом PlayerHealth при создании персонажа.</summary>
    public PlayerHealth Health { get; set; }

    public PlayerStateId StateId { get; private set; }
    public float DeltaTime { get; private set; }

    public Vector2 MoveInput { get; private set; }
    public bool InputLocked => _inputLockTimer > 0f;

    /// <summary>
    /// Идёт «фаза инерции»: горизонтальное торможение не применяется, но способности
    /// (рывок, прыжок, крюк, Bash) доступны. Нужна после прокида крюком и запусков.
    /// </summary>
    public bool HasMomentum => _momentumTimer > 0f;

    public bool JumpHeld => InputReader != null && InputReader.JumpHeld;
    public bool DashHeld => InputReader != null && InputReader.DashHeld;
    public bool GrappleHeld => InputReader != null && InputReader.GrappleHeld;
    public bool BashHeld => InputReader != null && InputReader.BashHeld;

    public bool JumpPressed { get; private set; }
    public bool DashPressed { get; private set; }
    public bool GrapplePressed { get; private set; }
    public bool BashPressed { get; private set; }

    public bool FacingRight { get; set; }
    public float FacingSign => FacingRight ? 1f : -1f;

    /// <summary>Сторона стены, с которой работает игрок: +1 — справа, -1 — слева.</summary>
    public int WallSide { get; set; } = 1;
    public PlayerMotor.SurfaceInfo CurrentWall =>
        WallSide > 0 ? Motor.WallRight : Motor.WallLeft;

    /// <summary>Идёт ли парение (для анимации/звука).</summary>
    public bool IsGliding { get; set; }

    // заряды и таймеры
    public bool JumpBufferActive => _jumpBufferTimer > 0f;
    public float CoyoteTimer => _coyoteTimer;
    public int DashCharges => _dashCharges;
    public float DashCooldownTimer => _dashCooldownTimer;
    public float GrappleCooldownTimer => _grappleCooldownTimer;
    public bool AirJumpUsed { get; set; }

    public bool CanDash => Has(PlayerAbility.Dash) && _dashCharges > 0 && _dashCooldownTimer <= 0f && !InputLocked;
    public bool CanGrapple => Has(PlayerAbility.Grapple) && _grappleCooldownTimer <= 0f;
    public bool CanBash => Has(PlayerAbility.Bash) && !InputLocked &&
                           (Health == null || Health.CanAffordBash);

    public GrappleAnchor PendingAnchor { get; set; }
    public IBashable PendingBashTarget { get; set; }

    public LineRenderer RopeLine { get; private set; }
    public LineRenderer AimLine { get; private set; }

    // ------------------------------------------------------------------ события для команды

    public event Action<PlayerStateId> StateChanged;
    public event Action<bool> Jumped;
    public event Action<Vector2> Dashed;
    public event Action<GrappleAnchor> GrappleAttached;
    public event Action GrappleReleased;
    public event Action<bool> GlideChanged;
    public event Action<IBashable, Vector2> Bashed;
    public event Action<Vector2> Launched;

    // ------------------------------------------------------------------ внутреннее

    readonly Dictionary<PlayerStateId, PlayerStateBase> _states = new Dictionary<PlayerStateId, PlayerStateBase>();
    PlayerStateBase _currentState;

    float _jumpBufferTimer;
    float _coyoteTimer;
    float _dashCooldownTimer;
    float _grappleCooldownTimer;
    float _inputLockTimer;
    float _momentumTimer;
    int _dashCharges;
    Vector2 _spawnPosition;
    Coroutine _hitstop;

    // ------------------------------------------------------------------ жизненный цикл

    public static bool QuietConfigWarning;

    void Awake()
    {
        Motor = GetComponent<PlayerMotor>();
        InputReader = GetComponent<PlayerInputReader>();
        if (InputReader == null)
            InputReader = gameObject.AddComponent<PlayerInputReader>();

        if (config == null)
        {
            config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            if (!QuietConfigWarning)
                Debug.LogWarning("PlayerController: не назначен PlayerMovementConfig, создан временный с настройками по умолчанию.", this);
        }

        Motor.Configure(config);

        FacingRight = startFacingRight;
        _dashCharges = config.maxDashCharges;
        _spawnPosition = spawnPoint != null ? (Vector2)spawnPoint.position : Motor.Position;

        EnsureLineRenderers();
        BuildStates();

        StateId = PlayerStateId.Normal;
        _currentState = _states[PlayerStateId.Normal];
        _currentState.Enter();
    }

    void OnDisable()
    {
        // не оставляем мир в замедлении, если объект выключили во время Bash
        PhysicsWorld.SetWorldTimeScale(1f);
        ShowRope(false, Vector2.zero, Vector2.zero);
        ShowAim(false, Vector2.zero, Vector2.zero, 0f);
    }

    void Update()
    {
        MoveInput = InputReader.Move;

        if (Mathf.Abs(MoveInput.x) > 0.35f)
            FacingRight = MoveInput.x > 0f;

        if (InputReader.ConsumeRespawnPress())
            Respawn();
    }

    void FixedUpdate()
    {
        if (config == null)
            return;

        float dt = PhysicsWorld.GetScaledDeltaTime();
        DeltaTime = dt;

        // 1. забираем защёлкнутые нажатия
        JumpPressed = InputReader.ConsumeJumpPress();
        DashPressed = InputReader.ConsumeDashPress();
        GrapplePressed = InputReader.ConsumeGrapplePress();
        BashPressed = InputReader.ConsumeBashPress();

        // 2. обновляем сенсоры
        Motor.TickSensors(dt);

        // 3. таймеры и заряды
        UpdateTimers(dt);

        // 4. состояние
        _currentState.FixedTick(dt);

        // 5. страховка по скорости падения
        Motor.ClampFallSpeed();

        UpdateVisual();
    }

    void UpdateTimers(float dt)
    {
        // jump buffer
        if (JumpPressed)
            _jumpBufferTimer = config.jumpBufferTime;
        else
            _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);

        // coyote time
        if (Motor.IsGrounded)
            _coyoteTimer = config.coyoteTime;
        else
            _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);

        // восстановление зарядов на земле
        if (Motor.IsGrounded)
        {
            _dashCharges = config.maxDashCharges;
            AirJumpUsed = false;
        }
        else if (Motor.AnyWallHit && config.wallJumpRefillsAirJump && Motor.VerticalVelocity <= 0.1f)
        {
            AirJumpUsed = false;
        }

        _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
        _grappleCooldownTimer = Mathf.Max(0f, _grappleCooldownTimer - dt);
        _inputLockTimer = Mathf.Max(0f, _inputLockTimer - dt);
        _momentumTimer = Mathf.Max(0f, _momentumTimer - dt);
    }

    // ------------------------------------------------------------------ способности и таймеры

    public bool Has(PlayerAbility ability) => (unlocked & ability) == ability;

    public void Unlock(PlayerAbility ability) => unlocked |= ability;

    /// <summary>Полностью заменить набор разблокированных способностей (загрузка сохранения).</summary>
    public void SetAbilities(PlayerAbility abilities) => unlocked = abilities;

    /// <summary>Настройка при создании из кода (GameBootstrap): конфиг, способности, визуал, спавн.</summary>
    public void ConfigureRuntime(PlayerMovementConfig movementConfig, PlayerAbility abilities,
        Transform visual, Vector2 spawn)
    {
        if (movementConfig != null)
        {
            config = movementConfig;
            Motor.Configure(movementConfig);
        }

        unlocked = abilities;
        _dashCharges = config != null ? config.maxDashCharges : _dashCharges;

        if (visual != null)
            visualRoot = visual;

        _spawnPosition = spawn;
        FacingRight = startFacingRight;
    }

    /// <summary>Точка возрождения (Духовный Колодец).</summary>
    public void SetSpawnPoint(Vector2 position) => _spawnPosition = position;

    /// <summary>Телепорт без эффектов — для загрузки/возрождения.</summary>
    public void TeleportAndReset(Vector2 position)
    {
        Motor.Teleport(position);
        Motor.Velocity = Vector2.zero;
        ResetAirAbilities();
        ConsumeJumpBuffer();
        ResetCoyote();
        IsGliding = false;
        if (StateId != PlayerStateId.Normal)
            RequestState(PlayerStateId.Normal);
    }

    public void ConsumeJumpBuffer() => _jumpBufferTimer = 0f;

    public void ResetCoyote() => _coyoteTimer = 0f;

    /// <summary>Снять блокировку управления (после смерти/возрождения).</summary>
    public void ClearInputLock() => _inputLockTimer = 0f;

    public void SetInputLock(float seconds)
    {
        if (seconds <= 0f)
            _inputLockTimer = 0f;
        else
            _inputLockTimer = Mathf.Max(_inputLockTimer, seconds);
    }

    /// <summary>
    /// Фаза инерции: воздушное торможение не гасит горизонтальную скорость,
    /// но рывок/прыжок/крюк/Bash остаются доступны (в отличие от <see cref="SetInputLock"/>).
    /// </summary>
    public void SetMomentum(float seconds) => _momentumTimer = Mathf.Max(_momentumTimer, seconds);

    public void ConsumeDashCharge()
    {
        _dashCharges = Mathf.Max(0, _dashCharges - 1);
        _dashCooldownTimer = config.dashCooldown;
    }

    public void StartGrappleCooldown() => _grappleCooldownTimer = config.grappleCooldown;

    /// <summary>Восстановить воздушные заряды (двойной прыжок, рывок). Используется Bash, батутом, крюком.</summary>
    public void ResetAirAbilities()
    {
        AirJumpUsed = false;
        _dashCharges = config.maxDashCharges;
        _dashCooldownTimer = 0f;
    }

    // ------------------------------------------------------------------ состояния

    public void RequestState(PlayerStateId id)
    {
        if (_currentState != null && StateId == id)
            return;

        if (!_states.TryGetValue(id, out PlayerStateBase next))
        {
            Debug.LogError($"PlayerController: состояние {id} не зарегистрировано.", this);
            return;
        }

        _currentState?.Exit();
        StateId = id;
        _currentState = next;
        _currentState.Enter();

        // Enter мог сразу перевести в другое состояние (например, крюк без цели)
        if (StateId == id)
            StateChanged?.Invoke(id);
    }

    void BuildStates()
    {
        _states[PlayerStateId.Normal] = new NormalState(this);
        _states[PlayerStateId.WallSlide] = new WallSlideState(this);
        _states[PlayerStateId.Climb] = new ClimbState(this);
        _states[PlayerStateId.Dash] = new DashState(this);
        _states[PlayerStateId.Grapple] = new GrappleState(this);
        _states[PlayerStateId.Bash] = new BashState(this);
    }

    // ------------------------------------------------------------------ публичный API для команды

    /// <summary>
    /// Внешний запуск (восходящий поток, батут, пинок врага). Задаёт скорость и ненадолго
    /// блокирует управление, чтобы импульс не «съедался» контроллером.
    /// </summary>
    public void ApplyLaunch(Vector2 velocity, float controlLockSeconds = 0.15f)
    {
        Motor.Velocity = velocity;
        ResetAirAbilities();
        ConsumeJumpBuffer();
        ResetCoyote();
        IsGliding = false;
        SetInputLock(controlLockSeconds);

        if (StateId != PlayerStateId.Normal)
            RequestState(PlayerStateId.Normal);

        Launched?.Invoke(velocity);
    }

    public void Respawn()
    {
        Motor.Teleport(_spawnPosition);
        ResetAirAbilities();
        ConsumeJumpBuffer();
        ResetCoyote();
        PhysicsWorld.SetWorldTimeScale(1f);
        if (StateId != PlayerStateId.Normal)
            RequestState(PlayerStateId.Normal);
    }

    /// <summary>Замедлить мир (прицеливание Bash).</summary>
    public void PlaySlowMotion(float scale) => PhysicsWorld.SetWorldTimeScale(scale);

    public void StopSlowMotion() => PhysicsWorld.SetWorldTimeScale(1f);

    /// <summary>Короткая «заморозка кадра» после удара/отскока.</summary>
    public void PlayHitstop(float scale, float realDuration)
    {
        if (_hitstop != null)
            StopCoroutine(_hitstop);
        _hitstop = StartCoroutine(HitstopRoutine(scale, realDuration));
    }

    IEnumerator HitstopRoutine(float scale, float duration)
    {
        PhysicsWorld.SetWorldTimeScale(scale);
        yield return new WaitForSecondsRealtime(duration);
        PhysicsWorld.SetWorldTimeScale(1f);
        _hitstop = null;
    }

    // поднятие событий (события C# можно вызывать только внутри класса-владельца)
    public void RaiseJumped(bool fromGround) => Jumped?.Invoke(fromGround);
    public void RaiseDashed(Vector2 direction) => Dashed?.Invoke(direction);
    public void RaiseGrappleAttached(GrappleAnchor anchor) => GrappleAttached?.Invoke(anchor);
    public void RaiseGrappleReleased() => GrappleReleased?.Invoke();
    public void RaiseGlide(bool active)
    {
        if (IsGliding == active)
            return;
        IsGliding = active;
        GlideChanged?.Invoke(active);
    }
    public void RaiseBashed(IBashable target, Vector2 direction) => Bashed?.Invoke(target, direction);

    // ------------------------------------------------------------------ визуал

    void UpdateVisual()
    {
        if (visualRoot == null)
            return;

        // поворачиваем визуал вслед за гравитацией (антигравитационные зоны)
        float angle = Mathf.Atan2(Motor.Up.y, Motor.Up.x) * Mathf.Rad2Deg - 90f;
        visualRoot.rotation = Quaternion.Euler(0f, 0f, angle);

        Vector3 scale = visualRoot.localScale;
        scale.x = Mathf.Abs(scale.x) * FacingSign;
        visualRoot.localScale = scale;
    }

    void EnsureLineRenderers()
    {
        RopeLine = CreateLineRenderer("Rope", new Color(0.95f, 0.9f, 0.65f));
        AimLine = CreateLineRenderer("Aim", new Color(0.45f, 0.9f, 1f));
    }

    LineRenderer CreateLineRenderer(string lineName, Color color)
    {
        GameObject go = new GameObject(lineName);
        go.transform.SetParent(transform, false);

        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = 0;
        line.startWidth = config.ropeWidth;
        line.endWidth = config.ropeWidth;
        line.numCapVertices = 2;
        line.textureMode = LineTextureMode.Stretch;
        line.alignment = LineAlignment.View;
        line.sortingOrder = 20;
        line.startColor = color;
        line.endColor = color;
        line.enabled = false;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            Material material = new Material(shader) { hideFlags = HideFlags.DontSave };
            material.color = color;
            line.material = material;
        }

        return line;
    }

    public void ShowRope(bool visible, Vector2 from, Vector2 to)
    {
        if (RopeLine == null)
            return;

        if (!visible)
        {
            RopeLine.enabled = false;
            RopeLine.positionCount = 0;
            return;
        }

        RopeLine.enabled = true;
        RopeLine.positionCount = 2;
        RopeLine.SetPosition(0, from);
        RopeLine.SetPosition(1, to);
    }

    public void ShowAim(bool visible, Vector2 from, Vector2 direction, float length)
    {
        if (AimLine == null)
            return;

        if (!visible)
        {
            AimLine.enabled = false;
            AimLine.positionCount = 0;
            return;
        }

        AimLine.enabled = true;
        AimLine.positionCount = 2;
        AimLine.SetPosition(0, from);
        AimLine.SetPosition(1, from + direction.normalized * length);
    }

    void OnDrawGizmos()
    {
        if (config == null || !config.drawGizmos)
            return;

        if (Motor != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(Motor.Position, config.grappleRange);
        }
    }
}
