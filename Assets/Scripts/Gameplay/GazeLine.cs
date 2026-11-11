using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Dotted line growing from the protagonist's eye toward a target.
/// Its length is the remaining time: when it touches the target, the protagonist sees it.
/// </summary>
public class GazeLine : MonoBehaviour
{
    const float Spacing = 0.32f;
    const float DotSize = 0.13f;

    readonly List<SpriteRenderer> dots = new List<SpriteRenderer>();
    Vector3 eye;
    Transform target;
    Color endColor = DangerColor;

    static readonly Color DangerColor = new Color(1f, 0.25f, 0.2f, 1f);
    /// <summary>Lucky signs want to be seen, so their gaze warms to gold instead of red.</summary>
    static readonly Color LuckyColor = new Color(1f, 0.82f, 0.2f, 1f);

    public void Init(Vector3 eyePosition, Transform targetTransform, bool lucky = false)
    {
        eye = eyePosition;
        target = targetTransform;
        endColor = lucky ? LuckyColor : DangerColor;
    }

    public void SetProgress(float t)
    {
        if (!target) return;
        t = Mathf.Clamp01(t);
        Vector3 full = target.position - eye;
        float length = full.magnitude * t;
        Vector3 dir = full.normalized;
        int count = Mathf.FloorToInt(length / Spacing);
        var color = Color.Lerp(new Color(1f, 1f, 1f, 0.9f), endColor, t * t);

        var dotArt = InteractionArt.Current ? InteractionArt.Current.gazeDot : null;
        while (dots.Count < count)
        {
            // A white pixel dot (tinted below) at its native size, or a soft placeholder circle.
            var dot = dotArt
                ? Placeholder.Shape(transform, "GazeDot", dotArt, Vector2.one, color, 50)
                : Placeholder.Dot(transform, "GazeDot", DotSize, color, 50);
            float size = dotArt ? 1f : DotSize;
            dot.transform.localScale = Vector3.zero;
            dot.transform.DOScale(size, 0.18f).SetEase(Ease.OutBack).SetLink(dot.gameObject);
            dots.Add(dot);
        }

        for (int i = 0; i < dots.Count; i++)
        {
            bool on = i < count;
            dots[i].enabled = on;
            if (!on) continue;
            dots[i].transform.position = eye + dir * (Spacing * (i + 1));
            dots[i].color = color;
        }
    }
}
