using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

/// <summary>
/// First-import settings for the art drawn by Tools/Aseprite/*.lua (rooms, props, jinxes, the protagonist):
/// 16 PPU so pixels match the rooms, a centred pivot (JinxBlock and RoomBuilder place sprites by their centre),
/// and no model prefab or animation clips. Without it a new file comes in at Unity's defaults (100 PPU, bottom
/// pivot) and shows at a sixth of its size. Applies only when a file has no import settings yet, so settings
/// changed by hand in the Inspector are left alone.
/// </summary>
public class AsepriteArtImporter : AssetPostprocessor
{
    const string Folder = "Assets/Art/Aseprite/";

    void OnPreprocessAsset()
    {
        if (!assetPath.StartsWith(Folder) || !assetImporter.importSettingsMissing) return;
        if (!(assetImporter is AsepriteImporter aseprite)) return;
        aseprite.spritePixelsPerUnit = 16;
        aseprite.pivotAlignment = SpriteAlignment.Center;
        aseprite.generateModelPrefab = false;
        aseprite.generateAnimationClips = false;
        aseprite.filterMode = FilterMode.Point;
    }
}
