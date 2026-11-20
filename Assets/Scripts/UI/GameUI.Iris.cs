using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The iris wipe between time slots: a circle closes on the protagonist as they leave, and opens again on the
/// next place. It covers the world and the HUD; menu cards (shop, lottery night, day intro) open above it.
/// </summary>
public partial class GameUI
{
    static readonly Color IrisInk = new Color(0.07f, 0.06f, 0.1f);

    RectTransform irisHole;      // the circle (a texture with a transparent disc); four bars fill the rest
    Texture2D irisTexture;
    int irisPixels = -1;         // radius of the current texture, in art pixels
    Tween irisTween;

    /// <summary>True while the iris covers the screen (closed, or on its way to closed or open).</summary>
    public bool IrisShut => irisHole && irisHole.gameObject.activeSelf;

    void BuildIris()
    {
        var hole = MakeImage(root, IrisInk);
        hole.color = Color.white; // the texture carries the colour
        irisHole = hole.rectTransform;
        irisHole.name = "Iris";
        irisHole.anchorMin = irisHole.anchorMax = irisHole.pivot = Centre;
        // Bars from the circle's edges out past the screen, as children so they follow it.
        Bar(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(10000, 20000));
        Bar(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(10000, 20000));
        Bar(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0), new Vector2(0, 10000));
        Bar(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 1), new Vector2(0, 10000));
        irisHole.gameObject.SetActive(false);

        void Bar(Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
        {
            var rt = MakeImage(irisHole, IrisInk).rectTransform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }
    }

    /// <summary>Closes the iris on <paramref name="worldCentre"/>; the screen stays dark until OpenIris.</summary>
    public Tween CloseIris(Vector3 worldCentre, float duration = 0.7f)
    {
        var centre = CanvasPoint(worldCentre);
        irisHole.gameObject.SetActive(true);
        irisHole.SetAsLastSibling(); // over the world and the HUD; panels opened later go above it
        return TweenIris(centre, IrisReach(centre), 0f, duration, Ease.InQuad, null);
    }

    /// <summary>Opens the iris from <paramref name="worldCentre"/>. Does nothing when it is already open.</summary>
    public Tween OpenIris(Vector3 worldCentre, float duration = 0.7f)
    {
        if (!IrisShut) return null;
        var centre = CanvasPoint(worldCentre);
        return TweenIris(centre, 0f, IrisReach(centre), duration, Ease.OutQuad,
            () => irisHole.gameObject.SetActive(false));
    }

    Tween TweenIris(Vector2 centre, float from, float to, float duration, Ease ease, TweenCallback done)
    {
        irisTween?.Kill();
        irisHole.anchoredPosition = centre;
        SetIrisRadius(from);
        irisTween = DOTween.To(() => from, SetIrisRadius, to, duration).SetEase(ease).SetLink(gameObject);
        if (done != null) irisTween.OnComplete(done);
        return irisTween;
    }

    /// <summary>
    /// Sizes the circle to <paramref name="radius"/> canvas units. The disc is redrawn in whole art pixels, so its
    /// edge steps like the rest of the pixel art instead of growing blocky as it scales.
    /// </summary>
    void SetIrisRadius(float radius)
    {
        int r = Mathf.Max(0, Mathf.CeilToInt(radius / ArtPixel));
        if (r != irisPixels)
        {
            irisPixels = r;
            int n = 2 * r + 2;
            if (irisTexture) Destroy(irisTexture);
            irisTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            Color32 ink = IrisInk, clear = new Color32(0, 0, 0, 0);
            float c = n / 2f, r2 = r * r;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                px[y * n + x] = r > 0 && dx * dx + dy * dy <= r2 ? clear : ink;
            }
            irisTexture.SetPixels32(px);
            irisTexture.Apply();
            var img = irisHole.GetComponent<Image>();
            if (img.sprite) Destroy(img.sprite);
            img.sprite = Sprite.Create(irisTexture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
        irisHole.sizeDelta = Vector2.one * ((2 * irisPixels + 2) * ArtPixel);
    }

    /// <summary>A radius that clears the farthest screen corner from <paramref name="centre"/>.</summary>
    float IrisReach(Vector2 centre)
    {
        var half = root.rect.size / 2f;
        float dx = Mathf.Abs(centre.x) + half.x, dy = Mathf.Abs(centre.y) + half.y;
        return Mathf.Sqrt(dx * dx + dy * dy) + 2f * ArtPixel;
    }

    /// <summary>A world position on the canvas, relative to the canvas centre.</summary>
    Vector2 CanvasPoint(Vector3 world)
    {
        var cam = GetComponent<Canvas>().worldCamera;
        var screen = RectTransformUtility.WorldToScreenPoint(cam, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, cam, out var local);
        return local;
    }
}
