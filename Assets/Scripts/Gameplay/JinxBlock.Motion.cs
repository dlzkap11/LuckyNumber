using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// How a jinx moves while the gaze approaches (see <see cref="MotionType"/>). Motion runs on the gaze's clock, so
/// Fever Time freezes it along with the gaze.
/// </summary>
public abstract partial class JinxBlock
{
    const float PeekTime = 0.45f;
    const float HopTime = 0.28f;
    const float HopHeight = 0.35f;
    /// <summary>A rolling object comes to rest after this share of its time limit.</summary>
    const float RollShare = 0.55f;
    /// <summary>How long the fairy may hover in range before a shy lucky sign ducks away.</summary>
    const float ShyGrace = 0.35f;
    const float MaskMargin = 0.1f;

    Vector3 home;
    float hopWait;
    float hopClock = -1f;
    Vector3 hopFrom, hopTo;
    bool rolledIn;
    SpriteMask peekMask;
    bool peekedOut;
    float shyClock;

    /// <summary>A shy lucky sign that ducked back into hiding because the fairy came too close.</summary>
    public bool ScaredAway { get; private set; }

    /// <summary>
    /// Moving through the room right now (a hop, a crossing, a roll not yet at rest), so it can run into things
    /// that were clear of its spawn spot, such as sparkles.
    /// </summary>
    public bool Moving => !resolved && (Data.motion == MotionType.Hop
                                        || (Data.motion == MotionType.Cross && elapsed < timeLimit)
                                        || (Data.motion == MotionType.Roll && !rolledIn));

    /// <summary>
    /// Whether the player's input counts yet. A peeking object is still behind its edge until it is out, and its
    /// collider (live from the start, so sparkles keep clear of the spot) must not take clicks meanwhile.
    /// </summary>
    protected bool AcceptsInput => !resolved && (Data.motion != MotionType.Peek || peekedOut);

    void InitMotion()
    {
        home = transform.position;
        switch (Data.motion)
        {
            case MotionType.Hop:
                hopWait = NextHopWait();
                break;
            case MotionType.Roll:
                transform.position = home + Vector3.right * Data.travel;
                break;
            case MotionType.Peek:
                StartPeek();
                break;
        }
    }

    /// <summary>Something else positions the object now (see DragBlock), so its own motion must not.</summary>
    protected virtual bool HeldInPlace => false;

    /// <param name="t">Gaze progress, elapsed / time limit.</param>
    void Move(float t)
    {
        if (HeldInPlace) return;
        switch (Data.motion)
        {
            case MotionType.Hop: Hop(); break;
            case MotionType.Cross: Cross(t); break;
            case MotionType.Roll: Roll(t); break;
            case MotionType.Peek: Shy(); break;
        }
    }

    // ---------- Hop: along x around its spot, like a bird on a wire ----------

    static float NextHopWait() => Random.Range(0.55f, 1.0f);

    void Hop()
    {
        if (hopClock >= 0f)
        {
            hopClock += Time.deltaTime;
            float k = Mathf.Clamp01(hopClock / HopTime);
            transform.position = Vector3.Lerp(hopFrom, hopTo, k) + Vector3.up * (4f * k * (1f - k) * HopHeight);
            if (k >= 1f)
            {
                hopClock = -1f;
                hopWait = NextHopWait();
            }
            return;
        }

        hopWait -= Time.deltaTime;
        if (hopWait > 0f) return;

        // Somewhere else within hopRange of its spot, at least a third of a body away from where it is.
        hopFrom = transform.position;
        float x = hopFrom.x;
        for (int tries = 0; tries < 8 && Mathf.Abs(x - hopFrom.x) < BodySize.x / 3f; tries++)
            x = home.x + Random.Range(-Data.hopRange, Data.hopRange);
        hopTo = new Vector3(x, home.y, home.z);
        body.flipX = hopTo.x > hopFrom.x; // the art faces left
        hopClock = 0f;
        Sfx.Play("hop", Sfx.Level.Faint, 1f, 0.15f);
    }

    // ---------- Cross: walks steadily the whole time ----------

    void Cross(float t)
    {
        transform.position = home + Vector3.right * (Data.travel * Mathf.Clamp01(t));
        // A little waddle while it walks. It turns the body only, so the hint above stays level, and stops
        // where a jinx's nervous shake (UrgentAt) takes the body's rotation over.
        if (t < (Data.isLucky ? 1f : UrgentAt))
            body.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(elapsed * 14f) * 6f);
        else if (Data.isLucky)
            body.transform.localRotation = Quaternion.identity;
    }

    // ---------- Roll: in from the side, slowing to a stop on its spot ----------

    void Roll(float t)
    {
        if (rolledIn) return;
        float k = Mathf.Clamp01(t / RollShare);
        float offset = Data.travel * (1f - k) * (1f - k); // decelerating
        transform.position = home + Vector3.right * offset;
        // Turn like a wheel (moving left turns it counter-clockwise). Only the body turns, so the hint stays
        // level; it is upright again on its spot, before a jinx's nervous shake (UrgentAt) needs the rotation.
        body.transform.localRotation = Quaternion.Euler(0, 0, -offset / (BodySize.x * 0.5f) * Mathf.Rad2Deg);
        rolledIn = k >= 1f;
    }

    // ---------- Peek: out from behind an edge; a shy one ducks back from the fairy ----------

    void StartPeek()
    {
        // Only what lies inside the spot shows, so sliding in from peekFrom looks like coming out from behind
        // whatever is drawn on that side of it.
        // Each peeking object is its own sorting group: a mask then only clips the sprites of its own object.
        // Without one, two masked objects on screen at once draw with each other's texture (seen with the
        // ladybug and the clover together).
        // The group sorts at the hint's order, so the hint plate still draws over other jinxes' bodies.
        gameObject.AddComponent<SortingGroup>().sortingOrder = HintOrder;
        peekMask = new GameObject("PeekMask").AddComponent<SpriteMask>();
        peekMask.sprite = Placeholder.Square;
        peekMask.transform.SetParent(transform, false);
        var size = BodySize + Vector2.one * (MaskMargin * 2f);
        peekMask.transform.localScale = new Vector3(size.x, size.y, 1f);
        SetPeekMasked(true);

        hint.gameObject.SetActive(false);
        visual.localPosition = Data.peekFrom;
        visual.DOLocalMove(Vector3.zero, PeekTime).SetEase(Ease.OutQuad).SetLink(gameObject)
            .OnComplete(() =>
            {
                if (resolved) return;
                peekedOut = true;
                SetHint(Loc.T(Data.hint));
            });
    }

    void SetPeekMasked(bool masked)
    {
        var mode = masked ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        body.maskInteraction = mode;
        var outline = visual.Find("LuckyOutline");
        if (outline) outline.GetComponent<SpriteRenderer>().maskInteraction = mode;
    }

    void Shy()
    {
        if (!peekedOut || Data.shyRadius <= 0f) return;
        bool near = FairyDistance() < Data.shyRadius;
        shyClock = near ? shyClock + Time.deltaTime : 0f;
        // Trembles while the fairy hovers close: a warning before it hides.
        body.transform.localPosition = near ? (Vector3)(Random.insideUnitCircle * 0.05f) : Vector3.zero;
        if (shyClock >= ShyGrace)
        {
            ScaredAway = true;
            Resolve(true);
        }
    }

    float FairyDistance()
    {
        var cam = Camera.main;
        var pointer = Pointer.current;
        if (!cam || pointer == null) return float.MaxValue;
        // Nothing hovers on a touchscreen, and its position stays where the last finger lifted: there only a
        // finger that is down counts as the fairy being near.
        if (pointer is Touchscreen && !pointer.press.isPressed) return float.MaxValue;
        Vector3 p = cam.ScreenToWorldPoint(pointer.position.ReadValue());
        p.z = 0f;
        return Vector2.Distance(p, transform.position);
    }

    /// <summary>
    /// Exit for a peeking object: a scared one slides back into hiding (returns true, the sequence is set up);
    /// otherwise it is unmasked so the usual exit can float past its spot (returns false).
    /// </summary>
    bool PeekExit(Sequence seq)
    {
        if (!peekMask) return false;
        if (!ScaredAway)
        {
            SetPeekMasked(false);
            return false;
        }
        seq.Append(visual.DOLocalMove(Data.peekFrom, 0.25f).SetEase(Ease.InQuad));
        return true;
    }
}
