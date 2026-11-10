using System.Collections.Generic;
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
        Refresh();
        if (count >= Data.mashCount) Resolve(true);
    }

    void Refresh() => label.text = $"{Data.label}\n{count}/{Data.mashCount}";
}

/// <summary>Keep the object covered for as long as the protagonist is looking at it.</summary>
public class HoldBlock : JinxBlock, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    bool holding;
    bool looking;
    float lookLeft;
    SpriteRenderer cover;

    protected override void OnInit()
    {
        cover = Placeholder.Box(transform, "Cover", BodySize * 1.08f, new Color(0.98f, 0.85f, 0.45f), 12);
        var t = Placeholder.Label(cover.transform, "COVERED", 0.26f, new Color(0.3f, 0.2f, 0.05f), 13);
        t.transform.localScale = new Vector3(1f / cover.transform.localScale.x, 1f / cover.transform.localScale.y, 1);
        cover.gameObject.SetActive(false);
    }

    public void OnPointerDown(PointerEventData e) => SetHolding(true);
    public void OnPointerUp(PointerEventData e) => SetHolding(false);
    public void OnPointerExit(PointerEventData e) => SetHolding(false);

    void SetHolding(bool value)
    {
        if (resolved) return;
        holding = value;
        cover.gameObject.SetActive(value);
    }

    protected override void OnGazeArrived()
    {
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
    Vector3 dropPoint;

    protected override void OnInit()
    {
        bool separateHandle = !string.IsNullOrEmpty(Data.dragLabel);

        if (separateHandle)
        {
            var go = new GameObject("DragHandle");
            go.transform.position = transform.position + Vector3.left * Offset;
            Placeholder.Dot(go.transform, "Body", 0.85f, new Color(0.95f, 0.75f, 0.2f), 20);
            Placeholder.Label(go.transform, Data.dragLabel, 0.2f, new Color(0.2f, 0.15f, 0.05f), 21);
            go.AddComponent<CircleCollider2D>().radius = 0.5f;
            go.AddComponent<DragHandle>().Owner = this;
            extras.Add(go);
            handle = go.transform;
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
            dropPoint = transform.position + Vector3.right * Offset;
            var zone = new GameObject("DropZone");
            zone.transform.position = dropPoint;
            Placeholder.Box(zone.transform, "Outline", new Vector2(1.1f, 1.1f), new Color(1f, 1f, 1f, 0.35f), 5);
            Placeholder.Label(zone.transform, Data.dropLabel, 0.2f, new Color(0.15f, 0.15f, 0.2f), 6);
            extras.Add(zone);
        }
    }

    public void DragTo(Vector3 world)
    {
        if (resolved || !handle) return;
        world.z = 0;
        handle.position = world;
        if (Vector2.Distance(world, dropPoint) <= DropRadius) Resolve(true);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (var go in extras)
            if (go) Destroy(go);
    }
}

/// <summary>Forwards drag events to the owning <see cref="DragBlock"/>.</summary>
public class DragHandle : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler
{
    public DragBlock Owner;

    public void OnPointerDown(PointerEventData e) { }
    public void OnBeginDrag(PointerEventData e) => Move(e);
    public void OnDrag(PointerEventData e) => Move(e);

    void Move(PointerEventData e)
    {
        var cam = Camera.main;
        if (Owner && cam) Owner.DragTo(cam.ScreenToWorldPoint(e.position));
    }
}
