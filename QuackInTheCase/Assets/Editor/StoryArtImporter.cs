using UnityEditor;
using UnityEngine;

// Story art is stored at its true pixel size (one texel per art pixel) and scaled up in the game,
// so import it as crisp, uncompressed sprites. At 6.25 pixels per unit one art pixel is 0.16 units,
// so a 120x68 backdrop fills the 19.2x10.8-unit view of the cutscene camera.
public class StoryArtImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Sprites/Story/"))
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.spritePixelsPerUnit = 6.25f;
        importer.maxTextureSize = 256;
        importer.alphaIsTransparency = true;

        // Plain UI pieces (a white square for panels and bars) are one unit across.
        if (assetPath.Contains("/UI/"))
        {
            importer.spritePixelsPerUnit = 4;
        }

        // Characters and props stand on their feet: a script's y position is where they touch the ground.
        bool centred = assetPath.Contains("/Props/pipe_") || (assetPath.Contains("/Props/drain_") && !assetPath.Contains("/Props/drain_truck")) || assetPath.Contains("/Props/whirlpool") || assetPath.Contains("/Props/cork") || assetPath.Contains("/Props/bun_van_top");
        bool standsOnGround = (assetPath.Contains("/Characters/") || assetPath.Contains("/Props/")) && !centred;
        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)(standsOnGround ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
        importer.SetTextureSettings(settings);
    }
}
