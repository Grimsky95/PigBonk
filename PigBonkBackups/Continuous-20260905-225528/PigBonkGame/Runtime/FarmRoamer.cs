using UnityEngine;
using System.Collections.Generic;
namespace PigBonk.Farm
{
 public sealed class FarmRoamer : MonoBehaviour
 {
  public FarmPigState State; public BoxCollider Body; public bool Moving; public Vector3 Destination;
  Animation clips; float changeAt,reaction,lastDamage=-1;
  readonly List<Material> skins=new List<Material>();
  public void Initialize(FarmPigState state,Material dark,Material pink)
  {
   State=state;
   // Preserve the FBX conversion transform; only the outside movement wrapper can turn.
   clips=GetComponentInChildren<Animation>();
   if(clips==null)throw new System.InvalidOperationException("Missing authored animation: "+name);
   clips.Play("Idle");
   Body=gameObject.AddComponent<BoxCollider>();Body.center=new Vector3(0,.38f,0);Body.size=new Vector3(.72f,.68f,.85f);
   if(state.Type==1){Body.center*=.64f;Body.size*=.64f;}
   var template=Resources.Load<Material>("PigBonkGame/Materials/DamageTemplate");
   var converted=new Dictionary<Material,Material>();
   foreach(var renderer in GetComponentsInChildren<Renderer>())
   {
    var set=renderer.sharedMaterials;
    for(int i=0;i<set.Length;i++)
    {
     var original=set[i];if(original==null||(!original.name.Contains("Ceramic")&&!(state.Type==3&&original.name=="Gold")))continue;
     if(!converted.TryGetValue(original,out var skin))
     {skin=new Material(template);skin.name=original.name+" damage";skin.SetColor("_BaseColor",original.color);skin.SetFloat("_Metallic",original.HasProperty("_Metallic")?original.GetFloat("_Metallic"):0);converted.Add(original,skin);skins.Add(skin);}
     set[i]=skin;
    }
    renderer.sharedMaterials=set;
   }
   ChooseDestination();Damage();
  }
  void ChooseDestination(){Destination=new Vector3(Random.Range(-.9f,.9f),0,Random.Range(-1.15f,1.4f));changeAt=Time.time+Random.Range(2.2f,4.5f);}
  void Damage()
  {float value=1-(float)State.HP/Mathf.Max(1,State.MaxHP);if(Mathf.Approximately(value,lastDamage))return;lastDamage=value;foreach(var skin in skins)skin.SetFloat("_Damage",value);}
  public void Tick(FarmRoamer[] neighbours,float dt)
  {
   Damage();reaction=Mathf.Max(0,reaction-dt);
   if(!Moving||State.HP<=0){if(clips!=null&&reaction<=0&&!clips.IsPlaying("Idle"))clips.CrossFade("Idle",.12f);return;}
   if(reaction>0)return;
   if(Time.time>changeAt||(Destination-transform.localPosition).sqrMagnitude<.04f)ChooseDestination();
   Vector3 desired=(Destination-transform.localPosition).normalized;
   foreach(var other in neighbours){if(other==null||other==this||other.State.HP<=0)continue;Vector3 delta=transform.localPosition-other.transform.localPosition;float d=delta.magnitude;if(d<.72f)desired+=(d>.001f?delta/d:Vector3.right)*(.72f-d)*5;}
   float speed=State.Type==2?.15f:State.Type==5?.12f:State.Type==1?.32f:.22f;
   Vector3 step=Vector3.ClampMagnitude(desired,1)*speed*dt;
   Vector3 p=transform.localPosition+step;p.x=Mathf.Clamp(p.x,-.9f,.9f);p.z=Mathf.Clamp(p.z,-1.15f,1.4f);transform.localPosition=p;
   if(step.sqrMagnitude>.00001f)transform.localRotation=Quaternion.RotateTowards(transform.localRotation,Quaternion.LookRotation(-step),85*dt);
   clips["Walk"].speed=Mathf.Clamp(step.magnitude/Mathf.Max(dt,.001f)/.14f,.5f,2.4f);
   if(!clips.IsPlaying("Walk"))clips.CrossFade("Walk",.12f);
  }
  public void Hit(bool heavy=false){reaction=heavy?.60f:.47f;Damage();clips.CrossFade(heavy?"HeavyHit":"Hit",.025f);}
  void OnDestroy(){foreach(var skin in skins)if(skin!=null)Destroy(skin);}
 }
}
