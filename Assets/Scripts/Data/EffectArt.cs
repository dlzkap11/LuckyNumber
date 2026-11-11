using UnityEngine;

/// <summary>
/// Pixel effects (Tools/Aseprite/effects.lua): the clickable luck sparkle, a white cross sparkle used for
/// bursts and the fairy's tail, and a white ring for flashes. White sprites are tinted by code.
/// GameManager publishes the active set through <see cref="Current"/>; without it the soft placeholder
/// circles are used.
/// </summary>
[CreateAssetMenu(menuName = "LuckyNumber/Effect Art", fileName = "EffectArt")]
public class EffectArt : ScriptableObject
{
    /// <summary>The set in use, or null for placeholders.</summary>
    public static EffectArt Current;

    [Header("Luck sparkle (two twinkle frames)")]
    public Sprite sparkle;
    public Sprite sparkleTwinkle;

    [Header("Particles (white, tinted by code)")]
    public Sprite plus;
    public Sprite ring;

    /// <summary>
    /// A tinted particle of roughly <paramref name="diameter"/> units: the pixel sprite scaled to that size,
    /// or a placeholder circle when there is no art.
    /// </summary>
    public static SpriteRenderer Particle(Sprite sprite, string name, float diameter, Color color, int order)
    {
        if (!sprite) return Placeholder.Dot(null, name, diameter, color, order);
        float scale = diameter / Mathf.Max(sprite.bounds.size.x, 0.01f);
        return Placeholder.Shape(null, name, sprite, new Vector2(scale, scale), color, order);
    }
}
