using DG.Tweening;
using UnityEngine;

/// <summary>The oblivious office worker. Placeholder: boxes + a text face (calm / shocked / happy).</summary>
public class Protagonist : MonoBehaviour
{
    public const string Calm = "- _ -";
    public const string Shocked = "O o O";
    public const string Happy = "^ u ^";

    TextMesh face;
    Transform rig;
    Vector3 home;
    Tween reaction, faceReset;

    public Vector3 Eye => home + new Vector3(0.45f, 1.75f, 0);

    public static Protagonist Create(Vector3 position)
    {
        var go = new GameObject("Protagonist");
        go.transform.position = position;
        var p = go.AddComponent<Protagonist>();
        p.home = position;

        // Everything visual sits under a rig so reactions never move the gaze origin.
        p.rig = new GameObject("Rig").transform;
        p.rig.SetParent(go.transform, false);

        var body = Placeholder.Box(p.rig, "Body", new Vector2(2.2f, 2.6f), new Color(0.25f, 0.35f, 0.55f), 2);
        body.transform.localPosition = new Vector3(0, -0.6f, 0);
        var head = Placeholder.Box(p.rig, "Head", new Vector2(1.7f, 1.5f), new Color(0.96f, 0.8f, 0.66f), 3);
        head.transform.localPosition = new Vector3(0, 1.55f, 0);
        p.face = Placeholder.Label(p.rig, Calm, 0.42f, new Color(0.15f, 0.12f, 0.1f), 4);
        p.face.transform.localPosition = new Vector3(0.1f, 1.55f, 0);

        // Calm breathing, and an occasional blink.
        p.rig.DOScaleY(1.025f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(go);
        DOTween.Sequence()
            .AppendInterval(2.8f)
            .Append(p.face.transform.DOScaleY(0.1f, 0.06f))
            .Append(p.face.transform.DOScaleY(1f, 0.06f))
            .SetLoops(-1)
            .SetLink(go);
        return p;
    }

    public void React(string expression, bool shake)
    {
        face.text = expression;
        reaction?.Complete();
        rig.localPosition = Vector3.zero;

        if (shake)
            reaction = rig.DOShakePosition(0.45f, new Vector3(0.25f, 0.1f, 0), 30, 90, false, true).SetLink(gameObject);
        else if (expression == Happy)
            reaction = rig.DOLocalJump(Vector3.zero, 0.4f, 1, 0.35f).SetLink(gameObject);
        else
            reaction = rig.DOPunchRotation(new Vector3(0, 0, 6f), 0.35f, 6, 0.5f).SetLink(gameObject);

        faceReset?.Kill();
        faceReset = DOVirtual.DelayedCall(0.8f, () => face.text = Calm).SetLink(gameObject);
    }
}
