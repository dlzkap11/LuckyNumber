using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Which jinxes appear and where: free mode's anchor cells, a scripted room's objects and their variants, and
/// keeping a new jinx (and its drag handle) clear of the ones already out.
/// </summary>
public partial class GameManager
{
    // Six spawn cells to the right of the protagonist; each leaves room for drag handles and drop zones.
    static readonly Vector3[] Anchors =
    {
        new Vector3(-2.2f, 1.9f), new Vector3(2.4f, 1.9f), new Vector3(7.0f, 1.9f),
        new Vector3(-2.2f, -2.5f), new Vector3(2.4f, -2.5f), new Vector3(7.0f, -2.5f),
    };

    readonly List<JinxBlock> active = new List<JinxBlock>();
    readonly bool[] anchorUsed = new bool[Anchors.Length];
    /// <summary>The object that showed up last in this room: not picked again while another one is free.</summary>
    StationJinx[] lastObject;

    bool SpawnFree(TimeSlotData slot, int index)
    {
        if (slot.jinxes == null || slot.jinxes.Length == 0) return false;

        // First pass introduces every entry in order, after that it is random (no duplicates on screen).
        JinxData data = index < slot.jinxes.Length ? slot.jinxes[index] : null;
        for (int tries = 0; tries < 10 && (data == null || active.Exists(a => a.Data == data)); tries++)
            data = slot.jinxes[Random.Range(0, slot.jinxes.Length)];
        if (data == null || active.Exists(a => a.Data == data)) return false;

        var free = new List<int>();
        for (int i = 0; i < Anchors.Length; i++)
            if (!anchorUsed[i]) free.Add(i);
        if (free.Count == 0) return false;
        int anchor = free[Random.Range(0, free.Count)];

        anchorUsed[anchor] = true;
        SpawnAt(data, Anchors[anchor], anchor);
        return true;
    }

    /// <summary>
    /// The room's objects: entries that share a home spot are variants of one object (the phone at 6:44 or
    /// 7:07, the bus numbered 44 or 77), and only one variant of an object is out at a time.
    /// </summary>
    static List<StationJinx[]> GroupVariants(StationJinx[] entries)
    {
        var objects = new List<List<StationJinx>>();
        foreach (var e in entries)
        {
            var same = objects.Find(o => o[0].position == e.position);
            if (same != null) same.Add(e);
            else objects.Add(new List<StationJinx> { e });
        }
        return objects.ConvertAll(o => o.ToArray());
    }

    /// <summary>
    /// The order the room shows each object once before repeating: random, except that objects with a variant
    /// that joins today come first, so a new jinx still gets its moment early in the room.
    /// </summary>
    List<StationJinx[]> IntroOrder(List<StationJinx[]> objects)
    {
        var order = new List<StationJinx[]>(objects);
        Shuffle(order);
        // Stable partition: today's newcomers to the front, both halves keeping their shuffled order.
        var fresh = order.FindAll(HasNewToday);
        order.RemoveAll(HasNewToday);
        order.InsertRange(0, fresh);
        return order;
    }

    bool HasNewToday(StationJinx[] obj) => System.Array.Exists(obj, e => e.fromDay == day + 1);

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    bool OnScreen(StationJinx[] obj) => active.Exists(a => System.Array.Exists(obj, e => e.jinx == a.Data));

    /// <summary>
    /// A jinx that belongs to this room (e.g. the phone on the nightstand). First every object once in
    /// <paramref name="intro"/> order, then any object not already out. The variant and the spot are drawn
    /// each time, so the player has to read the object rather than remember the room.
    /// </summary>
    /// <param name="objects">The room's objects today (see <see cref="GroupVariants"/>).</param>
    /// <param name="intro">Objects not shown yet in this room; consumed as they appear.</param>
    bool SpawnStation(List<StationJinx[]> objects, List<StationJinx[]> intro, Vector3 origin)
    {
        if (objects.Count == 0) return false;

        var obj = intro.Find(o => !OnScreen(o));
        bool introducing = obj != null;
        if (!introducing)
        {
            var idle = objects.FindAll(o => !OnScreen(o));
            if (idle.Count > 1) idle.Remove(lastObject);
            if (idle.Count == 0) return false;
            obj = idle[Random.Range(0, idle.Count)];
        }

        // A variant that joins today goes first; after that, any variant (a lucky sign or its jinx twin).
        var pool = introducing ? System.Array.FindAll(obj, e => e.fromDay == day + 1) : obj;
        if (pool.Length == 0) pool = obj;
        var entry = pool[Random.Range(0, pool.Length)];

        if (!PickSpot(entry, origin, out var pos)) return false;

        if (introducing) intro.Remove(obj);
        lastObject = obj;
        SpawnAt(entry.jinx, pos, -1);
        hero.LookAt(pos);
        return true;
    }

    /// <summary>
    /// A random spot of the entry's (home or extra) where neither the new jinx nor its drag handle would overlap a
    /// jinx on screen or its handle (a handle on top of a body takes the clicks meant for it).
    /// </summary>
    bool PickSpot(StationJinx entry, Vector3 origin, out Vector3 pos)
    {
        var spots = new List<Vector2> { entry.position };
        if (entry.extraSpots != null) spots.AddRange(entry.extraSpots);
        Shuffle(spots);

        foreach (var s in spots)
        {
            var p = origin + (Vector3)s;
            var newHandle = DragBlock.HandleSpot(entry.jinx, p);
            if (!active.Exists(a => Overlaps(a, p) || (newHandle.HasValue && Overlaps(a, newHandle.Value))))
            {
                pos = p;
                return true;
            }
        }
        pos = default;
        return false;
    }

    /// <summary>Whether something at <paramref name="p"/> would sit on <paramref name="jinx"/>'s body or its drag handle.</summary>
    static bool Overlaps(JinxBlock jinx, Vector3 p)
    {
        var size = JinxBlock.BodySize;
        bool Near(Vector3 q) => Mathf.Abs(q.x - p.x) < size.x && Mathf.Abs(q.y - p.y) < size.y;
        var handle = jinx.HandlePosition;
        return Near(jinx.transform.position) || (handle.HasValue && Near(handle.Value));
    }

    /// <param name="anchor">Free-mode anchor index to release when resolved, or -1.</param>
    void SpawnAt(JinxData data, Vector3 position, int anchor)
    {
        var go = new GameObject($"Jinx_{data.displayName}");
        go.transform.position = position;
        JinxBlock block;
        switch (data.interaction)
        {
            case InteractionType.Hold: block = go.AddComponent<HoldBlock>(); break;
            case InteractionType.Drag: block = go.AddComponent<DragBlock>(); break;
            case InteractionType.Mash: block = go.AddComponent<MashBlock>(); break;
            default: block = go.AddComponent<ClickBlock>(); break;
        }

        float limit = data.timeLimit * Today.gazeScale * (BoughtToday(UpgradeId.Coffee) ? 1f + coffeeSlowdown : 1f)
                      + (Owns(UpgradeId.Wings) ? swiftWingsBonus : 0f);
        block.AnchorIndex = anchor;
        block.Init(data, limit, hero.Eye, hero.Shoulder, Owns(UpgradeId.BigHand), BoughtToday(UpgradeId.Eye));
        if (block is HoldBlock hold) hold.PreCoverBlocks = Owns(UpgradeId.Palm);
        block.Resolved += OnResolved;

        active.Add(block);
        // A sparkle left under the new jinx (or its drag handle) would take the clicks meant for it.
        sparkles.ClearCovered();
        if (!encountered.Contains(data)) encountered.Add(data);
        if (Codex.Discover(data))
        {
            FloatingText.Spawn(position + Vector3.up * 1.9f, Loc.T("NEW in the jinx book!"), new Color(0.85f, 0.65f, 0.1f), 0.3f);
            Sfx.Play("discover", Sfx.Level.Event, 1f, 0f);
        }
    }

    /// <summary>How many jinxes the slot allows at once today.</summary>
    int MaxOnScreen(TimeSlotData slot) => slot.maxConcurrent + Today.extraConcurrent;

    /// <summary>
    /// Time until the next jinx. Jinxes arrive one at a time: while there is still room on screen (more are
    /// allowed at once on later days) the next one follows after its own short random gap instead of all of them
    /// appearing together; once the screen is full, the room's full interval.
    /// </summary>
    float NextSpawnDelay(float interval, bool roomLeft) =>
        interval * Today.intervalScale * (roomLeft ? Random.Range(0.15f, 0.45f) : Random.Range(0.85f, 1.15f));
}
