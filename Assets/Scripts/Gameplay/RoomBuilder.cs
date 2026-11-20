using UnityEngine;

/// <summary>
/// Lays out a scripted time slot's stations as rooms side by side, one screen wide each.
/// Room i is centred at <see cref="Origin"/>(i); the camera pans from room to room.
/// </summary>
public static class RoomBuilder
{
    public const float RoomWidth = 20f;
    const float RoomHeight = 10.8f;

    public static Vector3 Origin(int index) => new Vector3(index * RoomWidth, 0f, 0f);

    public static Transform Build(TimeSlotData slot)
    {
        var root = new GameObject("Rooms").transform;
        for (int i = 0; i < slot.stations.Length; i++)
        {
            var station = slot.stations[i];
            var room = new GameObject("Room_" + station.name).transform;
            room.SetParent(root, false);
            room.position = Origin(i);

            if (station.background)
            {
                // The art already contains the wall, floor and doorway.
                var bg = new GameObject("Background").AddComponent<SpriteRenderer>();
                bg.transform.SetParent(room, false);
                bg.sprite = station.background;
                bg.sortingOrder = -100;
            }
            else
            {
                var wall = station.roomColor;
                var trim = Color.Lerp(wall, Color.black, 0.25f);
                Placeholder.Box(room, "Wall", new Vector2(RoomWidth, RoomHeight), wall, -100);
                Placeholder.Box(room, "Floor", new Vector2(RoomWidth, 1.4f), trim, -99).transform.localPosition = new Vector3(0, -4.7f);
                if (i < slot.stations.Length - 1)
                    Placeholder.Box(room, "Doorway", new Vector2(1.6f, 5.6f), Color.Lerp(wall, Color.black, 0.45f), -98)
                        .transform.localPosition = new Vector3(RoomWidth / 2f - 0.8f, -1.2f);
            }

            if (station.props == null) continue;
            // Props are listed back to front (e.g. building, then its door), so later ones draw on top.
            for (int k = 0; k < station.props.Length; k++)
            {
                var prop = station.props[k];
                int order = -80 + k * 2;
                var sr = Placeholder.Box(room, prop.label, prop.size, prop.color, order);
                sr.transform.localPosition = prop.position;
                if (prop.sprite)
                {
                    sr.sprite = prop.sprite;
                    sr.color = Color.white;
                    sr.transform.localScale = Vector3.one;
                    continue;
                }
                if (string.IsNullOrEmpty(prop.label)) continue;
                var label = Placeholder.Label(room, Loc.T(prop.label), 0.26f, Color.Lerp(prop.color, Color.black, 0.55f), order + 1);
                label.transform.localPosition = prop.position;
            }
        }
        if (slot.parallax != null)
        {
            foreach (var layer in slot.parallax)
            {
                if (layer == null || !layer.sprite) continue;
                var sr = new GameObject("Parallax_" + layer.sprite.name).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(root, false);
                sr.sprite = layer.sprite;
                sr.sortingOrder = layer.order;
                var p = sr.gameObject.AddComponent<Parallax>();
                p.anchor = Origin(0).x + layer.anchor;
                p.follow = layer.follow;
                sr.transform.position = new Vector3(p.anchor, 0f, 0f);
            }
        }
        return root;
    }
}
