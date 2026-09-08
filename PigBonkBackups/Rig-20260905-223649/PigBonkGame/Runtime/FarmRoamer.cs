using UnityEngine;

namespace PigBonk.Farm
{
    public sealed class FarmRoamer : MonoBehaviour
    {
        public FarmPigState State;
        public BoxCollider Body;
        public bool Moving;
        public Vector3 Destination;
        Transform visual;
        Vector3 baseScale;
        float changeAt, reaction, phase;
        LineRenderer health, track;
        LineRenderer HealthLine(string name,Material material,float width)
        {
            var line=new GameObject(name,typeof(LineRenderer)).GetComponent<LineRenderer>();line.transform.SetParent(transform,false);
            line.useWorldSpace=true;line.positionCount=2;line.sharedMaterial=material;line.widthMultiplier=width;line.enabled=false;return line;
        }
        public void Initialize(FarmPigState state,Material dark,Material pink)
        {
            State=state;visual=transform.GetChild(0);baseScale=visual.localScale;
            phase=state.Number*1.73f;
            Body=gameObject.AddComponent<BoxCollider>();
            Body.center=new Vector3(0,.38f,0);Body.size=new Vector3(.72f,.68f,.85f);
            if(state.Type==1){Body.center*=.64f;Body.size*=.64f;}
            track=HealthLine("HP track",dark,.038f);health=HealthLine("HP",pink,.022f);
            ChooseDestination();
        }
        void ChooseDestination()
        { Destination=new Vector3(Random.Range(-1.05f,1.05f),0,Random.Range(-1.35f,1.6f));changeAt=Time.time+Random.Range(2.2f,4.5f); }
        public void Tick(FarmRoamer[] neighbours,float dt)
        {
            if(!Moving||State.HP<=0)return;
            reaction=Mathf.Max(0,reaction-dt);
            if(Time.time>changeAt||(Destination-transform.localPosition).sqrMagnitude<.04f)ChooseDestination();
            Vector3 desired=(Destination-transform.localPosition).normalized;
            foreach(var other in neighbours)
            {
                if(other==null||other==this||other.State.HP<=0)continue;
                Vector3 delta=transform.localPosition-other.transform.localPosition;float d=delta.magnitude;
                if(d<.72f)desired+= (d>.001f?delta/d:Vector3.right)*(.72f-d)*5;
            }
            float speed=State.Type==2?.15f:State.Type==5?.12f:State.Type==1?.38f:.24f;
            if(reaction<=0)
            {
                Vector3 step=Vector3.ClampMagnitude(desired,1)*speed*dt;
                Vector3 p=transform.localPosition+step;p.x=Mathf.Clamp(p.x,-1.05f,1.05f);p.z=Mathf.Clamp(p.z,-1.4f,1.6f);transform.localPosition=p;
                if(step.sqrMagnitude>.00001f)transform.localRotation=Quaternion.RotateTowards(transform.localRotation,Quaternion.LookRotation(-step),100*dt);
            }
            float squash=reaction>0?Mathf.Sin(reaction/.34f*Mathf.PI)*(State.Type==5?.15f:.34f):0;
            visual.localScale=Vector3.Scale(baseScale,new Vector3(1+squash*.5f,1-squash,1+squash*.5f));
            visual.localPosition=Vector3.up*(reaction>0?0:Mathf.Abs(Mathf.Sin(Time.time*9+phase))*.015f);
            visual.localRotation=Quaternion.Euler(0,0,reaction>0?Mathf.Sin(reaction*48)*reaction*20:Mathf.Sin(Time.time*9+phase)*2);
            track.enabled=health.enabled=State.HP<State.MaxHP;
            Vector3 left=transform.position+new Vector3(-.19f,State.Type==1?.43f:.64f,0);
            track.SetPosition(0,left);track.SetPosition(1,left+Vector3.right*.38f);
            health.SetPosition(0,left+Vector3.up*.005f);health.SetPosition(1,left+Vector3.up*.005f+Vector3.right*(.38f*State.HP/State.MaxHP));
        }
        public void Hit(){reaction=.34f;}
    }
}
