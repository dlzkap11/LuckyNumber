using UnityEngine;

public enum InteractionType { Click, Hold, Drag, Mash }

/// <summary>One jinx (or lucky sign). New jinxes are added as data only.</summary>
[CreateAssetMenu(menuName = "LuckyNumber/Jinx Data", fileName = "Jinx_")]
public class JinxData : ScriptableObject
{
    [Header("Codex")]
    public string displayName;
    public string origin;
    [TextArea] public string codexLine;

    [Header("Behaviour")]
    public InteractionType interaction;
    [Tooltip("Seconds until the protagonist's gaze reaches the object.")]
    public float timeLimit = 3.5f;
    [Tooltip("Lucky signs must NOT be blocked.")]
    public bool isLucky;

    [Header("Visuals (placeholder until art is assigned)")]
    public Sprite sprite;
    public Color placeholderColor = new Color(0.3f, 0.3f, 0.45f);
    public string label;
    public string hint;

    [Header("Hold")]
    [Tooltip("How long the protagonist keeps looking once the gaze arrives.")]
    public float lookDuration = 1.2f;

    [Header("Mash")]
    public int mashCount = 3;

    [Header("Drag")]
    [Tooltip("Label of a separate draggable handle. Empty = the object itself is dragged.")]
    public string dragLabel;
    [Tooltip("Label shown on the drop zone.")]
    public string dropLabel;
    [Tooltip("The handle is dropped onto the jinx object itself (e.g. coin into vending machine).")]
    public bool dropOnSelf;
    [Tooltip("The drop zone is on the protagonist's shoulder (e.g. salt over the left shoulder).")]
    public bool dropAtProtagonist;

    [Header("Click")]
    [Tooltip("The object falls this far while the gaze approaches (e.g. falling mirror).")]
    public float fallDistance;
}
