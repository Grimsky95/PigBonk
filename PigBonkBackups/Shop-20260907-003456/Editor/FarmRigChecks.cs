using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PigBonk.Farm.Editor
{
 public static class FarmRigChecks
 {
  static readonly List<string> report=new List<string>();
  static void Check(bool valid,string message)
  {report.Add((valid?"PASS ":"FAIL ")+message);Debug.Log("FARM RIG "+report.Last());File.WriteAllLines("Validation/Rig-Regression.txt",report);if(!valid)throw new Exception(message);}
  public static void Run()
  {
   Directory.CreateDirectory("Validation");report.Clear();
   foreach(string name in FarmRules.PigAssets)
   {
    var go=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("PigBonkGame/Models/"+name));
    var animation=go.GetComponentInChildren<Animation>();
    Check(animation!=null,name+" has skeletal Animation");
    var feet=go.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Foot_")).ToArray();
    Check(feet.Length==4,name+" has four independent feet");
    Vector3 rootPosition=go.transform.localPosition;Quaternion rootRotation=go.transform.localRotation;Vector3 rootScale=go.transform.localScale;
    Debug.Log("RIG ROOT "+name+" p="+rootPosition+" r="+rootRotation+" s="+rootScale);
    foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>().Take(2))Debug.Log("RIG MESH "+r.name+" local="+r.transform.localScale+" world="+r.transform.lossyScale+" mesh="+r.sharedMesh.bounds+" bounds="+r.bounds+" bone="+r.bones[0].name+" bscale="+r.bones[0].lossyScale);
    foreach(string clipName in new[]{"Idle","Walk","Hit","HeavyHit"})
    {
     var state=animation[clipName];Check(state!=null&&state.length>.1f,name+" imports "+clipName);
     float lowest=100,highest=-100;Vector3 footBefore=Vector3.zero;float footTravel=0;
     for(int step=0;step<=12;step++)
     {
      state.clip.SampleAnimation(animation.gameObject,state.length*step/12f);
      if(step==0)footBefore=feet[0].position;footTravel=Mathf.Max(footTravel,(feet[0].position-footBefore).magnitude);
      foreach(var renderer in go.GetComponentsInChildren<SkinnedMeshRenderer>())
      {
       var mesh=new Mesh();renderer.BakeMesh(mesh);
       foreach(var vertex in mesh.vertices){float y=renderer.transform.TransformPoint(vertex).y;lowest=Mathf.Min(lowest,y);highest=Mathf.Max(highest,y);}
       UnityEngine.Object.DestroyImmediate(mesh);
      }
     }
     Check(lowest>=-.015f&&lowest<.12f&&highest>.25f&&highest<2,name+" "+clipName+" mesh above table, y="+lowest.ToString("F4")+".."+highest.ToString("F4"));
     Check(go.transform.localPosition==rootPosition&&Quaternion.Angle(go.transform.localRotation,rootRotation)<.01f&&go.transform.localScale==rootScale,name+" "+clipName+" preserves FBX root");
     if(clipName=="Walk")Check(footTravel>.025f,name+" walk articulates foot, travel="+footTravel);
    }
    UnityEngine.Object.DestroyImmediate(go);
   }
   var shader=Shader.Find("PigBonk/CeramicDamage");
   Check(shader!=null&&shader.isSupported,"ceramic damage shader supported");
   foreach(var message in ShaderUtil.GetShaderMessages(shader))Check(message.severity.ToString()!="Error","shader: "+message.message);
   foreach(string name in new[]{"Windup","Swing","PigBounce","WoodBounce","Recover"})
   {
    var clip=Resources.Load<AnimationClip>("PigBonkGame/Motion/"+name);Check(clip!=null&&clip.length>.9f,"authored hammer clip "+name);
   }
  }
  public static void CheckDamage(FarmGame game)
  {
   var pig=game.Herd[0];var other=game.Herd[1];
   Func<FarmRoamer,Material[]> skins=p=>p.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m.shader.name=="PigBonk/CeramicDamage").Distinct().ToArray();
   var first=skins(pig);var second=skins(other);Check(first.Length>0&&second.Length>0,"per-pig ceramic damage materials present");
   Check(first.All(m=>m.GetFloat("_Damage")==0)&&second.All(m=>m.GetFloat("_Damage")==0),"healthy pigs have no cracks");
   int oldHP=pig.State.HP;var hp=typeof(FarmPigState).GetProperty("HP");hp.SetValue(pig.State,1);pig.Tick(new[]{pig,other},0);
   Check(first.All(m=>m.GetFloat("_Damage")>.7f)&&second.All(m=>m.GetFloat("_Damage")==0),"low HP increases damage shader only on injured pig");
   hp.SetValue(pig.State,oldHP);pig.Tick(new[]{pig,other},0);
   Check(!game.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(t=>t.text.Contains(" HP")),"no numeric HP in interface");
   RenderDamage();
  }
  static void RenderDamage()
  {
   // Pixel comparisons stay in memory: no image file or screenshot is produced.
   var sphere=GameObject.CreatePrimitive(PrimitiveType.Sphere);sphere.layer=30;sphere.transform.position=new Vector3(100,1,0);
   var material=new Material(Resources.Load<Material>("PigBonkGame/Materials/DamageTemplate"));material.SetColor("_BaseColor",new Color(.96f,.48f,.43f));sphere.GetComponent<Renderer>().sharedMaterial=material;
   var camera=new GameObject("Shader validation camera").AddComponent<Camera>();camera.transform.position=new Vector3(100,1,-2);camera.orthographic=true;camera.orthographicSize=.6f;camera.cullingMask=1<<30;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
   var target=new RenderTexture(256,256,24);var pixels=new Texture2D(256,256,TextureFormat.RGBA32,false);var previous=RenderTexture.active;camera.targetTexture=target;
   Color[] Sample(float damage){material.SetFloat("_Damage",damage);camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,256,256),0,0);pixels.Apply();return pixels.GetPixels();}
   try
   {
    var clean=Sample(0);var middle=Sample(.45f);var hurt=Sample(.95f);int visible=0,middleCracks=0,deepCracks=0;float red0=0,green0=0,red1=0,green1=0;
    for(int i=0;i<clean.Length;i++)if(clean[i].grayscale>.03f)
    {visible++;red0+=clean[i].r;green0+=clean[i].g;red1+=hurt[i].r;green1+=hurt[i].g;if(middle[i].grayscale<clean[i].grayscale*.65f)middleCracks++;if(hurt[i].grayscale<clean[i].grayscale*.65f)deepCracks++;}
    Check(visible>1000,"damage shader renders visible geometry");
    Check(red1/Mathf.Max(.001f,green1)>red0/Mathf.Max(.001f,green0)*1.10f,"GPU injury tint becomes redder");
    Check(deepCracks>middleCracks+30,"GPU cracks increase progressively: "+middleCracks+" -> "+deepCracks+" pixels");
    foreach(var message in ShaderUtil.GetShaderMessages(material.shader))Check(message.severity.ToString()!="Error","rendered shader: "+message.message);
   }
   finally{RenderTexture.active=previous;camera.targetTexture=null;target.Release();UnityEngine.Object.Destroy(camera.gameObject);UnityEngine.Object.Destroy(sphere);UnityEngine.Object.Destroy(material);UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(pixels);}
  }
 }
}
