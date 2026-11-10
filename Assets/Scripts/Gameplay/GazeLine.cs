using System.Collections.Generic;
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

    public void Init(Vector3 eyePosition, Transform targetTransform)
    {
        eye = eyePosition;
        target = targetTransform;
    }

    public void SetProgress(float t)
    {
        if (!target) return;
        t = Mathf.Clamp01(t);
        Vector3 full = target.position - eye;
        float length = full.magnitude * t;
        Vector3 dir = full.normalized;
        int count = Mathf.FloorToInt(length / Spacing);
        var color = Color.Lerp(new Color(1f, 1f, 1f, 0.9f), new Color(1f, 0.25f, 0.2f, 1f), t * t);

        while (dots.Count < count)
            dots.Add(Placeholder.Dot(transform, "GazeDot", DotSize, color, 50));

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
