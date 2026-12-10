using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Вся графика игры генерируется процедурно во время запуска: у команды нет готовых
/// спрайтов, а единый стиль проще держать в коде. Текстуры белые (тинируются
/// SpriteRenderer.color), поэтому один спрайт используется десятками объектов.
/// </summary>
public static class ArtLibrary
{
    public const int PPU = 100;
    static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(64);
    static Sprite _white;

    // ------------------------------------------------------------------ базовые спрайты

    public static Sprite White
    {
        get
        {
            if (_white == null)
            {
                Texture2D t = NewTexture(2, 2);
                Color32[] px = new Color32[4];
                for (int i = 0; i < px.Length; i++)
                    px[i] = new Color32(255, 255, 255, 255);
                t.SetPixels32(px);
                t.Apply(false, false);
                _white = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), PPU);
                _white.name = "White";
            }
            return _white;
        }
    }

    /// <summary>Мягкий круг — основной спрайт для свечения, частиц, тумана.</summary>
    public static Sprite SoftCircle(int size = 128, float falloff = 2.2f)
    {
        string key = "soft" + size + "_" + falloff.ToString("0.0");
        return Cached(key, () =>
        {
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - r) / r;
                    float dy = (y + 0.5f - r) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), falloff);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Кольцо (радар Bash, зоны, маркеры).</summary>
    public static Sprite Ring(int size = 128, float thickness = 6f)
    {
        string key = "ring" + size + "_" + thickness.ToString("0");
        return Cached(key, () =>
        {
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];
            float r = size * 0.5f - thickness * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - size * 0.5f;
                    float dy = y + 0.5f - size * 0.5f;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) - thickness * 0.5f;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Скруглённый прямоугольник с 9-slice рамкой — панели UI и платформы.</summary>
    public static Sprite RoundedRect(int size = 64, float radius = 16f, int border = 20)
    {
        string key = "round" + size + "_" + radius.ToString("0") + "_" + border;
        return Cached(key, () =>
        {
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];
            Vector2 half = new Vector2(size * 0.5f - 1f, size * 0.5f - 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SdRoundBox(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f, half, radius);
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex, new Vector4(border, border, border, border));
        });
    }

    /// <summary>Вертикальный градиент (белый сверху → прозрачный снизу) для тумана и стен.</summary>
    public static Sprite VerticalFade(int height = 128, float power = 1.6f)
    {
        string key = "vfade" + height + "_" + power.ToString("0.0");
        return Cached(key, () =>
        {
            Texture2D tex = NewTexture(4, height);
            Color32[] px = new Color32[4 * height];
            for (int y = 0; y < height; y++)
            {
                float t = 1f - (float)y / (height - 1);
                float a = Mathf.Pow(t, power);
                for (int x = 0; x < 4; x++)
                    px[y * 4 + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Горизонтальный градиент для световых лучей и «перьев».</summary>
    public static Sprite HorizontalFade(int width = 128, float power = 1.6f)
    {
        string key = "hfade" + width + "_" + power.ToString("0.0");
        return Cached(key, () =>
        {
            Texture2D tex = NewTexture(width, 4);
            Color32[] px = new Color32[width * 4];
            for (int x = 0; x < width; x++)
            {
                float t = 1f - (float)x / (width - 1);
                float a = Mathf.Pow(t, power);
                for (int y = 0; y < 4; y++)
                    px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    // ------------------------------------------------------------------ иконки

    public static Sprite Diamond(int size = 64)
    {
        return Cached("diamond" + size, () => Shape(size, size,
            (x, y) => SdDiamond(x - size * 0.5f, y - size * 0.5f, size * 0.46f)));
    }

    public static Sprite Triangle(int size = 64)
    {
        return Cached("tri" + size, () => Shape(size, size, (x, y) =>
        {
            Vector2[] pts =
            {
                new Vector2(size * 0.5f, size * 0.92f),
                new Vector2(size * 0.96f, size * 0.08f),
                new Vector2(size * 0.04f, size * 0.08f)
            };
            return SdPolygon(new Vector2(x, y), pts);
        }));
    }

    public static Sprite Star(int size = 64, int points = 5, float inner = 0.44f)
    {
        return Cached("star" + size + "_" + points, () =>
        {
            Vector2[] pts = new Vector2[points * 2];
            float c = size * 0.5f;
            for (int i = 0; i < points * 2; i++)
            {
                float r = (i % 2 == 0) ? size * 0.46f : size * 0.46f * inner;
                float a = Mathf.PI * 2f * i / (points * 2) + Mathf.PI * 0.5f;
                pts[i] = new Vector2(c + Mathf.Cos(a) * r, c + Mathf.Sin(a) * r);
            }
            return Shape(size, size, (x, y) => SdPolygon(new Vector2(x, y), pts));
        });
    }

    public static Sprite Heart(int size = 64)
    {
        return Cached("heart" + size, () => Shape(size, size, (x, y) =>
        {
            float px = (x - size * 0.5f) / (size * 0.5f);
            float py = (y - size * 0.5f) / (size * 0.5f);
            // два круга + перевёрнутый треугольник
            float d1 = Mathf.Sqrt((px + 0.28f) * (px + 0.28f) + (py - 0.18f) * (py - 0.18f)) - 0.38f;
            float d2 = Mathf.Sqrt((px - 0.28f) * (px - 0.28f) + (py - 0.18f) * (py - 0.18f)) - 0.38f;
            Vector2[] tri =
            {
                new Vector2(-0.64f, 0.1f), new Vector2(0.64f, 0.1f), new Vector2(0f, -0.72f)
            };
            float d3 = SdPolygon(new Vector2(px, py), tri);
            return Mathf.Min(Mathf.Min(d1, d2), d3) * size * 0.5f;
        }));
    }

    public static Sprite Cross(int size = 64, float thickness = 0.22f)
    {
        return Cached("cross" + size, () => Shape(size, size, (x, y) =>
        {
            float px = Mathf.Abs(x - size * 0.5f);
            float py = Mathf.Abs(y - size * 0.5f);
            float t = size * thickness;
            float a = Mathf.Min(Mathf.Max(px - t, py - size * 0.42f), Mathf.Max(py - t, px - size * 0.42f));
            return a;
        }));
    }

    // ------------------------------------------------------------------ флора и декор

    public static Sprite Tree(int seed, int width = 256, int height = 384)
    {
        return Cached("tree" + seed, () =>
        {
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(width, height);
            Color32[] px = new Color32[width * height];

            float baseX = width * (0.42f + (float)rnd.NextDouble() * 0.16f);
            float topX = baseX + (float)(rnd.NextDouble() - 0.5) * width * 0.18f;
            float trunkW = width * (0.05f + (float)rnd.NextDouble() * 0.035f);

            List<Vector3> blobs = new List<Vector3>();
            int count = 5 + rnd.Next(4);
            for (int i = 0; i < count; i++)
            {
                float bx = topX + (float)(rnd.NextDouble() - 0.5) * width * 0.55f;
                float by = height * (0.62f + (float)rnd.NextDouble() * 0.3f);
                float br = width * (0.12f + (float)rnd.NextDouble() * 0.13f);
                blobs.Add(new Vector3(bx, by, br));
            }

            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                float cx = Mathf.Lerp(baseX, topX, Mathf.Pow(t, 0.7f));
                float halfW = Mathf.Lerp(trunkW, trunkW * 0.28f, Mathf.Pow(t, 0.6f));
                for (int x = 0; x < width; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - cx) - halfW;
                    float trunk = Mathf.Max(d, -1f);
                    float crown = 9999f;
                    for (int b = 0; b < blobs.Count; b++)
                    {
                        Vector3 blob = blobs[b];
                        float bx = (x + 0.5f - blob.x) / blob.z;
                        float by = (y + 0.5f - blob.y) / (blob.z * 0.82f);
                        float bd = (Mathf.Sqrt(bx * bx + by * by) - 1f) * blob.z;
                        crown = Mathf.Min(crown, bd);
                    }
                    float final = Mathf.Min(trunk, crown);
                    float a = Mathf.Clamp01(0.5f - final);
                    if (a <= 0f)
                        continue;
                    px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    public static Sprite Fern(int seed)
    {
        return Cached("fern" + seed, () =>
        {
            const int size = 128;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];
            int fronds = 4 + rnd.Next(3);
            List<Vector4> stems = new List<Vector4>();
            for (int i = 0; i < fronds; i++)
            {
                float t = (float)i / Mathf.Max(1, fronds - 1);
                float angle = Mathf.Lerp(-1.15f, 1.15f, t) + (float)(rnd.NextDouble() - 0.5) * 0.25f;
                stems.Add(new Vector4(angle, 0.55f + (float)rnd.NextDouble() * 0.35f, 0.02f, 0f));
            }
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float min = 9999f;
                    for (int i = 0; i < stems.Count; i++)
                    {
                        float len = size * stems[i].y;
                        float ang = stems[i].x;
                        float ex = size * 0.5f + Mathf.Sin(ang) * len;
                        float ey = size * 0.12f + Mathf.Cos(ang) * len;
                        float d = SdQuad(new Vector2(x, y), new Vector2(size * 0.5f, size * 0.1f),
                            new Vector2(size * 0.5f + Mathf.Sin(ang) * len * 0.5f, size * 0.1f + Mathf.Cos(ang) * len * 0.55f),
                            new Vector2(ex, ey)) - 1.5f;
                        min = Mathf.Min(min, d);
                    }
                    float a = Mathf.Clamp01(0.5f - min);
                    if (a > 0f)
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    public static Sprite Mushroom(int seed)
    {
        return Cached("mush" + seed, () =>
        {
            const int size = 64;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];
            float capW = size * (0.26f + (float)rnd.NextDouble() * 0.08f);
            float capY = size * 0.56f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px2 = x + 0.5f - size * 0.5f;
                    float py2 = y + 0.5f - size * 0.5f;
                    float cap = Mathf.Sqrt((px2 / capW) * (px2 / capW) + ((py2 - capY + size * 0.5f) / (capW * 0.55f)) * ((py2 - capY + size * 0.5f) / (capW * 0.55f))) - 1f;
                    float stem = SdRoundBox(px2, py2 + size * 0.16f, new Vector2(size * 0.055f, size * 0.22f), 2f);
                    float d = Mathf.Min(cap * capW * 0.55f, stem);
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a > 0f)
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    public static Sprite Rock(int seed)
    {
        return Cached("rock" + seed, () =>
        {
            const int size = 96;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];
            Vector2[] pts = new Vector2[5 + rnd.Next(3)];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = Mathf.PI * (1f + (float)i / pts.Length);
                float r = size * (0.22f + (float)rnd.NextDouble() * 0.2f);
                pts[i] = new Vector2(size * 0.5f + Mathf.Cos(a) * r, size * 0.35f + Mathf.Sin(a) * r * 0.8f);
            }
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = SdPolygon(new Vector2(x, y), pts);
                    float a = Mathf.Clamp01(0.5f - d);
                    if (a > 0f)
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    public static Sprite Grass(int seed)
    {
        return Cached("grass" + seed, () =>
        {
            const int w = 64, h = 32;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(w, h);
            Color32[] px = new Color32[w * h];
            int blades = 5 + rnd.Next(4);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float min = 9999f;
                    for (int i = 0; i < blades; i++)
                    {
                        float bx = w * (0.1f + 0.8f * i / (blades - 1f)) + (float)(rnd.NextDouble() - 0.5) * 3f;
                        float bh = h * (0.4f + (float)rnd.NextDouble() * 0.55f);
                        float lean = (float)(rnd.NextDouble() - 0.5) * 12f;
                        float d = SdSegment(new Vector2(x, y), new Vector2(bx, 0f), new Vector2(bx + lean, bh), 1.1f);
                        min = Mathf.Min(min, d);
                    }
                    float a = Mathf.Clamp01(0.5f - min);
                    if (a > 0f)
                        px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    public static Sprite Vine(int seed)
    {
        return Cached("vine" + seed, () =>
        {
            const int w = 32, h = 192;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(w, h);
            Color32[] px = new Color32[w * h];
            float phase = (float)rnd.NextDouble() * 6f;

            for (int y = 0; y < h; y++)
            {
                float t = (float)y / h;
                float cx = w * 0.5f + Mathf.Sin(t * 6f + phase) * w * 0.22f;
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - cx) - 1.3f;

                    // листья: эллипсы в точках вдоль стебля
                    float leaf = 9999f;
                    for (int i = 0; i < 5; i++)
                    {
                        float ly = 22f + i * 36f;
                        float lyT = ly / h;
                        float lx = w * 0.5f + Mathf.Sin(lyT * 6f + phase) * w * 0.22f;
                        float side = (i % 2 == 0) ? 1f : -1f;
                        float dx = (x + 0.5f - (lx + side * 6.5f)) / 6.5f;
                        float dy = (y + 0.5f - ly) / 2.8f;
                        leaf = Mathf.Min(leaf, (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * 2.8f);
                    }

                    float a = Mathf.Clamp01(0.5f - Mathf.Min(d, leaf));
                    if (a > 0f)
                        px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    public static Sprite Fog(int width = 256, int height = 96, int seed = 1)
    {
        return Cached("fog" + width + "_" + seed, () =>
        {
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(width, height);
            Color32[] px = new Color32[width * height];
            float offset = (float)rnd.NextDouble() * 10f;
            for (int y = 0; y < height; y++)
            {
                float vy = (float)y / height;
                float vertical = Mathf.Sin(vy * Mathf.PI);
                for (int x = 0; x < width; x++)
                {
                    float vx = (float)x / width;
                    float n = Mathf.PerlinNoise(vx * 4f + offset, vy * 2f + offset);
                    float edge = Mathf.SmoothStep(0f, 0.18f, vx) * Mathf.SmoothStep(0f, 0.18f, 1f - vx);
                    float a = Mathf.Clamp01(vertical * edge * (0.35f + n * 0.65f));
                    px[y * width + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Живая кромка мха: неровная шапка с травинками. Для верхней кромки платформ.</summary>
    public static Sprite MossCap(int width = 128, int height = 32, int seed = 7)
    {
        return Cached("mosscap" + width + "_" + height + "_" + seed, () =>
        {
            Texture2D tex = NewTexture(width, height);
            Color32[] px = new Color32[width * height];
            System.Random rnd = new System.Random(seed);

            int bladeCount = 26;
            float[] bx = new float[bladeCount];
            float[] bh = new float[bladeCount];
            float[] bl = new float[bladeCount];
            for (int i = 0; i < bladeCount; i++)
            {
                bx[i] = (float)rnd.NextDouble() * width;
                bh[i] = 3f + (float)rnd.NextDouble() * (height * 0.45f);
                bl[i] = ((float)rnd.NextDouble() - 0.5f) * 7f;
            }

            float Top(float x)
            {
                return height * 0.56f
                    + Mathf.Sin(x * 0.19f + seed * 0.7f) * 2.4f
                    + Mathf.Sin(x * 0.061f + seed) * 3.4f;
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float top = Top(x);
                    float alpha = Mathf.Clamp01(top - (y + 0.5f) + 0.5f);

                    for (int i = 0; i < bladeCount; i++)
                    {
                        float dist = SdSegment(new Vector2(x + 0.5f, y + 0.5f),
                            new Vector2(bx[i], Top(bx[i])),
                            new Vector2(bx[i] + bl[i], Top(bx[i]) + bh[i]), 0.9f);
                        alpha = Mathf.Max(alpha, Mathf.Clamp01(0.5f - dist));
                    }

                    if (alpha > 0f)
                        px[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex, new Vector4(14f, 0f, 14f, 0f));
        });
    }

    /// <summary>Куст — несколько мягких кругов, силуэт для фона и декора.</summary>
    public static Sprite Bush(int seed = 1)
    {
        return Cached("bush" + seed, () =>
        {
            const int size = 96;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];

            int count = 5 + rnd.Next(3);
            Vector3[] blobs = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI * (0.1f + 0.8f * i / count);
                float radius = size * (0.22f + (float)rnd.NextDouble() * 0.12f);
                blobs[i] = new Vector3(size * 0.5f + Mathf.Cos(angle) * size * 0.22f,
                    size * 0.26f + Mathf.Sin(angle) * size * 0.18f, radius);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = 9999f;
                    for (int i = 0; i < blobs.Length; i++)
                    {
                        float dx = (x + 0.5f - blobs[i].x) / blobs[i].z;
                        float dy = (y + 0.5f - blobs[i].y) / (blobs[i].z * 0.85f);
                        dist = Mathf.Min(dist, (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * blobs[i].z);
                    }
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0f)
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Пучок свисающих корней.</summary>
    public static Sprite RootCluster(int seed = 1)
    {
        return Cached("roots" + seed, () =>
        {
            const int w = 96, h = 96;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(w, h);
            Color32[] px = new Color32[w * h];

            int strands = 4 + rnd.Next(3);
            Vector2[][] curves = new Vector2[strands][];
            for (int i = 0; i < strands; i++)
            {
                float startX = w * (0.35f + (float)rnd.NextDouble() * 0.3f);
                float endX = w * (0.1f + (float)rnd.NextDouble() * 0.8f);
                curves[i] = new[]
                {
                    new Vector2(startX, h * 0.98f),
                    new Vector2(startX + (float)(rnd.NextDouble() - 0.5) * 16f, h * 0.55f),
                    new Vector2(endX, h * (0.05f + (float)rnd.NextDouble() * 0.2f))
                };
            }

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dist = 9999f;
                    for (int i = 0; i < curves.Length; i++)
                    {
                        float d = Mathf.Min(
                            SdSegment(new Vector2(x, y), curves[i][0], curves[i][1], 1.4f),
                            SdSegment(new Vector2(x, y), curves[i][1], curves[i][2], 1.1f));
                        dist = Mathf.Min(dist, d);
                    }
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0f)
                        px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Неровное пятно мха на камне.</summary>
    public static Sprite MossPatch(int seed = 1)
    {
        return Cached("mosspatch" + seed, () =>
        {
            const int size = 64;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];

            Vector4[] blobs = new Vector4[4];
            for (int i = 0; i < blobs.Length; i++)
            {
                blobs[i] = new Vector4(
                    size * (0.2f + (float)rnd.NextDouble() * 0.6f),
                    size * (0.25f + (float)rnd.NextDouble() * 0.5f),
                    size * (0.12f + (float)rnd.NextDouble() * 0.16f),
                    (float)rnd.NextDouble() * 3f);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = 9999f;
                    for (int i = 0; i < blobs.Length; i++)
                    {
                        float dx = (x + 0.5f - blobs[i].x) / blobs[i].z;
                        float dy = (y + 0.5f - blobs[i].y) / (blobs[i].z * 0.7f);
                        dist = Mathf.Min(dist, (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * blobs[i].z);
                    }
                    float a = Mathf.Clamp01(0.5f - dist);
                    if (a > 0f)
                        px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    /// <summary>Лист с прожилкой: уши духа, лепестки, крылья мотыльков.</summary>
    public static Sprite Leaf(int seed = 1)
    {
        return Cached("leaf" + seed, () =>
        {
            const int size = 64;
            System.Random rnd = new System.Random(seed);
            Texture2D tex = NewTexture(size, size);
            Color32[] px = new Color32[size * size];

            float lean = ((float)rnd.NextDouble() - 0.5f) * 0.25f;
            float width = 0.13f + (float)rnd.NextDouble() * 0.04f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y - size * 0.5f) / (size * 0.46f);
                float taper = Mathf.Clamp01(1f - Mathf.Abs(ny));
                float halfWidth = size * width * Mathf.Pow(taper, 0.62f);
                float center = size * 0.5f + ny * size * lean;

                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - center);
                    float a = Mathf.Clamp01(halfWidth - dx + 0.5f);
                    if (a <= 0f)
                        continue;

                    // прожилка: чуть темнее тело листа по центру
                    float vein = Mathf.Clamp01(1f - dx / Mathf.Max(1f, halfWidth * 0.12f));
                    byte alpha = (byte)(a * 255f);
                    byte shade = (byte)Mathf.Lerp(180f, 255f, 1f - vein);
                    px[y * size + x] = new Color32(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Make(tex);
        });
    }

    // ------------------------------------------------------------------ утилиты

    public static Sprite Cached(string key, Func<Sprite> factory)
    {
        if (Cache.TryGetValue(key, out Sprite sprite) && sprite != null)
            return sprite;
        sprite = factory();
        sprite.name = key;
        Cache[key] = sprite;
        return sprite;
    }

    public static Texture2D NewTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.hideFlags = HideFlags.DontSave;
        return tex;
    }

    static Sprite Make(Texture2D tex, Vector4 border = default)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
            PPU, 0, SpriteMeshType.FullRect, border);
    }

    static Sprite Shape(int w, int h, Func<float, float, float> sdf)
    {
        Texture2D tex = NewTexture(w, h);
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float d = sdf(x + 0.5f, y + 0.5f);
                float a = Mathf.Clamp01(0.5f - d);
                if (a > 0f)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Make(tex);
    }

    static float SdRoundBox(float px, float py, Vector2 half, float radius)
    {
        float qx = Mathf.Abs(px) - half.x + radius;
        float qy = Mathf.Abs(py) - half.y + radius;
        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        return Mathf.Min(Mathf.Max(qx, qy), 0f) + outside - radius;
    }

    static float SdDiamond(float px, float py, float r)
    {
        return (Mathf.Abs(px) + Mathf.Abs(py) - r) * 0.7071f;
    }

    static float SdSegment(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude - r;
    }

    static float SdQuad(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = SdSegment(p, a, b, 0f);
        float d2 = SdSegment(p, b, c, 0f);
        return Mathf.Min(d1, d2);
    }

    static float SdPolygon(Vector2 p, Vector2[] v)
    {
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i];
            Vector2 w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(0.0001f, Vector2.Dot(e, e)));
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c1 = p.y >= v[i].y;
            bool c2 = p.y < v[j].y;
            bool c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3))
                s = -s;
        }
        return s * Mathf.Sqrt(d);
    }
}
