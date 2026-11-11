using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>Runtime-generated placeholder graphics so the prototype needs no art assets.</summary>
public static class Placeholder
{
    static Sprite square, circle;
    static Font font;

    public static Sprite Square
    {
        get
        {
            if (!square)
            {
                var t = new Texture2D(4, 4) { filterMode = FilterMode.Point };
                var px = new Color[16];
                for (int i = 0; i < px.Length; i++) px[i] = Color.white;
                t.SetPixels(px);
                t.Apply();
                square = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            }
            return square;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (!circle)
            {
                const int n = 64;
                var t = new Texture2D(n, n) { filterMode = FilterMode.Bilinear };
                var px = new Color[n * n];
                float r = n / 2f;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - d));
                }
                t.SetPixels(px);
                t.Apply();
                circle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            }
            return circle;
        }
    }

    /// <summary>The pixel font from <see cref="UiArt"/>, or Unity's built-in font when none is assigned.</summary>
    public static Font Font
    {
        get
        {
            var art = UiArt.Current;
            if (art && art.font)
            {
                if (art.font != pixelFont) UsePointFiltering(art.font);
                return art.font;
            }
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    /// <summary>True when text uses the pixel font, whose sizes should snap to <see cref="FontPixel"/>.</summary>
    public static bool PixelFont => UiArt.Current && UiArt.Current.font;

    /// <summary>Native pixel height of the pixel font.</summary>
    public static int FontPixel => UiArt.Current ? Mathf.Max(1, UiArt.Current.pixelSize) : 1;

    // World labels draw one font pixel as half an art pixel (16 PPU), so text is readable next to the
    // objects without being as chunky as the props themselves.
    const float WorldFontPixel = 1f / 32f;

    static Font pixelFont;

    // The dynamic font texture is regenerated whenever new glyphs are requested; keep it crisp each time.
    static void UsePointFiltering(Font f)
    {
        if (!pixelFont) Font.textureRebuilt += rebuilt => { if (rebuilt == pixelFont) PointFilter(rebuilt); };
        pixelFont = f;
        PointFilter(f);
    }

    static void PointFilter(Font f)
    {
        var tex = f.material ? f.material.mainTexture : null;
        if (tex) tex.filterMode = FilterMode.Point;
    }

    /// <summary>
    /// Snaps a UI font size to a whole multiple of the pixel font's native size (keeps fallback sizes as they are).
    /// </summary>
    public static int SnapFontSize(int size)
    {
        if (!PixelFont) return size;
        int px = FontPixel;
        return Mathf.Max(px, Mathf.RoundToInt(size / (float)px) * px);
    }

    public static SpriteRenderer Shape(Transform parent, string name, Sprite sprite, Vector2 size, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localScale = new Vector3(size.x, size.y, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    public static SpriteRenderer Box(Transform parent, string name, Vector2 size, Color color, int order)
        => Shape(parent, name, Square, size, color, order);

    public static SpriteRenderer Dot(Transform parent, string name, float diameter, Color color, int order)
        => Shape(parent, name, Circle, new Vector2(diameter, diameter), color, order);

    /// <summary>World-space text. <paramref name="height"/> is the approximate line height in world units.</summary>
    public static TextMesh Label(Transform parent, string text, float height, Color color, int order)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(parent, false);
        var tm = go.AddComponent<TextMesh>();
        tm.font = Font;
        if (PixelFont)
        {
            // Render glyphs at the font's native size and scale whole font pixels: 1, 2, ... x WorldFontPixel.
            // The pixel font looks smaller than the built-in one at the same size, hence the 1.25.
            int px = FontPixel;
            float pixels = Mathf.Max(1f, Mathf.Round(height * 1.25f / (px * WorldFontPixel)));
            tm.fontSize = px;
            tm.characterSize = pixels * WorldFontPixel * 10f; // a TextMesh glyph pixel is characterSize / 10 units
        }
        else
        {
            tm.fontSize = 80;
            tm.characterSize = height * 10f / 80f;
        }
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.text = text;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Font.material;
        mr.sortingOrder = order;
        return tm;
    }

    static readonly Regex Tags = new Regex("<.*?>");

    /// <summary>World size of a label's text, measured from the glyph advances (rich-text tags ignored).</summary>
    public static Vector2 TextSize(TextMesh tm)
    {
        var f = tm.font;
        string plain = Tags.Replace(tm.text ?? "", "");
        f.RequestCharactersInTexture(plain, tm.fontSize, tm.fontStyle);

        float widest = 0f, width = 0f;
        int lines = 1;
        foreach (char c in plain)
        {
            if (c == '\n') { widest = Mathf.Max(widest, width); width = 0f; lines++; continue; }
            if (f.GetCharacterInfo(c, out var info, tm.fontSize, tm.fontStyle)) width += info.advance;
        }
        widest = Mathf.Max(widest, width);

        float unit = tm.characterSize * 0.1f;
        int size = tm.fontSize > 0 ? tm.fontSize : f.fontSize;
        return new Vector2(widest * unit, lines * size * tm.lineSpacing * unit);
    }
}
