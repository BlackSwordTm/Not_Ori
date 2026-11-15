using UnityEngine;

/// <summary>
/// «Мотор» персонажа: единственное место, которое трогает Rigidbody2D и знает про
/// направление гравитации. Все механики работают в локальных осях мотора
/// (Up — «вверх» по гравитации, Right — поперёк), поэтому антигравитационные зоны
/// и перевёрнутый мир работают без изменений в логике прыжков/рывка/лазания.
///
/// Физика тела: Dynamic Rigidbody2D, gravityScale = 0 (гравитация применяется вручную из
/// PhysicsWorld), freezeRotation, Continuous. Движение задаётся скоростью, а не силами —
/// так контроллер остаётся предсказуемым и «отзывчивым» (как в Ori).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMotor : MonoBehaviour
{
    /// <summary>Информация о поверхности под/сбоку от игрока.</summary>
    public struct SurfaceInfo
    {
        public bool Hit;
        public Collider2D Collider;
        public Vector2 Normal;
        public float Distance;
        public SurfaceModifier Modifier;
        public ClimbableSurface Climbable;
    }

    [SerializeField] PlayerMovementConfig config;

    Rigidbody2D _rb;
    BoxCollider2D _col;
    readonly RaycastHit2D[] _hits = new RaycastHit2D[12];
    ContactFilter2D _filter = new ContactFilter2D { useTriggers = false };

    public PlayerMovementConfig Config => config;
    public Rigidbody2D Body => _rb;
    public BoxCollider2D Collider => _col;

    public Vector2 Position => _rb != null ? _rb.position : (Vector2)transform.position;

    public Vector2 Velocity
    {
        get => _rb != null ? _rb.linearVelocity : Vector2.zero;
        set { if (_rb != null) _rb.linearVelocity = value; }
    }

    /// <summary>Гравитация в текущей точке мира (с учётом зон).</summary>
    public Vector2 Gravity { get; private set; }
    /// <summary>Локальный «верх» — противоположность гравитации.</summary>
    public Vector2 Up { get; private set; }
    /// <summary>Локальный «вправо» — перпендикуляр к <see cref="Up"/>.</summary>
    public Vector2 Right { get; private set; }
    public float GravityMagnitude => Gravity.magnitude;

    public bool IsGrounded { get; private set; }
    public SurfaceInfo Ground { get; private set; }
    public SurfaceInfo WallRight { get; private set; }
    public SurfaceInfo WallLeft { get; private set; }
    public bool AnyWallHit => WallRight.Hit || WallLeft.Hit;

    /// <summary>Сколько времени прошло с последнего касания земли.</summary>
    public float TimeSinceGrounded { get; private set; }

    // ------------------------------------------------------------------ настройка

    /// <summary>Инициализация мотора. Вызывается контроллером до первого шага физики.</summary>
    public void Configure(PlayerMovementConfig movementConfig)
    {
        if (movementConfig != null)
            config = movementConfig;

        if (_rb == null)
            _rb = GetComponent<Rigidbody2D>();

        if (_col == null)
            _col = GetComponent<BoxCollider2D>();

        if (_col == null)
        {
            _col = gameObject.AddComponent<BoxCollider2D>();
            _col.size = new Vector2(0.7f, 1.2f);
        }

        // Тело полностью управляется кодом: гравитация из PhysicsWorld, трения нет.
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.linearDamping = 0f;
        _rb.angularDamping = 0f;
        _rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        // триггеры (зоны, потоки) не должны считаться «землёй»
        _filter = new ContactFilter2D { useTriggers = false };
        _filter.SetLayerMask(PlayerLayers.StandMask);

        // нулевое трение: движением управляет код, трение движка только мешает
        if (_col.sharedMaterial == null)
        {
            _col.sharedMaterial = new PhysicsMaterial2D("PlayerFrictionless")
            {
                friction = 0f,
                bounciness = 0f,
                hideFlags = HideFlags.DontSave
            };
        }

        RecomputeAxes();
    }

    void RecomputeAxes()
    {
        Gravity = PhysicsWorld.GetGravity(Position);
        if (Gravity.sqrMagnitude < 0.0001f)
            Gravity = PhysicsWorld.Gravity;

        Up = (-Gravity).normalized;
        Right = new Vector2(Up.y, -Up.x);
    }

    // ------------------------------------------------------------------ сенсоры

    /// <summary>Обновляет оси, землю и стены. Вызывается один раз за физический шаг ДО логики состояний.</summary>
    public void TickSensors(float dt)
    {
        RecomputeAxes();

        Ground = ProbeGround();
        IsGrounded = Ground.Hit && VerticalVelocity <= 0.5f;

        WallRight = ProbeWall(Right);
        WallLeft = ProbeWall(-Right);

        TimeSinceGrounded = IsGrounded ? 0f : TimeSinceGrounded + dt;
    }

    SurfaceInfo ProbeGround()
    {
        SurfaceInfo info = default;
        if (config == null || _col == null)
            return info;

        Bounds b = _col.bounds;
        Vector2 size = new Vector2(
            Mathf.Max(0.01f, b.size.x - 0.06f),
            Mathf.Max(0.01f, b.size.y - 0.04f));

        int count = Physics2D.BoxCast(
            b.center, size, 0f, -Up, _filter, _hits, config.groundProbeDistance);

        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = _hits[i];
            if (hit.collider == null || hit.collider == _col || hit.collider.isTrigger)
                continue;
            // нормаль должна «смотреть на игрока», иначе это стена, а не пол
            if (Vector2.Dot(hit.normal, Up) < 0.6f)
                continue;
            if (hit.distance >= bestDistance)
                continue;

            bestDistance = hit.distance;
            info = new SurfaceInfo
            {
                Hit = true,
                Collider = hit.collider,
                Normal = hit.normal,
                Distance = hit.distance,
                Modifier = hit.collider.GetComponentInParent<SurfaceModifier>(),
                Climbable = hit.collider.GetComponentInParent<ClimbableSurface>()
            };
        }

        return info;
    }

    SurfaceInfo ProbeWall(Vector2 direction)
    {
        SurfaceInfo info = default;
        if (config == null || _col == null)
            return info;

        Bounds b = _col.bounds;
        Vector2 size = new Vector2(
            Mathf.Max(0.01f, b.size.x - 0.04f),
            Mathf.Max(0.01f, b.size.y - 0.25f));

        int count = Physics2D.BoxCast(
            b.center, size, 0f, direction, _filter, _hits, config.wallProbeDistance);

        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = _hits[i];
            if (hit.collider == null || hit.collider == _col || hit.collider.isTrigger)
                continue;
            // нормаль должна смотреть навстречу направлению луча
            if (Vector2.Dot(hit.normal, direction) > -0.6f)
                continue;
            if (hit.distance >= bestDistance)
                continue;

            bestDistance = hit.distance;
            info = new SurfaceInfo
            {
                Hit = true,
                Collider = hit.collider,
                Normal = hit.normal,
                Distance = hit.distance,
                Modifier = hit.collider.GetComponentInParent<SurfaceModifier>(),
                Climbable = hit.collider.GetComponentInParent<ClimbableSurface>()
            };
        }

        return info;
    }

    // ------------------------------------------------------------------ движение

    public float HorizontalVelocity => Vector2.Dot(Velocity, Right);
    public float VerticalVelocity => Vector2.Dot(Velocity, Up);

    public void SetHorizontalVelocity(float speed)
    {
        Vector2 v = Velocity;
        v += Right * (speed - Vector2.Dot(v, Right));
        Velocity = v;
    }

    public void SetVerticalVelocity(float speed)
    {
        Vector2 v = Velocity;
        v += Up * (speed - Vector2.Dot(v, Up));
        Velocity = v;
    }

    /// <summary>Разгон/торможение по горизонтали с ограничением ускорения.</summary>
    public void MoveHorizontalTowards(float targetSpeed, float acceleration, float dt)
    {
        float next = Mathf.MoveTowards(HorizontalVelocity, targetSpeed, Mathf.Max(0f, acceleration) * dt);
        SetHorizontalVelocity(next);
    }

    /// <summary>Применить гравитацию PhysicsWorld за шаг.</summary>
    public void ApplyGravity(float dt, float multiplier = 1f)
    {
        if (multiplier <= 0f)
            return;
        Velocity += Gravity * (dt * multiplier);
        ClampFallSpeed();
    }

    /// <summary>Ограничить скорость падения (MaxFallSpeed).</summary>
    public void ClampFallSpeed()
    {
        float maxFall = config != null ? config.ResolvedMaxFallSpeed : PhysicsWorld.MaxFallSpeed;
        float downward = -VerticalVelocity;
        if (downward > maxFall)
            SetVerticalVelocity(-maxFall);
    }

    public void SetVelocityRelative(float horizontal, float vertical)
    {
        Velocity = Right * horizontal + Up * vertical;
    }

    public void Teleport(Vector2 position)
    {
        if (_rb == null)
            return;
        _rb.position = position;
        _rb.linearVelocity = Vector2.zero;
    }

    // ------------------------------------------------------------------ отладка

    void OnDrawGizmosSelected()
    {
        if (config == null || !config.drawGizmos || _col == null)
            return;

        Vector2 up = Up.sqrMagnitude > 0.001f ? Up : -(Vector2)PhysicsWorld.Gravity.normalized;
        Vector2 right = new Vector2(up.y, -up.x);
        Bounds b = _col.bounds;

        Vector2 size = new Vector2(Mathf.Max(0.01f, b.size.x - 0.06f), Mathf.Max(0.01f, b.size.y - 0.04f));
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube(b.center - (Vector3)(up * config.groundProbeDistance), size);

        Vector2 wallSize = new Vector2(Mathf.Max(0.01f, b.size.x - 0.04f), Mathf.Max(0.01f, b.size.y - 0.25f));
        Gizmos.color = WallRight.Hit ? Color.cyan : Color.grey;
        Gizmos.DrawWireCube(b.center + (Vector3)(right * config.wallProbeDistance), wallSize);
        Gizmos.color = WallLeft.Hit ? Color.cyan : Color.grey;
        Gizmos.DrawWireCube(b.center - (Vector3)(right * config.wallProbeDistance), wallSize);

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(b.center, Gravity.normalized);
    }
}
