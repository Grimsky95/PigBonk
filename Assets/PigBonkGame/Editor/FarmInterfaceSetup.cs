using UnityEditor;
using UnityEngine;

namespace PigBonk.Farm.Editor
{
    // Import hand-drawn SVG exports as uncompressed UI art, with stable full-rect UVs.
    public sealed class FarmInterfaceSetup : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("/InterfaceArtwork/"))return;
            var importer=(TextureImporter)assetImporter;
            bool mask=assetPath.EndsWith("PanelMask.png"),grain=assetPath.EndsWith("CabinetGrain.png");
            importer.textureType=mask||grain?TextureImporterType.Default:TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.mipmapEnabled=false;importer.alphaIsTransparency=!grain;
            importer.wrapMode=grain?TextureWrapMode.Repeat:TextureWrapMode.Clamp;
            importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.maxTextureSize=512;
        }
    }
}
