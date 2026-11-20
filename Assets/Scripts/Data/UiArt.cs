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
    [Tooltip("Pixel font used for everything while the game is in Korean (Galmuri11, a Latin + Hangul subset).")]
    public Font koreanFont;
    [Tooltip("Native pixel size of the Korean font (Galmuri11: 12).")]
    public int koreanPixelSize = 12;

    /// <summary>The pixel font for the current language (null when none is assigned).</summary>
    public Font CurrentFont => Loc.Korean && koreanFont ? koreanFont : font;

    /// <summary>Native pixel size of <see cref="CurrentFont"/>.</summary>
    public int CurrentPixelSize => Loc.Korean && koreanFont ? koreanPixelSize : pixelSize;

    [Header("9-slice frames (16 PPU)")]
    [Tooltip("Gold-framed card behind the title, shop and ending. Used untinted.")]
    public Sprite card;
    [Tooltip("Grey button, tinted per use.")]
    public Sprite button;
    [Tooltip("Grey label plate for the HUD and the jinx hints, tinted per use.")]
    public Sprite chip;
    [Tooltip("Dark groove of the luck meter.")]
    public Sprite bar;
    [Tooltip("Luck meter fill (greys, tinted by the luck colour; 9-slice).")]
    public Sprite barFill;

    [Header("Illustrations (Tools/Aseprite/ui_art.lua)")]
    public Sprite iconMorning;
    public Sprite iconCommute;
    public Sprite iconDaytime;
    public Sprite iconLuck;
    [Tooltip("Fairy's Rest upgrade icons, by upgrade id: bighand, wings, eye, charm, pouch, streak, horseshoe, palm.")]
    public Sprite upBigHand;
    public Sprite upWings;
    public Sprite upEye;
    public Sprite upCharm;
    public Sprite upPouch;
    public Sprite upStreak;
    public Sprite upHorseshoe;
    public Sprite upPalm;
    [Tooltip("The lottery ticket on the ending (128 x 48; GameUI.ShowEnding places the numbers and stamp on it) " +
             "and the red grade stamp.")]
    public Sprite ticket;
    public Sprite stamp;
    [Tooltip("The two characters on the title card.")]
    public Sprite titleHero;
    public Sprite titleFairy;
    [Tooltip("JINX / FAIRY title logo (Tools/Aseprite/title.lua).")]
    public Sprite logo;

    /// <summary>Icon for a time slot's display name (MORNING / COMMUTE / DAYTIME); null for others.</summary>
    public Sprite SlotIcon(string slotName)
    {
        switch ((slotName ?? "").ToUpperInvariant())
        {
            case "MORNING": return iconMorning;
            case "COMMUTE": return iconCommute;
            case "DAYTIME": return iconDaytime;
            default: return null;
        }
    }

    /// <summary>Icon for a Fairy's Rest item (an <see cref="UpgradeId"/>); null when there is none.</summary>
    public Sprite UpgradeIcon(string id)
    {
        switch (id)
        {
            case UpgradeId.BigHand: return upBigHand;
            case UpgradeId.Wings: return upWings;
            case UpgradeId.Eye: return upEye;
            case UpgradeId.Charm: return upCharm;
            case UpgradeId.SpareCharm: return upCharm;   // the same charm, one more use
            case UpgradeId.Pouch: return upPouch;
            case UpgradeId.Streak: return upStreak;
            case UpgradeId.Horseshoe: return upHorseshoe;
            case UpgradeId.Palm: return upPalm;
            default: return null;
        }
    }
}
