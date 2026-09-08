using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
namespace PigBonk.Farm.Editor
{
    public static class FarmSculptChecks
    {
        static readonly List<string> report=new List<string>();
        static void Check(bool ok,string message){report.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines("Validation/Sculpt-Regression.txt",report);if(!ok)throw new Exception(message);}
        public static void Run()
        {
            report.Clear();Directory.CreateDirectory("Validation");
            foreach(string name in FarmRules.PigAssets)
            {
                var prefab=Resources.Load<GameObject>("PigBonkGame/Models/"+name);var skin=prefab.GetComponentInChildren<SkinnedMeshRenderer>();
                Check(skin!=null&&skin.sharedMesh.vertexCount>10000&&skin.sharedMesh.vertexCount<110000,"sculpted smooth mesh within geometry budget: "+name);
                var importer=(TextureImporter)AssetImporter.GetAtPath("Assets/PigBonkGame/Resources/PigBonkGame/Portraits/"+name+".png");
                Check(importer.textureCompression==TextureImporterCompression.Uncompressed&&importer.filterMode==FilterMode.Bilinear,"portrait preserves soft edges: "+name);
                string source="Assets/PigBonkGame/Resources/PigBonkGame/Models/"+name+".fbx",stamp="Assets/PigBonkGame/Resources/PigBonkGame/Destruction/Meshes/"+name+".source.txt";
                Check(File.Exists(stamp)&&File.ReadAllText(stamp)==AssetDatabase.GetAssetDependencyHash(source).ToString(),"destruction fragments match current sculpt: "+name);
            }
        }
    }
}
