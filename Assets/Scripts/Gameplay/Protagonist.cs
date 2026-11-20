using DG.Tweening;
using UnityEngine;

/// <summary>
/// The oblivious office worker. Drawn from <see cref="ProtagonistArt"/> sprites (body, arms, a face per
/// expression, props in hand), or placeholder boxes + a text face when no art is assigned.
/// Can lie in bed, wake up, walk between rooms and loop a small "busy" animation per room.
/// </summary>
public class Protagonist : MonoBehaviour
{
    // Expressions. The strings double as the placeholder text face.
    public const string Calm = "- _ -";
    public const string Shocked = "O o O";
    public const string Happy = "^ u ^";
    public const string Asleep = "u _ u";
    public const string Chewing = "- o -";
    public const string Alert = "o _ o";
    public const string Content = "^ _ ^";
    public const string Whistling = "- 3 -";

    static readonly Vector3 EyeOffset = new Vector3(0.3f, -0.2f, 0);
    // The art is 16 px per unit (big round head on a tiny body, eyes at y ~-0.2): whole-pixel offsets keep the face on the head's pixel grid.
    static readonly Vector3 BodyOffset = new Vector3(0f, -7f / 16f, 0);
    static readonly Vector3 FaceOffset = new Vector3(0f, -5f / 16f, 0);
    const float LookShift = 2f / 16f;

    ProtagonistArt art;
    TextMesh face;               // placeholder face
    SpriteRenderer faceSprite;   // art face
    SpriteRenderer bodySprite, armLeft, armRight, hiddenArm;
    Transform rig;
    SpriteRenderer heldProp;
    Transform heldPivot;         // optional hand pivot the held prop swings about (pointer stick)
    // Hero_Held_Pointer: the fist's centre is this far right of the sprite's centre (26 x 5 art, fist at x 23).
    const float PointerFist = 10f / 16f;
    Tween reaction, faceReset, busy, walkBob, snore;
    string restFace = Calm;      // the face a reaction returns to (whistling while strolling, calm otherwise)

    Transform FaceT => faceSprite ? faceSprite.transform : face.transform;

    /// <summary>Where the gaze line starts. Ignores the rig, so bobbing never moves it.</summary>
    public Vector3 Eye => transform.position + EyeOffset;

    /// <summary>Above the shoulder on the left side of the screen.</summary>
    public Vector3 Shoulder => transform.position + new Vector3(-0.8f, -0.7f, 0);

    public static Protagonist Create(Vector3 position, ProtagonistArt art = null)
    {
        var go = new GameObject("Protagonist");
        go.transform.position = position;
        var p = go.AddComponent<Protagonist>();
        p.art = art && art.body ? art : null;

        // Everything visual sits under a rig so reactions never move the gaze origin.
        p.rig = new GameObject("Rig").transform;
        p.rig.SetParent(go.transform, false);

        if (p.art)
        {
            p.bodySprite = p.Part("Body", p.art.body, BodyOffset, 2);
            p.armLeft = p.Part("ArmLeft", p.art.armLeft, BodyOffset, 3);
            p.armRight = p.Part("ArmRight", p.art.armRight, BodyOffset, 3);
            p.faceSprite = p.Part("Face", p.art.calm, FaceOffset, 4);
        }
        else
        {
            var body = Placeholder.Box(p.rig, "Body", new Vector2(1.2f, 1.1f), new Color(0.25f, 0.35f, 0.55f), 2);
            body.transform.localPosition = new Vector3(0, -1.3f, 0);
            var head = Placeholder.Box(p.rig, "Head", new Vector2(1.9f, 1.5f), new Color(0.96f, 0.8f, 0.66f), 3);
            head.transform.localPosition = new Vector3(0, -0.1f, 0);
            p.face = Placeholder.Label(p.rig, Calm, 0.42f, new Color(0.15f, 0.12f, 0.1f), 4);
            p.FaceT.localPosition = FaceOffset;
        }

        // Calm breathing, and an occasional blink.
        p.rig.DOScaleY(1.025f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(go);
        DOTween.Sequence()
            .AppendInterval(2.8f)
            .Append(p.FaceT.DOScaleY(0.1f, 0.06f))
            .Append(p.FaceT.DOScaleY(1f, 0.06f))
            .SetLoops(-1)
            .SetLink(go);
        return p;
    }

    SpriteRenderer Part(string name, Sprite sprite, Vector3 localPos, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(rig, false);
        sr.transform.localPosition = localPos;
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    void SetFace(string expression)
    {
        if (faceSprite) faceSprite.sprite = art.Face(expression) ? art.Face(expression) : art.calm;
        else face.text = expression;
    }

    // ---------- Reactions ----------

    public void React(string expression, bool shake)
    {
        SetFace(expression);
        reaction?.Complete();
        if (walkBob == null) rig.localPosition = Vector3.zero;

        if (shake)
            reaction = rig.DOShakePosition(0.45f, new Vector3(0.25f, 0.1f, 0), 30, 90, false, true).SetLink(gameObject);
        else if (expression == Happy)
            reaction = rig.DOLocalJump(Vector3.zero, 0.4f, 1, 0.35f).SetLink(gameObject);
        else
            reaction = rig.DOPunchRotation(new Vector3(0, 0, 6f), 0.35f, 6, 0.5f).SetLink(gameObject);

        faceReset?.Kill();
        faceReset = DOVirtual.DelayedCall(0.8f, () => SetFace(restFace)).SetLink(gameObject);
    }

    /// <summary>Turn the face toward something (the face shifts toward it).</summary>
    public void LookAt(Vector3 target)
    {
        float side = Mathf.Sign(target.x - transform.position.x);
        FaceT.DOKill();
        FaceT.DOLocalMoveX(FaceOffset.x + side * LookShift, 0.2f).SetLink(gameObject);
    }

    // ---------- Day script ----------

    /// <summary>True while wearing pajamas (the morning rooms before heading out).</summary>
    public bool InPajamas { get; private set; }

    /// <summary>
    /// Pajamas or the work shirt and tie. With <paramref name="poof"/> the change happens in a little
    /// puff (used when he dresses on the way to the door). No effect without art.
    /// </summary>
    public void SetPajamas(bool on, bool poof = false)
    {
        if (InPajamas == on && !poof) return;
        InPajamas = on;
        if (!bodySprite) return;
        bodySprite.sprite = on && art.pajamas ? art.pajamas : art.body;
        if (!poof) return;
        var at = transform.position + BodyOffset + new Vector3(0, -0.4f, 0);
        Juice.Burst(at, Color.white, 12, 1.1f, 0.26f, 60);
        Sfx.Play("page", Sfx.Level.Feedback, 1.2f);
    }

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
        SetFace(Calm);
        FaceT.localPosition = FaceOffset;
    }

    /// <summary>Lying on the bed, asleep.</summary>
    public void LieDown(Vector3 position)
    {
        ResetPose(position);
        rig.localRotation = Quaternion.Euler(0, 0, 90f); // head to the left, toward the pillow
        SetFace(Asleep);
        // Snores drift over the title screen, but not over a rules card covering the bedroom.
        snore = DOVirtual.DelayedCall(1.1f, () =>
            {
                if (!GameUI.CardOpen)
                    FloatingText.Spawn(transform.position + new Vector3(-0.3f, 1.1f), "z z Z", new Color(0.35f, 0.35f, 0.6f), 0.35f);
            })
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
                SetFace(Shocked);
                FloatingText.Spawn(transform.position + new Vector3(-1.2f, 0.8f), "!", new Color(0.8f, 0.3f, 0.2f), 0.6f);
            })
            .Append(rig.DOLocalRotate(Vector3.zero, 0.45f).SetEase(Ease.OutBack))
            .AppendCallback(() =>
            {
                SetFace(Chewing);
                FloatingText.Spawn(transform.position + new Vector3(0, 1.4f), Loc.T("*yaaawn*"), new Color(0.35f, 0.35f, 0.5f), 0.32f);
            })
            .Append(rig.DOPunchRotation(new Vector3(0, 0, 8f), 0.6f, 4, 0.5f))
            .Append(transform.DOJump(standSpot, 1.0f, 1, 0.5f))
            .AppendCallback(() => SetFace(Calm))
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

        // Duration from the distance, not SetSpeedBased: DOTween ignores that on a tween nested in a Sequence
        // (ExitThrough), where the speed would be read as a duration in seconds.
        float time = Vector3.Distance(transform.position, target) / Mathf.Max(speed, 0.01f);
        return transform.DOMove(target, time).SetEase(Ease.Linear).SetLink(gameObject)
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
        if (face) { var fc = face.color; fc.a = a; face.color = fc; }
    }

    /// <summary>Loop a small animation that shows what the protagonist is doing in this room.</summary>
    public void SetBusy(StationAction action)
    {
        StopBusy();
        switch (action)
        {
            case StationAction.BrushTeeth:
                // Brush head at the corner of the mouth, the fist just outside the cheek.
                heldProp = Hold(new Vector2(0.9f, 0.16f), new Color(0.3f, 0.75f, 0.95f), new Vector3(0.66f, -0.6f), art ? art.toothbrush : null);
                busy = heldProp.transform.DOLocalMoveX(0.8f, 0.12f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;

            case StationAction.EatBread:
                heldProp = Hold(new Vector2(0.7f, 0.55f), new Color(0.88f, 0.68f, 0.38f), new Vector3(0.75f, -1.1f), art ? art.bread : null);
                var bread = heldProp.transform;
                busy = DOTween.Sequence()
                    .AppendInterval(0.6f)
                    .Append(bread.DOLocalMove(new Vector3(0.45f, -0.55f), 0.12f))
                    .AppendCallback(() =>
                    {
                        SetFace(Chewing);
                        FloatingText.Spawn(transform.position + new Vector3(0.9f, 1.2f), Loc.T("nom"), new Color(0.45f, 0.3f, 0.15f), 0.28f);
                    })
                    .Append(bread.DOLocalMove(new Vector3(0.75f, -1.1f), 0.15f))
                    .AppendInterval(0.3f)
                    .AppendCallback(() => SetFace(Calm))
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.PutOnShoes:
                busy = rig.DOLocalRotate(new Vector3(0, 0, -12f), 0.45f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;

            case StationAction.Whistle:
                // Carefree sway with a little tune.
                restFace = Whistling;
                SetFace(Whistling);
                busy = DOTween.Sequence()
                    .Append(rig.DOLocalRotate(new Vector3(0, 0, 4f), 0.5f).SetEase(Ease.InOutSine))
                    .AppendCallback(() =>
                        FloatingText.Spawn(transform.position + new Vector3(Random.Range(0.5f, 1.2f), 1.3f), Loc.T("~ la ~"),
                            new Color(0.3f, 0.35f, 0.6f), 0.3f))
                    .Append(rig.DOLocalRotate(new Vector3(0, 0, -4f), 0.5f).SetEase(Ease.InOutSine))
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.CheckWatch:
                // Raise the wrist, glance at the watch, lower it again.
                heldProp = Hold(new Vector2(0.45f, 0.35f), new Color(0.9f, 0.8f, 0.3f), new Vector3(0.7f, -1.3f), art ? art.watch : null);
                var watch = heldProp.transform;
                busy = DOTween.Sequence()
                    .AppendInterval(0.8f)
                    // Up to the chest, below the eye, and look down at it.
                    .Append(watch.DOLocalMove(new Vector3(0.85f, -0.8f), 0.2f).SetEase(Ease.OutQuad))
                    .AppendCallback(() => { SetFace(Alert); FaceT.localPosition = FaceOffset + new Vector3(LookShift, -LookShift); })
                    .AppendInterval(0.6f)
                    .Append(watch.DOLocalMove(new Vector3(0.7f, -1.3f), 0.2f))
                    .AppendCallback(() => { SetFace(Calm); FaceT.localPosition = FaceOffset; })
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.WaitForBus:
                // Impatient foot tapping, glancing down the road.
                FaceT.localPosition = FaceOffset + new Vector3(LookShift, 0);
                busy = DOTween.Sequence()
                    .Append(rig.DOLocalMoveY(0.12f, 0.08f))
                    .Append(rig.DOLocalMoveY(0f, 0.08f))
                    .AppendInterval(0.25f)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.Typing:
                // Hands hammering a keyboard, with the odd "clack".
                heldProp = Hold(new Vector2(1.1f, 0.22f), new Color(0.85f, 0.85f, 0.9f), new Vector3(0.6f, -1.25f), art ? art.keyboard : null);
                // The keyboard art has both fists on it, so both hands go (else three hands show).
                if (art && art.keyboard) { armLeft.enabled = false; armRight.enabled = false; }
                var keys = heldProp.transform;
                busy = DOTween.Sequence()
                    .Append(keys.DOLocalMoveY(-1.17f, 0.06f))
                    .Append(keys.DOLocalMoveY(-1.25f, 0.06f))
                    .Append(keys.DOLocalMoveY(-1.17f, 0.06f))
                    .Append(keys.DOLocalMoveY(-1.25f, 0.06f))
                    .AppendCallback(() =>
                    {
                        if (Random.value < 0.35f)
                            FloatingText.Spawn(transform.position + new Vector3(1.2f, -0.6f), Loc.T("clack"), new Color(0.4f, 0.4f, 0.5f), 0.26f);
                    })
                    .AppendInterval(0.15f)
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.SipCoffee:
                // Bring the mug up for a sip now and then.
                heldProp = Hold(new Vector2(0.5f, 0.55f), new Color(0.95f, 0.95f, 0.95f), new Vector3(0.75f, -1.05f), art ? art.mug : null);
                var mug = heldProp.transform;
                busy = DOTween.Sequence()
                    .AppendInterval(1.0f)
                    // Up to the corner of the mouth and tipped toward it, not in front of the face.
                    .Append(mug.DOLocalMove(new Vector3(0.62f, -0.66f), 0.25f).SetEase(Ease.OutQuad))
                    .Join(mug.DOLocalRotate(new Vector3(0, 0, 28f), 0.25f))
                    .AppendCallback(() => SetFace(Chewing))
                    .AppendInterval(0.5f)
                    .AppendCallback(() =>
                    {
                        SetFace(Content);
                        FloatingText.Spawn(transform.position + new Vector3(0.9f, 1.2f), Loc.T("ahh"), new Color(0.45f, 0.3f, 0.15f), 0.28f);
                    })
                    .Append(mug.DOLocalMove(new Vector3(0.75f, -1.05f), 0.25f))
                    .Join(mug.DOLocalRotate(Vector3.zero, 0.25f))
                    .AppendCallback(() => SetFace(Calm))
                    .SetLoops(-1)
                    .SetLink(gameObject);
                break;

            case StationAction.Presenting:
                // Pointer stick tapping the whiteboard behind him (to his left).
                FaceT.localPosition = FaceOffset - new Vector3(LookShift, 0);
                heldProp = Hold(new Vector2(1.6f, 0.1f), new Color(0.3f, 0.25f, 0.2f), new Vector3(-1.15f, -0.75f), art ? art.pointer : null);
                if (art && art.pointer)
                {
                    // The fist sits where the left hand is, raised to the shoulder, and the stick swings
                    // about the fist (a pivot at the hand) pointing up-left at the whiteboard.
                    heldPivot = new GameObject("PointerHand").transform;
                    heldPivot.SetParent(rig, false);
                    heldPivot.localPosition = new Vector3(-0.8f, -1.0f);
                    heldProp.transform.SetParent(heldPivot, false);
                    heldProp.transform.localPosition = new Vector3(-PointerFist, 0f);
                    heldPivot.localRotation = Quaternion.Euler(0, 0, -38f);
                    busy = heldPivot.DOLocalRotate(new Vector3(0, 0, -50f), 0.35f).SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                }
                else
                    busy = heldProp.transform.DOLocalRotate(new Vector3(0, 0, -18f), 0.35f).SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                break;

            case StationAction.FixTie:
                heldProp = Hold(new Vector2(0.3f, 0.9f), new Color(0.8f, 0.2f, 0.25f), new Vector3(0, -1.1f), art ? art.tie : null);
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
        if (heldPivot) Destroy(heldPivot.gameObject);
        heldPivot = null;
        if (hiddenArm) hiddenArm.enabled = true;
        hiddenArm = null;
        if (armLeft) armLeft.enabled = true;
        if (armRight) armRight.enabled = true;
        rig.DOKill(); // also stops a lean from PutOnShoes; restart breathing below
        rig.localRotation = Quaternion.identity;
        rig.localScale = Vector3.one;
        rig.DOScaleY(1.025f, 1.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        rig.localPosition = Vector3.zero;
        restFace = Calm;
        SetFace(Calm);
        FaceT.localPosition = FaceOffset;
    }

    /// <summary>A prop in hand. With art, the art includes the hand, so that side's arm is hidden.</summary>
    SpriteRenderer Hold(Vector2 size, Color color, Vector3 localPos, Sprite sprite)
    {
        if (!sprite)
        {
            var box = Placeholder.Box(rig, "HeldProp", size, color, 5);
            box.transform.localPosition = localPos;
            return box;
        }
        hiddenArm = localPos.x < -0.2f ? armLeft : armRight;
        if (hiddenArm) hiddenArm.enabled = false;
        return Part("HeldProp", sprite, localPos, 5);
    }
}
