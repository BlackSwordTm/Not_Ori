using UnityEngine;

/// <summary>
/// Живой фон биома: градиентное небо, три слоя силуэтов деревьев с параллаксом,
/// туман, лучи света и светлячки. Всё процедурное, без внешних ассетов.
/// </summary>
public class ForestBackground : MonoBehaviour
{
    Camera _camera;
    Transform _far;
    Transform _mid;
    Transform _near;
    Transform _fogLayer;
    SpriteRenderer[] _fireflies;
    Vector3[] _fireflyBase;
    float[] _fireflyPhase;

    public void Build(Camera camera, Rect bounds)
    {
        _camera = camera;

        BuildSky();
        _far = BuildTreeLayer("FarTrees", 0.88f, -985, 16, 0.55f, 0.9f);
        _mid = BuildTreeLayer("MidTrees", 0.72f, -970, 12, 0.7f, 1.2f);
        _near = BuildTreeLayer("NearTrees", 0.45f, -955, 8, 0.8f, 1.3f);

        BuildFog();
        BuildLightShafts();
        BuildFireflies();
    }

    void BuildSky()
    {
        const int height = 256;
        Texture2D texture = ArtLibrary.NewTexture(8, height);
        Color32[] pixels = new Color32[8 * height];
        for (int y = 0; y < height; y++)
        {
            float t = 1f - (float)y / (height - 1);
            Color color = Color.Lerp(Palette.BgDeep, Palette.BgMid, Mathf.Pow(t, 0.8f));
            Color32 c = color;
            for (int x = 0; x < 8; x++)
                pixels[y * 8 + x] = c;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, false);

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 8, height), new Vector2(0.5f, 0.5f), 100f);
        GameObject go = new GameObject("Sky");
        go.transform.SetParent(_camera.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 12f);
        go.transform.localScale = new Vector3(620f, 9f, 1f);

        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.white;
        renderer.sortingOrder = -1000;
    }

    Transform BuildTreeLayer(string layerName, float parallax, int sortingOrder, int count,
        float minScale, float maxScale)
    {
        GameObject layer = new GameObject(layerName);
        layer.transform.SetParent(transform, false);

        Color color = sortingOrder < -975
            ? Color.Lerp(Palette.BgMid, Palette.TerrainDark, 0.5f)
            : sortingOrder < -960
                ? Color.Lerp(Palette.TerrainDark, Palette.Terrain, 0.65f)
                : Color.Lerp(Palette.Terrain, Palette.Ink, 0.35f);

        for (int i = 0; i < count; i++)
        {
            float x = -34f + i * (220f / count) + Random.Range(-6f, 6f);
            float scale = Random.Range(minScale, maxScale);

            // шесть общих силуэтов вместо уникальной текстуры на каждое дерево:
            // это резко уменьшает число текстур и draw call'ов фона
            SpriteRenderer tree = Vis.Sprite(layer.transform, "Tree", ArtLibrary.Tree((i % 6) + 1),
                Palette.WithAlpha(color, Random.Range(0.35f, 0.62f)), sortingOrder,
                new Vector3(x, -4.5f, 0f), new Vector2(2.56f * scale, 3.84f * scale));

            if (Random.value < 0.4f)
                tree.transform.localScale = new Vector3(-tree.transform.localScale.x, tree.transform.localScale.y, 1f);
        }

        // запоминаем множитель параллакса в имени, чтобы не плодить поля
        layer.name = layerName + "|" + parallax;
        return layer.transform;
    }

    void BuildFog()
    {
        GameObject fog = new GameObject("Fog");
        fog.transform.SetParent(transform, false);
        _fogLayer = fog.transform;

        for (int i = 0; i < 7; i++)
        {
            SpriteRenderer band = Vis.Sprite(_fogLayer, "FogBand", ArtLibrary.Fog(256, 96, i + 1),
                Palette.WithAlpha(Palette.Fog, Random.Range(0.08f, 0.16f)), -940,
                new Vector3(-30f + i * 30f, Random.Range(1.5f, 8f), 0f),
                new Vector2(Random.Range(18f, 34f), Random.Range(3f, 6f)));
            band.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-3f, 3f));
        }
    }

    void BuildLightShafts()
    {
        for (int i = 0; i < 4; i++)
        {
            SpriteRenderer shaft = Vis.Sprite(transform, "LightShaft", ArtLibrary.VerticalFade(128, 1.8f),
                Palette.WithAlpha(Palette.SpiritCyan, 0.035f), -935,
                new Vector3(18f + i * 34f, 20f, 0f), new Vector2(Random.Range(3f, 6f), 34f));
            shaft.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(12f, 24f));
        }
    }

    void BuildFireflies()
    {
        _fireflies = new SpriteRenderer[20];
        _fireflyBase = new Vector3[_fireflies.Length];
        _fireflyPhase = new float[_fireflies.Length];

        GameObject layer = new GameObject("Fireflies");
        layer.transform.SetParent(transform, false);

        for (int i = 0; i < _fireflies.Length; i++)
        {
            Vector3 position = new Vector3(Random.Range(-5f, 145f), Random.Range(2f, 40f), 0f);
            _fireflies[i] = Vis.Sprite(layer.transform, "Firefly", ArtLibrary.SoftCircle(64, 1.8f),
                Palette.WithAlpha(Palette.Gold, Random.Range(0.25f, 0.6f)), -930,
                position, new Vector2(Random.Range(0.14f, 0.26f), Random.Range(0.14f, 0.26f)));
            _fireflyBase[i] = position;
            _fireflyPhase[i] = Random.value * 10f;
        }
    }

    void LateUpdate()
    {
        if (_camera == null)
            return;

        float x = _camera.transform.position.x;

        // множители зашиты в именах слоёв при создании
        if (_far != null)
            _far.localPosition = new Vector3(x * 0.88f, 0f, 0f);
        if (_mid != null)
            _mid.localPosition = new Vector3(x * 0.72f, 0f, 0f);
        if (_near != null)
            _near.localPosition = new Vector3(x * 0.45f, 0f, 0f);
        if (_fogLayer != null)
            _fogLayer.localPosition = new Vector3(x * 0.55f, 0f, 0f);

        float t = Time.time;
        for (int i = 0; i < _fireflies.Length; i++)
        {
            if (_fireflies[i] == null)
                continue;

            Vector3 basePosition = _fireflyBase[i];
            _fireflies[i].transform.localPosition = basePosition + new Vector3(
                Mathf.Sin(t * 0.4f + _fireflyPhase[i]) * 1.4f,
                Mathf.Sin(t * 0.65f + _fireflyPhase[i] * 1.7f) * 0.8f,
                0f);

            Color color = Palette.Gold;
            color.a = 0.28f + Mathf.Sin(t * 1.6f + _fireflyPhase[i]) * 0.2f;
            _fireflies[i].color = color;
        }
    }
}
