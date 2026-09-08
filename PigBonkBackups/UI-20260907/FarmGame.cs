using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace PigBonk.Farm
{
    public sealed class FarmGame : MonoBehaviour
    {
        public FarmRules Rules { get; private set; }
        public bool Busy { get; private set; }
        public Camera View { get; private set; }
        public Vector3 Aim { get; private set; } = new Vector3(0, 0, .35f);
        public bool validationMode;
        Transform hammer, socket, marker, hand,decorRoot;
        public Transform DecorRoot=>decorRoot;
        Vector3 followedAim;
        bool ending,stopRequested,testSession;
        public bool Dropping {get;private set;}
        public bool DropComplete {get;private set;}
        public string HammerPhase {get;private set;}="Rest";
        public Transform HammerTransform => hammer;
        public bool IsValidation => validationMode||testSession;
        readonly List<FarmRoamer> herd = new List<FarmRoamer>();
        public IReadOnlyList<FarmRoamer> Herd => herd;
        public int LastContactNumber { get; private set; }
        public string LastImpact { get; private set; }
        Vector3 socketOffset;
        Vector3[] hammerVertices;
        readonly AnimationClip[] motion=new AnimationClip[5];
        GameObject motionSampler;
        float SampleMotion(int clip,float time)
        {motion[clip].SampleAnimation(motionSampler,Mathf.Clamp01(time));return motionSampler.transform.localPosition.x;}
        RectTransform safe, modal, hud;
        CanvasScaler scaler;
        FarmJoystick stick;
        Text bank, progress, energyText, hint, kills;
        Image energyFill;
        AudioSource sound;
        AudioClip bonk, miss, crack;
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        float messageUntil,arrivalTimer;
        public float ImpactRadius => (float)Rules.Hammer.ImpactRadius*Mathf.Sqrt((float)Rules.ImpactAreaMultiplier);
        Vector3 cameraHome = new Vector3(0, 8.8f, -4.1f);
        const string SaveKey = "PigBonk.Farm.v1";
        static readonly Color Cream = new Color(.96f, .90f, .78f);
        static readonly Color Gold = new Color(1f, .68f, .22f);
        static readonly Color Panel = new Color(.075f, .055f, .043f, .97f);

        void Awake()
        {
            #if UNITY_EDITOR
            testSession=System.IO.File.Exists("PigBonk.live-verify");
            #endif
            Rules = new FarmRules(IsValidation ? new FarmSave() : ReadSave());
            Screen.orientation = ScreenOrientation.Portrait; Application.targetFrameRate = 60;
            BuildWorld(); RefreshDecor(); BuildUI(); Fit(); SpawnPig(); EquipVisual(); ShowHub();
        }
        FarmSave ReadSave()
        {
            foreach (string key in new[] { SaveKey, SaveKey + ".backup" })
                try
                {
                    if (!PlayerPrefs.HasKey(key)) continue;
                    FarmSave save = JsonUtility.FromJson<FarmSave>(PlayerPrefs.GetString(key));
                    if (save != null && save.version == 1) { save.Sanitize(); return save; }
                }
                catch (Exception e) { Debug.LogWarning("Sauvegarde FARM illisible : " + e.Message); }
            return new FarmSave();
        }
        public void Persist()
        {
            if (IsValidation) return;
            // Two copies of the current committed state; awarded coins never wait for the summary.
            string json = JsonUtility.ToJson(Rules.Save);
            PlayerPrefs.SetString(SaveKey, json); PlayerPrefs.SetString(SaveKey + ".backup", json); PlayerPrefs.Save();
        }
        Material MaterialFor(string name)
        {
            name = name.Replace(" (Instance)", "");
            if (materials.TryGetValue(name, out Material found)) return found;
            Material authored = Resources.Load<Material>("PigBonkGame/Materials/" + name);
            if (authored == null) throw new InvalidOperationException("Matériau FARM manquant : " + name + ". Utiliser PigBonk > Préparer FARM.");
            materials[name] = authored; return authored;
        }
        Transform Model(string asset, Vector3 pos, float yaw = 0, float scale = 1)
        {
            GameObject prefab = Resources.Load<GameObject>("PigBonkGame/Models/" + asset);
            if (prefab == null) throw new InvalidOperationException("Asset FARM manquant : " + asset);
            Transform root = new GameObject(asset).transform; root.SetParent(transform, false);
            Transform model = Instantiate(prefab, root).transform;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                Material[] set = renderer.sharedMaterials;
                for (int i = 0; i < set.Length; i++) set[i] = MaterialFor(set[i] == null ? "Charcoal" : set[i].name);
                renderer.sharedMaterials = set;
            }
            root.localPosition = pos; root.localRotation = Quaternion.Euler(0, yaw, 0); root.localScale = Vector3.one * scale;
            return root;
        }
        void BuildWorld()
        {
            motionSampler=new GameObject("Authored hammer pose sampler");motionSampler.transform.SetParent(transform,false);
            string[] motionNames={"Windup","Swing","PigBounce","WoodBounce","Recover"};
            for(int i=0;i<motion.Length;i++){motion[i]=Resources.Load<AnimationClip>("PigBonkGame/Motion/"+motionNames[i]);if(motion[i]==null)throw new InvalidOperationException("Missing authored motion: "+motionNames[i]);}
            View = new GameObject("FARM Portrait POV", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            View.transform.SetParent(transform, false); View.tag = "MainCamera";
            View.transform.localPosition = cameraHome; View.transform.LookAt(new Vector3(0, .1f, -.25f));
            View.fieldOfView = 36; View.nearClipPlane = .05f; View.farClipPlane = 50;
            View.clearFlags = CameraClearFlags.SolidColor; View.backgroundColor = new Color(.018f, .012f, .008f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.32f, .28f, .25f); RenderSettings.fog = false;
            Light key = new GameObject("Lampe chaude", typeof(Light)).GetComponent<Light>(); key.transform.SetParent(transform, false);
            key.type = LightType.Directional; key.transform.rotation = Quaternion.Euler(52, -35, 0);
            key.intensity = 1.5f; key.color = new Color(1, .81f, .66f); key.shadows = LightShadows.Soft;
            key.shadowBias = .018f; key.shadowNormalBias = .08f;
            Light fill = new GameObject("Reflet atelier", typeof(Light)).GetComponent<Light>(); fill.transform.SetParent(transform, false);
            fill.type = LightType.Point; fill.transform.localPosition = new Vector3(2, 3, -1);
            fill.range = 9; fill.intensity = 2; fill.color = new Color(.65f, .72f, .83f);
            Model("TABLE_FARM_WORKBENCH", Vector3.zero);
            Model("ENV_BarnWall", new Vector3(0, -.4f, 2.85f), 0, 1.6f);
            Model("PROP_DeskLamp", new Vector3(-1.42f, 0, 1.98f));
            Model("PROP_Radio", new Vector3(1.35f, 0, 1.94f), -12, .8f);
            Model("PROP_CoffeeMug", new Vector3(1.44f, 0, -1.5f), -20);
            Model("PROP_Papers", new Vector3(-1.37f, .01f, -1.55f), 18);
            Model("PROP_CoinTray", new Vector3(1.45f, 0, -.55f));
            Model("ENV_FARM_CRATE", new Vector3(-2.18f, -1.3f, 1.85f));
            Model("ENV_FARM_HAYBALE", new Vector3(2.16f, -.6f, 2.02f));
            Model("ENV_FARM_BARREL", new Vector3(2.23f, -1.3f, .9f));
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Sol sombre"; floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(0, -1.4f, 0); floor.transform.localScale = new Vector3(20, .1f, 20);
            floor.GetComponent<Renderer>().sharedMaterial = MaterialFor("Charcoal"); Destroy(floor.GetComponent<Collider>());
            var line = new GameObject("Point de frappe", typeof(LineRenderer)).GetComponent<LineRenderer>();
            marker = line.transform; marker.SetParent(transform, false); line.useWorldSpace = false;
            line.loop = true; line.positionCount = 48; line.widthMultiplier = .012f; line.sharedMaterial = MaterialFor("Gold");
            for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; line.SetPosition(i, new Vector3(Mathf.Cos(a) * .18f, 0, Mathf.Sin(a) * .18f)); }
            sound = gameObject.AddComponent<AudioSource>(); bonk = Tone(150, .15f, false); miss = Tone(70, .09f, false); crack = Tone(310, .25f, true);
        }
        void SpawnPig()
        {
            foreach(var old in herd)if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            herd.Clear();
            if(!Rules.Active) { AddPig(new FarmPigState{Number=1,Type=0,MaxHP=10,HP=10},new Vector3(0,0,.35f)); return; }
            Vector3[] positions={new Vector3(0,0,.35f),new Vector3(-.85f,0,1.2f),new Vector3(.85f,0,1.2f),new Vector3(-.78f,0,-.85f),new Vector3(.78f,0,-.85f)};
            for(int i=0;i<Rules.Targets.Count;i++)AddPig(Rules.Targets[i],i<positions.Length?positions[i]:FreeSpawn());
        }
        void AddPig(FarmPigState state,Vector3 position)
        {
            Transform root=Model(FarmRules.PigAssets[state.Type],position,-15,.45f);
            var walker=root.gameObject.AddComponent<FarmRoamer>();walker.Initialize(state,MaterialFor("Charcoal"),MaterialFor("Ceramic • blush"));walker.Moving=Rules.Active;herd.Add(walker);
        }
        Vector3 FreeSpawn()
        {
            Vector3 best=Vector3.zero;float bestDistance=-1;
            for(int i=0;i<25;i++)
            {Vector3 p=FarmNavigation.RandomPoint(.33f);float distance=100;
             foreach(var other in herd)if(other!=null&&other.State.HP>0)distance=Mathf.Min(distance,(other.transform.localPosition-p).sqrMagnitude);
             if(distance>bestDistance){best=p;bestDistance=distance;}}
            return best;
        }
        public void SetAim(Vector3 point) { Aim=new Vector3(Mathf.Clamp(point.x,-1.2f,1.2f),0,Mathf.Clamp(point.z,-1.75f,1.8f)); }
        public void EquipVisual()
        {
            if (hammer != null) {hammer.gameObject.SetActive(false);Destroy(hammer.gameObject);}
            hammer = Model(Rules.Hammer.Asset, Vector3.zero);
            socket = null;
            foreach (Transform t in hammer.GetComponentsInChildren<Transform>()) if (t.name == "SOCKET_HIT") { socket = t; break; }
            if (socket == null) throw new InvalidOperationException("SOCKET_HIT manquant sur " + Rules.Hammer.Asset);
            socketOffset = hammer.InverseTransformPoint(socket.position);
            var vertices=new List<Vector3>();
            foreach(var renderer in hammer.GetComponentsInChildren<Renderer>())
            {
                Mesh mesh=null;bool temporary=false;
                if(renderer is SkinnedMeshRenderer skin){mesh=new Mesh();skin.BakeMesh(mesh);temporary=true;}
                else{var filter=renderer.GetComponent<MeshFilter>();if(filter!=null)mesh=filter.sharedMesh;}
                if(mesh!=null)
                {
                    Vector3[] points;
                    if(mesh.isReadable)points=mesh.vertices;
                    else{var b=mesh.bounds;points=new Vector3[8];for(int i=0;i<8;i++)points[i]=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);}
                    foreach(var v in points)vertices.Add(hammer.InverseTransformPoint(renderer.transform.TransformPoint(v)));
                }
                if(temporary)Destroy(mesh);
            }
            hammerVertices=vertices.ToArray();if(hammerVertices.Length==0)throw new InvalidOperationException("Hammer has no geometry for table contact");
            if(hand!=null)Destroy(hand.gameObject);
            hand=Model("HAND_Player",Vector3.zero);hand.SetParent(hammer,false);
            hand.localPosition=new Vector3(0,0,.34f);hand.localRotation=Quaternion.Euler(0,0,Rules.Save.equipped==1?0:-90);
            hand.localScale=Vector3.one*1.25f;
            var fingers=hand.GetComponentInChildren<Animation>();if(fingers!=null){fingers.Stop();fingers["Grip"].clip.SampleAnimation(fingers.gameObject,0);}
            DropComplete=false;
            Pose(Aim + new Vector3(.55f, .8f, -.7f), Quaternion.Euler(-28, 0, Rules.Save.equipped==1?0:90));
        }
        void Pose(Vector3 head, Quaternion rotation)
        { hammer.localRotation = rotation; hammer.localPosition = head - rotation * socketOffset; }
        public static float InterfaceScale(int pixelHeight) => Mathf.Max(.01f, pixelHeight / 1920f);
        void Fit()
        {
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height), target = 9f / 16;
            View.rect = aspect > target ? new Rect((1-target/aspect)/2, 0, target/aspect, 1) : new Rect(0, (1-aspect/target)/2, 1, aspect/target);
            scaler.scaleFactor = InterfaceScale(View.pixelHeight);
            Rect pixels = View.pixelRect, area = Screen.safeArea;
            safe.anchorMin = new Vector2(Mathf.Clamp01((area.xMin-pixels.xMin)/pixels.width), Mathf.Clamp01((area.yMin-pixels.yMin)/pixels.height));
            safe.anchorMax = new Vector2(Mathf.Clamp01((area.xMax-pixels.xMin)/pixels.width), Mathf.Clamp01((area.yMax-pixels.yMin)/pixels.height));
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }
        void Update()
        {
            Fit();
            var neighbours=herd.ToArray();foreach(var roamer in neighbours)if(roamer!=null&&roamer.gameObject.activeSelf)roamer.Tick(neighbours,Time.deltaTime);
            RefreshHUD();
            if(!Rules.Active||ending)return;
            arrivalTimer+=Time.deltaTime;
            if(arrivalTimer>=6){arrivalTimer=0;if(Rules.TryArrival())AddPig(Rules.Targets[Rules.Targets.Count-1],FreeSpawn());}
            Vector2 input=stick.Value;
            if(Keyboard.current!=null)
            {input.x+=(Keyboard.current.dKey.isPressed?1:0)-(Keyboard.current.aKey.isPressed||Keyboard.current.qKey.isPressed?1:0);
             input.y+=(Keyboard.current.wKey.isPressed||Keyboard.current.zKey.isPressed?1:0)-(Keyboard.current.sKey.isPressed?1:0);}
            SetAim(Aim+new Vector3(input.x,0,input.y)*1.8f*Time.deltaTime);
            followedAim=Vector3.MoveTowards(followedAim,Aim,3.2f*Time.deltaTime);
            marker.localPosition=Aim+Vector3.up*.025f;
            if(Time.time>messageUntil)hint.text="Glisse pour viser · Frappe automatique";
        }
        public void StartRun()
        {
            if(!Rules.Start(Rules.InitialPopulation))return;
            arrivalTimer=0;marker.localScale=Vector3.one*(ImpactRadius/.18f);
            ending=stopRequested=Dropping=DropComplete=false;ClearModal();hud.gameObject.SetActive(true);stick.Cancel();stick.AcceptInput=true;
            Aim=followedAim=new Vector3(0,0,.35f);SpawnPig();EquipVisual();marker.gameObject.SetActive(true);Persist();
            StartCoroutine(AutomaticRun());
        }
        public void TryStrike() { /* AutomaticRun owns the single strike sequence. */ }
        IEnumerator AutomaticRun()
        {
            Busy=true;
            while(Rules.Active&&!Rules.Exhausted&&!stopRequested)yield return Strike();
            if(Rules.Active&&!stopRequested){ending=true;yield return DropHammer();}
            Busy=false;ending=false;FinishRun();
        }
        float HeadDepth()=>Rules.Save.equipped==1?.13f:Rules.Save.equipped==2?.37f:Rules.Save.equipped==3?.53f:Rules.Save.equipped==4?.43f:Rules.Save.equipped==5?.62f:.40f;
        IEnumerator Strike()
        {
            bool heavy=Rules.Hammer.Cost>=3,palm=Rules.Save.equipped==1;
            float depth=HeadDepth(),roll=palm?0:90;float cycle=1f/(float)Rules.AttackRate;
            Vector3 faceOffset=palm?new Vector3(0,-(depth-.12f),0):new Vector3(-(depth-.12f),0,0);
            Quaternion lift=Quaternion.Euler(-78,0,roll),startRotation=hammer.localRotation;
            Vector3 startOffset=socket.position-followedAim;
            HammerPhase="Lift";
            float duration=cycle*.50f;
            for(float e=0;e<duration;)
            {e+=Time.deltaTime;float t=SampleMotion(0,e/duration);Vector3 grip=followedAim+new Vector3(0,depth,-socketOffset.z);
             Pose(Vector3.Lerp(followedAim+startOffset,grip+lift*socketOffset,t),Quaternion.Slerp(startRotation,lift,t));yield return null;}
            HammerPhase="Swing";LastContactNumber=0;LastImpact="";
            FarmRoamer touched=null;Vector3 previous=socket.position+lift*faceOffset;Quaternion impactRotation=lift;
            duration=cycle*.23f;float oldT=0;
            for(float elapsed=0;elapsed<duration&&touched==null;)
            {
                elapsed+=Time.deltaTime;float t=Mathf.Clamp01(elapsed/duration);int steps=Mathf.Max(1,Mathf.CeilToInt((t-oldT)*32));
                for(int i=1;i<=steps;i++)
                {
                    float part=Mathf.Lerp(oldT,t,(float)i/steps);impactRotation=Quaternion.Euler(Mathf.Lerp(-78,0,SampleMotion(1,part)),0,roll);
                    Vector3 grip=followedAim+new Vector3(0,depth,-socketOffset.z);Vector3 next=grip+impactRotation*(socketOffset+faceOffset);
                    touched=SweepHead(previous,next,out Vector3 contact);Pose((touched!=null?contact:next)-impactRotation*faceOffset,impactRotation);previous=socket.position+impactRotation*faceOffset;if(touched!=null)break;
                }
                oldT=t;yield return null;
            }
            HitResult result=Rules.StrikeTarget(touched!=null?touched.State:null,UnityEngine.Random.value);Persist();
            LastContactNumber=touched!=null?touched.State.Number:0;LastImpact=touched!=null?"pig":"table";HammerPhase="Impact";
            sound.pitch=UnityEngine.Random.Range(.94f,1.06f);sound.PlayOneShot(touched!=null?(result.Killed?crack:bonk):miss);
            hint.text=touched!=null?(result.Critical?"CRITIQUE !":"BONK !"):"TOC ! · Sur le bois";messageUntil=Time.time+.4f;
            if(result.Killed&&Rules.LastUnlockedSpecies>=0){hint.text="NOUVEAU COCHON : "+FarmPigCollection.Species[Rules.LastUnlockedSpecies].Name.ToUpperInvariant();messageUntil=Time.time+2;}
            if(touched!=null)
            {StartCoroutine(FloatDamage(result));StartCoroutine(Shake(result.Critical));if(Application.isMobilePlatform&&!IsValidation)Handheld.Vibrate();
             Vector3 origin=touched.transform.localPosition+Vector3.up*.24f;if(result.Killed){Burst(true,origin);touched.gameObject.SetActive(false);}else{touched.Hit(heavy);Burst(false,origin);}}
            else StartCoroutine(TableImpact(new Vector3(previous.x,0,previous.z)));
            yield return new WaitForSeconds(touched!=null?.055f:.025f);
            HammerPhase="Rebound";Vector3 offset=socket.position-followedAim;Quaternion reboundRotation=Quaternion.Euler(touched!=null?-28:-38,0,roll);
            duration=Mathf.Max(.045f,cycle*.27f-(touched!=null?.055f:.025f));
            for(float e=0;e<duration;)
            {e+=Time.deltaTime;float t=SampleMotion(touched!=null?2:3,e/duration);Pose(followedAim+offset+Vector3.up*(touched!=null?.18f:.30f)*t,Quaternion.SlerpUnclamped(impactRotation,reboundRotation,t));yield return null;}
            if(result.Killed&&touched!=null){herd.Remove(touched);if(Rules.ReplacePig(touched.State))AddPig(Rules.Selected,FreeSpawn());Destroy(touched.gameObject);}
        }
        float LowestHammerPoint(Quaternion rotation)
        {
            float min=float.MaxValue;
            foreach(var v in hammerVertices)min=Mathf.Min(min,(rotation*v).y);
            return min;
        }
        Quaternion RestingRotation()
        {
            Quaternion best=Quaternion.identity;float difference=float.MaxValue;
            for(float pitch=-25;pitch<=25;pitch+=.5f)
            {var rotation=Quaternion.Euler(pitch,22,0);float grip=float.MaxValue,head=float.MaxValue;
             foreach(var v in hammerVertices){float y=(rotation*v).y;if(v.z<.35f)grip=Mathf.Min(grip,y);if(v.z>.8f)head=Mathf.Min(head,y);}
             float d=Mathf.Abs(grip-head);if(d<difference){difference=d;best=rotation;}}
            return best;
        }
        IEnumerator DropHammer()
        {
            Dropping=true;HammerPhase="Drop";stick.Cancel();stick.AcceptInput=false;marker.gameObject.SetActive(false);
            var fingers=hand.GetComponentInChildren<Animation>();if(fingers!=null){fingers["Release"].speed=2;fingers.Play("Release");}
            Vector3 start=hammer.localPosition;Quaternion rotation=hammer.localRotation;Quaternion end=RestingRotation();
            Vector3 final=new Vector3(Mathf.Clamp(Aim.x-.25f,-.7f,.7f),-LowestHammerPoint(end)+.008f,Mathf.Clamp(Aim.z-.65f,-1.65f,.55f));
            Vector3 handStart=hand.position;hand.SetParent(transform,true);Vector3 handScale=hand.localScale;
            for(float t=0;t<.42f;t+=Time.deltaTime)
            {
                float u=Mathf.Clamp01(t/.42f);Quaternion r=Quaternion.Slerp(rotation,end,u*u);hammer.localRotation=r;
                Vector3 p=Vector3.Lerp(start,final,u);p.y=Mathf.Max(-LowestHammerPoint(r)+.008f,Mathf.Lerp(start.y,final.y,u*u));hammer.localPosition=p;
                hand.position=handStart+Vector3.right*u*.5f+Vector3.back*u*.6f;hand.localScale=handScale*(1-u*.65f);yield return null;
            }
            hand.gameObject.SetActive(false);sound.PlayOneShot(miss);
            for(float t=0;t<.38f;t+=Time.deltaTime)
            {float u=t/.38f;Quaternion r=end*Quaternion.Euler(0,0,Mathf.Sin(u*Mathf.PI*3)*8*(1-u));hammer.localRotation=r;hammer.localPosition=new Vector3(final.x,-LowestHammerPoint(r)+.008f+Mathf.Abs(Mathf.Sin(u*Mathf.PI*2))*.065f*(1-u),final.z);yield return null;}
            hammer.localRotation=end;hammer.localPosition=final;Dropping=false;DropComplete=true;HammerPhase="Dropped";yield return new WaitForSeconds(.25f);
        }
        FarmRoamer SweepHead(Vector3 from,Vector3 to,out Vector3 point)
        {
            Physics.SyncTransforms();point=to;Vector3 delta=to-from;FarmRoamer winner=null;float nearest=float.PositiveInfinity;
            foreach(var c in Physics.OverlapSphere(from,ImpactRadius))
            {var p=c.GetComponent<FarmRoamer>();if(p!=null&&p.State.HP>0){point=from;return p;}}
            if(delta.sqrMagnitude>.000001f)
                foreach(var hit in Physics.SphereCastAll(from,ImpactRadius,delta.normalized,delta.magnitude))
                {var p=hit.collider.GetComponent<FarmRoamer>();if(p!=null&&p.State.HP>0&&hit.distance<nearest){winner=p;nearest=hit.distance;point=from+delta.normalized*hit.distance;}}
            return winner;
        }
        IEnumerator TableImpact(Vector3 point)
        {
            var ring=new GameObject("Wood impact",typeof(LineRenderer)).GetComponent<LineRenderer>();ring.transform.SetParent(transform,false);
            ring.transform.localPosition=point+Vector3.up*.018f;ring.useWorldSpace=false;ring.loop=true;ring.positionCount=32;ring.sharedMaterial=MaterialFor("Honey ash");
            for(float t=0;t<.22f;t+=Time.deltaTime)
            {float radius=Mathf.Lerp(.05f,.30f,t/.22f);ring.widthMultiplier=.025f*(1-t/.22f);for(int i=0;i<32;i++){float a=i*Mathf.PI/16;ring.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}yield return null;}
            Destroy(ring.gameObject);
        }
        IEnumerator HammerMove(Vector3 a, Vector3 b, Quaternion ra, Quaternion rb, float duration,int clip=4)
        {
            for (float e = 0; e < duration;)
            { e += Time.deltaTime; float t = SampleMotion(clip,e/duration); Pose(Vector3.LerpUnclamped(a,b,t), Quaternion.SlerpUnclamped(ra,rb,t)); yield return null; }
        }
        void Burst(bool death,Vector3 origin)
        {
            if (death)
            {
                Transform fragments = Model("FX_CeramicShards", origin);
                foreach (Renderer r in fragments.GetComponentsInChildren<Renderer>()) StartCoroutine(Fly(r.transform, new Vector3(UnityEngine.Random.Range(-1.6f,1.6f), UnityEngine.Random.Range(1.4f,2.8f), UnityEngine.Random.Range(-1.5f,1.5f)), .65f));
                Destroy(fragments.gameObject, .8f);
                for (int i = 0; i < 7; i++)
                { Transform coin = Model("REWARD_Coin", origin, 0, .75f); StartCoroutine(Fly(coin, new Vector3(UnityEngine.Random.Range(-1.4f,1.4f), UnityEngine.Random.Range(2f,3.4f), UnityEngine.Random.Range(-1,1)), .8f)); Destroy(coin.gameObject, .9f); }
            }
            else
            { Transform star = Model("FX_ImpactStar", origin + Vector3.up * .2f, 0, .4f); Destroy(star.gameObject, .13f); }
        }
        IEnumerator Fly(Transform t, Vector3 velocity, float duration)
        {
            Vector3 scale = t.localScale;
            for (float e = 0; e < duration && t != null; e += Time.deltaTime)
            { velocity += Vector3.down * 6 * Time.deltaTime; t.position += velocity * Time.deltaTime; t.Rotate(120*Time.deltaTime, 240*Time.deltaTime, 80*Time.deltaTime); t.localScale = scale * Mathf.Clamp01((duration-e)*5); yield return null; }
        }
        IEnumerator Shake(bool critical)
        {
            for (float e = 0; e < .12f; e += Time.deltaTime)
            { View.transform.localPosition = cameraHome + new Vector3(Mathf.Sin(e*170), Mathf.Cos(e*110), 0) * (critical ? .05f : .023f) * (1-e/.12f); yield return null; }
            View.transform.localPosition = cameraHome;
        }
        AudioClip Tone(float hz, float duration, bool noise)
        {
            const int rate = 22050; var data = new float[(int)(rate*duration)]; var rng = new System.Random(17);
            for (int i=0;i<data.Length;i++) { float t=(float)i/rate; data[i]=(Mathf.Sin(2*Mathf.PI*hz*t)*(1-t/duration)+(noise ? (float)(rng.NextDouble()*2-1)*.5f : 0))*Mathf.Exp(-t*20)*.45f; }
            AudioClip clip=AudioClip.Create("FARM impact",data.Length,1,rate,false); clip.SetData(data,0); owned.Add(clip); return clip;
        }
        public void FinishRun()
        {
            if(Busy){stopRequested=true;return;}
            if(!Rules.End())return;
            foreach(var roamer in herd)if(roamer!=null)roamer.Moving=false;
            stick.Cancel(); stick.AcceptInput = false; marker.gameObject.SetActive(false); hud.gameObject.SetActive(false); Persist();
            ClearModal(); Card(modal, "Bilan", 920, 810, 0, -140);
            Label(modal, "RUN TERMINÉE", 0, 155, 46, 900);
            Label(modal, "+ " + Rules.Money + " PIÈCES", 0, 65, 72, 900, Gold);
            Label(modal, Rules.Kills + " cochons cassés     ·     " + Rules.Hits + " frappes", 0, -45, 32, 900);
            Label(modal, Rules.Crits + " critiques     ·     Record : " + Rules.Save.bestRun, 0, -110, 32, 900);
            Label(modal, "Tes gains sont sauvegardés.", 0, -215, 27, 900);
            Button(modal, "RETOUR À L’ATELIER", 0, -365, 740, 104, ShowHub);
        }
        void OnApplicationPause(bool pause) { if (pause) { stick?.Cancel(); if (Rules != null) Persist(); } }
        void OnApplicationFocus(bool focus) { if (!focus) stick?.Cancel(); }
        void OnDestroy() { FarmNavigation.SetDecorations(0);if (Rules != null) { Rules.End(); Persist(); } foreach (var item in owned) if (item != null) Destroy(item); }

        void BuildUI()
        {
            var events = new GameObject("FARM Input", typeof(EventSystem), typeof(InputSystemUIInputModule)); events.transform.SetParent(transform, false);
            Canvas canvas = new GameObject("FARM Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>(); canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = View; canvas.planeDistance = .4f;
            scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            safe = Rect(canvas.transform, "Safe area"); Stretch(safe);
            var zone = Rect(safe, "Glisser pour viser"); Stretch(zone); zone.gameObject.AddComponent<Image>().color = Color.clear;
            stick = zone.gameObject.AddComponent<FarmJoystick>(); stick.AcceptInput = false;
            Card(safe, "Bandeau", 1080, 210, 0, -105, true);
            Label(safe, "PIG BONK", -220, -75, 46, 540, Cream, true);
            bank = Label(safe, "", 300, -75, 34, 400, Gold, true);
            progress = Label(safe, "", 0, -153, 26, 1000, Cream, true);
            hud = Rect(safe, "Run HUD"); Stretch(hud);
            energyText = Label(hud, "", 0, -245, 30, 950, Cream, true);
            energyFill = Bar(hud, -290, Gold);
            kills = Label(hud, "", 0, -345, 25, 950, Cream, true);
            hint = Label(hud, "Glisse pour viser · Frappe automatique", 0, 130, 29, 1000, Cream, false, true);
            Button(hud, "TERMINER LA RUN", 0, 55, 410, 62, () => FinishRun(), false, true);
            modal = Rect(safe, "Menus"); Stretch(modal);
        }
        void RefreshHUD()
        {
            bank.text = Rules.Save.coins + " PIÈCES";
            progress.text = "FARM  /  L’ATELIER     ·     " + Mathf.Min(100, Rules.Save.totalKills) + " / 100 COCHONS";
            if (!Rules.Active) return;
            energyText.text = "ENDURANCE  " + Rules.Energy + " / " + Rules.Capacity + "     ·     −" + Rules.StrikeCost.ToString("0.##") + " / frappe";
            energyFill.fillAmount = (float)Rules.Energy / Rules.Capacity;
            kills.text = Rules.Kills + " cassés · "+herd.Count+" / "+Rules.MaxPopulation+" sur la table · +" + Rules.Money + " pièces     ·     " + Rules.Damage + " dégâts";
        }
        void ClearModal() { foreach (Transform t in modal) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }
        public void ShowHub()
        {
            ClearModal(); hud.gameObject.SetActive(false); marker.gameObject.SetActive(false); stick.AcceptInput = false;
            RefreshDecor();SpawnPig();EquipVisual();
            Card(modal, "Atelier", 1000, 650, 0, 340, false, true);
            Label(modal, "UNE BONNE JOURNÉE POUR TOUT CASSER.", 0, 598, 27, 970, Cream, false, true);
            Label(modal, Rules.Hammer.Name + "  ·  " + Rules.Damage + " dégâts  ·  " + Rules.Capacity + " endurance", 0, 541, 29, 950, Gold, false, true);
            Button(modal, "COMMENCER UNE RUN", 0, 430, 900, 110, StartRun, false, true);
            Button(modal, "AMÉLIORATIONS", -230, 316, 435, 85, ShowSkills, false, true);
            Button(modal, "BOUTIQUE", 230, 316, 435, 85, ShowHammers, false, true);
            Button(modal,"LES COCHONS",0,210,900,85,ShowPigs,false,true);
            Button(modal, "PROGRESSION & RECORDS", 0, 105, 900, 72, ShowRecords, false, true);
        }
        void Page(string title)
        {
            ClearModal(); Card(modal, title, 1010, 1470, 0, -85);
            Label(modal, title, 0, 560, 44, 950);
            Button(modal, "RETOUR", 0, -720, 860, 86, ShowHub);
        }
        public void ShowSkills()
        {
            if(Rules.Active)return;
            ClearModal();var tree=Rect(modal,"Competences");Stretch(tree);
            tree.gameObject.AddComponent<FarmSkillTree>().Initialize(this);
        }
        public void ShowPigs()
        {
            if(Rules.Active)return;
            ClearModal();var shelf=Rect(modal,"Collection cochons");Stretch(shelf);
            shelf.gameObject.AddComponent<FarmPigMenu>().Initialize(this);
        }
        public void ShowHammers()
        {
            if(Rules.Active)return;
            ClearModal();var shop=Rect(modal,"Boutique");Stretch(shop);shop.gameObject.AddComponent<FarmShopMenu>().Initialize(this);
        }
        public void RefreshDecor()
        {
            if(decorRoot!=null){decorRoot.gameObject.SetActive(false);Destroy(decorRoot.gameObject);}
            decorRoot=new GameObject("Décorations achetées").transform;decorRoot.SetParent(transform,false);
            FarmNavigation.SetDecorations(Rules.Save.decorOwned);
            for(int i=0;i<FarmDecor.Items.Length;i++)if(Rules.HasDecor(i))
            {
                var prefab=Resources.Load<GameObject>("PigBonkGame/Shop/Decors/"+FarmDecor.Items[i].Asset);
                if(prefab==null)throw new InvalidOperationException("Décoration manquante : "+FarmDecor.Items[i].Asset);
                var item=Instantiate(prefab,decorRoot).transform;Vector3 position=FarmNavigation.DecorationSites[i];item.localPosition=new Vector3(position.x,0,position.z);item.localRotation=Quaternion.Euler(0,i%2==0?15:-15,0);item.localScale=Vector3.one;
            }
        }
        public void ShowRecords()
        {
            Page("FARM & RECORDS"); var s=Rules.Save;
            Label(modal,Mathf.Min(100,s.totalKills)+" / 100 COCHONS",0,395,42,950,Gold);
            Label(modal,"Objectif cumulé entre tes runs",0,325,27,950);
            Label(modal,"Record de run : "+s.bestRun+" cochons\n\nTotal cassés : "+s.totalKills+"  ·  Boss : "+s.bosses+"\n\nFrappes : "+s.totalHits+"  ·  Critiques : "+s.totalCrits+"\n\nPièces gagnées : "+s.earned,0,85,30,940,height:350);
            Label(modal,"COFFRE FARM\n500 pièces + marteau en or",0,-235,33,940,Gold,height:115);
            Button(modal,s.chestClaimed?"COFFRE RÉCUPÉRÉ":s.totalKills>=100?"OUVRIR LE COFFRE":"CASSER 100 COCHONS",0,-355,850,90,()=>{if(Rules.ClaimChest()){Persist();ShowRecords();}},interactable:s.totalKills>=100&&!s.chestClaimed);
            Label(modal,"Continue à améliorer ton atelier après les 100 cochons.",0,-495,25,960);
        }
        IEnumerator FloatDamage(HitResult result)
        {
            Text text=Label(hud,(result.Critical?"CRIT !  ":"")+"−"+result.Damage+(result.Killed?"\n+"+result.Reward+" pièces":""),0,20,result.Critical?62:48,900,result.Critical?Gold:Cream,height:160);
            for(float e=0;e<.72f;e+=Time.deltaTime){text.rectTransform.anchoredPosition=new Vector2(0,20+e*180);Color c=text.color;c.a=Mathf.Clamp01((.72f-e)*3);text.color=c;yield return null;}
            Destroy(text.gameObject);
        }
        static RectTransform Rect(Transform parent,string name)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        static void Place(RectTransform r,float x,float y,float w,float h,bool top=false,bool bottom=false)
        {r.anchorMin=r.anchorMax=new Vector2(.5f,top?1:bottom?0:.5f);r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        static Image Card(Transform p,string name,float w,float h,float x,float y,bool top=false,bool bottom=false)
        {var r=Rect(p,name);Place(r,x,y,w,h,top,bottom);var im=r.gameObject.AddComponent<Image>();im.color=Panel;im.raycastTarget=true;return im;}
        static Text Label(Transform p,string text,float x,float y,int size,float width,Color? color=null,bool top=false,bool bottom=false,float height=70)
        {
            var r=Rect(p,text);Place(r,x,y,width,height,top,bottom);Text t=r.gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text=text;t.fontSize=size;t.verticalOverflow=VerticalWrapMode.Overflow;t.alignment=TextAnchor.MiddleCenter;t.color=color??Cream;t.raycastTarget=false;
            var shadow=r.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.7f);shadow.effectDistance=new Vector2(1,-2);return t;
        }
        static void Button(Transform p,string text,float x,float y,float w,float h,Action action,bool top=false,bool bottom=false,bool interactable=true)
        {
            Image im=Card(p,text,w,h,x,y,top,bottom);im.color=new Color(.57f,.29f,.085f);
            var b=im.gameObject.AddComponent<Button>();b.targetGraphic=im;b.interactable=interactable;b.onClick.AddListener(()=>action());
            var c=b.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1,.9f,.7f);c.pressedColor=new Color(.75f,.65f,.5f);c.disabledColor=new Color(.38f,.35f,.3f,.8f);b.colors=c;
            Label(im.transform,text,0,0,28,w-20,height:h-4);
        }
        Image Bar(Transform p,float y,Color color)
        {
            Card(p,"Jauge",860,17,0,y,true);Image im=Card(p,"Remplissage",860,17,0,y,true);im.color=color;im.raycastTarget=false;
            Sprite sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,2,2),Vector2.zero);owned.Add(sprite);
            im.sprite=sprite;im.type=Image.Type.Filled;im.fillMethod=Image.FillMethod.Horizontal;return im;
        }
    }
}






