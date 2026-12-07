using System.Collections;
using UnityEngine;

/// <summary>
/// Пропадающая платформа (элемент платформинга №1): при наступании мигает, затем исчезает
/// на несколько секунд и возвращается.
///
/// Важно для перемещения: когда коллайдер выключается, персонаж перестаёт «стоять» —
/// мотор сам определит потерю опоры, сбросит coyote time и перейдёт в падение.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
public class FadingPlatform : MonoBehaviour
{
    [Header("Тайминги")]
    [Tooltip("Сколько секунд платформа мигает перед исчезновением.")]
    [SerializeField] float blinkDuration = 1.2f;
    [Tooltip("Сколько секунд платформа отсутствует.")]
    [SerializeField] float hiddenDuration = 4f;
    [Tooltip("Интервал мигания, сек.")]
    [SerializeField] float blinkInterval = 0.12f;

    [Header("Поведение")]
    [Tooltip("Запускать только игроком (иначе — любым телом).")]
    [SerializeField] bool playerOnly = true;

    Collider2D[] _colliders;
    Renderer[] _renderers;
    bool _busy;

    /// <summary>Настройка из кода (левел-билдер).</summary>
    public void Configure(float blinkSeconds, float hiddenSeconds)
    {
        blinkDuration = Mathf.Max(0.1f, blinkSeconds);
        hiddenDuration = Mathf.Max(0.1f, hiddenSeconds);
    }

    void Reset()
    {
        if (GetComponent<Collider2D>() == null)
            gameObject.AddComponent<BoxCollider2D>();
    }

    void Awake()
    {
        Rigidbody2D body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;

        if (GetComponentsInChildren<Collider2D>().Length == 0)
            Debug.LogError("FadingPlatform: нужен коллайдер (BoxCollider2D).", this);

        _colliders = GetComponentsInChildren<Collider2D>();
        _renderers = GetComponentsInChildren<Renderer>();
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryBegin(collision.collider);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        TryBegin(collision.collider);
    }

    void TryBegin(Collider2D other)
    {
        if (_busy)
            return;

        if (playerOnly && other.gameObject.layer != PhysicsWorld.Layers.Player)
            return;

        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        _busy = true;

        float elapsed = 0f;
        bool visible = true;

        while (elapsed < blinkDuration)
        {
            SetVisible(visible);
            yield return new WaitForSeconds(blinkInterval);
            visible = !visible;
            elapsed += blinkInterval;
        }

        SetCollidersEnabled(false);
        SetVisible(false);

        yield return new WaitForSeconds(hiddenDuration);

        SetCollidersEnabled(true);
        SetVisible(true);

        _busy = false;
    }

    void SetCollidersEnabled(bool enabled)
    {
        if (_colliders == null)
            return;

        for (int i = 0; i < _colliders.Length; i++)
        {
            if (_colliders[i] != null)
                _colliders[i].enabled = enabled;
        }
    }

    void SetVisible(bool visible)
    {
        if (_renderers == null)
            return;

        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] != null)
                _renderers[i].enabled = visible;
        }
    }
}
