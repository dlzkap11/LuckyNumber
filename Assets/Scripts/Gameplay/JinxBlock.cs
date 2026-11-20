using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Base for the four interaction types. Owns the gaze timer and the placeholder visuals;
/// subclasses only decide when the player has "blocked" the object.
/// </summary>
public abstract partial class JinxBlock : MonoBehaviour
{
    public static readonly Vector2 BodySize = new Vector2(1.5f, 1.5f);
    const float UrgentAt = 0.7f;
    /// <summary>Sorting order of the hint plate, above every jinx body (10).</summary>
    const int HintOrder = 14;

    public JinxData Data { get; private set; }
    public int AnchorIndex { get; set; }

    /// <summary>A clickable drag handle apart from the body, if this jinx has one (see <see cref="DragBlock"/>).</summary>
    public virtual Vector3? HandlePosition => null;

    /// <summary>bool = the player blocked it before the protagonist saw it.</summary>
    public event Action<JinxBlock, bool> Resolved;

    protected float timeLimit;
    protected float elapsed;
    protected bool resolved;
    /// <summary>Hit-area multiplier from the Big Hand upgrade (1 without it); also applies to drag handles.</summary>
    protected float reach = 1f;
    bool exitBlocked;
    protected SpriteRenderer body;
    protected GazeLine gaze;
    LabelChip hint;

    static readonly Color HintInk = new Color(0.17f, 0.14f, 0.2f);
    static readonly Color HintPlate = new Color(1f, 0.97f, 0.88f);
    /// <summary>The protagonist's shoulder, for drop zones on the protagonist (salt over the shoulder).</summary>
    protected Vector3 shoulder;

    Transform visual;
    Vector3 bodyScale = Vector3.one;
    Tween punchTween, urgentTween;

    /// <summary>Parent for anything that should pop, bob and vanish with the object.</summary>
    protected Transform Visual => visual;

    public void Init(JinxData data, float limit, Vector3 eyePosition, Vector3 protagonistShoulder, bool bigHand, bool highlightLucky)
    {
        Data = data;
        timeLimit = Mathf.Max(0.1f, limit); // elapsed / timeLimit drives the gaze; never divide by zero
        shoulder = protagonistShoulder;
        reach = bigHand ? 1.3f : 1f;

        // All visuals live under one child so tweens never fight over the root (which the drag moves).
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        body = Placeholder.Box(visual, "Body", BodySize, data.placeholderColor, 10);
        if (data.sprite)
        {
            // Pixel art is shown at its native size (crisp pixels, same density as the rooms);
            // only art bigger than the placeholder box is shrunk to fit.
            body.sprite = data.sprite;
            body.color = Color.white;
            var size = data.sprite.bounds.size;
            float fit = Mathf.Min(1f, Mathf.Min(BodySize.x / size.x, BodySize.y / size.y));
            body.transform.localScale = new Vector3(fit, fit, 1f);
        }
        bodyScale = body.transform.localScale;
        if (highlightLucky && data.isLucky)
        {
            var auraArt = InteractionArt.Current ? InteractionArt.Current.luckyAura : null;
            var outline = auraArt
                ? Placeholder.Shape(visual, "LuckyOutline", auraArt, Vector2.one, Color.white, 9)
                : Placeholder.Box(visual, "LuckyOutline", BodySize + new Vector2(0.22f, 0.22f), new Color(0.3f, 0.9f, 0.35f), 9);
            outline.DOFade(0.35f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        }

        // A big text label only stands in for missing art.
        if (!data.sprite && !string.IsNullOrEmpty(data.label))
            Placeholder.Label(visual, Loc.T(data.label), 0.4f, Color.white, 11);

        // "HOLD to cover" on a plate above the object, the verb coloured by interaction type.
        hint = LabelChip.Create(visual, "", 0.26f, HintInk, HintPlate, HintOrder);
        hint.transform.localPosition = new Vector3(0, BodySize.y / 2 + 0.42f, 0);
        SetHint(Loc.T(data.hint));

        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = BodySize * reach;

        gaze = new GameObject("GazeLine").AddComponent<GazeLine>();
        gaze.Init(eyePosition, transform, data.isLucky);

        // Pop in, then bob gently while waiting. (Infinite loops can't be nested in a Sequence.)
        // A peeking object slides out from hiding instead (see InitMotion) and keeps still once out.
        if (data.motion != MotionType.Peek)
        {
            visual.localScale = Vector3.zero;
            visual.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject)
                .OnComplete(() =>
                {
                    if (!resolved)
                        visual.DOLocalMoveY(0.08f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
                });
        }

        Sfx.Play("spawn", Sfx.Level.Feedback, 1f, 0.1f);
        OnInit();
        InitMotion(); // after OnInit: drag handles are placed from the spawn spot, before a roll moves the object off it
    }

    protected virtual void OnInit() { }

    /// <summary>Shows a hint like "HOLD to cover", with the leading verb in the interaction's colour.</summary>
    protected void SetHint(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            hint.gameObject.SetActive(false);
            return;
        }
        hint.gameObject.SetActive(true);
        int space = text.IndexOf(' ');
        string verb = space < 0 ? text : text.Substring(0, space);
        string rest = space < 0 ? "" : text.Substring(space);
        hint.SetText($"<color=#{ColorUtility.ToHtmlStringRGB(VerbColor(Data.interaction))}>{verb}</color>{rest}");
    }

    /// <summary>The colour of an interaction's verb, on the hints and on the rules card.</summary>
    public static Color VerbColor(InteractionType type)
    {
        switch (type)
        {
            case InteractionType.Click: return new Color(0.16f, 0.42f, 0.55f);
            case InteractionType.Hold: return new Color(0.7f, 0.2f, 0.27f);
            case InteractionType.Drag: return new Color(0.5f, 0.3f, 0.14f);
            default: return new Color(0.33f, 0.27f, 0.62f);
        }
    }

    protected virtual void Update()
    {
        // Fever Time stops game time: the gaze (and a HOLD's look, a falling object) wait where they are.
        if (resolved || GameManager.TimeStopped) return;
        elapsed += Time.deltaTime;
        float t = elapsed / timeLimit;
        gaze.SetProgress(t);
        Sfx.Gaze(t);

        // The gaze is about to land: make a jinx nervous, a lucky sign eager to be seen.
        if (urgentTween == null && t >= UrgentAt)
            urgentTween = Data.isLucky
                ? body.transform.DOScale(bodyScale * 1.1f, 0.25f).SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo).SetLink(gameObject)
                : body.transform.DOShakeRotation(0.5f, new Vector3(0, 0, 9f), 14, 90, false)
                    .SetLoops(-1).SetLink(gameObject);

        Move(t);
        if (resolved) return; // a shy lucky sign may have ducked away
        Tick();
        if (!resolved && elapsed >= timeLimit) OnGazeArrived();
    }

    protected virtual void Tick() { }

    /// <summary>Default: the protagonist sees it the moment the gaze arrives.</summary>
    protected virtual void OnGazeArrived() => Resolve(false);

    protected void Resolve(bool blocked)
    {
        if (resolved) return;
        resolved = true;
        if (gaze) Destroy(gaze.gameObject);
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;

        exitBlocked = blocked;
        Resolved?.Invoke(this, blocked); // a listener may still save it: see MarkBlocked
        OnResolved(exitBlocked);
        PlayExit(exitBlocked);
    }

    /// <summary>
    /// Call from a <see cref="Resolved"/> listener when something else stopped the jinx after all (the Clover
    /// Charm), so it leaves with the "blocked" animation instead of the jinxed one.
    /// </summary>
    public void MarkBlocked() => exitBlocked = true;

    protected virtual void OnResolved(bool blocked) { }

    void PlayExit(bool blocked)
    {
        visual.DOKill();
        body.transform.DOKill();
        body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = bodyScale;
        body.transform.localPosition = Vector3.zero;

        var seq = DOTween.Sequence().SetLink(gameObject);
        if (PeekExit(seq))
        {
            // A shy lucky sign slides back into hiding (set up by PeekExit).
        }
        else if (Data.isLucky)
        {
            // For lucky signs, NOT being blocked is the success.
            if (blocked) LuckyBlockedExit(seq);
            else LuckySeenExit(seq);
        }
        else if (blocked)
        {
            seq.Append(visual.DOPunchScale(Vector3.one * 0.35f, 0.18f, 8, 0.6f))
               .Append(visual.DOScale(0f, 0.2f).SetEase(Ease.InBack))
               .Join(visual.DOLocalRotate(new Vector3(0, 0, 180f), 0.2f, RotateMode.FastBeyond360));
        }
        else
        {
            seq.Append(body.DOColor(new Color(0.85f, 0.2f, 0.2f), 0.08f))
               .Join(visual.DOShakePosition(0.35f, 0.25f, 30, 90, false, false))
               .Append(visual.DOScale(0f, 0.2f).SetEase(Ease.InQuad));
        }
        seq.OnComplete(() => Destroy(gameObject));
    }

    /// <summary>The protagonist saw the lucky sign: it glows gold and floats up, twinkling away.</summary>
    void LuckySeenExit(Sequence seq)
    {
        var glow = new Color(1f, 0.95f, 0.55f, body.color.a);
        seq.Append(body.DOColor(glow, 0.1f))
           .Join(visual.DOPunchScale(Vector3.one * 0.3f, 0.25f, 6, 0.5f))
           .Append(visual.DOLocalMoveY(0.6f, 0.45f).SetEase(Ease.OutQuad))
           .Join(visual.DOScale(0f, 0.45f).SetEase(Ease.InBack))
           .Join(visual.DOLocalRotate(new Vector3(0, 0, 25f), 0.45f));
    }

    /// <summary>The player covered a lucky sign: it greys out and droops away (an "oops", not a jinx).</summary>
    void LuckyBlockedExit(Sequence seq)
    {
        var dull = new Color(0.55f, 0.55f, 0.6f, body.color.a);
        seq.Append(body.DOColor(dull, 0.15f))
           .Append(visual.DOLocalMoveY(-0.25f, 0.3f).SetEase(Ease.InQuad))
           .Join(visual.DOScale(0f, 0.3f).SetEase(Ease.InQuad));
    }

    protected void Punch()
    {
        punchTween?.Complete();
        punchTween = visual.DOPunchScale(Vector3.one * 0.18f, 0.15f, 6, 0.5f).SetLink(gameObject);
    }

    protected virtual void OnDestroy()
    {
        if (gaze) Destroy(gaze.gameObject);
    }
}
