using UnityEngine;

/// <summary>Медленно дрейфующая светящаяся пыльца/спора. Оживляет пустые области комнат.</summary>
public class FloatingMote : MonoBehaviour
{
    Vector3 _origin;
    float _phase;
    float _speed;
    float _amplitude;
    SpriteRenderer _renderer;
    Color _color;

    public void Configure(Color color, float amplitude, float speed, float phase)
    {
        _color = color;
        _amplitude = amplitude;
        _speed = speed;
        _phase = phase;

        _renderer = GetComponent<SpriteRenderer>();
        if (_renderer != null)
            _renderer.color = color;
    }

    void Start()
    {
        _origin = transform.localPosition;
        _phase += Random.value * 6f;
    }

    void Update()
    {
        if (_renderer == null)
            return;

        float t = Time.time * _speed + _phase;
        transform.localPosition = _origin + new Vector3(
            Mathf.Sin(t * 0.7f) * _amplitude,
            Mathf.Sin(t * 1.1f + 1.7f) * _amplitude * 0.7f,
            0f);

        Color color = _color;
        color.a = _color.a * (0.7f + Mathf.Sin(t * 1.6f) * 0.3f);
        _renderer.color = color;
    }
}
