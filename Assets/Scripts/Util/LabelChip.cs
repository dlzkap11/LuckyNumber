using UnityEngine;

/// <summary>
/// World-space text on a small plate (the chip from <see cref="UiArt"/>), so labels stay readable
/// over busy room art. The plate resizes to the text whenever <see cref="SetText"/> is called.
/// </summary>
public class LabelChip : MonoBehaviour
{
    const float PadX = 0.2f, PadY = 0.1f;

    public TextMesh Text { get; private set; }
    public SpriteRenderer Plate { get; private set; }

    public static LabelChip Create(Transform parent, string text, float height, Color ink, Color plate, int order)
    {
        var go = new GameObject("Chip");
        go.transform.SetParent(parent, false);
        var chip = go.AddComponent<LabelChip>();

        var sprite = UiArt.Current ? UiArt.Current.chip : null;
        if (sprite)
        {
            var sr = new GameObject("Plate").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(go.transform, false);
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.color = plate;
            sr.sortingOrder = order;
            chip.Plate = sr;
        }
        else
        {
            chip.Plate = Placeholder.Box(go.transform, "Plate", Vector2.one, plate, order);
        }

        chip.Text = Placeholder.Label(go.transform, text, height, ink, order + 1);
        chip.SetText(text);
        return chip;
    }

    public void SetText(string text)
    {
        Text.text = text;
        var size = Placeholder.TextSize(Text) + new Vector2(PadX * 2f, PadY * 2f);
        if (Plate.drawMode == SpriteDrawMode.Sliced) Plate.size = size;
        else Plate.transform.localScale = new Vector3(size.x, size.y, 1f);
    }
}
