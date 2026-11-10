using DG.Tweening;
using UnityEngine;

/// <summary>
/// The oblivious office worker. Placeholder: boxes + a text face (calm / shocked / happy).
/// Can lie in bed, wake up, walk between rooms and loop a small "busy" animation per room.
/// </summary>
public class Protagonist : MonoBehaviour
{
    public const string Calm = "- _ -";
    public const string Shocked = "O o O";
    public const string Happy = "^ u ^";
    const string Asleep = "u _ u";
    const string Chewing = "- o -";

    static readonly Vector3 EyeOffset = new Vector3(0.45f, 1.75f, 0);
    static readonly Vector3 FaceOffset = new Vector3(0.1f, 1.55f, 0);

    TextMesh face;
    Transform rig;
    SpriteRenderer heldProp;
    Tween reaction, faceReset, busy, walkBob, snore;

    /// <summary>Where the gaze line starts. Ignores the rig, so bobbing never moves it.</summary>
    public Vector3 Eye => transform.position + EyeOffset;

    /// <summary>Above the shoulder on the left side of the screen.</summary>
    public Vector3 Shoulder => transform.position + new Vector3(-1.1f, 1.0f, 0);

    public static Protagonist Create(Vector3 position)
    {
        var go = new GameObject("Protagonist");
        go.transform.position = position;
        var p = go.AddComponent<Protagonist>();

        // Everything visual sits under a rig so reactions never move the gaze origin.
        p.rig = new GameObject("Rig").transform;
        p.rig.SetParent(go.transform, false);

        var body = Placeholder.Box(p.rig, "Body", new Vector2(2.2f, 2.6f), new Color(0.25f, 0.35f, 0.55f), 2);
        body.transform.localPosition = new Vector3(0, -0.6f, 0);
        var head = Placeholder.Box(p.rig, "Head", new Vector2(1.7f, 1.5f), new Color(0.96f, 0.8f, 0.66f), 3);
        head.transform.localPosition = new Vector3(0, 1.55f, 0);
        p.face = Placeholder.Label(p.rig, Calm, 0.42f, new Color(0.15f, 0.12f, 0.1f), 4);
        p.face.transform.localPosition = FaceOffset;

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

    // ---------- Reactions ----------

    public void React(string expression, bool shake)
    {
        face.text = expression;
        reaction?.Complete();
        if (walkBob == null) rig.localPosition = Vector3.zero;

        if (shake)
            reaction = rig.DOShakePosition(0.45f, new Vector3(0.25f, 0.1f, 0), 30, 90, false, true).SetLink(gameObject);
        else if (expression == Happy)
            reaction = rig.DOLocalJump(Vector3.zero, 0.4f, 1, 0.35f).SetLink(gameObject);
        else
            reaction = rig.DOPunchRotation(new Vector3(0, 0, 6f), 0.35f, 6, 0.5f).SetLink(gameObject);

        faceReset?.Kill();
        faceReset = DOVirtual.DelayedCall(0.8f, () => face.text = Calm).SetLink(gameObject);
    }

    /// <summary>Turn the face toward something (the face shifts toward it).</summary>
    public void LookAt(Vector3 target)
    {
        float side = Mathf.Sign(target.x - transform.position.x);
        face.transform.DOKill();
        face.transform.DOLocalMoveX(FaceOffset.x + side * 0.22f, 0.2f).SetLink(gameObject);
    }

    // ---------- Day script ----------

    /// <summary>Back to standing, idle, full size at <paramref name="position"/>.</summary>
    public void ResetPose(Vector3 position)
    {
        StopBusy();
        snore?.Kill();
        walkBob?.Kill();
        walkBob = null;
        transform.DOKill();
        transform.position = position;
        transform.localScale = Vector3.one;
        SetAlpha(1f); // after fading out through a door
        rig.localPosition = Vector3.zero;
        rig.localRotation = Quaternion.identity;
        face.text = Calm;
        face.transform.localPosition = FaceOffset;
    }

    /// <summary>Lying on the bed, asleep.</summary>
    public void LieDown(Vector3 position)
    {
        ResetPose(position);
        rig.localRotation = Quaternion.Euler(0, 0, 90f); // head to the left, toward the pillow
        face.text = Asleep;
        snore = DOVirtual.DelayedCall(1.1f, () =>
                FloatingText.Spawn(transform.position + new Vector3(-1.2f, 1.2f), "z z Z", new Color(0.35f, 0.35f, 0.6f), 0.35f))
            .SetLoops(-1).SetLink(gameObject);
    }

    /// <summary>Sit up, stretch, and hop out of bed to <paramref name="standSpot"/>.</summary>
    public Tween WakeUp(Vector3 standSpot)
    {
        snore?.Kill();
        return DOTween.Sequence()
            .AppendInterval(0.4f)
            .AppendCallback(() =>
            {
                face.text = Shocked;
                FloatingText.Spawn(transform.position + new Vector3(-1.5f, 1.5f), "!", new Color(0.8f, 0.3f, 0.2f), 0.6f);
            })
            .Append(rig.DOLocalRotate(Vector3.zero, 0.45f).SetEase(Ease.OutBack))
            .AppendCallback(() =>
            {
                face.text = "- o -";
                FloatingText.Spawn(transform.position + new Vector3(0, 2.6f), "*yaaawn*", new Color(0.35f, 0.35f, 0.5f), 0.32f);
            })
            .Append(rig.DOPunchRotation(new Vector3(0, 0, 8f), 0.6f, 4, 0.5f))
            .Append(transform.DOJump(standSpot, 1.0f, 1, 0.5f))
            .AppendCallback(() => face.text = Calm)
            .SetLink(gameObject);
    }

    /// <summary>Walk to <paramref name="target"/> with a little step bounce. Speed is in units per second.</summary>
    public Tween WalkTo(Vector3 target, float speed)
    {
        StopBusy();
        LookAt(target);
        walkBob?.Kill();
        rig.localPosition = Vector3.zero;
        walkBob = rig.DOLocalMoveY(0.2f, 0.17f).SetEase(Ease.OutQuad).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);

        return transform.DOMove(target, speed).SetSpeedBased().SetEase(Ease.Linear).SetLink(gameObject)
            .OnComplete(() =>
            {
                walkBob?.Kill();
                walkBob = null;
                rig.localPosition = Vector3.zero;
            });
    }

    /// <summary>Walk into a doorway and vanish through it.</summary>
    public Tween ExitThrough(Vector3 door, float speed)
    {
        return DOTween.Sequence()
            .Append(WalkTo(door, speed))
            .Append(transform.DOScale(new Vector3(0.6f, 0.6f, 1f), 0.35f).SetEase(Ease.InBack))
            .Join(DOTween.To(() => 1f, a => SetAlpha(a), 0f, 0.35f))
            .SetLink(gameObject);
    }

    void SetAlpha(float a)
    {
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>()) { var c = sr.color; c.a = a; sr.color = c; }
        var fc = face.color; fc.a = a; face.color = fc;
    }

    /// <summary>Loop a small animation that shows what the protagonist is doing in this room.</summary>
    public void SetBusy(StationAction action)
    {
        StopBusy();
        switch (action)
        {
            case StationAction.BrushTeeth:
                heldProp = Hold(new Vector2(0.9f, 0.16f), new Color(0.3f, 0.75f, 0.95f), new Vector3(0.75f, 1.2f));
                busy = heldProp.transform.DOLocalMoveX(1.0f, 0.12f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;

            case StationAction.EatBread:
                heldProp = Hold(new Vector2(0.7f, 0.55f), new Color(0.88f, 0.68f, 0.38f), new Vector3(1.0f, 0.9f));
                var bread = heldProp.transform;
                busy = DOTween.Sequence()
                    .AppendInterval(0.6f)
                    .Append(bread.DOLocalMove(new Vector3(0.6f, 1.25f), 0.12f))
                    .AppendCallback(() =>
                    {
                        face.text = Chewing;
                        FloatingText.Spawn(transform.position + new Vector3(1.1f, 2.4f), "nom", new Color(0.45f, 0.3f, 0.15f), 0.28f);
                    })
                    .Append(bread.DOLocalMove(new Vector3(1.0f, 0.9f), 0.15f))
                    .AppendInterval(0.3f)
                    .AppendCallback(() => face.text = Calm)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.PutOnShoes:
                busy = rig.DOLocalRotate(new Vector3(0, 0, -12f), 0.45f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;

            case StationAction.Whistle:
                // Carefree sway with a little tune.
                face.text = "- 3 -";
                busy = DOTween.Sequence()
                    .Append(rig.DOLocalRotate(new Vector3(0, 0, 4f), 0.5f).SetEase(Ease.InOutSine))
                    .AppendCallback(() =>
                        FloatingText.Spawn(transform.position + new Vector3(Random.Range(0.6f, 1.4f), 2.5f), "~ la ~",
                            new Color(0.3f, 0.35f, 0.6f), 0.3f))
                    .Append(rig.DOLocalRotate(new Vector3(0, 0, -4f), 0.5f).SetEase(Ease.InOutSine))
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.CheckWatch:
                // Raise the wrist, glance at the watch, lower it again.
                heldProp = Hold(new Vector2(0.45f, 0.35f), new Color(0.9f, 0.8f, 0.3f), new Vector3(1.0f, -0.5f));
                var watch = heldProp.transform;
                busy = DOTween.Sequence()
                    .AppendInterval(0.8f)
                    .Append(watch.DOLocalMove(new Vector3(0.95f, 1.0f), 0.2f).SetEase(Ease.OutQuad))
                    .AppendCallback(() => face.text = "o _ o")
                    .AppendInterval(0.6f)
                    .Append(watch.DOLocalMove(new Vector3(1.0f, -0.5f), 0.2f))
                    .AppendCallback(() => face.text = Calm)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.WaitForBus:
                // Impatient foot tapping, glancing down the road.
                face.transform.localPosition = FaceOffset + new Vector3(0.22f, 0);
                busy = DOTween.Sequence()
                    .Append(rig.DOLocalMoveY(0.12f, 0.08f))
                    .Append(rig.DOLocalMoveY(0f, 0.08f))
                    .AppendInterval(0.25f)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.Typing:
                // Hands hammering a keyboard, with the odd "clack".
                heldProp = Hold(new Vector2(1.1f, 0.22f), new Color(0.85f, 0.85f, 0.9f), new Vector3(1.0f, -0.2f));
                var keys = heldProp.transform;
                busy = DOTween.Sequence()
                    .Append(keys.DOLocalMoveY(-0.12f, 0.06f))
                    .Append(keys.DOLocalMoveY(-0.2f, 0.06f))
                    .Append(keys.DOLocalMoveY(-0.12f, 0.06f))
                    .Append(keys.DOLocalMoveY(-0.2f, 0.06f))
                    .AppendCallback(() =>
                    {
                        if (Random.value < 0.35f)
                            FloatingText.Spawn(transform.position + new Vector3(1.5f, 0.6f), "clack", new Color(0.4f, 0.4f, 0.5f), 0.26f);
                    })
                    .AppendInterval(0.15f)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.SipCoffee:
                // Bring the mug up for a sip now and then.
                heldProp = Hold(new Vector2(0.5f, 0.55f), new Color(0.95f, 0.95f, 0.95f), new Vector3(1.1f, 0.2f));
                var mug = heldProp.transform;
                busy = DOTween.Sequence()
                    .AppendInterval(1.0f)
                    .Append(mug.DOLocalMove(new Vector3(0.7f, 1.2f), 0.25f).SetEase(Ease.OutQuad))
                    .AppendCallback(() => face.text = "- o -")
                    .AppendInterval(0.5f)
                    .AppendCallback(() =>
                    {
                        face.text = "^ _ ^";
                        FloatingText.Spawn(transform.position + new Vector3(1.0f, 2.4f), "ahh", new Color(0.45f, 0.3f, 0.15f), 0.28f);
                    })
                    .Append(mug.DOLocalMove(new Vector3(1.1f, 0.2f), 0.25f))
                    .AppendCallback(() => face.text = Calm)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.Presenting:
                // Pointer stick tapping the whiteboard behind him (to his left).
                face.transform.localPosition = FaceOffset - new Vector3(0.22f, 0);
                heldProp = Hold(new Vector2(1.6f, 0.1f), new Color(0.3f, 0.25f, 0.2f), new Vector3(-1.4f, 0.9f));
                busy = heldProp.transform.DOLocalRotate(new Vector3(0, 0, -18f), 0.35f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;

            case StationAction.FixTie:
                heldProp = Hold(new Vector2(0.3f, 0.9f), new Color(0.8f, 0.2f, 0.25f), new Vector3(0, 0.15f));
                busy = heldProp.transform.DOLocalRotate(new Vector3(0, 0, 14f), 0.25f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;
        }
    }

    public void StopBusy()
    {
        busy?.Kill();
        busy = null;
        if (heldProp) Destroy(heldProp.gameObject);
        heldProp = null;
        rig.DOKill(); // also stops a lean from PutOnShoes; restart breathing below
        rig.localRotation = Quaternion.identity;
        rig.localScale = Vector3.one;
        rig.DOScaleY(1.025f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        rig.localPosition = Vector3.zero;
        face.text = Calm;
        face.transform.localPosition = FaceOffset;
    }

    SpriteRenderer Hold(Vector2 size, Color color, Vector3 localPos)
    {
        var sr = Placeholder.Box(rig, "HeldProp", size, color, 5);
        sr.transform.localPosition = localPos;
        return sr;
    }
}
