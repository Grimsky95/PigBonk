using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace PigBonk.Farm.Editor
{
 public static class FarmDestructionSetup
 {
  const string Root="Assets/PigBonkGame/Resources/PigBonkGame/Destruction/";
  public static readonly string[] LootNames={"CoinGold","CoinSilver","GemEmerald","GemRuby","GemSapphire","GemDiamond"};
  struct Face {public int a,b,c;public Color color;public Vector3 center;}
  sealed class Geometry {public List<Vector3> p=new List<Vector3>(),n=new List<Vector3>();public List<Face> faces=new List<Face>();}
  static Material surface;
  public static void Prepare()
  {
   foreach(string d in new[]{"Models","Meshes","Loot","Fractures"})Directory.CreateDirectory(Root+d);AssetDatabase.Refresh();
   surface=AssetDatabase.LoadAssetAtPath<Material>(Root+"LootSurface.mat");if(surface==null){var shader=Shader.Find("PigBonk/Loot Surface");if(shader==null)throw new Exception("Loot shader missing");surface=new Material(shader);AssetDatabase.CreateAsset(surface,Root+"LootSurface.mat");}
   foreach(string name in LootNames)
   {
    if(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Loot/"+name+".prefab")!=null)continue;
    string path=Root+"Models/"+name+".fbx";var importer=AssetImporter.GetAtPath(path) as ModelImporter;if(importer==null)throw new Exception("Missing Blender model "+path);
    importer.isReadable=true;importer.bakeAxisConversion=true;importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.SaveAndReimport();
    var root=new GameObject(name);UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform,false);
    var geo=Read(root);UnityEngine.Object.DestroyImmediate(root);var mesh=MakeSolid(geo);mesh.name=name;AssetDatabase.CreateAsset(mesh,Root+"Meshes/"+name+".asset");
    var prefab=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));prefab.GetComponent<MeshFilter>().sharedMesh=mesh;prefab.GetComponent<MeshRenderer>().sharedMaterial=surface;PrefabUtility.SaveAsPrefabAsset(prefab,Root+"Loot/"+name+".prefab");UnityEngine.Object.DestroyImmediate(prefab);
   }
   foreach(string pig in FarmRules.PigAssets)
   {
    string source="Assets/PigBonkGame/Resources/PigBonkGame/Models/"+pig+".fbx",stamp=Root+"Meshes/"+pig+".source.txt",hash=AssetDatabase.GetAssetDependencyHash(source).ToString();
    if(AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Fractures/"+pig+".prefab")!=null&&File.Exists(stamp)&&File.ReadAllText(stamp)==hash)continue;
    var root=new GameObject(pig);UnityEngine.Object.Instantiate(Resources.Load<GameObject>("PigBonkGame/Models/"+pig),root.transform,false);var geo=Read(root);UnityEngine.Object.DestroyImmediate(root);
    // Farthest-point seeds split the actual surface into eighteen spatial fragments.
    var seeds=new List<Vector3>{geo.faces[geo.faces.Count/2].center};for(int seed=1;seed<18;seed++)
    {float far=-1;Vector3 point=seeds[0];foreach(var face in geo.faces){float nearest=float.MaxValue;foreach(var s in seeds)nearest=Mathf.Min(nearest,(face.center-s).sqrMagnitude);if(nearest>far){far=nearest;point=face.center;}}seeds.Add(point);}
    var groups=new List<Face>[18];for(int i=0;i<18;i++)groups[i]=new List<Face>();foreach(var face in geo.faces){int found=0;float nearest=float.MaxValue;for(int i=0;i<18;i++){float d=(face.center-seeds[i]).sqrMagnitude;if(d<nearest){nearest=d;found=i;}}groups[found].Add(face);}
    var broken=new GameObject(pig+" fractured");for(int i=0;i<18;i++)
    {if(groups[i].Count==0)continue;Vector3 center=Vector3.zero;foreach(var f in groups[i])center+=f.center;center/=groups[i].Count;var mesh=MakeShard(geo,groups[i],center);mesh.name=pig+" fragment "+i;mesh=SaveMesh(mesh,Root+"Meshes/"+pig+"_"+i+".asset");var part=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));part.transform.SetParent(broken.transform,false);part.transform.localPosition=center;part.GetComponent<MeshFilter>().sharedMesh=mesh;part.GetComponent<MeshRenderer>().sharedMaterial=surface;}
    PrefabUtility.SaveAsPrefabAsset(broken,Root+"Fractures/"+pig+".prefab");UnityEngine.Object.DestroyImmediate(broken);File.WriteAllText(stamp,hash);Debug.Log("Fracture prepared: "+pig);
   }
   AssetDatabase.SaveAssets();AssetDatabase.Refresh();
  }
  static Mesh SaveMesh(Mesh mesh,string path)
  {var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}EditorUtility.CopySerialized(mesh,saved);EditorUtility.SetDirty(saved);UnityEngine.Object.DestroyImmediate(mesh);return saved;}
  static Color ColorOf(Material m)
  {
   if(m==null)return Color.white;var authored=Resources.Load<Material>("PigBonkGame/Materials/"+m.name);if(authored!=null)m=authored;
   return m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.color;
  }
  static Geometry Read(GameObject root)
  {
   var g=new Geometry();foreach(var r in root.GetComponentsInChildren<Renderer>())
   {
    Mesh mesh=null;bool temporary=false;if(r is SkinnedMeshRenderer skin){mesh=new Mesh();skin.BakeMesh(mesh);temporary=true;}else{var f=r.GetComponent<MeshFilter>();if(f!=null)mesh=f.sharedMesh;}if(mesh==null)continue;
    int offset=g.p.Count;var verts=mesh.vertices;var normals=mesh.normals;Matrix4x4 matrix=root.transform.worldToLocalMatrix*r.transform.localToWorldMatrix;var norm=matrix.inverse.transpose;
    for(int i=0;i<verts.Length;i++){g.p.Add(matrix.MultiplyPoint3x4(verts[i]));g.n.Add(norm.MultiplyVector(normals.Length==verts.Length?normals[i]:Vector3.up).normalized);}
    for(int sub=0;sub<mesh.subMeshCount;sub++)
    {var tris=mesh.GetTriangles(sub);Color color=ColorOf(r.sharedMaterials[Mathf.Min(sub,r.sharedMaterials.Length-1)]);for(int i=0;i<tris.Length;i+=3){int a=offset+tris[i],b=offset+tris[i+1],c=offset+tris[i+2];g.faces.Add(new Face{a=a,b=b,c=c,color=color,center=(g.p[a]+g.p[b]+g.p[c])/3});}}
    if(temporary)UnityEngine.Object.DestroyImmediate(mesh);
   }return g;
  }
  static Mesh MakeSolid(Geometry g)
  {
   var p=new List<Vector3>();var n=new List<Vector3>();var c=new List<Color>();var t=new List<int>();foreach(var f in g.faces)foreach(int index in new[]{f.a,f.b,f.c}){t.Add(p.Count);p.Add(g.p[index]);n.Add(g.n[index]);c.Add(f.color);}return Finish(p,n,c,t);
  }
  static Mesh MakeShard(Geometry g,List<Face> faces,Vector3 center)
  {
   var p=new List<Vector3>();var n=new List<Vector3>();var colors=new List<Color>();var tris=new List<int>();var map=new Dictionary<int,int>();var edges=new Dictionary<ulong,int[]>();
   int Vertex(int source,Color color)
   {if(map.TryGetValue(source,out int index))return index;index=p.Count;map[source]=index;p.Add(g.p[source]-center);n.Add(g.n[source]);colors.Add(color);p.Add(g.p[source]-center-g.n[source]*.020f);n.Add(-g.n[source]);colors.Add(Color.Lerp(color,new Color(.14f,.09f,.07f),.48f));return index;}
   void Edge(int a,int b){uint lo=(uint)Mathf.Min(a,b),hi=(uint)Mathf.Max(a,b);ulong key=((ulong)lo<<32)|hi;if(edges.TryGetValue(key,out var edge))edge[2]++;else edges.Add(key,new[]{a,b,1});}
   foreach(var f in faces){int a=Vertex(f.a,f.color),b=Vertex(f.b,f.color),c=Vertex(f.c,f.color);tris.AddRange(new[]{a,b,c,c+1,b+1,a+1});Edge(f.a,f.b);Edge(f.b,f.c);Edge(f.c,f.a);}
   foreach(var edge in edges.Values)if(edge[2]==1)
   {int a=map[edge[0]],b=map[edge[1]],start=p.Count;Vector3 normal=Vector3.Cross(p[b]-p[a],p[a+1]-p[a]).normalized;foreach(int v in new[]{a,b,b+1,a+1}){p.Add(p[v]);n.Add(normal);colors.Add(colors[a+1]);}tris.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});}
   return Finish(p,n,colors,tris);
  }
  static Mesh Finish(List<Vector3> p,List<Vector3> n,List<Color> c,List<int> t)
  {var mesh=new Mesh();if(p.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateBounds();return mesh;}
 }
}
