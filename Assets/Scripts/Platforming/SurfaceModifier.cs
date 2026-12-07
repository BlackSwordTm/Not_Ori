using UnityEngine;

/// <summary>Тип поверхности по «тактильности».</summary>
public enum SurfaceType
{
    Normal,
    /// <summary>Лёд — разгон медленнее, максимальная скорость выше, тормозить тяжело.</summary>
    Ice,
    /// <summary>Мёд — липнет: скорость ниже, торможение резкое, прыжок и лазание слабее.</summary>
    Honey
}

/// <summary>
/// Модификатор поверхности: лёд и мёд (элемент платформинга №4).
/// Контроллер каждый кадр спрашивает компонент у поверхности под ногами и подмешивает
/// множители в разгон/торможение/прыжок/скольжение/лазание. Сама физика остаётся в моторе.
///
/// Повесить на объект с коллайдером (или на родителя тайлмапа/префаба).
/// </summary>
[DisallowMultipleComponent]
public class SurfaceModifier : MonoBehaviour
{
    [Header("Тип поверхности")]
    [SerializeField] SurfaceType _type = SurfaceType.Ice;

    [Header("Множители (1 = обычная поверхность)")]
    [Tooltip("Разгон и торможение. Меньше 1 — скользко, больше 1 — липко.")]
    [SerializeField] float _traction = 0.25f;
    [Tooltip("Максимальная скорость бега.")]
    [SerializeField] float _maxSpeedMultiplier = 1.4f;
    [Tooltip("Высота и сила прыжка.")]
    [SerializeField] float _jumpMultiplier = 0.95f;
    [Tooltip("Скорость скольжения по стене.")]
    [SerializeField] float _wallSlideMultiplier = 1.3f;
    [Tooltip("Скорость лазания.")]
    [SerializeField] float _climbSpeedMultiplier = 1.2f;

    public SurfaceType Type => _type;
    public float Traction => Mathf.Max(0.01f, _traction);
    public float MaxSpeedMultiplier => Mathf.Max(0.01f, _maxSpeedMultiplier);
    public float JumpMultiplier => Mathf.Clamp(_jumpMultiplier, 0.1f, 2f);
    public float WallSlideMultiplier => Mathf.Max(0.01f, _wallSlideMultiplier);
    public float ClimbSpeedMultiplier => Mathf.Max(0.01f, _climbSpeedMultiplier);

    /// <summary>Настройка из кода (левел-билдер): тип поверхности и её пресет.</summary>
    public void Configure(SurfaceType type)
    {
        _type = type;
        ApplyPreset();
    }

    void Reset()
    {
        ApplyPreset();
    }

    [ContextMenu("Применить пресет поверхности")]
    public void ApplyPreset()
    {
        switch (_type)
        {
            case SurfaceType.Ice:
                _traction = 0.25f;
                _maxSpeedMultiplier = 1.4f;
                _jumpMultiplier = 0.95f;
                _wallSlideMultiplier = 1.3f;
                _climbSpeedMultiplier = 1.2f;
                break;

            case SurfaceType.Honey:
                _traction = 1.8f;
                _maxSpeedMultiplier = 0.55f;
                _jumpMultiplier = 0.8f;
                _wallSlideMultiplier = 0.55f;
                _climbSpeedMultiplier = 0.5f;
                break;

            default:
                _traction = 1f;
                _maxSpeedMultiplier = 1f;
                _jumpMultiplier = 1f;
                _wallSlideMultiplier = 1f;
                _climbSpeedMultiplier = 1f;
                break;
        }
    }

    void OnValidate()
    {
        // защита от нулевых/отрицательных значений в инспекторе
        _traction = Mathf.Max(0.01f, _traction);
        _maxSpeedMultiplier = Mathf.Max(0.01f, _maxSpeedMultiplier);
        _jumpMultiplier = Mathf.Clamp(_jumpMultiplier, 0.1f, 2f);
        _wallSlideMultiplier = Mathf.Max(0.01f, _wallSlideMultiplier);
        _climbSpeedMultiplier = Mathf.Max(0.01f, _climbSpeedMultiplier);
    }
}
