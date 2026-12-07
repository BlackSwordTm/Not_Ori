using UnityEngine;

/// <summary>Палитра биома: тёмный лес, светящийся мох, тёплые огни и холодный дух игрока.</summary>
public static class Palette
{
    public static readonly Color Ink = Hex("07100F");
    public static readonly Color BgDeep = Hex("071619");
    public static readonly Color BgMid = Hex("0E2A2E");
    public static readonly Color BgLight = Hex("174247");
    public static readonly Color Fog = Hex("1E4F52");

    public static readonly Color TerrainDark = Hex("0F231E");
    public static readonly Color Terrain = Hex("1A3A2E");
    public static readonly Color TerrainLight = Hex("2C5A43");
    public static readonly Color Moss = Hex("4C9060");
    public static readonly Color MossBright = Hex("8FE3A4");
    public static readonly Color Wood = Hex("5A3B2A");
    public static readonly Color Stone = Hex("33454C");

    public static readonly Color Spirit = Hex("E9FFFF");
    public static readonly Color SpiritCyan = Hex("9BEEFF");
    public static readonly Color SpiritDeep = Hex("43C6E0");
    public static readonly Color SpiritGlow = Hex("5FE0FF");

    public static readonly Color Life = Hex("7BE495");
    public static readonly Color Energy = Hex("6BC7FF");
    public static readonly Color Gold = Hex("FFC46B");
    public static readonly Color Danger = Hex("E4574C");
    public static readonly Color DangerDark = Hex("7E2525");
    public static readonly Color Boss = Hex("C05CE0");
    public static readonly Color BossDeep = Hex("6E2A8C");

    public static readonly Color Text = Hex("E9F7F1");
    public static readonly Color TextDim = Hex("93B4A9");
    public static readonly Color Panel = Hex("0B1B1D");
    public static readonly Color Accent = Hex("9BE8D8");

    public static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString("#" + hex, out Color color))
            return color;
        return Color.magenta;
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
