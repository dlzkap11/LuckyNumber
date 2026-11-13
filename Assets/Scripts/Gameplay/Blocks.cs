using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Click once to block (flip the calendar, catch the mirror, flip the coin).</summary>
public class ClickBlock : JinxBlock, IPointerDownHandler
{
    protected override void Tick()
    {
        if (Data.fallDistance > 0f)
            transform.position += Vector3.down * (Data.fallDistance / timeLimit * Time.deltaTime);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!resolved) Resolve(true);
    }
}

/// <summary>Click repeatedly before the gaze arrives (knock on wood).</summary>
public class MashBlock : JinxBlock, IPointerDownHandler
{
    int count;

    protected override void OnInit() => Refresh();

    public void OnPointerDown(PointerEventData e)
    {
        if (resolved) return;
        count++;
        Punch();
        Sfx.Play("knock", Sfx.Level.Feedback, 1f + 0.05f * count);
        Refresh();
        FloatingText.Spawn(transform.position + new Vector3(Random.Range(-0.5f, 0.5f), 0.6f), "KNOCK!", new Color(0.45f, 0.28f, 0.12f), 0.3f);
        if (count >= Data.mashCount) Resolve(true);
    }

    void Refresh() => SetHint($"{Data.hint}  {count}/{Data.mashCount}");
}

/// <summary>Keep the object covered for as long as the protagonist is looking at it.</summary>
public class HoldBlock : JinxBlock, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    bool holding;
    bool looking;
    float lookLeft;

    /// <summary>
    /// Steady Palm: a jinx already covered when the gaze arrives counts as blocked at once, without holding
    /// through the look. Lucky signs are unaffected (covering one is still a mistake).
    /// </summary>
    public bool PreCoverBlocks { get; set; }
    SpriteRenderer cover;
    Vector3 coverScale;

    protected override void OnInit()
    {
        var art = InteractionArt.Current;
        if (art && art.cover)
        {
            // The fairy's glowing hand.
            cover = Placeholder.Shape(Visual, "Cover", art.cover, Vector2.one, Color.white, 12);
        }
        else
        {
            cover = Placeholder.Box(Visual, "Cover", BodySize * 1.08f, new Color(0.98f, 0.85f, 0.45f), 12);
            var t = Placeholder.Label(cover.transform, "COVERED", 0.26f, new Color(0.3f, 0.2f, 0.05f), 13);
            t.transform.localScale = new Vector3(1f / cover.transform.localScale.x, 1f / cover.transform.localScale.y, 1);
        }
        coverScale = cover.transform.localScale;
        cover.gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData e) => SetHolding(true);
    public void OnPointerUp(PointerEventData e) => SetHolding(false);
    public void OnPointerExit(PointerEventData e) => SetHolding(false);

    void SetHolding(bool value)
    {
        if (resolved || holding == value) return;
        holding = value;
        Sfx.Play("cover", value ? Sfx.Level.Feedback : Sfx.Level.Soft, value ? 1f : 1.6f);
        cover.transform.DOKill();
        if (value)
        {
            // The fairy's hand slams down over the object.
            cover.gameObject.SetActive(true);
            cover.transform.localScale = new Vector3(coverScale.x * 1.25f, 0f, 1f);
            cover.transform.DOScale(coverScale, 0.12f).SetEase(Ease.OutBack).SetLink(gameObject);
        }
        else
        {
            cover.transform.DOScaleY(0f, 0.08f).SetLink(gameObject)
                .OnComplete(() => cover.gameObject.SetActive(false));
        }
    }

    protected override void OnGazeArrived()
    {
        if (!looking && holding && PreCoverBlocks && !Data.isLucky)
        {
            Resolve(true);
            return;
        }
        if (!looking)
        {
            looking = true;
            lookLeft = Data.lookDuration;
        }
    }

    protected override void Tick()
    {
        if (!looking) return;
        gaze.SetProgress(1f);
        lookLeft -= Time.deltaTime;

        if (Data.isLucky)
        {
            // Covering a lucky sign at any point while they look means they missed it.
            if (holding) Resolve(true);
            else if (lookLeft <= 0f) Resolve(false);
        }
        else
        {
            if (!holding) Resolve(false);
            else if (lookLeft <= 0f) Resolve(true);
        }
    }
}

/// <summary>
/// Drag something into place: the object itself to a drop zone (ladder),
/// a handle to a drop zone (yarn, finger), or a handle onto the object (coin into the machine).
/// </summary>
public class DragBlock : JinxBlock
{
    const float Offset = 1.5f;
    const float DropRadius = 0.6f;

    readonly List<GameObject> extras = new List<GameObject>();
    Transform handle;
    Transform zoneVisual;
    Vector3 dropPoint;
    bool hovering;

    /// <summary>Where a jinx placed at <paramref name="at"/> puts its separate drag handle, or null if it has none.</summary>
    public static Vector3? HandleSpot(JinxData data, Vector3 at) =>
        data && data.interaction == InteractionType.Drag && !string.IsNullOrEmpty(data.dragLabel)
            ? at + Vector3.left * Offset
            : (Vector3?)null;

    public override Vector3? HandlePosition => handle && handle != transform ? handle.position : (Vector3?)null;

    protected override void OnInit()
    {
        bool separateHandle = !string.IsNullOrEmpty(Data.dragLabel);

        if (separateHandle)
        {
            var go = new GameObject("DragHandle");
            go.transform.position = HandleSpot(Data, transform.position).Value;
            var art = new GameObject("Art").transform;
            art.SetParent(go.transform, false);
            var handleArt = InteractionArt.Current ? InteractionArt.Current.Handle(Data.dragLabel) : null;
            if (handleArt)
                Placeholder.Shape(art, "Body", handleArt, Vector2.one, Color.white, 20);
            else
            {
                Placeholder.Dot(art, "Body", 0.85f, new Color(0.95f, 0.75f, 0.2f), 20);
                Placeholder.Label(art, Data.dragLabel, 0.2f, new Color(0.2f, 0.15f, 0.05f), 21);
            }
            go.AddComponent<CircleCollider2D>().radius = 0.5f * reach;
            go.AddComponent<DragHandle>().Owner = this;
            extras.Add(go);
            handle = go.transform;

            // "Grab me" pulse.
            art.localScale = Vector3.zero;
            art.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetLink(go)
                .OnComplete(() => art.DOScale(1.12f, 0.45f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(go));
        }
        else
        {
            gameObject.AddComponent<DragHandle>().Owner = this;
            handle = transform;
        }

        if (Data.dropOnSelf && separateHandle)
        {
            dropPoint = transform.position;
        }
        else
        {
            dropPoint = Data.dropAtProtagonist ? shoulder : transform.position + Vector3.right * Offset;
            var zone = new GameObject("DropZone");
            zone.transform.position = dropPoint;
            zoneVisual = new GameObject("Art").transform;
            zoneVisual.SetParent(zone.transform, false);
            var zoneArt = InteractionArt.Current ? InteractionArt.Current.dropZone : null;
            var outline = zoneArt
                ? Placeholder.Shape(zoneVisual, "Outline", zoneArt, Vector2.one, Color.white, 5)
                : Placeholder.Box(zoneVisual, "Outline", new Vector2(1.1f, 1.1f), new Color(1f, 1f, 1f, 0.35f), 5);
            if (!string.IsNullOrEmpty(Data.dropLabel))
                LabelChip.Create(zoneVisual, Data.dropLabel, 0.2f, new Color(0.17f, 0.14f, 0.2f), new Color(0.85f, 0.95f, 0.7f), 6);
            outline.DOFade(zoneArt ? 0.45f : 0.12f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetLink(zone);
            extras.Add(zone);
        }
    }

    public void DragTo(Vector3 world)
    {
        if (resolved || !handle) return;
        world.z = 0;
        handle.position = world;

        float distance = Vector2.Distance(world, dropPoint);
        bool near = distance <= DropRadius * 2f;
        if (near != hovering && zoneVisual)
        {
            hovering = near;
            zoneVisual.DOKill();
            zoneVisual.DOScale(near ? 1.2f : 1f, 0.12f).SetLink(zoneVisual.gameObject);
        }

        if (distance <= DropRadius)
        {
            handle.position = dropPoint;
            Resolve(true);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (var go in extras)
            if (go) Destroy(go);
    }

    protected override void OnResolved(bool blocked)
    {
        // Handle and drop zone shrink away together with the object instead of vanishing.
        foreach (var go in extras)
        {
            if (!go) continue;
            // Not children of the jinx, so Resolve did not switch these off: a shrinking handle must not take clicks.
            foreach (var c in go.GetComponentsInChildren<Collider2D>()) c.enabled = false;
            go.transform.DOKill();
            go.transform.DOScale(0f, 0.2f).SetEase(Ease.InBack).SetLink(go);
        }
    }
}

/// <summary>Forwards drag events to the owning <see cref="DragBlock"/>.</summary>
public class DragHandle : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
{
    public DragBlock Owner;

    public void OnPointerDown(PointerEventData e) => Sfx.Play("grab", Sfx.Level.Feedback);
    public void OnBeginDrag(PointerEventData e) => Move(e);
    public void OnDrag(PointerEventData e) => Move(e);

    void Move(PointerEventData e)
    {
        var cam = Camera.main;
        if (Owner && cam) Owner.DragTo(cam.ScreenToWorldPoint(e.position));
    }
}
