using DG.Tweening;
using UnityEngine;

/// <summary>Short feedback text that pops in, drifts up and fades.</summary>
public class FloatingText : MonoBehaviour
{
    /// <summary>Removes every floating text still on screen (e.g. when a full-screen layer opens over the world).</summary>
    public static void ClearAll()
    {
        foreach (var text in FindObjectsByType<FloatingText>())
            Destroy(text.gameObject);
    }

    public static void Spawn(Vector3 pos, string text, Color color, float height = 0.45f)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = pos;
        go.AddComponent<FloatingText>();
        // A hard drop shadow, one font pixel down-right, keeps the coloured text readable on any wall.
        var shadow = Placeholder.Label(go.transform, text, height, new Color(0.17f, 0.14f, 0.2f, 0.75f), 499);
        var tm = Placeholder.Label(go.transform, text, height, color, 500);
        float px = tm.characterSize * 0.1f;
        shadow.transform.localPosition = new Vector3(px, -px, 0f);
        float shadowAlpha = shadow.color.a;

        go.transform.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(go.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
            .Join(go.transform.DOMoveY(pos.y + 1.2f, 1.1f).SetEase(Ease.OutCubic))
            .Insert(0.55f, DOTween.To(() => tm.color.a, a =>
            {
                var c = tm.color; c.a = a; tm.color = c;
                var s = shadow.color; s.a = a * shadowAlpha; shadow.color = s;
            }, 0f, 0.55f))
            .SetLink(go)
            .OnComplete(() => Destroy(go));
    }
}
