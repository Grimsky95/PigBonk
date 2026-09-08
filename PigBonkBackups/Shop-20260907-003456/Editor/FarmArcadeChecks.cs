using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
namespace PigBonk.Farm.Editor
{
    public static class FarmArcadeChecks
    {
        static readonly List<string> report=new List<string>();
        static void Check(bool ok,string message){report.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines("Validation/Arcade-Regression.txt",report);if(!ok)throw new Exception(message);}
        public static void Run()
        {
            report.Clear();Directory.CreateDirectory("Validation");
            foreach(var species in FarmPigCollection.Species)
            {
                var model=Resources.Load<GameObject>("PigBonkGame/Models/"+species.Asset);
                Check(model.GetComponentsInChildren<SkinnedMeshRenderer>().Length==1,"one animated cartoon skin: "+species.Asset);
                var names=model.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(m=>m.name).Distinct();
                Check(names.Contains("Arcade_EyeWhite")&&names.Contains("Arcade_Ink"),"new cartoon eyes and pupils imported: "+species.Asset);
                foreach(var name in names.Where(n=>n.Contains("Arcade")))
                {
                    var mat=Resources.Load<Material>("PigBonkGame/Materials/"+name);
                    if(mat==null||mat.GetFloat("_Metallic")>.001f||mat.GetFloat("_Smoothness")>.05f)throw new Exception("Non-matte arcade material: "+name);
                }
            }
            Check(true,"all arcade costume and face materials are matte and nonmetallic");
            var shader=Shader.Find("PigBonk/CeramicDamage");Check(shader!=null&&shader.isSupported,"cartoon damage shader supported");
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.layer=30;quad.transform.position=new Vector3(100,1,0);
            var material=new Material(shader);material.SetColor("_BaseColor",new Color(.8f,.2f,.36f));quad.GetComponent<Renderer>().sharedMaterial=material;
            var camera=new GameObject("Arcade material verification").AddComponent<Camera>();camera.cullingMask=1<<30;camera.orthographic=true;camera.orthographicSize=.7f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            var target=new RenderTexture(128,128,24);var pixels=new Texture2D(128,128,TextureFormat.RGBA32,false);var previous=RenderTexture.active;camera.targetTexture=target;
            Color Sample(float metal,Vector3 position)
            {material.SetFloat("_Metallic",metal);camera.transform.position=position;camera.transform.LookAt(quad.transform);camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,128,128),0,0);pixels.Apply();return pixels.GetPixel(64,64);}
            try
            {
                var matte=Sample(0,new Vector3(100,1,-2));var oldMetal=Sample(1,new Vector3(100,1,-2));var angle=Sample(1,new Vector3(101,1,-2));
                Check(matte.r>.1f,"GPU cartoon surface renders visible color");
                Check(Mathf.Abs(matte.r-oldMetal.r)+Mathf.Abs(matte.g-oldMetal.g)+Mathf.Abs(matte.b-oldMetal.b)<.01f,"legacy metallic value cannot restore porcelain shine");
                Check(Mathf.Abs(angle.r-oldMetal.r)+Mathf.Abs(angle.g-oldMetal.g)+Mathf.Abs(angle.b-oldMetal.b)<.04f,"surface color stays stable as viewing angle changes");
                foreach(var error in ShaderUtil.GetShaderMessages(shader))Check(error.severity.ToString()!="Error","shader compiler: "+error.message);
            }
            finally{camera.targetTexture=null;RenderTexture.active=previous;target.Release();UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(camera.gameObject);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(pixels);}
            Debug.Log("FARM ARCADE PASS: "+report.Count+" checks");
        }
    }
}
