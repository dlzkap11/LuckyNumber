using UnityEngine;

public enum InteractionType { Click, Hold, Drag, Mash }

/// <summary>How a jinx moves while the gaze approaches. Any interaction can be combined with any motion.</summary>
public enum MotionType
{
    /// <summary>Stays on its spot.</summary>
    None,
    /// <summary>Hops back and forth along x around its spot (a magpie on the wire).</summary>
    Hop,
    /// <summary>Walks steadily along x for its whole time limit (a black cat crossing your path).</summary>
    Cross,
    /// <summary>Rolls in from the side and comes to rest on its spot (a coin).</summary>
    Roll,
    /// <summary>Slides out from behind an edge; a shy one ducks back when the fairy comes close.</summary>
    Peek,
}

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

    [Header("Motion")]
    public MotionType motion;
    [Tooltip("Cross: how far it walks along x over its time limit. Roll: how far from its spot it starts " +
             "rolling. Negative = to the left (Cross) / from the left (Roll).")]
    public float travel;
    [Tooltip("Hop: how far from its spot, along x, a hop may land.")]
    public float hopRange = 1.2f;
    [Tooltip("Peek: where it hides, relative to its spot. It slides out from there past the edge of its spot, " +
             "so it seems to come out from behind whatever is drawn on that side.")]
    public Vector2 peekFrom;
    [Tooltip("Peek: if the fairy lingers this close it ducks back into hiding (a missed lucky sign). 0 = never shy.")]
    public float shyRadius;
}
