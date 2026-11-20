using System;
using UnityEngine;

/// <summary>
/// A sprite that moves with the camera by <see cref="follow"/> of its movement: 1 stays put on screen (infinitely
/// far), 0 is fixed in the world, a negative value moves the other way, faster than the world (in front of it).
/// At camera x == <see cref="anchor"/> the sprite sits exactly at the anchor.
/// </summary>
public class Parallax : MonoBehaviour
{
    public float anchor;
    public float follow;
    Transform cam;

    void LateUpdate()
    {
        if (!cam)
        {
            var main = Camera.main;
            if (!main) return;
            cam = main.transform;
        }
        var p = transform.position;
        p.x = anchor + (cam.position.x - anchor) * follow;
        transform.position = p;
    }
}

/// <summary>A layer behind (or in front of) a scripted time slot's rooms; see <see cref="Parallax"/>.</summary>
[Serializable]
public class ParallaxLayer
{
    public Sprite sprite;
    [Tooltip("World x, relative to the first room's centre, where the layer sits when the camera is there too.")]
    public float anchor;
    [Tooltip("Share of the camera's movement the layer follows: 1 = sky, 0 = the rooms, negative = foreground.")]
    public float follow;
    [Tooltip("Sorting order. Rooms are at -100: lower is behind them, above 10 is in front of the jinxes.")]
    public int order;
}
