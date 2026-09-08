using System.Collections.Generic;
using UnityEngine;
namespace PigBonk.Farm
{
 // Table coordinates, shared by path search, steering and spawn placement.
 public static class FarmNavigation
 {
  const float Cell=.16f; const int Width=19,Height=29;
  public static readonly Vector3[] Obstacles={new Vector3(-1.42f,.32f,1.98f),new Vector3(1.35f,.44f,1.94f),new Vector3(1.44f,.27f,-1.5f),new Vector3(-1.37f,.31f,-1.55f),new Vector3(1.45f,.25f,-.55f),new Vector3(-.98f,.22f,1.68f)};
  public static readonly Vector3[] DecorationSites={new Vector3(-1.42f,.18f,.45f),new Vector3(1.42f,.20f,.60f),new Vector3(-.65f,.20f,2.06f),new Vector3(0,.23f,2.06f),new Vector3(.65f,.20f,2.06f),new Vector3(-1.42f,.30f,-.50f)};
  static int decorationMask;
  public static void SetDecorations(int mask){decorationMask=mask&63;}
  public static IEnumerable<Vector3> AllObstacles
  {get{foreach(var o in Obstacles)yield return o;for(int i=0;i<DecorationSites.Length;i++)if((decorationMask&(1<<i))!=0)yield return DecorationSites[i];}}
  public static bool Clear(Vector3 p,float radius)
  {
   if(Mathf.Abs(p.x)>1.65f-radius||Mathf.Abs(p.z)>2.35f-radius)return false;
   foreach(var obstacle in AllObstacles)if(new Vector2(p.x-obstacle.x,p.z-obstacle.z).sqrMagnitude<(radius+obstacle.y)*(radius+obstacle.y))return false;
   return true;
  }
  public static bool Segment(Vector3 a,Vector3 b,float radius)
  {int count=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.07f));for(int i=0;i<=count;i++)if(!Clear(Vector3.Lerp(a,b,(float)i/count),radius))return false;return true;}
  static Vector3 Point(int index)=>new Vector3((index%Width-9)*Cell,0,(index/Width-14)*Cell);
  static int Nearest(Vector3 p,float radius)
  {int found=-1;float best=float.MaxValue;for(int i=0;i<Width*Height;i++){var q=Point(i);float d=(q-p).sqrMagnitude;if(d<best&&Clear(q,radius)){best=d;found=i;}}return found;}
  public static List<Vector3> Path(Vector3 from,Vector3 to,float radius)
  {
   var result=new List<Vector3>();if(Segment(from,to,radius)){result.Add(to);return result;}
   int start=Nearest(from,radius),goal=Nearest(to,radius);if(start<0||goal<0)return result;
   int count=Width*Height;var cost=new float[count];var parent=new int[count];var closed=new bool[count];var open=new List<int>{start};
   for(int i=0;i<count;i++){cost[i]=float.MaxValue;parent[i]=-1;}cost[start]=0;
   while(open.Count>0)
   {
    int best=0;float score=float.MaxValue;for(int i=0;i<open.Count;i++){float s=cost[open[i]]+Vector3.Distance(Point(open[i]),Point(goal));if(s<score){score=s;best=i;}}
    int current=open[best];open.RemoveAt(best);if(current==goal)break;closed[current]=true;
    for(int z=-1;z<=1;z++)for(int x=-1;x<=1;x++)
    {int nx=current%Width+x,nz=current/Width+z;if((x==0&&z==0)||nx<0||nz<0||nx>=Width||nz>=Height)continue;int next=nz*Width+nx;
     if(closed[next]||!Segment(Point(current),Point(next),radius))continue;float c=cost[current]+Cell*Mathf.Sqrt(x*x+z*z);if(c>=cost[next])continue;cost[next]=c;parent[next]=current;if(!open.Contains(next))open.Add(next);}
   }
   if(start!=goal&&parent[goal]<0)return result;
   for(int node=goal;node!=start;node=parent[node])result.Add(Point(node));result.Reverse();
   if(result.Count==0)result.Add(Point(goal));return result;
  }
  public static Vector3 RandomPoint(float radius)
  {for(int i=0;i<80;i++){var p=new Vector3(Random.Range(-1.35f,1.35f),0,Random.Range(-2.05f,2.05f));if(Clear(p,radius))return p;}return Vector3.zero;}
 }
}
