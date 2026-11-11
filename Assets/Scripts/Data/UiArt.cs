using UnityEngine;

/// <summary>
/// Font and 9-slice frames for the UI and the world labels (Tools/Aseprite/ui.lua).
/// Every field is optional: without it the UI falls back to the built-in font and flat boxes.
/// </summary>
[CreateAssetMenu(menuName = "LuckyNumber/UI Art", fileName = "UiArt")]
public class UiArt : ScriptableObject
{
    /// <summary>The set in use, assigned by <see cref="GameManager"/> before anything is built.</summary>
    public static UiArt Current;

    [Tooltip("Pixel font. Sizes snap to multiples of pixelSize so every font pixel stays square.")]
    public Font font;
    [Tooltip("Native pixel height of the font (Orange Kid: 13).")]
    public int pixelSize = 13;

    [Header("9-slice frames (16 PPU)")]
    [Tooltip("Gold-framed card behind the title, shop and ending. Used untinted.")]
    public Sprite card;
    [Tooltip("Grey button, tinted per use.")]
    public Sprite button;
    [Tooltip("Grey label plate for the HUD and the jinx hints, tinted per use.")]
    public Sprite chip;
    [Tooltip("Dark groove of the luck meter.")]
    public Sprite bar;
}
