using UnityEngine;

/// <summary>One part of the day (morning / commute / office ...).</summary>
[CreateAssetMenu(menuName = "LuckyNumber/Time Slot Data", fileName = "Slot_")]
public class TimeSlotData : ScriptableObject
{
    public string displayName;
    public string place;
    public Color backgroundColor = new Color(0.85f, 0.8f, 0.7f);
    [Tooltip("Optional background art. Placeholder colour is used when empty.")]
    public Sprite background;

    [Tooltip("Jinxes and lucky signs that can appear. The first pass spawns them in this order.")]
    public JinxData[] jinxes;
    public float spawnInterval = 6f;
    public float duration = 90f;
    public int maxConcurrent = 1;

    [TextArea] public string monologue;
}
