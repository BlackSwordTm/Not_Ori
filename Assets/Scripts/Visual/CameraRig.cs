using UnityEngine;

/// <summary>
/// Камера-следопыт: плавное следование с упреждением по скорости, ограничение границами
/// биома и тряска. Отдельный синглтон, чтобы эффекты могли тряхнуть камеру одной строкой.
/// </summary>
public class CameraRig : MonoBehaviour
{
    public static CameraRig Instance { get; private set; }

    public Camera Camera { get; private set; }

    Transform _target;
    PlayerMotor _motor;
    Rect _bounds = new Rect(-20f, -20f, 220f, 120f);
    Vector3 _velocity;
    float _shakeAmount;
    float _shakeTime;
    float _shakeDuration;
    Vector2 _lookAhead;
    bool _following = true;

    [SerializeField] float smoothTime = 0.18f;
    [SerializeField] float lookAheadDistance = 1.6f;
    [SerializeField] float lookAheadSmooth = 3.5f;

    public Rect Bounds => _bounds;

    void Awake()
    {
        Instance = this;
        Camera = GetComponent<Camera>();
        if (Camera == null)
            Camera = Camera.main;

        if (Camera != null)
            Camera.orthographic = true;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Follow(Transform target)
    {
        _target = target;
        _motor = target != null ? target.GetComponent<PlayerMotor>() : null;
        _following = true;
    }

    public void SetBounds(Rect bounds)
    {
        _bounds = bounds;
        _following = _target != null;
    }

    public void SetFollowing(bool value) => _following = value;

    public void SnapTo(Vector2 position)
    {
        _velocity = Vector3.zero;
        _lookAhead = Vector2.zero;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        ClampToBounds();
    }

    public void Shake(float amount, float duration = 0.25f)
    {
        if (!SettingsStore.CameraShake)
            return;

        if (amount > _shakeAmount || _shakeTime <= 0f)
        {
            _shakeAmount = amount;
            _shakeDuration = Mathf.Max(0.05f, duration);
            _shakeTime = _shakeDuration;
        }
    }

    void LateUpdate()
    {
        if (Camera == null)
            return;

        float dt = Time.unscaledDeltaTime;

        Vector2 desired = transform.position;

        if (_following && _target != null)
        {
            Vector2 targetVelocity = _motor != null ? _motor.Velocity : Vector2.zero;
            Vector2 look = new Vector2(
                Mathf.Clamp(targetVelocity.x / 8f, -1f, 1f) * lookAheadDistance,
                Mathf.Clamp(targetVelocity.y / 12f, -1f, 1f) * lookAheadDistance * 0.45f);

            _lookAhead = Vector2.Lerp(_lookAhead, look, 1f - Mathf.Exp(-lookAheadSmooth * dt));

            desired = (Vector2)_target.position + new Vector2(0f, 2.0f) + _lookAhead;
        }

        Vector3 current = transform.position;
        Vector3 smoothed = Vector3.SmoothDamp(
            new Vector3(current.x, current.y, 0f),
            new Vector3(desired.x, desired.y, 0f),
            ref _velocity, smoothTime, Mathf.Infinity, dt);

        Vector2 shake = Vector2.zero;
        if (_shakeTime > 0f)
        {
            _shakeTime -= dt;
            float k = Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration));
            float strength = _shakeAmount * k * k;
            shake = new Vector2(
                (Mathf.PerlinNoise(Time.unscaledTime * 38f, 0.2f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(0.7f, Time.unscaledTime * 41f) - 0.5f) * 2f) * strength;
        }

        transform.position = new Vector3(smoothed.x + shake.x, smoothed.y + shake.y, current.z);
        ClampToBounds();

        // тряска не должна «уезжать» за границы — возвращаем внутрь
        if (shake.sqrMagnitude > 0.0001f)
        {
            Vector3 clamped = transform.position;
            clamped.x = Mathf.Clamp(clamped.x, _bounds.xMin + HalfWidth, _bounds.xMax - HalfWidth);
            clamped.y = Mathf.Clamp(clamped.y, _bounds.yMin + HalfHeight, _bounds.yMax - HalfHeight);
            transform.position = clamped;
        }
    }

    void ClampToBounds()
    {
        if (Camera == null)
            return;

        float halfH = Camera.orthographicSize;
        float halfW = halfH * Camera.aspect;

        Vector3 p = transform.position;
        float minX = _bounds.xMin + halfW;
        float maxX = _bounds.xMax - halfW;
        float minY = _bounds.yMin + halfH;
        float maxY = _bounds.yMax - halfH;

        p.x = minX <= maxX ? Mathf.Clamp(p.x, minX, maxX) : _bounds.center.x;
        p.y = minY <= maxY ? Mathf.Clamp(p.y, minY, maxY) : _bounds.center.y;
        transform.position = p;
    }

    float HalfWidth => Camera != null ? Camera.orthographicSize * Camera.aspect : 12f;
    float HalfHeight => Camera != null ? Camera.orthographicSize : 7f;
}
