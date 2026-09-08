using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace PigBonk.Farm.Editor
{
 public static class FarmShopSetup
 {
  const string Root="Assets/PigBonkGame/Resources/PigBonkGame/Shop/";
  static Material wood,brass,mint,red,navy,ivory,black,green,steel;
  static Material Mat(string name,Color color){string path=Root+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=color;m.SetFloat("_Smoothness",.17f);AssetDatabase.CreateAsset(m,path);}return m;}
  static Transform Part(Transform parent,string name,PrimitiveType shape,Vector3 p,Vector3 size,Material m,Vector3 rotation=default)
  {var o=GameObject.CreatePrimitive(shape);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=p;o.transform.localScale=size;o.transform.localRotation=Quaternion.Euler(rotation);o.GetComponent<Renderer>().sharedMaterial=m;UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());return o.transform;}
  static void Ball(Transform t,string n,Vector3 p,Vector3 s,Material m)=>Part(t,n,PrimitiveType.Sphere,p,s,m);
  static void Box(Transform t,string n,Vector3 p,Vector3 s,Material m,Vector3 rot=default)=>Part(t,n,PrimitiveType.Cube,p,s,m,rot);
  static void Cylinder(Transform t,string n,Vector3 p,float radius,float height,Material m)=>Part(t,n,PrimitiveType.Cylinder,p,new Vector3(radius*2,height*.5f,radius*2),m);
  static GameObject Build(int id)
  {
   var root=new GameObject(FarmDecor.Items[id].Asset);var t=root.transform;
   if(id==0)
   {
    Cylinder(t,"Terracotta pot",new Vector3(0,.105f,0),.13f,.21f,red);Cylinder(t,"Rolled rim",new Vector3(0,.205f,0),.148f,.035f,brass);Cylinder(t,"Soil",new Vector3(0,.226f,0),.123f,.009f,wood);
    for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Box(t,"Pot fluting",new Vector3(Mathf.Cos(a)*.13f,.10f,Mathf.Sin(a)*.13f),new Vector3(.013f,.15f,.013f),brass);}
    for(int stem=0;stem<3;stem++){Vector3 p=new Vector3((stem-1)*.073f,.33f+stem*.037f,(stem%2)*.04f);Cylinder(t,"Clover stem",new Vector3(p.x,(p.y+.22f)*.5f,p.z),.009f,p.y-.22f,green);for(int leaf=0;leaf<4;leaf++){float a=leaf*Mathf.PI/2;var o=Part(t,"Heart leaf",PrimitiveType.Sphere,p+new Vector3(Mathf.Cos(a)*.054f,0,Mathf.Sin(a)*.054f),new Vector3(.095f,.025f,.077f),mint,new Vector3(0,-a*Mathf.Rad2Deg,0));Ball(o,"Leaf lobe",new Vector3(.19f,.15f,.17f),new Vector3(.7f,.8f,.7f),green);}}
   }
   if(id==1)
   {
    Ball(t,"Pink alarm body",new Vector3(0,.21f,0),new Vector3(.32f,.32f,.16f),red);Ball(t,"Cream clock dial",new Vector3(0,.215f,-.084f),new Vector3(.255f,.255f,.022f),ivory);
    for(int i=0;i<12;i++){float a=i*Mathf.PI/6;Ball(t,"Hour marker",new Vector3(Mathf.Sin(a)*.102f,.215f+Mathf.Cos(a)*.102f,-.102f),Vector3.one*.012f,navy);}
    Box(t,"Minute hand",new Vector3(.023f,.252f,-.112f),new Vector3(.009f,.085f,.01f),navy,new Vector3(0,0,-32));Box(t,"Hour hand",new Vector3(-.024f,.22f,-.115f),new Vector3(.057f,.012f,.01f),navy);
    Ball(t,"Pig nose",new Vector3(0,.187f,-.124f),new Vector3(.072f,.046f,.02f),red);for(int side=-1;side<=1;side+=2){Ball(t,"Nostril",new Vector3(side*.016f,.188f,-.137f),Vector3.one*.009f,black);Ball(t,"Alarm bell",new Vector3(side*.111f,.395f,0),new Vector3(.12f,.065f,.12f),brass);Box(t,"Bell strut",new Vector3(side*.10f,.354f,0),new Vector3(.018f,.072f,.02f),navy);Ball(t,"Clock foot",new Vector3(side*.09f,.04f,0),new Vector3(.062f,.045f,.085f),navy);}
    Box(t,"Alarm hammer",new Vector3(0,.413f,0),new Vector3(.095f,.016f,.017f),steel);
   }
   if(id==2)
   {
    Cylinder(t,"Insulated flask",new Vector3(0,.19f,0),.105f,.33f,navy);Cylinder(t,"Foot ring",new Vector3(0,.03f,0),.112f,.038f,brass);Cylinder(t,"Thermos lid",new Vector3(0,.38f,0),.117f,.065f,mint);Cylinder(t,"Cup rim",new Vector3(0,.415f,0),.119f,.015f,brass);
    for(float y=.10f;y<.30f;y+=.075f)Cylinder(t,"Grip stripe",new Vector3(0,y,0),.108f,.013f,mint);
    Box(t,"Handle outer",new Vector3(.157f,.235f,0),new Vector3(.027f,.20f,.048f),red);for(float y=.15f;y<=.32f;y+=.16f)Box(t,"Handle bridge",new Vector3(.125f,y,0),new Vector3(.065f,.023f,.048f),red);
    Ball(t,"Pig emblem",new Vector3(0,.232f,-.11f),new Vector3(.095f,.073f,.025f),brass);for(int side=-1;side<=1;side+=2)Ball(t,"Emblem ear",new Vector3(side*.032f,.27f,-.112f),new Vector3(.025f,.032f,.015f),brass);
   }
   if(id==3)
   {
    Box(t,"Chest body",new Vector3(0,.105f,0),new Vector3(.34f,.21f,.26f),wood);Box(t,"Recessed opening",new Vector3(0,.215f,0),new Vector3(.285f,.025f,.20f),black);
    var lid=new GameObject("Open hinged lid").transform;lid.SetParent(t,false);lid.localPosition=new Vector3(0,.22f,.13f);lid.localRotation=Quaternion.Euler(52,0,0);Box(lid,"Lid",new Vector3(0,0,-.13f),new Vector3(.35f,.055f,.27f),red);
    for(int side=-1;side<=1;side+=2){Box(t,"Brass binding",new Vector3(side*.12f,.11f,-.137f),new Vector3(.028f,.215f,.018f),brass);Box(lid,"Lid binding",new Vector3(side*.12f,.035f,-.13f),new Vector3(.025f,.015f,.27f),brass);}
    Box(t,"Clasp",new Vector3(0,.14f,-.143f),new Vector3(.065f,.09f,.02f),brass);for(int i=0;i<12;i++)Cylinder(t,"Coin pile",new Vector3((i%4-1.5f)*.055f,.237f+(i/4)*.018f,(i%3-1)*.05f),.034f,.012f,brass);
   }
   if(id==4)
   {
    Cylinder(t,"Lamp plinth",new Vector3(0,.028f,0),.155f,.055f,navy);Cylinder(t,"Gilt bezel",new Vector3(0,.065f,0),.125f,.035f,brass);
    var mesh=new Mesh();mesh.vertices=new[]{new Vector3(0,.47f,0),new Vector3(-.11f,.24f,0),new Vector3(0,.24f,-.11f),new Vector3(.11f,.24f,0),new Vector3(0,.24f,.11f),new Vector3(0,.09f,0)};mesh.triangles=new[]{0,2,1,0,3,2,0,4,3,0,1,4,5,1,2,5,2,3,5,3,4,5,4,1};mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,Root+"Crystal.asset");
    var gem=new GameObject("Faceted jade crystal",typeof(MeshFilter),typeof(MeshRenderer));gem.transform.SetParent(t,false);gem.GetComponent<MeshFilter>().sharedMesh=mesh;gem.GetComponent<MeshRenderer>().sharedMaterial=mint;
    for(int side=-1;side<=1;side+=2)Box(t,"Crystal mounting prong",new Vector3(side*.10f,.115f,0),new Vector3(.022f,.12f,.04f),brass,new Vector3(0,0,side*-18));
   }
   if(id==5)
   {
    Cylinder(t,"Walnut pedestal",new Vector3(0,.075f,0),.16f,.15f,wood);Cylinder(t,"Pedestal binding",new Vector3(0,.075f,0),.164f,.022f,brass);
    Box(t,"Anvil foot",new Vector3(0,.17f,0),new Vector3(.25f,.06f,.18f),navy);Box(t,"Anvil waist",new Vector3(0,.235f,0),new Vector3(.105f,.09f,.105f),steel);Box(t,"Anvil face",new Vector3(0,.30f,0),new Vector3(.30f,.055f,.15f),steel);Ball(t,"Rounded anvil horn",new Vector3(.18f,.285f,0),new Vector3(.18f,.045f,.08f),steel);Box(t,"Mini mallet handle",new Vector3(-.09f,.21f,-.135f),new Vector3(.022f,.22f,.022f),red,new Vector3(0,0,-20));Box(t,"Mini mallet head",new Vector3(-.055f,.32f,-.135f),new Vector3(.11f,.055f,.055f),brass);
   }
   float bottom=float.MaxValue;foreach(var renderer in root.GetComponentsInChildren<Renderer>())bottom=Mathf.Min(bottom,renderer.bounds.min.y);
   foreach(Transform child in t)child.localPosition-=Vector3.up*bottom;
   return root;
  }
  public static void Prepare()
  {
   Directory.CreateDirectory(Root+"Materials");Directory.CreateDirectory(Root+"Decors");Directory.CreateDirectory(Root+"Previews");AssetDatabase.Refresh();
   wood=Mat("Walnut",new Color(.27f,.12f,.065f));brass=Mat("Brass",new Color(.95f,.64f,.20f));mint=Mat("Mint",new Color(.17f,.70f,.54f));red=Mat("Coral",new Color(.87f,.26f,.29f));navy=Mat("Navy",new Color(.07f,.13f,.23f));ivory=Mat("Cream",new Color(.97f,.89f,.69f));black=Mat("Ink",new Color(.025f,.03f,.045f));green=Mat("Leaf",new Color(.32f,.72f,.18f));steel=Mat("Steel",new Color(.42f,.55f,.66f));
   for(int i=0;i<6;i++){string path=Root+"Decors/"+FarmDecor.Items[i].Asset+".prefab";if(AssetDatabase.LoadAssetAtPath<GameObject>(path)==null){var obj=Build(i);PrefabUtility.SaveAsPrefabAsset(obj,path);UnityEngine.Object.DestroyImmediate(obj);}}
   AssetDatabase.SaveAssets();
   for(int column=0;column<2;column++)for(int i=0;i<6;i++)
   {string asset=column==0?FarmRules.Hammers[i].Asset:FarmDecor.Items[i].Asset;if(File.Exists(Root+"Previews/"+asset+".png")&&File.Exists(Root+"Previews/"+asset+"_Gray.png"))continue;var prefab=column==0?Resources.Load<GameObject>("PigBonkGame/Models/"+asset):AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Decors/"+asset+".prefab");Render(prefab,asset,column==0);}
   AssetDatabase.Refresh();
  }
  static void Render(GameObject prefab,string asset,bool hammer)
  {
   var scene=EditorSceneManager.NewPreviewScene();var obj=new GameObject("Shop preview model");SceneManager.MoveGameObjectToScene(obj,scene);UnityEngine.Object.Instantiate(prefab,obj.transform,false);obj.transform.position=new Vector3(100,0,0);if(hammer)obj.transform.rotation=Quaternion.Euler(0,90,-12);
   foreach(var child in obj.GetComponentsInChildren<Transform>())child.gameObject.layer=30;
   var renderers=obj.GetComponentsInChildren<Renderer>();Bounds b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
   var c=new GameObject("Shop preview camera").AddComponent<Camera>();SceneManager.MoveGameObjectToScene(c.gameObject,scene);c.scene=scene;c.cameraType=CameraType.Preview;c.enabled=false;c.useOcclusionCulling=false;c.cullingMask=1<<30;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Color.clear;c.orthographic=true;c.aspect=384f/224;c.transform.position=b.center+new Vector3(1.3f,.9f,-2.6f)*3;c.transform.LookAt(b.center);
   float framing=0;for(int corner=0;corner<8;corner++){Vector3 offset=new Vector3((corner&1)==0?-b.extents.x:b.extents.x,(corner&2)==0?-b.extents.y:b.extents.y,(corner&4)==0?-b.extents.z:b.extents.z);framing=Mathf.Max(framing,Mathf.Abs(Vector3.Dot(offset,c.transform.up)),Mathf.Abs(Vector3.Dot(offset,c.transform.right))/c.aspect);}c.orthographicSize=Mathf.Max(.1f,framing*1.14f);
   var light=new GameObject("Shop studio light").AddComponent<Light>();SceneManager.MoveGameObjectToScene(light.gameObject,scene);light.type=LightType.Directional;light.intensity=1.4f;light.transform.rotation=Quaternion.Euler(40,-35,0);light.cullingMask=1<<30;
   var rt=new RenderTexture(384,224,24);var pixels=new Texture2D(384,224,TextureFormat.RGBA32,false);var previous=RenderTexture.active;c.targetTexture=rt;
   try{c.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,384,224),0,0);pixels.Apply();File.WriteAllBytes(Root+"Previews/"+asset+".png",pixels.EncodeToPNG());var colors=pixels.GetPixels();for(int i=0;i<colors.Length;i++){float g=colors[i].grayscale*.65f;colors[i]=new Color(g,g,g,colors[i].a);}pixels.SetPixels(colors);pixels.Apply();File.WriteAllBytes(Root+"Previews/"+asset+"_Gray.png",pixels.EncodeToPNG());}
   finally{RenderTexture.active=previous;c.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(pixels);EditorSceneManager.ClosePreviewScene(scene);}
  }
 }
}
