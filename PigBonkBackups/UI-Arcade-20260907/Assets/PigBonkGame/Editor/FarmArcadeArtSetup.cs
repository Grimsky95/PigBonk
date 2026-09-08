using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PigBonk.Farm.Editor
{
    public sealed class FarmArcadeArtSetup:AssetPostprocessor
    {
        [Serializable] sealed class Entry{public string name;public int x,y,width,height;}
        [Serializable] sealed class Sheet{public Entry[] items;}
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("/ArcadeUI/"))return;
            var importer=(TextureImporter)assetImporter;string name=Path.GetFileNameWithoutExtension(assetPath);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=name=="Buttons"?SpriteImportMode.Multiple:SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit=100;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);
            importer.maxTextureSize=name=="Backdrop"||name=="Buttons"?2048:name.StartsWith("Frame")?512:char.IsUpper(name[0])?1024:256;
            if(name=="Buttons")
            {
                var sheet=JsonUtility.FromJson<Sheet>(File.ReadAllText(Path.ChangeExtension(assetPath,"json")));
                #pragma warning disable 0618
                importer.spritesheet=sheet.items.Select(e=>new SpriteMetaData{name=e.name,rect=new Rect(e.x,e.y,e.width,e.height),pivot=Vector2.one*.5f,alignment=9,border=new Vector4(104,80,104,80)}).ToArray();
                #pragma warning restore 0618
            }
            else if(name.StartsWith("Frame"))importer.spriteBorder=new Vector4(56,56,56,56);
            else if(name.StartsWith("Energy"))importer.spriteBorder=new Vector4(48,32,48,32);
        }
    }
}
