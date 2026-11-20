using System;
using UnityEngine;

/// <summary>What the protagonist is busy with while standing at a station.</summary>
public enum StationAction { None, WakeUp, BrushTeeth, EatBread, PutOnShoes, Whistle, CheckWatch, WaitForBus, FixTie, Typing, SipCoffee, Presenting }

/// <summary>
/// A jinx that appears at one of a few spots in a station's room.
/// Entries with the same <see cref="position"/> are variants of one object (the phone at 6:44 or 7:07):
/// only one of them is out at a time, and which one shows up is drawn at random.
/// </summary>
[Serializable]
public class StationJinx
{
    public JinxData jinx;
    [Tooltip("Home spot, relative to the room centre. Entries sharing it are variants of one object.")]
    public Vector2 position;
    [Tooltip("Other spots it may show up at instead (e.g. elsewhere on the table). A free one is picked at random.")]
    public Vector2[] extraSpots;
    [Tooltip("First day of the week (1 = Monday, 2 = Wednesday, 3 = Friday) this jinx can show up.")]
    public int fromDay = 1;
}

/// <summary>Background furniture of a room. Placeholder box until a sprite is assigned.</summary>
[Serializable]
public class PropBox
{
    public string label;
    public Vector2 position;
    public Vector2 size = Vector2.one;
    public Color color = Color.gray;
    public Sprite sprite;
}

/// <summary>
/// One beat of a scripted time slot (e.g. bedroom -> bathroom -> kitchen -> front door).
/// Each station is its own room, one screen wide; the protagonist walks between them.
/// </summary>
[Serializable]
public class Station
{
    public string name;
    public Color roomColor = new Color(0.9f, 0.86f, 0.78f);
    [Tooltip("Optional room art (320 x 174 px at 16 PPU). Replaces the wall, floor and doorway placeholders.")]
    public Sprite background;
    public StationAction action;
    [Tooltip("The protagonist is still in pajamas here. He changes, in a puff, on the walk into the first " +
             "room without it.")]
    public bool pajamas;
    [Tooltip("Where the protagonist stands while busy, relative to the room centre.")]
    public Vector2 heroSpot = new Vector2(0f, -2.3f);
    [Tooltip("First station only. WakeUp: where the protagonist lies before getting up. " +
             "Otherwise: where he walks in from (e.g. off-screen left). Zero = start at heroSpot.")]
    public Vector2 startSpot;
    [Tooltip("Last station only: where the protagonist walks to leave (e.g. the front door). Zero = stay.")]
    public Vector2 exitSpot;

    public float duration = 20f;
    public float spawnInterval = 5f;
    [Tooltip("Each object shows up once in random order (today's new ones first), then at random.")]
    public StationJinx[] jinxes;
    public PropBox[] props;
}

/// <summary>One part of the day (morning / commute / office ...).</summary>
[CreateAssetMenu(menuName = "LuckyNumber/Time Slot Data", fileName = "Slot_")]
public class TimeSlotData : ScriptableObject
{
    public string displayName;
    public string place;
    public Color backgroundColor = new Color(0.85f, 0.8f, 0.7f);
    [Tooltip("Optional background art. Placeholder colour is used when empty.")]
    public Sprite background;

    [Header("Scripted mode (used when stations are set)")]
    [Tooltip("The protagonist goes through these in order; each has its own jinxes.")]
    public Station[] stations;
    [Tooltip("Layers spanning all the rooms that move at their own share of the camera's pan (e.g. one sky over the " +
             "whole commute, so it does not change from room to room; a foreground lamp post that sweeps past a seam).")]
    public ParallaxLayer[] parallax;

    [Header("Free mode (used when there are no stations)")]
    [Tooltip("Jinxes and lucky signs that can appear. The first pass spawns them in this order.")]
    public JinxData[] jinxes;
    public float spawnInterval = 6f;
    public float duration = 90f;

    [Header("Common")]
    public int maxConcurrent = 1;
    [TextArea] public string monologue;

    public bool IsScripted => stations != null && stations.Length > 0;
}
