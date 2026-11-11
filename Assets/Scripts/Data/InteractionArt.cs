using UnityEngine;

/// <summary>
/// Sprites for what the player touches while blocking jinxes (Tools/Aseprite/interaction.lua): the
/// fairy's covering hand, the drag handles, the drop zone, the lucky aura and the gaze dot.
/// GameManager publishes the active set through <see cref="Current"/>; any missing sprite falls back to
/// the placeholder shape.
/// </summary>
[CreateAssetMenu(menuName = "LuckyNumber/Interaction Art", fileName = "InteractionArt")]
public class InteractionArt : ScriptableObject
{
    /// <summary>The set in use, or null for placeholders.</summary>
    public static InteractionArt Current;

    [Header("Hold")]
    public Sprite cover;

    [Header("Drag handles, picked by JinxData.dragLabel")]
    public Sprite yarn;
    public Sprite pinch;
    public Sprite coin;
    public Sprite mat;
    public Sprite finger;

    [Header("Markers")]
    public Sprite dropZone;
    public Sprite luckyAura;
    public Sprite gazeDot;

    /// <summary>The handle art for a drag label such as "YARN" or "COIN"; null when there is none.</summary>
    public Sprite Handle(string dragLabel)
    {
        switch ((dragLabel ?? "").Trim().ToUpperInvariant())
        {
            case "YARN": return yarn;
            case "PINCH": return pinch;
            case "COIN": return coin;
            case "MAT": return mat;
            case "FINGER": return finger;
            default: return null;
        }
    }
}
