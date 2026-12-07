using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Общие стили и фабрики uGUI-элементов. Весь интерфейс собирается кодом.</summary>
public static class UITheme
{
    public static readonly Color PanelColor = new Color(0.035f, 0.09f, 0.095f, 0.92f);
    public static readonly Color PanelLight = new Color(0.07f, 0.16f, 0.16f, 0.94f);
    public static readonly Color ButtonColor = new Color(0.09f, 0.21f, 0.2f, 1f);
    public static readonly Color ButtonHighlight = new Color(0.16f, 0.36f, 0.32f, 1f);
    public static readonly Color ButtonPressed = new Color(0.24f, 0.55f, 0.45f, 1f);
    public static readonly Color Accent = new Color(0.62f, 0.93f, 0.85f, 1f);
    public static readonly Color Dim = new Color(0.55f, 0.68f, 0.64f, 1f);

    static Font _font;
    static Sprite _panel;
    static Sprite _button;

    public static Font Font
    {
        get
        {
            if (_font == null)
                _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _font;
        }
    }

    public static Sprite PanelSprite => _panel != null
        ? _panel
        : (_panel = ArtLibrary.RoundedRect(64, 16f, 20));

    public static Sprite ButtonSprite => _button != null
        ? _button
        : (_button = ArtLibrary.RoundedRect(64, 18f, 22));

    public static RectTransform Stretch(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot,
        Vector2 position, Vector2 size, Color color, bool raycast = false)
    {
        RectTransform rect = Rect(parent, name, anchor, pivot, position, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = PanelSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    public static Text Label(Transform parent, string text, int fontSize, Color color,
        TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = Rect(parent, "Label", anchor, anchor, position, size);

        Text label = rect.gameObject.AddComponent<Text>();
        label.font = Font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return label;
    }

    public static Button Button(Transform parent, string text, Vector2 position, Vector2 size,
        Action action, int fontSize = 26)
    {
        RectTransform rect = Rect(parent, "Button_" + text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, size);

        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = ButtonSprite;
        image.type = Image.Type.Sliced;
        image.color = Color.white;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = ButtonHighlight;
        colors.pressedColor = ButtonPressed;
        colors.selectedColor = ButtonHighlight;
        colors.disabledColor = new Color(0.12f, 0.16f, 0.16f, 0.8f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        Text label = Label(rect, text, fontSize, Palette.Text, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, size);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(14f, 4f);
        label.rectTransform.offsetMax = new Vector2(-14f, -4f);

        button.onClick.AddListener(() =>
        {
            AudioDirector.Instance?.PlaySfx(Sfx.MenuClick, 0.7f);
            action?.Invoke();
        });

        rect.gameObject.AddComponent<UIButtonFx>();
        return button;
    }

    public static Image Bar(Transform parent, string name, Vector2 position, Vector2 size,
        Color fillColor, out Image fill)
    {
        Image background = Panel(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f),
            position, size, new Color(0.02f, 0.05f, 0.05f, 0.95f));

        RectTransform fillRect = Stretch(background.transform, "Fill");
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = ArtLibrary.RoundedRect(64, 12f, 18);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.color = fillColor;
        fill.raycastTarget = false;

        return background;
    }
}

/// <summary>Лёгкая анимация кнопки и звук наведения.</summary>
public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Vector3 _baseScale;
    bool _initialized;

    void Awake()
    {
        _baseScale = transform.localScale;
        _initialized = true;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_initialized)
            _baseScale = transform.localScale;
        transform.localScale = _baseScale * 1.02f;
        AudioDirector.Instance?.PlaySfx(Sfx.MenuHover, 0.4f);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = _baseScale;
    }

    void OnDisable()
    {
        transform.localScale = _baseScale;
    }
}
