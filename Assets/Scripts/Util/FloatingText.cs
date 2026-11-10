using DG.Tweening;
using UnityEngine;

/// <summary>Short feedback text that pops in, drifts up and fades.</summary>
public class FloatingText : MonoBehaviour
{
    public static void Spawn(Vector3 pos, string text, Color color, float height = 0.45f)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = pos;
        go.AddComponent<FloatingText>();
        var tm = Placeholder.Label(go.transform, text, height, color, 500);

        go.transform.localScale = Vector3.zero;
        DOTween.Sequence()
            .Append(go.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack))
            .Join(go.transform.DOMoveY(pos.y + 1.2f, 1.1f).SetEase(Ease.OutCubic))
            .Insert(0.55f, DOTween.To(() => tm.color.a, a => { var c = tm.color; c.a = a; tm.color = c; }, 0f, 0.55f))
            .SetLink(go)
            .OnComplete(() => Destroy(go));
    }
}
