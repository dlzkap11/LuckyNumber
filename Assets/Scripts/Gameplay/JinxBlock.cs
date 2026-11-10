using System;
using UnityEngine;

/// <summary>
/// Base for the four interaction types. Owns the gaze timer and the placeholder visuals;
/// subclasses only decide when the player has "blocked" the object.
/// </summary>
public abstract class JinxBlock : MonoBehaviour
{
    public static readonly Vector2 BodySize = new Vector2(1.5f, 1.5f);

    public JinxData Data { get; private set; }
    public int AnchorIndex { get; set; }

    /// <summary>bool = the player blocked it before the protagonist saw it.</summary>
    public event Action<JinxBlock, bool> Resolved;
    public event Action<JinxBlock> OnSuccess;
    public event Action<JinxBlock> OnFail;

    protected float timeLimit;
    protected float elapsed;
    protected bool resolved;
    protected SpriteRenderer body;
    protected TextMesh label;
    protected GazeLine gaze;

    public void Init(JinxData data, float limit, Vector3 eyePosition, bool bigHand, bool highlightLucky)
    {
        Data = data;
        timeLimit = limit;

        body = Placeholder.Box(transform, "Body", BodySize, data.placeholderColor, 10);
        if (data.sprite)
        {
            body.sprite = data.sprite;
            body.color = Color.white;
            body.transform.localScale = Vector3.one;
        }
        if (highlightLucky && data.isLucky)
            Placeholder.Box(transform, "LuckyOutline", BodySize + new Vector2(0.22f, 0.22f), new Color(0.3f, 0.9f, 0.35f), 9);

        label = Placeholder.Label(transform, data.label, 0.4f, Color.white, 11);
        var hint = Placeholder.Label(transform, data.hint, 0.24f, new Color(0.15f, 0.15f, 0.2f), 11);
        hint.transform.localPosition = new Vector3(0, -BodySize.y / 2 - 0.25f, 0);

        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = BodySize * (bigHand ? 1.3f : 1f);

        gaze = new GameObject("GazeLine").AddComponent<GazeLine>();
        gaze.Init(eyePosition, transform);

        OnInit();
    }

    protected virtual void OnInit() { }

    protected virtual void Update()
    {
        if (resolved) return;
        elapsed += Time.deltaTime;
        gaze.SetProgress(elapsed / timeLimit);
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
        (blocked ? OnSuccess : OnFail)?.Invoke(this);
        Resolved?.Invoke(this, blocked);
        Destroy(gameObject, 0.25f);
    }

    protected void Punch()
    {
        if (body) body.transform.localScale *= 0.9f;
    }

    protected virtual void OnDestroy()
    {
        if (gaze) Destroy(gaze.gameObject);
    }
}
