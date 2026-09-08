using UnityEngine;
using UnityEditor;
namespace PigBonk.Farm.Editor
{
    public static class FarmSculptSetup
    {
        public static void Prepare()
        {
            foreach(string asset in FarmRules.PigAssets)
            {
                string path="Assets/PigBonkGame/Resources/PigBonkGame/Portraits/"+asset+".png";
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                if(importer.textureCompression==TextureImporterCompression.Uncompressed&&importer.filterMode==FilterMode.Bilinear)continue;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.alphaIsTransparency=true;importer.SaveAndReimport();
            }
        }
    }
}
