using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace PigBonk.Workshop
{
    // Dedicated scene component: never automatically attaches to unrelated scenes.
    public sealed class PigBonkWorkshopGame : MonoBehaviour
    {
        Camera view;
        Transform mallet, aimRing;
        CanvasScaler scaler;
        WorkshopJoystick stick;
        Image staminaFill;
        Text scoreLabel, status;
        AudioSource audioSource;
        AudioClip bonk, thud;
        readonly List<WorkshopPig> pigs = new List<WorkshopPig>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        Vector3 aim = new Vector3(.8f, 0, -1.6f);
        float stamina = 100, feedbackUntil;
        int score;
        bool striking;
        Vector3 cameraHome;
        const float Width = 5.1f, Depth = 7.6f;
        public int Score => score;
        public bool IsStriking => striking;

        void Awake()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            BuildWorld();
            BuildUI();
            FitPortrait();
        }

        Material Mat(string name)
        {
            if (materials.TryGetValue(name, out Material existing)) return existing;
            Color color;
            switch (name)
            {
                case "ceramic": color = new Color(.96f,.46f,.43f); break;
                case "snout": color = new Color(1,.59f,.53f); break;
                case "ear": color = new Color(.73f,.23f,.25f); break;
                case "ivory": color = new Color(.93f,.86f,.69f); break;
                case "orange": color = new Color(.95f,.19f,.065f); break;
                case "red": color = new Color(.62f,.035f,.023f); break;
                case "metal": color = new Color(.07f,.085f,.09f); break;
                case "paper": color = new Color(.54f,.48f,.34f); break;
                case "brass": color = new Color(.42f,.28f,.105f); break;
                case "wood": color = new Color(.39f,.24f,.13f); break;
                case "coffee": color = new Color(.035f,.012f,.006f); break;
                default: color = new Color(.024f,.017f,.012f); break;
            }
            Material authored = Resources.Load<Material>("PigBonkWorkshop/Materials/" + name);
            Material m = authored != null ? new Material(authored) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = name; m.color = color;
            m.SetFloat("_Smoothness", name == "ceramic" || name == "snout" ? .38f : .16f);
            if (name == "metal" || name == "brass") m.SetFloat("_Metallic", .5f);
            if (name == "wood")
            {
                m.color = new Color(.75f,.68f,.61f);
                m.mainTexture = Resources.Load<Texture2D>("PigBonkWorkshop/Textures/Walnut");
                m.mainTextureScale = new Vector2(1, 2);
            }
            owned.Add(m); materials.Add(name,m); return m;
        }

        Transform Model(string name, Vector3 position, Vector3 rotation, float scale = 1)
        {
            GameObject asset = Resources.Load<GameObject>("PigBonkWorkshop/Models/" + name);
            if (asset == null) throw new InvalidOperationException("Missing PigBonk model: " + name);
            Transform t = Instantiate(asset, transform).transform;
            t.name = name; t.localPosition = position; t.localRotation = Quaternion.Euler(rotation);
            t.localScale = Vector3.one * scale;
            foreach (Renderer renderer in t.GetComponentsInChildren<Renderer>())
            {
                Material[] set = renderer.sharedMaterials;
                for (int i=0;i<set.Length;i++)
                {
                    string key = set[i] == null ? "black" : set[i].name.Replace(" (Instance)", "");
                    set[i] = Mat(key);
                }
                renderer.sharedMaterials = set;
            }
            return t;
        }

        Transform Box(string name, Vector3 position, Vector3 scale, string material)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.SetParent(transform, false);
            g.transform.localPosition = position; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = Mat(material);
            return g.transform;
        }

        void BuildWorld()
        {
            view = new GameObject("Portrait POV", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            view.transform.SetParent(transform, false); view.tag = "MainCamera";
            cameraHome = new Vector3(0, 9.7f, -7.8f);
            view.transform.localPosition = cameraHome;
            view.transform.LookAt(transform.TransformPoint(new Vector3(0,0,.20f)));
            view.fieldOfView = 44; view.nearClipPlane = .08f;
            view.clearFlags = CameraClearFlags.SolidColor; view.backgroundColor = new Color(.018f,.012f,.010f);
            view.allowHDR = true;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.29f,.24f,.21f);
            RenderSettings.fog = false;
            Light key = new GameObject("Warm desk light", typeof(Light)).GetComponent<Light>();
            key.transform.SetParent(transform,false); key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(53,-32,0); key.color = new Color(1,.79f,.62f);
            key.intensity = 1.55f; key.shadows = LightShadows.Soft;
            key.shadowBias = .025f; key.shadowNormalBias = .12f;
            Light fill = new GameObject("Soft room bounce", typeof(Light)).GetComponent<Light>();
            fill.transform.SetParent(transform,false); fill.type = LightType.Point;
            fill.transform.localPosition = new Vector3(2,4,-1); fill.color = new Color(.49f,.57f,.7f);
            fill.intensity = 1.8f; fill.range = 9;

            Box("Table slab", new Vector3(0,-.17f,0), new Vector3(Width,.34f,Depth), "wood");
            for (int i=1;i<9;i++)
                Box("Plank seam",new Vector3(0,.002f,-Depth/2+i*Depth/9),new Vector3(Width,.004f,.008f),"black");
            Box("Front apron",new Vector3(0,-.36f,-3.69f),new Vector3(Width,.4f,.13f),"wood");
            Box("Room floor",new Vector3(0,-1.3f,0),new Vector3(16,.1f,18),"black");
            Box("Back wall",new Vector3(0,1,4.4f),new Vector3(9,4,.3f),"black");
            for(int row=0;row<7;row++) for(int col=0;col<9;col++)
                Box("Wall brick",new Vector3(-4.2f+col*1.03f+(row%2)*.5f,-.2f+row*.35f,4.22f),new Vector3(.98f,.30f,.08f),"metal");
            Model("DeskRadio",new Vector3(1.87f,0,3.07f),new Vector3(0,-18,0),.9f);
            Model("CoffeeMug",new Vector3(2.12f,0,-2.05f),new Vector3(0,-35,0),1.2f);
            Model("Ashtray",new Vector3(2.13f,0,-.9f),new Vector3(0,-30,0),.9f);
            Model("DeskPaper",new Vector3(-2.06f,0,-2.5f),new Vector3(0,-23,0),1.2f);
            Model("DeskPaper",new Vector3(-2.02f,.018f,-2.7f),new Vector3(0,8,0),1.1f);
            Model("DeskPaper",new Vector3(1.95f,0,-2.85f),new Vector3(0,20,0),.9f);
            Model("DeskPaper",new Vector3(-2.02f,0,1.8f),new Vector3(0,30,0),.9f);
            // Ten original piggy banks; deterministic layout for a repeatable composition.
            Vector3[] places = {new Vector3(-.45f,0,2.35f),new Vector3(.25f,0,2.14f),
                new Vector3(-.55f,0,1.65f),new Vector3(-1.3f,0,.7f),new Vector3(1.25f,0,1.05f),
                new Vector3(.69f,0,.2f),new Vector3(1.42f,0,-.3f),new Vector3(-.65f,0,-.95f),
                new Vector3(-1.25f,0,-2.15f),new Vector3(.4f,0,-1.7f)};
            for(int i=0;i<places.Length;i++)
            {
                Transform p = Model("PiggyBank",places[i],new Vector3(0,(i*71)%360,0),.78f);
                BoxCollider body = p.gameObject.AddComponent<BoxCollider>();
                body.center = new Vector3(0,.37f,0); body.size = new Vector3(.73f,.67f,.90f);
                WorkshopPig pig = p.gameObject.AddComponent<WorkshopPig>(); pigs.Add(pig);
            }
            mallet = Model("BonkMallet",RestPosition(),new Vector3(-42,0,-12),1.05f);
            // A discreet contact marker helps depth perception under the first-person tool.
            GameObject marker = new GameObject("Aim shadow", typeof(LineRenderer));
            marker.transform.SetParent(transform,false); aimRing = marker.transform;
            var line = marker.GetComponent<LineRenderer>(); line.useWorldSpace=false;
            line.loop=true; line.positionCount=48; line.widthMultiplier=.013f;
            line.sharedMaterial=Mat("brass");
            for(int i=0;i<48;i++) line.SetPosition(i,new Vector3(Mathf.Cos(i*Mathf.PI/24)*.18f,0,Mathf.Sin(i*Mathf.PI/24)*.18f));
            audioSource = gameObject.AddComponent<AudioSource>();
            bonk = Tone(155,.14f); thud = Tone(78,.1f);
        }

        AudioClip Tone(float frequency, float duration)
        {
            const int rate=22050; float[] samples=new float[(int)(rate*duration)];
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                samples[i]=Mathf.Sin(2*Mathf.PI*frequency*t)*Mathf.Exp(-t*35)*.3f;
            }
            AudioClip clip=AudioClip.Create("Generated bonk",samples.Length,1,rate,false);
            clip.SetData(samples,0); owned.Add(clip); return clip;
        }

        Vector3 RestPosition() => aim + new Vector3(.21f,1.35f,-.23f);
        void FitPortrait()
        {
            float actual=(float)Screen.width/Mathf.Max(1,Screen.height), target=9f/16;
            view.rect=actual>target ? new Rect((1-target/actual)*.5f,0,target/actual,1)
                : new Rect(0,(1-actual/target)*.5f,1,actual/target);
            scaler.scaleFactor=Mathf.Max(.01f,view.pixelHeight/1920f);
        }

        void Update()
        {
            FitPortrait();
            stamina=Mathf.Min(100,stamina+Time.deltaTime*19);
            staminaFill.fillAmount=stamina/100;
            if(Time.time>feedbackUntil) status.text="Glisse pour viser · Relâche pour frapper";
            if(striking) return;
            Vector2 input=stick.Value;
            if(Keyboard.current!=null)
            {
                input.x += (Keyboard.current.dKey.isPressed?1:0)-(Keyboard.current.aKey.isPressed?1:0);
                input.y += (Keyboard.current.wKey.isPressed?1:0)-(Keyboard.current.sKey.isPressed?1:0);
                if(Keyboard.current.spaceKey.wasPressedThisFrame) TryStrike();
            }
            if(striking) return;
            aim+=new Vector3(input.x,0,input.y)*3.2f*Time.deltaTime;
            aim.x=Mathf.Clamp(aim.x,-1.9f,1.9f); aim.z=Mathf.Clamp(aim.z,-2.85f,2.85f);
            mallet.localPosition=Vector3.Lerp(mallet.localPosition,RestPosition(),1-Mathf.Exp(-18*Time.deltaTime));
            mallet.localRotation=Quaternion.Euler(-42,0,-12);
            aimRing.localPosition=aim+Vector3.up*.018f;
        }

        public void TryStrike()
        {
            if(striking) return;
            if(stamina<18) { Feedback("Reprends ton souffle…"); return; }
            StartCoroutine(Strike());
        }

        IEnumerator Strike()
        {
            striking=true; stick.Cancel(); stick.AcceptInput=false; stamina-=18;
            Vector3 start=mallet.localPosition;
            Vector3 raised=start+new Vector3(.12f,.55f,-.2f);
            yield return MoveHammer(start,raised,Quaternion.Euler(-42,0,-12),Quaternion.Euler(-68,0,-20),.10f);
            Vector3 impact=new Vector3(aim.x,.16f,aim.z);
            var touched=new HashSet<WorkshopPig>();
            Vector3 previous=raised;
            for(float elapsed=0;elapsed<.13f;)
            {
                elapsed+=Time.deltaTime; float t=Mathf.Clamp01(elapsed/.13f);
                Vector3 next=Vector3.Lerp(raised,impact,t*t);
                Contact(previous,next,touched);
                mallet.localPosition=next;
                mallet.localRotation=Quaternion.Slerp(Quaternion.Euler(-68,0,-20),Quaternion.identity,t);
                previous=next; yield return null;
            }
            foreach(WorkshopPig pig in touched) { pig.Bonk(); score++; }
            scoreLabel.text="BONKS  "+score;
            Feedback(touched.Count>0 ? "BONK !" : "À côté !");
            audioSource.PlayOneShot(touched.Count>0?bonk:thud);
            if(touched.Count>0) StartCoroutine(Shake());
            yield return new WaitForSeconds(.06f);
            yield return MoveHammer(impact,RestPosition(),Quaternion.identity,Quaternion.Euler(-42,0,-12),.22f);
            stick.AcceptInput=true; striking=false;
        }

        // Sweep the striking head through its travel to avoid skipping targets at low FPS.
        void Contact(Vector3 from,Vector3 to,HashSet<WorkshopPig> touched)
        {
            Physics.SyncTransforms();
            Vector3 half=new Vector3(.31f,.15f,.45f), delta=to-from;
            Vector3 world=transform.TransformPoint(from);
            foreach(Collider c in Physics.OverlapBox(world,half,Quaternion.identity)) Add(c,touched);
            if(delta.sqrMagnitude>0.000001f)
                foreach(RaycastHit h in Physics.BoxCastAll(world,half,delta.normalized,Quaternion.identity,delta.magnitude)) Add(h.collider,touched);
            foreach(Collider c in Physics.OverlapBox(transform.TransformPoint(to),half,Quaternion.identity)) Add(c,touched);
        }
        static void Add(Collider c,HashSet<WorkshopPig> touched)
        { var pig=c.GetComponentInParent<WorkshopPig>(); if(pig!=null) touched.Add(pig); }

        IEnumerator MoveHammer(Vector3 a,Vector3 b,Quaternion ra,Quaternion rb,float duration)
        {
            for(float e=0;e<duration;)
            { e+=Time.deltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(e/duration));mallet.localPosition=Vector3.Lerp(a,b,t);mallet.localRotation=Quaternion.Slerp(ra,rb,t);yield return null; }
            mallet.localPosition=b;mallet.localRotation=rb;
        }
        IEnumerator Shake()
        {
            for(float t=0;t<.12f;t+=Time.deltaTime)
            {view.transform.localPosition=cameraHome+new Vector3(Mathf.Sin(t*170),Mathf.Cos(t*130),0)*.022f*(1-t/.12f);yield return null;}
            view.transform.localPosition=cameraHome;
        }
        void Feedback(string message) {status.text=message;feedbackUntil=Time.time+1;}
        void OnApplicationFocus(bool focus) {if(!focus&&stick!=null) stick.Cancel();}
        void OnApplicationPause(bool pause) {if(pause&&stick!=null) stick.Cancel();}
        void OnDestroy() {foreach(var item in owned) if(item!=null) Destroy(item);}

        void BuildUI()
        {
            GameObject events=new GameObject("Workshop input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform,false);
            Canvas canvas=new GameObject("Portrait HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform,false); canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=view; canvas.planeDistance=.4f;
            scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;
            // Vignette made from a generated transparent texture, leaving the scene visible.
            Texture2D tex=new Texture2D(128,128,TextureFormat.RGBA32,false);
            for(int y=0;y<128;y++) for(int x=0;x<128;x++)
            {float radius=new Vector2((x-63.5f)/63.5f,(y-63.5f)/63.5f).magnitude;tex.SetPixel(x,y,new Color(0,0,0,Mathf.Clamp01((radius-.58f)*.62f)));}
            tex.Apply(); owned.Add(tex);
            Sprite vignette=Sprite.Create(tex,new Rect(0,0,128,128),Vector2.one*.5f);owned.Add(vignette);
            Image shade=UIBox(canvas.transform,"Vignette",Color.white,Vector2.zero,Vector2.zero,Vector2.zero);
            shade.sprite=vignette;shade.rectTransform.anchorMax=Vector2.one;shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;
            var zone=new GameObject("Touch surface",typeof(RectTransform),typeof(Image));zone.transform.SetParent(canvas.transform,false);
            RectTransform rect=zone.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            zone.GetComponent<Image>().color=Color.clear;
            stick=zone.AddComponent<WorkshopJoystick>();stick.Released+=TryStrike;
            UIBox(canvas.transform,"Endurance track",new Color(.12f,.10f,.08f,.9f),new Vector2(0,1),new Vector2(54,-110),new Vector2(255,13));
            staminaFill=UIBox(canvas.transform,"Endurance",new Color(.96f,.65f,.17f),new Vector2(0,1),new Vector2(54,-110),new Vector2(255,13));
            // Filled Images require a sprite to honour fillAmount.
            Texture2D white=Texture2D.whiteTexture;
            Sprite bar=Sprite.Create(white,new Rect(0,0,white.width,white.height),Vector2.zero);owned.Add(bar);
            staminaFill.sprite=bar;staminaFill.type=Image.Type.Filled;staminaFill.fillMethod=Image.FillMethod.Horizontal;
            Label(canvas.transform,"ENDURANCE",new Vector2(0,1),new Vector2(54,-135),new Vector2(300,40),24,TextAnchor.UpperLeft);
            scoreLabel=Label(canvas.transform,"BONKS  0",new Vector2(1,1),new Vector2(-300,-104),new Vector2(246,50),30,TextAnchor.UpperRight);
            status=Label(canvas.transform,"Glisse pour viser · Relâche pour frapper",new Vector2(.5f,0),new Vector2(-475,92),new Vector2(950,55),29,TextAnchor.MiddleCenter);
        }
        static Image UIBox(Transform parent,string name,Color color,Vector2 anchor,Vector2 pos,Vector2 size)
        {
            Image img=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();img.transform.SetParent(parent,false);
            RectTransform r=img.rectTransform;r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;
            img.color=color;img.raycastTarget=false;return img;
        }
        static Text Label(Transform parent,string value,Vector2 anchor,Vector2 pos,Vector2 size,int font,TextAnchor alignment)
        {
            Text text=new GameObject(value,typeof(RectTransform),typeof(Text)).GetComponent<Text>();text.transform.SetParent(parent,false);
            RectTransform r=text.rectTransform;r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;
            text.text=value;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=font;text.color=new Color(.92f,.87f,.76f);
            text.alignment=alignment;text.raycastTarget=false;return text;
        }
    }

    public sealed class WorkshopPig : MonoBehaviour
    {
        Vector3 normal;
        Coroutine reaction;
        void Awake() {normal=transform.localScale;}
        public void Bonk() {if(reaction!=null) StopCoroutine(reaction);reaction=StartCoroutine(React());}
        IEnumerator React()
        {
            for(float t=0;t<.32f;t+=Time.deltaTime)
            {float squash=Mathf.Sin(Mathf.PI*t/.32f)*.35f;transform.localScale=Vector3.Scale(normal,new Vector3(1+squash*.5f,1-squash,1+squash*.5f));yield return null;}
            transform.localScale=normal;reaction=null;
        }
    }

    public sealed class WorkshopJoystick : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
    {
        public Vector2 Value {get;private set;}
        public bool AcceptInput=true;
        public event Action Released;
        int? pointer;
        RectTransform pad,knob;
        const float Radius=100;
        void Awake()
        {
            Texture2D tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-d)));}
            tex.Apply();sprite=Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f);texture=tex;
            pad=Circle(transform,"Joystick",260,new Color(.12f,.09f,.07f,.32f));
            knob=Circle(pad,"Thumb",86,new Color(.96f,.69f,.32f,.65f));pad.gameObject.SetActive(false);
        }
        Texture2D texture;Sprite sprite;
        RectTransform Circle(Transform parent,string name,float size,Color color)
        {
            Image img=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();img.transform.SetParent(parent,false);
            img.sprite=sprite;img.color=color;img.raycastTarget=false;img.rectTransform.sizeDelta=Vector2.one*size;return img.rectTransform;
        }
        public void OnPointerDown(PointerEventData e)
        {
            if(!AcceptInput||pointer.HasValue||e.button!=PointerEventData.InputButton.Left) return;
            pointer=e.pointerId;RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out Vector2 p);
            pad.anchoredPosition=p;knob.anchoredPosition=Vector2.zero;Value=Vector2.zero;pad.gameObject.SetActive(true);
        }
        public void OnDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pad,e.position,e.pressEventCamera,out Vector2 p);
            Value=Vector2.ClampMagnitude(p/Radius,1);knob.anchoredPosition=Value*Radius;
        }
        public void OnPointerUp(PointerEventData e) {if(pointer!=e.pointerId) return;Cancel();Released?.Invoke();}
        public void Cancel() {pointer=null;Value=Vector2.zero;if(pad!=null)pad.gameObject.SetActive(false);}
        void OnDisable()=>Cancel();
        void OnDestroy() {if(sprite!=null)Destroy(sprite);if(texture!=null)Destroy(texture);}
    }
}
