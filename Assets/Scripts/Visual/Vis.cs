using UnityEngine;

/// <summary>Мелкие помощники для сборки визуала из кода.</summary>
public static class Vis
{
    public static GameObject Node(string name, Transform parent, Vector3 localPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        return go;
    }

    public static SpriteRenderer Sprite(Transform parent, string name, Sprite sprite, Color color,
        int order, Vector3 localPosition, Vector2 size = default, bool sliced = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;

        if (size.sqrMagnitude > 0.0001f)
        {
            if (sliced)
            {
                renderer.drawMode = SpriteDrawMode.Sliced;
                renderer.size = size;
            }
            else
            {
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
            }
        }

        return renderer;
    }

    public static SpriteRenderer Glow(Transform parent, Color color, float size, int order, Vector3 localPosition)
    {
        SpriteRenderer renderer = Sprite(parent, "Glow", ArtLibrary.SoftCircle(128), color, order, localPosition);
        renderer.transform.localScale = new Vector3(size, size, 1f);
        return renderer;
    }

    public static void SetSize(SpriteRenderer renderer, float width, float height)
    {
        if (renderer == null)
            return;

        if (renderer.drawMode == SpriteDrawMode.Sliced)
            renderer.size = new Vector2(width, height);
        else
            renderer.transform.localScale = new Vector3(width, height, 1f);
    }

    public static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        if (renderer == null)
            return;
        Color color = renderer.color;
        color.a = alpha;
        renderer.color = color;
    }

    public static void SetAlpha(SpriteRenderer[] renderers, float alpha)
    {
        if (renderers == null)
            return;
        for (int i = 0; i < renderers.Length; i++)
            SetAlpha(renderers[i], alpha);
    }

    public static void SetSorting(SpriteRenderer renderer, int order)
    {
        if (renderer != null)
            renderer.sortingOrder = order;
    }

    public static GameObject WorldText(Transform parent, string text, int fontSize, Color color, Vector3 localPosition, int order)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;

        TextMesh mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = fontSize;
        mesh.color = color;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;

        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.sortingOrder = order;

        return go;
    }
}
