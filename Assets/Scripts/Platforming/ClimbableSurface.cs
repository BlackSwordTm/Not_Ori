using UnityEngine;

/// <summary>
/// Пометка поверхности как ЛАЗАЕМОЙ (мох, лианы, корни). По таким поверхностям персонаж
/// карабкается (ClimbState), по остальным стенам — только скользит (WallSlideState).
///
/// Элемент платформинга: «лазанье по определённым поверхностям».
/// Компонент можно вешать как на сам объект с коллайдером, так и на его родителя —
/// мотор ищет его через GetComponentInParent.
/// </summary>
[DisallowMultipleComponent]
public class ClimbableSurface : MonoBehaviour
{
    [Tooltip("Множитель скорости лазания по этой поверхности (1 — как в конфиге игрока).")]
    [SerializeField] float climbSpeedMultiplier = 1f;

    public float ClimbSpeedMultiplier => Mathf.Max(0.01f, climbSpeedMultiplier);

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.4f, 1f, 0.5f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
