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
        FarmImpactReticle reticle;
        float hammerYaw,yawVelocity,surfaceHeight;
        public float HammerYaw=>hammerYaw;
        public float StrikeProgress=>reticle!=null?reticle.Progress:0;
        public Vector3 ImpactPoint=>followedAim;
        Quaternion AimRotation=>Quaternion.Euler(0,hammerYaw,0);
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
        Text hint;
        FarmArcadeHUD arcadeHUD;
        AudioSource sound;
        AudioClip bonk, miss, crack;
        public FarmDestruction Destruction {get;private set;}
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        float messageUntil,arrivalTimer;
        public float ImpactRadius => (float)Rules.Hammer.ImpactRadius*Mathf.Sqrt((float)Rules.ImpactAreaMultiplier);
        Vector3 cameraHome = new Vector3(0, 7.25f, -7.65f);
        const string SaveKey = "PigBonk.Farm.v1";
        static readonly Color Cream = new Color(.96f, .90f, .78f);
        static readonly Color Gold = new Color(1f, .68f, .22f);

        void Awake()
        {
            #if UNITY_EDITOR
            testSession=System.IO.File.Exists("PigBonk.live-verify")||System.IO.File.Exists("PigBonk.rework-verify");
            #endif
            Rules = new FarmRules(IsValidation ? new FarmSave() : ReadSave());
            Screen.orientation = ScreenOrientation.Portrait; Application.targetFrameRate = 60;
            BuildWorld(); Destruction=new GameObject("Destruction and loot").AddComponent<FarmDestruction>();Destruction.transform.SetParent(transform,false);Destruction.Initialize(this); RefreshDecor(); BuildUI(); Fit(); SpawnPig(); EquipVisual(); ShowHub();
        }
        FarmSave ReadSave()
        {
            foreach (string key in new[] { SaveKey, SaveKey + ".backup" })
                try
                {
                    if (!PlayerPrefs.HasKey(key)) continue;
                    FarmSave save = JsonUtility.FromJson<FarmSave>(PlayerPrefs.GetString(key));
                    if (save != null && save.version == 1) { save.Sanitize();
                        if(save.runOpen)FarmCampaign.CompleteRun(save,save.lastRunKills,save.lastRunHits,save.lastRunCrits,save.lastRunMoney);
                        return save; }
                }
                catch (Exception e) { Debug.LogWarning("Sauvegarde FARM illisible : " + e.Message); }
            return new FarmSave();
        }
        public void Persist()
        {
            if (IsValidation) return;
            // Two copies of the current committed state; awarded coins never wait for the summary.
            if(Rules.Active){Rules.Save.lastRunKills=Rules.Kills;Rules.Save.lastRunHits=Rules.Hits;Rules.Save.lastRunCrits=Rules.Crits;Rules.Save.lastRunMoney=Rules.Money;}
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
            View.transform.localPosition = cameraHome; View.transform.LookAt(new Vector3(0, .12f, .20f));
            View.fieldOfView = 39; View.nearClipPlane = .05f; View.farClipPlane = 50;
            View.clearFlags = CameraClearFlags.SolidColor; View.backgroundColor = new Color(.018f, .012f, .008f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.125f, .095f, .073f); RenderSettings.fog = false;
            Light key = new GameObject("Lampe chaude", typeof(Light)).GetComponent<Light>(); key.transform.SetParent(transform, false);
            key.type = LightType.Directional; key.transform.rotation = Quaternion.Euler(52, -35, 0);
            key.intensity = .72f; key.color = new Color(1, .79f, .59f); key.shadows = LightShadows.Soft;
            key.shadowBias = .018f; key.shadowNormalBias = .08f;
            Light fill = new GameObject("Reflet atelier", typeof(Light)).GetComponent<Light>(); fill.transform.SetParent(transform, false);
            fill.type = LightType.Point; fill.transform.localPosition = new Vector3(2, 3, -1);
            fill.range = 8; fill.intensity = .55f; fill.color = new Color(.62f, .65f, .72f);
            Light lamp=new GameObject("Desk lamp pool",typeof(Light)).GetComponent<Light>();lamp.transform.SetParent(transform,false);
            lamp.type=LightType.Spot;lamp.transform.localPosition=new Vector3(-1.42f,.93f,1.97f);lamp.transform.LookAt(new Vector3(-.5f,0,.74f));
            lamp.spotAngle=102;lamp.innerSpotAngle=52;lamp.range=4.8f;lamp.intensity=5;lamp.color=new Color(1,.63f,.30f);lamp.shadows=LightShadows.Soft;lamp.shadowBias=.012f;lamp.shadowNormalBias=.04f;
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
            reticle=new GameObject("Point de frappe",typeof(FarmImpactReticle)).GetComponent<FarmImpactReticle>();
            marker=reticle.transform;marker.SetParent(transform,false);
            sound = gameObject.AddComponent<AudioSource>(); bonk = Tone(150, .15f, false); miss = Tone(70, .09f, false); crack = Tone(310, .25f, true);
        }
        void SpawnPig()
        {
            foreach(var old in herd)if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            herd.Clear();
            if(!Rules.Active) { AddPig(new FarmPigState{Number=1,Type=0,MaxHP=10,HP=10},new Vector3(0,0,.35f)); return; }
            Vector3[] positions={new Vector3(0,0,.35f),new Vector3(-.72f,0,1.08f),new Vector3(.85f,0,1.2f),new Vector3(-.78f,0,-.85f),new Vector3(.78f,0,-.85f)};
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
        public void SetAim(Vector3 point) { Aim=new Vector3(Mathf.Clamp(point.x,-1.65f,1.65f),0,Mathf.Clamp(point.z,-2.10f,2.18f)); }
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
            hammerYaw=FacingYaw(Aim,hammerYaw);yawVelocity=0;followedAim=Aim;surfaceHeight=0;
            Pose(followedAim+AimRotation*new Vector3(0,.68f,-.12f),AimRotation*Quaternion.Euler(-30,0,Rules.Save.equipped==1?0:90));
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
            hammerYaw=Mathf.SmoothDampAngle(hammerYaw,FacingYaw(followedAim,hammerYaw),ref yawVelocity,.14f,300,Time.deltaTime);
            marker.localPosition=followedAim+Vector3.up*.018f;
            if(Time.time>messageUntil)hint.text="Glisse pour viser · Frappe automatique";
        }
        public void StartRun()
        {
            if(!FarmCampaign.CanStart(Rules.Save)){ResumeCampaign();return;}
            if(!Rules.Start(Rules.InitialPopulation))return;
            FarmCampaign.BeginRun(Rules.Save);Destruction.ResetRun();arrivalTimer=0;reticle.SetRadius(ImpactRadius);reticle.SetProgress(0);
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
        public static float FacingYaw(Vector3 point,float fallback)
        {
            Vector2 fromCenter=new Vector2(point.x,point.z-.2f);
            if(fromCenter.sqrMagnitude<.055f)return fallback;
            return Mathf.Atan2(-fromCenter.x,-fromCenter.y)*Mathf.Rad2Deg;
        }
        static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*t*(t*(t*6-15)+10);}
        FarmRoamer ContactAtAim(out float surface)
        {
            Physics.SyncTransforms();FarmRoamer best=null;float distance=float.MaxValue;surface=0;
            foreach(var pig in herd)
            {
                if(pig==null||!pig.gameObject.activeSelf||pig.State.HP<=0)continue;
                var bounds=pig.Body.bounds;
                Vector3 at=new Vector3(followedAim.x,bounds.center.y,followedAim.z),nearest=pig.Body.ClosestPoint(at);
                if((nearest-at).sqrMagnitude>ImpactRadius*ImpactRadius)continue;
                float d=(new Vector2(bounds.center.x-followedAim.x,bounds.center.z-followedAim.z)).sqrMagnitude;
                if(d<distance){best=pig;distance=d;surface=Mathf.Max(0,bounds.max.y-.065f);}
            }
            return best;
        }
        void ArcPose(float pitch,float twist,float surface)
        {
            bool palm=Rules.Save.equipped==1;float depth=HeadDepth();
            Quaternion local=Quaternion.Euler(pitch,twist,palm?0:90);
            Vector3 grip=new Vector3(0,depth+surface,-socketOffset.z);
            // A rigid arc about the grip gives the head real travel, not a vertical teleport.
            Pose(followedAim+AimRotation*(grip+local*socketOffset),AimRotation*local);
        }
        IEnumerator Strike()
        {
            bool heavy=Rules.Hammer.Cost>=3;float cycle=1f/(float)Rules.AttackRate;
            Quaternion startRotation=Quaternion.Inverse(AimRotation)*hammer.localRotation;
            Vector3 startOffset=Quaternion.Inverse(AimRotation)*(socket.position-followedAim);
            HammerPhase="Lift";reticle.SetProgress(0);float wind=cycle*.34f;
            for(float e=0;e<wind;)
            {
                e=Mathf.Min(wind,e+Time.deltaTime);float t=Smooth(e/wind);
                ContactAtAim(out float top);surfaceHeight=Mathf.Lerp(surfaceHeight,top,1-Mathf.Exp(-18*Time.deltaTime));
                ArcPose(-72,0,surfaceHeight);Vector3 goal=Quaternion.Inverse(AimRotation)*(socket.position-followedAim);Quaternion rotation=Quaternion.Inverse(AimRotation)*hammer.localRotation;
                Pose(followedAim+AimRotation*Vector3.Lerp(startOffset,goal,t),AimRotation*Quaternion.Slerp(startRotation,rotation,t));
                reticle.SetProgress(e/cycle/.72f);yield return null;
            }
            HammerPhase="Windup";float anticipation=cycle*.16f;
            for(float e=0;e<anticipation;)
            {e=Mathf.Min(anticipation,e+Time.deltaTime);float t=Smooth(e/anticipation);ContactAtAim(out float top);surfaceHeight=Mathf.Lerp(surfaceHeight,top,1-Mathf.Exp(-20*Time.deltaTime));ArcPose(Mathf.Lerp(-72,-112,t),Mathf.Sin(t*Mathf.PI*.5f)*-7,surfaceHeight);reticle.SetProgress((.34f+e/cycle)/.72f);yield return null;}
            HammerPhase="Swing";LastContactNumber=0;LastImpact="";float fall=cycle*.22f;
            for(float e=0;e<fall;)
            {e=Mathf.Min(fall,e+Time.deltaTime);float t=e/fall;ContactAtAim(out float top);surfaceHeight=Mathf.Lerp(surfaceHeight,top,1-Mathf.Exp(-36*Time.deltaTime));ArcPose(Mathf.Lerp(-112,0,t*t),Mathf.Lerp(-7,0,t),surfaceHeight);reticle.SetProgress((.5f+e/cycle)/.72f);if(e<fall)yield return null;}
            var touched=ContactAtAim(out float contactHeight);surfaceHeight=contactHeight;ArcPose(0,0,contactHeight);reticle.SetProgress(1);
            var result=Rules.StrikeTarget(touched!=null?touched.State:null,UnityEngine.Random.value,UnityEngine.Random.value);Persist();
            LastContactNumber=touched!=null?touched.State.Number:0;LastImpact=touched!=null?"pig":"table";HammerPhase="Impact";
            sound.pitch=UnityEngine.Random.Range(.94f,1.06f);sound.PlayOneShot(touched!=null?(result.Killed?crack:bonk):miss);
            hint.text=touched!=null?(result.Critical?"CRITIQUE !":"BONK !"):"TOC !";messageUntil=Time.time+.36f;
            if(result.Killed&&Rules.LastUnlockedSpecies>=0){hint.text="NOUVEAU COCHON : "+FarmPigCollection.Species[Rules.LastUnlockedSpecies].Name.ToUpperInvariant();messageUntil=Time.time+1.4f;}
            if(touched!=null)
            {
                StartCoroutine(FloatDamage(result,touched.transform.position+Vector3.up*.4f));StartCoroutine(Shake(result.Critical));
                if(Application.isMobilePlatform&&!IsValidation)Handheld.Vibrate();
                Vector3 origin=touched.transform.localPosition+Vector3.up*.24f;
                if(result.Killed){Destruction.Break(touched,result);touched.gameObject.SetActive(false);}
                else{touched.Hit(heavy);Destruction.Chip(origin);Burst(false,origin);}
            }
            else StartCoroutine(TableImpact(followedAim));
            float hold=cycle*(touched!=null?.045f:.025f);yield return new WaitForSeconds(hold);
            HammerPhase="Rebound";reticle.SetProgress(0);float recovery=cycle*.28f-hold;
            float kick=touched!=null?-32:-45;
            for(float e=0;e<recovery;)
            {e=Mathf.Min(recovery,e+Time.deltaTime);float t=e/recovery;float pitch=t<.45f?Mathf.Lerp(0,kick,1-Mathf.Pow(1-t/.45f,3)):Mathf.Lerp(kick,-26,Smooth((t-.45f)/.55f));surfaceHeight=Mathf.Lerp(contactHeight,0,Smooth(t));ArcPose(pitch,0,surfaceHeight);yield return null;}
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
            Transform star = Model("FX_ImpactStar", origin + Vector3.up * .2f, 0, .4f); Destroy(star.gameObject, .13f);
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
            FarmCampaign.CompleteRun(Rules.Save,Rules.Kills,Rules.Hits,Rules.Crits,Rules.Money);
            foreach(var roamer in herd)if(roamer!=null)roamer.Moving=false;
            stick.Cancel(); stick.AcceptInput = false; marker.gameObject.SetActive(false); hud.gameObject.SetActive(false); Persist();
            ShowRunSummary();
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
            hud = Rect(safe, "Run HUD"); Stretch(hud);
            arcadeHUD=hud.gameObject.AddComponent<FarmArcadeHUD>();arcadeHUD.Initialize(this);hint=arcadeHUD.Hint;
            modal = Rect(safe, "Menus"); Stretch(modal);
        }
        void RefreshHUD() { arcadeHUD?.Refresh(); }
        void ClearModal() { foreach (Transform t in modal) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }
        public void ShowHub()
        {
            if(Rules.Active)return;
            if(Rules.Save.bankruptNotice||Rules.Save.billRewardPending||Rules.Save.awaitingBill){ResumeCampaign();return;}
            ClearModal(); hud.gameObject.SetActive(false); marker.gameObject.SetActive(false); stick.AcceptInput = false;
            RefreshDecor();SpawnPig();EquipVisual();
            FarmArcadeScreens.Hub(modal,this);
        }
        void ResumeCampaign()
        {
            if(Rules.Save.bankruptNotice){ClearModal();FarmCampaignScreens.Bankruptcy(modal,this);return;}
            if(Rules.Save.billRewardPending){ClearModal();FarmCampaignScreens.Rewards(modal,this);return;}
            if(Rules.Save.awaitingBill){ShowRunSummary();return;}
            if(!FarmCampaign.CanStart(Rules.Save)){ShowBills();return;}
            ShowHub();
        }
        void ShowRunSummary(){ClearModal();hud.gameObject.SetActive(false);FarmArcadeScreens.Summary(modal,this);}
        public void ContinueAfterRun()
        {
            int id=FarmCampaign.NextReveal(Rules.Save);ClearModal();
            if(id>=0)FarmCampaignScreens.Unlock(modal,this,id);else ShowBills();
        }
        public void AcknowledgePig(int id){FarmCampaign.AcknowledgeReveal(Rules.Save,id);Persist();ContinueAfterRun();}
        public void ShowBills()
        {
            if(Rules.Active)return;
            if(Rules.Save.billRewardPending||Rules.Save.bankruptNotice){ResumeCampaign();return;}
            ClearModal();hud.gameObject.SetActive(false);FarmCampaignScreens.Bill(modal,this);
        }
        public void PayBill(){if(!FarmCampaign.Pay(Rules.Save))return;Persist();ResumeCampaign();}
        public void ChooseBillBonus(int id){if(!FarmCampaign.Choose(Rules.Save,id))return;Persist();ShowHub();}
        public void DeferBill()
        {
            if(FarmCampaign.Defer(Rules.Save)){Persist();ShowHub();return;}
            var fresh=FarmCampaign.Bankruptcy(Rules.Save);if(fresh==null)return;
            Rules=new FarmRules(fresh);Destruction.ResetRun();RefreshDecor();SpawnPig();EquipVisual();Persist();ResumeCampaign();
        }
        public void AcceptBankruptcy(){Rules.Save.bankruptNotice=false;Persist();ShowHub();}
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
        { ClearModal(); FarmArcadeScreens.Records(modal,this); }
        IEnumerator FloatDamage(HitResult result,Vector3 world)
        {
            string value=(result.Critical?"CRIT !  ":"")+"−"+result.Damage;
            if(result.Killed)value+="\n+"+result.BaseReward+" pièces";
            if(result.GemBonus>0)value+="\n"+FarmRules.GemNames[result.GemKind]+" +"+result.GemBonus;
            Text text=Label(hud,value,0,20,result.Critical?54:44,840,result.Critical?Gold:Cream,height:250);text.font=FarmMenuUI.Font;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud,View.WorldToScreenPoint(world),View,out Vector2 at);at.x=Mathf.Clamp(at.x,-280,280);at.y=Mathf.Clamp(at.y,-650,580);
            for(float e=0;e<.95f;e+=Time.deltaTime){text.rectTransform.anchoredPosition=at+Vector2.up*e*135;Color c=text.color;c.a=Mathf.Clamp01((.95f-e)*3);text.color=c;yield return null;}
            Destroy(text.gameObject);
        }
        static RectTransform Rect(Transform parent,string name)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);return r;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        static void Place(RectTransform r,float x,float y,float w,float h,bool top=false,bool bottom=false)
        {r.anchorMin=r.anchorMax=new Vector2(.5f,top?1:bottom?0:.5f);r.pivot=Vector2.one*.5f;r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);}
        static Text Label(Transform p,string text,float x,float y,int size,float width,Color? color=null,bool top=false,bool bottom=false,float height=70)
        {
            var r=Rect(p,text);Place(r,x,y,width,height,top,bottom);Text t=r.gameObject.AddComponent<Text>();t.font=FarmMenuUI.Font;
            t.text=text;t.fontSize=size;t.verticalOverflow=VerticalWrapMode.Overflow;t.alignment=TextAnchor.MiddleCenter;t.color=color??Cream;t.raycastTarget=false;
            var shadow=r.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.7f);shadow.effectDistance=new Vector2(1,-2);return t;
        }
    }
}






