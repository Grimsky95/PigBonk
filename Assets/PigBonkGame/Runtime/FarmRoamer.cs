using UnityEngine;
using System.Collections.Generic;
namespace PigBonk.Farm
{
 public sealed class FarmRoamer : MonoBehaviour
 {
  [System.NonSerialized] public FarmPigState State; public BoxCollider Body; public bool Moving; public Vector3 Destination;
  Animation clips; float reaction,lastDamage=-1,walkTime,idleTime,blocked; bool heavyReaction;
  float moveSpeed,yawVelocity;Vector3 steer;
  Transform[] joints;Vector3[] lastP,lastS,blendP,blendS;Quaternion[] lastR,blendR;string sampledClip;float transition=1;
  readonly List<Vector3> path=new List<Vector3>();
  public Vector3 Velocity {get;private set;}
  public float DistanceWalked {get;private set;}
  public float Radius => (State.Type==1?.18f:State.Type==5?.33f:State.Type==15?.42f:.27f)*.75f;
  public float BaseSpeed => (State.Type==1?.52f:State.Type==2?.31f:State.Type==5?.27f:.40f)*1.35f;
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
   joints=clips.GetComponentsInChildren<Transform>();lastP=new Vector3[joints.Length];lastS=new Vector3[joints.Length];lastR=new Quaternion[joints.Length];blendP=new Vector3[joints.Length];blendS=new Vector3[joints.Length];blendR=new Quaternion[joints.Length];
   for(int i=0;i<joints.Length;i++){lastP[i]=joints[i].localPosition;lastS[i]=joints[i].localScale;lastR[i]=joints[i].localRotation;}
   steer=-transform.forward;ChooseDestination();Damage();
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
   dt=Mathf.Min(dt,.05f);Damage();reaction=Mathf.Max(0,reaction-dt);Vector3 start=transform.localPosition;
   bool walking=Moving&&State.HP>0&&reaction<(heavyReaction?.30f:.22f);
   if(walking)
   {
    if(path.Count==0)ChooseDestination();
    while(path.Count>0&&(path[0]-start).sqrMagnitude<.012f)path.RemoveAt(0);
    if(path.Count>0)
    {
     // Follow the furthest visible waypoint to remove grid-shaped turns.
     int visible=0;for(int i=1;i<path.Count;i++){if(!FarmNavigation.Segment(start,path[i],Radius+.01f))break;visible=i;}
     if(visible>0)path.RemoveRange(0,visible);
     Vector3 goal=(path[0]-start).normalized;float bestScore=float.NegativeInfinity;Vector3 best=goal;
     float lookAhead=.22f+moveSpeed*.38f;
     for(int sample=0;sample<11;sample++)
     {
      float angle=sample==0?0:((sample+1)/2)*24*(sample%2==1?1:-1);
      Vector3 candidate=Quaternion.Euler(0,angle,0)*goal;Vector3 future=start+candidate*lookAhead;
      if(!FarmNavigation.Segment(start,future,Radius+.012f))continue;
      float score=Vector3.Dot(candidate,goal)*2+Vector3.Dot(candidate,steer)*.65f;
      foreach(var other in neighbours)
      {
       if(other==null||other==this||other.State.HP<=0)continue;
       Vector3 separation=start-other.transform.localPosition;
       float gap=Radius+other.Radius+.12f,d=(future-other.transform.localPosition-other.Velocity*.3f).magnitude;
       if(d<gap){score-=4*(1-d/gap);score+=Vector3.Dot(candidate,Vector3.Cross(Vector3.up,separation.normalized))*.2f;}
      }
      if(score>bestScore){bestScore=score;best=candidate;}
     }
     if(float.IsNegativeInfinity(bestScore)){best=Quaternion.Euler(0,70,0)*steer;blocked+=dt;}
     steer=Vector3.Slerp(steer,best,1-Mathf.Exp(-8*dt)).normalized;
     float targetYaw=Quaternion.LookRotation(-steer).eulerAngles.y;
     float yaw=Mathf.SmoothDampAngle(transform.localEulerAngles.y,targetYaw,ref yawVelocity,.13f,330,dt);transform.localRotation=Quaternion.Euler(0,yaw,0);
     Vector3 forward=-transform.forward;float alignment=Mathf.Clamp01(Vector3.Dot(forward,best));
     moveSpeed=Mathf.MoveTowards(moveSpeed,BaseSpeed*alignment,BaseSpeed*4*dt);
     Vector3 step=forward*moveSpeed*dt;
     // Slide tangentially at contact instead of alternating between teleporting and a hard stop.
     foreach(var obstacle in FarmNavigation.AllObstacles)
     {Vector3 delta=start+step-new Vector3(obstacle.x,0,obstacle.z);float gap=Radius+obstacle.y+.004f;if(delta.magnitude<gap){Vector3 normal=(start-new Vector3(obstacle.x,0,obstacle.z)).normalized;step-=normal*Mathf.Min(0,Vector3.Dot(step,normal));}}
     foreach(var other in neighbours)
     {if(other==null||other==this||other.State.HP<=0)continue;float gap=Radius+other.Radius+.005f;if((start+step-other.transform.localPosition).magnitude<gap){Vector3 normal=(start-other.transform.localPosition).normalized;step-=normal*Mathf.Min(0,Vector3.Dot(step,normal));}}
     bool clear=FarmNavigation.Segment(start,start+step,Radius);
     foreach(var other in neighbours)
     {if(other==null||other==this||other.State.HP<=0)continue;float before=(start-other.transform.localPosition).magnitude,after=(start+step-other.transform.localPosition).magnitude;if(after<Radius+other.Radius&&after<before-.00001f)clear=false;}
     if(clear)transform.localPosition=start+step;else moveSpeed=Mathf.MoveTowards(moveSpeed,0,BaseSpeed*6*dt);
     if(!clear||step.magnitude<.001f)blocked+=dt;else blocked=0;
     if(blocked>.8f)ChooseDestination();
    }
   }
   else moveSpeed=Mathf.MoveTowards(moveSpeed,0,BaseSpeed*5*dt);
   Velocity=(transform.localPosition-start)/Mathf.Max(dt,.001f);float distance=(transform.localPosition-start).magnitude;DistanceWalked+=distance;
   walkTime+=distance/(.32f*(State.Type==1?.64f:1)*transform.localScale.x);idleTime+=dt;
   string clip=reaction>0?(heavyReaction?"HeavyHit":"Hit"):Velocity.sqrMagnitude>.0004f?"Walk":"Idle";
   if(clip!=sampledClip){sampledClip=clip;transition=0;for(int i=0;i<joints.Length;i++){blendP[i]=lastP[i];blendS[i]=lastS[i];blendR[i]=lastR[i];}}
   float time=clip=="Walk"?Mathf.Repeat(walkTime,clips[clip].length):clip=="Idle"?Mathf.Repeat(idleTime,clips[clip].length):Mathf.Clamp((heavyReaction?.60f:.47f)-reaction,0,clips[clip].length);
   clips[clip].clip.SampleAnimation(clips.gameObject,time);transition=Mathf.Min(1,transition+dt/(reaction>0?.045f:.12f));float blend=Mathf.SmoothStep(0,1,transition);
   for(int i=0;i<joints.Length;i++)
   {var joint=joints[i];if(transition<1){joint.localPosition=Vector3.Lerp(blendP[i],joint.localPosition,blend);joint.localScale=Vector3.Lerp(blendS[i],joint.localScale,blend);joint.localRotation=Quaternion.Slerp(blendR[i],joint.localRotation,blend);}lastP[i]=joint.localPosition;lastS[i]=joint.localScale;lastR[i]=joint.localRotation;}
  }
  public void Hit(bool heavy=false){heavyReaction=heavy;reaction=heavy?.60f:.47f;Damage();}
  void OnDestroy(){foreach(var skin in skins)if(skin!=null)Destroy(skin);}
 }
}

