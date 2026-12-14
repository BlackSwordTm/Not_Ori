using UnityEngine;

/// <summary>Движущаяся платформа (оранжевые платформы на схеме биома).</summary>
public class MovingPlatform : MonoBehaviour
{
    Vector2 _pointA;
    Vector2 _pointB;
    float _speed;
    float _t = 0.5f;
    int _direction = 1;
    Rigidbody2D _body;
    BoxCollider2D _collider;
    Vector2 _lastPosition;
    Vector2 _delta;

    public static MovingPlatform Spawn(Vector2 pointA, Vector2 pointB, float width, float speed, Transform parent = null)
    {
        GameObject go = new GameObject("MovingPlatform");
        go.transform.position = pointA;
        if (parent != null)
            go.transform.SetParent(parent, true);

        MovingPlatform platform = go.AddComponent<MovingPlatform>();
        platform.Build(pointA, pointB, width, speed);
        return platform;
    }

    void Build(Vector2 pointA, Vector2 pointB, float width, float speed)
    {
        _pointA = pointA;
        _pointB = pointB;
        _speed = Mathf.Max(0.1f, speed);

        Vis.Sprite(transform, "Top", ArtLibrary.RoundedRect(64, 14f, 18),
            Palette.Gold, 6, new Vector3(0f, 0.18f, 0f), new Vector2(width, 0.18f), true);
        Vis.Sprite(transform, "Body", ArtLibrary.RoundedRect(64, 14f, 18),
            Palette.Wood, 5, Vector3.zero, new Vector2(width, 0.42f), true);
        Vis.Sprite(transform, "Glow", ArtLibrary.SoftCircle(128, 2.4f),
            Palette.WithAlpha(Palette.Gold, 0.16f), 4, Vector3.zero, new Vector2(width * 1.2f, 1.1f));

        _collider = gameObject.AddComponent<BoxCollider2D>();
        _collider.size = new Vector2(width, 0.42f);
        _collider.usedByEffector = false;

        _body = gameObject.AddComponent<Rigidbody2D>();
        _body.bodyType = RigidbodyType2D.Kinematic;
        _body.interpolation = RigidbodyInterpolation2D.Interpolate;
        _body.simulated = true;

        _lastPosition = transform.position;
    }

    /// <summary>
    /// Восстановить путь после загрузки из сцены-превью. Видимые части и коллайдер уже есть,
    /// приватные поля движения в сцену не сохраняются.
    /// </summary>
    public void Adopt(Vector2 pointA, Vector2 pointB, float speed)
    {
        _pointA = pointA;
        _pointB = pointB;
        _speed = Mathf.Max(0.1f, speed);
        _body = GetComponent<Rigidbody2D>();
        _collider = GetComponent<BoxCollider2D>();
        _lastPosition = transform.position;
        _t = 0.5f;
        _direction = 1;
        _delta = Vector2.zero;
    }

    void FixedUpdate()
    {
        float distance = Vector2.Distance(_pointA, _pointB);
        if (distance < 0.01f)
            return;

        _t += _direction * (_speed / distance) * Time.fixedDeltaTime;

        if (_t >= 1f)
        {
            _t = 1f;
            _direction = -1;
        }
        else if (_t <= 0f)
        {
            _t = 0f;
            _direction = 1;
        }

        Vector2 next = Vector2.Lerp(_pointA, _pointB, Mathf.SmoothStep(0f, 1f, _t));
        _delta = next - (Vector2)transform.position;
        _body.MovePosition(next);

        PlayerController player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (player != null && player.Motor != null && player.Motor.Ground.Collider == _collider)
        {
            // переносим игрока вместе с платформой
            player.Motor.Body.position += _delta;
        }
    }
}
