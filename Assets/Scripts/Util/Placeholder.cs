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

    public static Font Font
    {
        get
        {
            if (!font) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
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
        tm.fontSize = 80;
        tm.characterSize = height * 10f / 80f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        tm.text = text;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = Font.material;
        mr.sortingOrder = order;
        return tm;
    }
}
