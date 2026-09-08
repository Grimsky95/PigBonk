using UnityEngine;
using System.Collections.Generic;
namespace PigBonk.Farm
{
 public sealed class FarmRoamer : MonoBehaviour
 {
  [System.NonSerialized] public FarmPigState State; public BoxCollider Body; public bool Moving; public Vector3 Destination;
  Animation clips; float reaction,lastDamage=-1,walkTime,idleTime,blocked; bool heavyReaction;
  readonly List<Vector3> path=new List<Vector3>();
  public Vector3 Velocity {get;private set;}
  public float DistanceWalked {get;private set;}
  public float Radius => State.Type==1?.18f:State.Type==5?.33f:State.Type==15?.42f:.27f;
  readonly List<Material> skins=new List<Material>();
  public void Initialize(FarmPigState state,Material dark,Material pink)
  {
   State=state;
   // Preserve the FBX conversion transform; only the outside movement wrapper can turn.
   clips=GetComponentInChildren<Animation>();
   if(clips==null)throw new System.InvalidOperationException("Missing authored animation: "+name);
   clips.Stop();clips.enabled=false;
   walkTime=Random.value;idleTime=Random.value;
   foreach(var mesh in GetComponentsInChildren<SkinnedMeshRenderer>())mesh.updateWhenOffscreen=true;
   Body=gameObject.AddComponent<BoxCollider>();Body.center=new Vector3(0,.49f,-.04f);Body.size=new Vector3(.84f,.90f,1.15f);
   if(state.Type==2||state.Type==5)Body.size=new Vector3(.99f,.94f,1.23f);
   if(state.Type==1){Body.center*=.64f;Body.size*=.64f;}
   Body.center=new Vector3(Body.center.x,Body.center.y,Body.center.z*.90f);Body.size=new Vector3(Body.size.x*1.08f,Body.size.y,Body.size.z*.90f);
   var template=Resources.Load<Material>("PigBonkGame/Materials/DamageTemplate");
   var converted=new Dictionary<Material,Material>();
   foreach(var renderer in GetComponentsInChildren<Renderer>())
   {
    var set=renderer.sharedMaterials;
    for(int i=0;i<set.Length;i++)
    {
     var original=set[i];if(original==null||(!original.name.Contains("Ceramic")&&!original.name.StartsWith("PB_")&&!(state.Type==3&&original.name=="Gold")))continue;
     if(!converted.TryGetValue(original,out var skin))
     {skin=new Material(template);skin.name=original.name+" damage";skin.SetColor("_BaseColor",original.color);skin.SetFloat("_Metallic",original.HasProperty("_Metallic")?original.GetFloat("_Metallic"):0);converted.Add(original,skin);skins.Add(skin);}
     set[i]=skin;
    }
    renderer.sharedMaterials=set;
   }
   ChooseDestination();Damage();
  }
  void ChooseDestination()
  {
   for(int i=0;i<12;i++){Destination=FarmNavigation.RandomPoint(Radius);if((Destination-transform.localPosition).sqrMagnitude>.8f)break;}
   path.Clear();path.AddRange(FarmNavigation.Path(transform.localPosition,Destination,Radius));blocked=0;
  }
  void Damage()
  {float value=1-(float)State.HP/Mathf.Max(1,State.MaxHP);if(Mathf.Approximately(value,lastDamage))return;lastDamage=value;foreach(var skin in skins)skin.SetFloat("_Damage",value);}
  public void Tick(FarmRoamer[] neighbours,float dt)
  {
   dt=Mathf.Min(dt,.05f);Damage();reaction=Mathf.Max(0,reaction-dt);Velocity=Vector3.zero;
   if(Moving&&State.HP>0&&reaction<(heavyReaction?.30f:.22f))
   {
    if(path.Count==0)ChooseDestination();
    while(path.Count>0&&(path[0]-transform.localPosition).sqrMagnitude<.018f)path.RemoveAt(0);
    if(path.Count>0)
    {
     Vector3 desired=(path[0]-transform.localPosition).normalized;
     foreach(var other in neighbours)
     {
      if(other==null||other==this||other.State.HP<=0)continue;
      Vector3 delta=transform.localPosition-other.transform.localPosition-other.Velocity*.25f;float d=delta.magnitude;
      float range=Radius+other.Radius+.28f;
      if(d<range){Vector3 away=d>.001f?delta/d:Vector3.right;desired+=away*(1-d/range)*2.2f;
       if(Vector3.Dot(away,desired)<.2f)desired+=Vector3.Cross(Vector3.up,away)*.7f;}
     }
     desired.y=0;if(desired.sqrMagnitude<.001f)desired=-transform.forward;desired.Normalize();
     transform.localRotation=Quaternion.RotateTowards(transform.localRotation,Quaternion.LookRotation(-desired),230*dt);
     float speed=State.Type==1?.52f:State.Type==2?.31f:State.Type==5?.27f:.40f;
     float alignment=Mathf.Clamp01(Vector3.Dot(-transform.forward,desired));
     Vector3 step=-transform.forward*speed*alignment*dt;Vector3 next=transform.localPosition+step;
     bool clear=FarmNavigation.Segment(transform.localPosition,next,Radius);
     foreach(var other in neighbours)
     {if(other==null||other==this||other.State.HP<=0)continue;float before=(transform.localPosition-other.transform.localPosition).magnitude,after=(next-other.transform.localPosition).magnitude;if(after<Radius+other.Radius&&after<before)clear=false;}
     if(clear){transform.localPosition=next;Velocity=step/Mathf.Max(dt,.001f);float distance=step.magnitude;DistanceWalked+=distance;walkTime+=distance/(.32f*(State.Type==1?.64f:1)*transform.localScale.x);}
     if(!clear||step.magnitude<.0003f)blocked+=dt;else blocked=0;
     if(blocked>.55f)ChooseDestination();
    }
   }
   idleTime+=dt;
   if(reaction>0){string clip=heavyReaction?"HeavyHit":"Hit";float duration=heavyReaction?.60f:.47f;clips[clip].clip.SampleAnimation(clips.gameObject,Mathf.Clamp(duration-reaction,0,clips[clip].length));}
   else if(Velocity.sqrMagnitude>.001f)clips["Walk"].clip.SampleAnimation(clips.gameObject,Mathf.Repeat(walkTime,clips["Walk"].length));
   else clips["Idle"].clip.SampleAnimation(clips.gameObject,Mathf.Repeat(idleTime,clips["Idle"].length));
  }
  public void Hit(bool heavy=false){heavyReaction=heavy;reaction=heavy?.60f:.47f;Damage();}
  void OnDestroy(){foreach(var skin in skins)if(skin!=null)Destroy(skin);}
 }
}

