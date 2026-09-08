using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace PigBonk.Farm
{
 public sealed class FarmDestruction:MonoBehaviour
 {
  public const int PoolLimit=144,StackLimit=24;
  public static readonly Vector3 BankCenter=new Vector3(-.98f,0,1.68f);
  enum Kind {Shard,Coin,Gem,Spark}
  sealed class Piece
  {
   public Transform t;public MeshFilter mesh;public MeshRenderer renderer;public MaterialPropertyBlock block=new MaterialPropertyBlock();
   public bool active,collecting;public Kind kind;public Vector3 velocity,spin,start,scale;public Quaternion initial;public float age,delay,life,flight;public int slot;public Color tint;
  }
  Vector3[] obstacles;Piece[] pool;Transform[] stacks;float[] stackPulse;Mesh[] loot=new Mesh[6];Mesh spark;Material material;FarmGame game;AudioSource audioSource;AudioClip bounce,chime,gemChime,ceramic;
  readonly Dictionary<int,MeshFilter[]> fractures=new Dictionary<int,MeshFilter[]>();int nextSlot,serial;float nextSound;
  public int ActiveCount{get;private set;}public int StackCount{get;private set;}public int PeakActive{get;private set;}public int BounceCount{get;private set;}public int TotalCollected{get;private set;}public int GemsSpawned{get;private set;}public int LastShardCount{get;private set;}
  public bool AllInsideTable{get{foreach(var p in pool)if(p.active&&p.kind!=Kind.Spark&&(Mathf.Abs(p.t.localPosition.x)>1.66f||Mathf.Abs(p.t.localPosition.z)>2.36f||p.t.localPosition.y<-.06f))return false;return true;}}
  public void Initialize(FarmGame owner)
  {
   game=owner;obstacles=FarmNavigation.AllObstacles.ToArray();material=Resources.Load<Material>("PigBonkGame/Destruction/LootSurface");if(material==null)throw new InvalidOperationException("Destruction assets not prepared");
   string[] names={"CoinGold","CoinSilver","GemEmerald","GemRuby","GemSapphire","GemDiamond"};for(int i=0;i<6;i++)loot[i]=Resources.Load<GameObject>("PigBonkGame/Destruction/Loot/"+names[i]).GetComponent<MeshFilter>().sharedMesh;
   spark=SparkMesh();pool=new Piece[PoolLimit];for(int i=0;i<pool.Length;i++){var t=Node("Reusable loot "+i);pool[i]=new Piece{t=t,mesh=t.GetComponent<MeshFilter>(),renderer=t.GetComponent<MeshRenderer>()};t.gameObject.SetActive(false);}
   stacks=new Transform[StackLimit];stackPulse=new float[StackLimit];for(int i=0;i<stacks.Length;i++){stacks[i]=Node("Bank coin "+i);stacks[i].GetComponent<MeshFilter>().sharedMesh=loot[0];stacks[i].localPosition=StackPosition(i);stacks[i].gameObject.SetActive(false);}
   audioSource=gameObject.AddComponent<AudioSource>();audioSource.playOnAwake=false;audioSource.volume=.22f;
   bounce=Bell("Coin on wood",1700,.10f,.18f);chime=Bell("Coin collected",2100,.14f,.025f);gemChime=Bell("Gem collected",1100,.33f,.005f);ceramic=Bell("Ceramic scatter",820,.17f,.52f);
  }
  Transform Node(string name){var o=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));o.transform.SetParent(transform,false);var r=o.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.On;return o.transform;}
  public void ResetRun()
  {obstacles=FarmNavigation.AllObstacles.ToArray();foreach(var p in pool){p.active=false;p.t.gameObject.SetActive(false);}foreach(var s in stacks)s.gameObject.SetActive(false);Array.Clear(stackPulse,0,stackPulse.Length);ActiveCount=StackCount=PeakActive=BounceCount=TotalCollected=GemsSpawned=0;nextSlot=serial=0;}
  Piece Emit(Kind kind,Mesh mesh,Vector3 position,Vector3 scale,Color tint)
  {
   Piece p=null;foreach(var candidate in pool)if(!candidate.active){p=candidate;break;}
   if(p==null){foreach(var candidate in pool)if(candidate.kind==Kind.Shard&&(p==null||candidate.age>p.age))p=candidate;p=p??pool[serial++%pool.Length];Release(p);}
   p.active=true;p.kind=kind;p.collecting=false;p.age=0;p.mesh.sharedMesh=mesh;p.scale=scale;p.tint=tint;p.t.localScale=scale;p.t.localPosition=position;p.t.localRotation=Random.rotation;p.velocity=Vector3.zero;p.spin=Vector3.zero;p.flight=0;p.t.gameObject.SetActive(true);p.renderer.shadowCastingMode=kind==Kind.Spark?ShadowCastingMode.Off:ShadowCastingMode.On;Visual(p,1,0);ActiveCount++;PeakActive=Mathf.Max(PeakActive,ActiveCount);return p;
  }
  void Release(Piece p){if(!p.active)return;p.active=false;p.t.gameObject.SetActive(false);ActiveCount--;}
  public void Break(FarmRoamer pig,HitResult hit)
  {
   if(!hit.Killed)return;Vector3 origin=transform.InverseTransformPoint(pig.transform.position)+Vector3.up*.23f;
   if(!fractures.TryGetValue(pig.State.Type,out var chunks)){var prefab=Resources.Load<GameObject>("PigBonkGame/Destruction/Fractures/"+FarmRules.PigAssets[pig.State.Type]);chunks=prefab.GetComponentsInChildren<MeshFilter>();fractures[pig.State.Type]=chunks;}
   LastShardCount=0;foreach(var chunk in chunks)
   {
    Vector3 position=transform.InverseTransformPoint(pig.transform.TransformPoint(chunk.transform.localPosition));var p=Emit(Kind.Shard,chunk.sharedMesh,position,pig.transform.localScale,Color.white);p.t.localRotation=pig.transform.localRotation;
    Vector3 radial=position-origin;radial.y=0;radial=radial.sqrMagnitude>.001f?radial.normalized:Random.onUnitSphere;
    p.velocity=radial*Random.Range(.65f,1.6f)+Vector3.up*Random.Range(1.25f,2.65f);p.spin=Random.insideUnitSphere*540;p.life=Random.Range(1.8f,2.5f);LastShardCount++;
   }
   int count=Mathf.Clamp(8+hit.Reward/14,8,14);for(int i=0;i<count;i++)
   {var p=Emit(Kind.Coin,loot[i%3==0?0:1],origin+Random.insideUnitSphere*.045f,Vector3.one,Color.white);p.velocity=new Vector3(Random.Range(-1.65f,1.65f),Random.Range(2.0f,3.25f),Random.Range(-1.45f,1.45f));p.spin=Random.insideUnitSphere*760;p.delay=Random.Range(1.55f,2.25f);p.life=4;}
   if(hit.GemKind>=0&&hit.GemBonus>0)
   {var p=Emit(Kind.Gem,loot[hit.GemKind+2],origin,Vector3.one*1.25f,Color.white);p.velocity=new Vector3(Random.Range(-1,1),2.7f,Random.Range(-1,1));p.spin=Random.insideUnitSphere*300;p.delay=2.35f;p.life=4;GemsSpawned++;}
   Sparkles(origin,hit.GemKind>=0?GemColor(hit.GemKind):new Color(1,.77f,.33f),7);audioSource.PlayOneShot(ceramic,.65f);
  }
  public void Chip(Vector3 origin){Sparkles(origin,new Color(1,.87f,.61f),3);}
  void Sparkles(Vector3 position,Color color,int count)
  {for(int i=0;i<count;i++){var p=Emit(Kind.Spark,spark,position+Random.insideUnitSphere*.13f,Vector3.one*Random.Range(.04f,.09f),color);p.velocity=Random.insideUnitSphere*.55f+Vector3.up*.3f;p.life=Random.Range(.20f,.48f);}}
  void Update()
  {
   if(pool==null)return;float remaining=Mathf.Min(Time.deltaTime,.10f);while(remaining>0){float dt=Mathf.Min(remaining,1f/60);Simulate(dt);remaining-=dt;}
   for(int i=0;i<stacks.Length;i++)if(stackPulse[i]>0){stackPulse[i]=Mathf.Max(0,stackPulse[i]-Time.deltaTime);stacks[i].localScale=Vector3.one*(1+Mathf.Sin(stackPulse[i]/.18f*Mathf.PI)*.10f);}
  }
  void Simulate(float dt)
  {
   foreach(var p in pool)
   {
    if(!p.active)continue;p.age+=dt;
    if(p.kind==Kind.Spark){p.t.localPosition+=p.velocity*dt;p.t.rotation=Quaternion.LookRotation(-game.View.transform.forward,game.View.transform.up);p.t.localScale=p.scale*Mathf.Sin(Mathf.Clamp01(p.age/p.life)*Mathf.PI);Visual(p,1-p.age/p.life,1.6f);if(p.age>=p.life)Release(p);continue;}
    if(p.collecting)
    {
     p.flight+=dt;float t=Mathf.Clamp01(p.flight/.66f),smooth=t*t*(3-2*t);Vector3 target=StackPosition(p.slot);p.t.localPosition=Vector3.Lerp(p.start,target,smooth)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.50f;p.t.localRotation=Quaternion.Slerp(p.initial,Quaternion.Euler(0,p.slot*31,0),smooth);
     Visual(p,1,p.kind==Kind.Gem?.5f:.2f);if(p.kind==Kind.Gem)p.t.localScale=p.scale*(1-smooth*.8f);
     if(t>=1){if(!stacks[p.slot].gameObject.activeSelf){StackCount++;stacks[p.slot].gameObject.SetActive(true);}stacks[p.slot].GetComponent<MeshFilter>().sharedMesh=p.kind==Kind.Gem?loot[0]:p.mesh.sharedMesh;stacks[p.slot].localRotation=Quaternion.Euler(0,p.slot*31,0);stackPulse[p.slot]=.18f;TotalCollected++;Sound(p.kind==Kind.Gem?gemChime:chime,p.kind==Kind.Gem?1:.4f);Release(p);}continue;
    }
    p.velocity+=Vector3.down*7.5f*dt;Vector3 position=p.t.localPosition+p.velocity*dt;p.t.localRotation*=Quaternion.Euler(p.spin*dt);
    Bounds b=p.mesh.sharedMesh.bounds;Vector3 ex=Vector3.Scale(b.extents,p.scale);Quaternion q=p.t.localRotation;float floor=Mathf.Abs((q*Vector3.right).y)*ex.x+Mathf.Abs((q*Vector3.up).y)*ex.y+Mathf.Abs((q*Vector3.forward).y)*ex.z-(q*Vector3.Scale(b.center,p.scale)).y+.004f;
    if(position.y<floor)
    {position.y=floor;if(p.velocity.y<-.30f){BounceCount++;if(p.kind!=Kind.Shard)Sound(bounce,.20f);}p.velocity.y=Mathf.Abs(p.velocity.y)*(p.kind==Kind.Shard?.22f:.36f);if(p.velocity.y<.18f)p.velocity.y=0;p.velocity.x*=.72f;p.velocity.z*=.72f;p.spin*=.68f;}
    if(Mathf.Abs(position.x)>1.57f){position.x=Mathf.Clamp(position.x,-1.57f,1.57f);p.velocity.x*=-.45f;}if(Mathf.Abs(position.z)>2.27f){position.z=Mathf.Clamp(position.z,-2.27f,2.27f);p.velocity.z*=-.45f;}
    if(position.y<.35f)foreach(var o in obstacles)
    {Vector3 diff=new Vector3(position.x-o.x,0,position.z-o.z);float gap=o.y+.07f;if(diff.sqrMagnitude<gap*gap){Vector3 normal=diff.sqrMagnitude>.00001f?diff.normalized:Vector3.right;position.x=o.x+normal.x*gap;position.z=o.z+normal.z*gap;Vector3 lateral=new Vector3(p.velocity.x,0,p.velocity.z);if(Vector3.Dot(lateral,normal)<0){lateral=Vector3.Reflect(lateral,normal)*.45f;p.velocity.x=lateral.x;p.velocity.z=lateral.z;}}}
    position.x=Mathf.Clamp(position.x,-1.57f,1.57f);position.z=Mathf.Clamp(position.z,-2.27f,2.27f);p.t.localPosition=position;
    if(p.kind==Kind.Shard){float fade=Mathf.Clamp01((p.life-p.age)/.65f);p.t.localScale=p.scale*Mathf.Lerp(.75f,1,fade);Visual(p,fade,0);if(p.age>=p.life)Release(p);}
    else
    {if(p.age>.9f&&p.velocity.y<.25f)p.t.localRotation=Quaternion.Slerp(p.t.localRotation,Quaternion.Euler(0,p.t.localEulerAngles.y,0),dt*9);float glow=p.kind==Kind.Gem?.20f+Mathf.Sin(p.age*9)*.12f:Mathf.Pow(Mathf.Max(0,Mathf.Sin(p.age*11)),18)*.5f;Visual(p,1,glow);if(p.age>=p.delay){p.collecting=true;p.start=p.t.localPosition;p.initial=p.t.localRotation;p.slot=nextSlot++%StackLimit;p.flight=0;}}
   }
  }
  void Visual(Piece p,float fade,float glow){p.block.Clear();p.block.SetFloat("_Fade",Mathf.Clamp01(fade));p.block.SetFloat("_Glow",glow);p.block.SetColor("_BaseColor",p.tint);p.renderer.SetPropertyBlock(p.block);}
  void Sound(AudioClip clip,float volume){if(Time.time<nextSound)return;nextSound=Time.time+.065f;audioSource.pitch=Random.Range(.91f,1.12f);audioSource.PlayOneShot(clip,volume);}
  static Vector3 StackPosition(int slot){int pile=slot%4,level=slot/4;return BankCenter+new Vector3((pile%2-.5f)*.17f,.014f+level*.027f,(pile/2-.5f)*.17f);}
  public static Color GemColor(int kind)=>kind==0?new Color(.12f,1,.38f):kind==1?new Color(1,.15f,.23f):kind==2?new Color(.18f,.49f,1):new Color(.7f,.96f,1);
  static Mesh SparkMesh(){var m=new Mesh();var v=new Vector3[9];var c=new Color[9];var n=new Vector3[9];var t=new int[24];for(int i=0;i<9;i++){c[i]=Color.white;n[i]=Vector3.forward;if(i>0){float a=(i-1)*Mathf.PI/4,r=i%2==1?.5f:.11f;v[i]=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,0);}if(i<8){t[i*3]=0;t[i*3+1]=i+1;t[i*3+2]=(i+1)%8+1;}}m.vertices=v;m.normals=n;m.colors=c;m.triangles=t;m.RecalculateBounds();return m;}
  static AudioClip Bell(string name,float frequency,float duration,float noise)
  {int rate=22050;var data=new float[(int)(rate*duration)];var random=new System.Random(73);for(int i=0;i<data.Length;i++){float t=(float)i/rate;data[i]=((Mathf.Sin(t*frequency*6.283f)+.32f*Mathf.Sin(t*frequency*2.73f*6.283f))*.25f+(float)(random.NextDouble()*2-1)*noise)*Mathf.Exp(-t/duration*7);}var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;}
  void OnDestroy(){if(spark!=null)Destroy(spark);foreach(var clip in new[]{bounce,chime,gemChime,ceramic})if(clip!=null)Destroy(clip);}
 }
}
