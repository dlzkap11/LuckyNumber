using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Import rules for the UI frames drawn by Tools/Aseprite/ui.lua: crisp pixels at the art's 16 PPU,
/// full-rect meshes (so SpriteRenderers can 9-slice them too) and the 9-slice borders per file.
/// </summary>
public class UiArtImporter : AssetPostprocessor
{
    const string Folder = "Assets/Art/UI/";

    // left, bottom, right, top (px)
    static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "UI_Card", new Vector4(6, 6, 6, 6) },
        { "UI_Button", new Vector4(4, 5, 4, 4) },
        { "UI_Chip", new Vector4(3, 3, 3, 3) },
        { "UI_Bar", new Vector4(3, 3, 3, 3) },
        { "UI_BarFill", new Vector4(0, 2, 0, 2) },
        { "UI_Ticket", new Vector4(8, 8, 8, 8) },
    };

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;

        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        ti.SetTextureSettings(settings);

        if (Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var border))
            ti.spriteBorder = border;
    }
}
