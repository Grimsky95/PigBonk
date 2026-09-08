using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace PigBonk.Farm
{
    // Layout and interaction only. Every visible surface is an imported artist asset.
    public static class FarmMenuUI
    {
        public static readonly Color Ink=new Color(.06f,.12f,.20f), Navy=new Color(.12f,.22f,.32f),
            Mint=new Color(.33f,.88f,.75f), Coral=new Color(1,.51f,.42f), Cream=new Color(1,.95f,.84f),
            Muted=new Color(.68f,.77f,.83f), Gold=new Color(1,.79f,.34f);
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static Font font,bodyFont;
        public static Font Font=>font!=null?font:(font=Resources.Load<Font>("PigBonkGame/Fonts/LilitaOne-Regular"));
        public static Font BodyFont=>bodyFont!=null?bodyFont:(bodyFont=Resources.Load<Font>("PigBonkGame/Fonts/NunitoSans-ExtraBold"));
        public static Sprite Sprite(string name)
        {
            if(sprites.TryGetValue(name,out var found))return found;
            if(name.Contains("_"))foreach(var s in Resources.LoadAll<Sprite>("PigBonkGame/ArcadeUI/Buttons"))sprites[s.name]=s;
            if(sprites.TryGetValue(name,out found))return found;
            found=Resources.Load<Sprite>("PigBonkGame/ArcadeUI/"+name);sprites[name]=found;return found;
        }
        public static RectTransform Rect(Transform p,string name,Vector2 at,Vector2 size,int anchor=0)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(.5f,anchor==1?1:anchor==-1?0:.5f);r.anchoredPosition=at;r.sizeDelta=size;return r;}
        public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        public static Text Text(Transform p,string value,Vector2 at,Vector2 size,int fontSize,Color color,int anchor=0,TextAnchor alignment=TextAnchor.MiddleCenter,bool body=false)
        {
            var t=Rect(p,value,at,size,anchor).gameObject.AddComponent<Text>();t.text=value;t.font=body?BodyFont:Font;t.fontSize=fontSize;t.color=color;t.alignment=alignment;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            if(!body){var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(.025f,.055f,.10f,.65f);shadow.effectDistance=new Vector2(0,-2.5f);}
            return t;
        }
        public static Image Art(Transform p,string asset,Vector2 at,Vector2 size,int anchor=0,bool sliced=false)
        {
            var image=Rect(p,asset,at,size,anchor).gameObject.AddComponent<Image>();image.sprite=Sprite(asset);image.raycastTarget=false;
            image.type=sliced?Image.Type.Sliced:Image.Type.Simple;image.preserveAspect=!sliced;image.pixelsPerUnitMultiplier=1.25f;return image;
        }
        public static Image Icon(Transform p,string asset,Vector2 at,float size)=>Art(p,asset,at,Vector2.one*size);
        public static Image Frame(Transform p,string name,Vector2 at,Vector2 size,string style="Blue",int anchor=0)
        {var f=Art(p,"Frame"+style,at,size,anchor,true);f.name=name;f.pixelsPerUnitMultiplier=2.2f;return f;}
        public static Button Button(Transform p,string label,Vector2 at,Vector2 size,UnityAction action,bool enabled=true,int anchor=0,string style="Mint",string icon=null,int fontSize=36)
        {
            var image=Art(p,style+"_Normal",at,size,anchor,true);image.name=label;image.raycastTarget=true;image.pixelsPerUnitMultiplier=2;
            var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.interactable=enabled;b.transition=Selectable.Transition.SpriteSwap;
            b.spriteState=new SpriteState{highlightedSprite=Sprite(style+"_Normal"),pressedSprite=Sprite(style+"_Pressed"),selectedSprite=Sprite(style+"_Normal"),disabledSprite=Sprite(style+"_Disabled")};
            b.onClick.AddListener(action);b.gameObject.AddComponent<FarmButtonFeel>();
            var copy=Text(b.transform,label,new Vector2(icon==null?0:20,6),size-new Vector2(icon==null?52:104,14),fontSize,Cream);copy.name="Button label";
            if(icon!=null)Icon(b.transform,icon,new Vector2(-size.x*.5f+size.y*.50f,6),size.y*.60f);
            return b;
        }
        public static void Close(Transform p,Vector2 at,UnityAction action)=>Button(p,"",at,new Vector2(76,76),action,true,0,"Blue","close");
        public static RectTransform Background(Transform owner,string name="Atelier menu")
        {
            var body=Rect(owner,name,Vector2.zero,Vector2.zero);Stretch(body);
            var bg=body.gameObject.AddComponent<Image>();bg.sprite=Sprite("Backdrop");bg.raycastTarget=true;
            body.gameObject.AddComponent<FarmMenuReveal>();return body;
        }
        public static void Brand(Transform body,int coins)
        {
            Art(body,"Wordmark",new Vector2(-286,-77),new Vector2(470,133),1);
            var wallet=Frame(body,"Coin purse",new Vector2(323,-75),new Vector2(360,100),"Blue",1);
            Icon(wallet.transform,"coin",new Vector2(-120,4),78);
            Text(wallet.transform,coins.ToString("N0"),new Vector2(28,4),new Vector2(235,67),43,Cream);
        }
        public static RectTransform Shell(Transform owner,FarmGame game,int page,string subtitle)
        {
            var body=Background(owner);Brand(body,game.Rules.Save.coins);
            string[] names={"Améliorations","Cochons","Boutique"},icons={"hammer","pigs","shop"};UnityAction[] actions={game.ShowSkills,game.ShowPigs,game.ShowHammers};
            for(int i=0;i<3;i++)
            {
                var b=Button(body,names[i],new Vector2((i-1)*326,-202),new Vector2(316,104),actions[i],true,1,i==page?"Mint":"Blue",null,36);b.name="Menu tab "+i;
                if(i==page)Icon(b.transform,"spark",new Vector2(127,33),24);
            }
            string[] headings={"LE BONK PARFAIT","LA BANDE À BONK","LE COMPTOIR"};
            Art(body,"Ribbon",new Vector2(0,-320),new Vector2(932,142),1);
            Text(body,headings[page],new Vector2(0,-313),new Vector2(800,80),49,Cream,1);
            Text(body,subtitle,new Vector2(0,-407),new Vector2(970,46),26,Cream,1,body:true);
            return body;
        }
        public static void Footer(Transform body,FarmGame game)
        {
            Frame(body,"Footer timber",new Vector2(0,78),new Vector2(1100,184),"Wood",-1);
            Button(body,"Atelier",new Vector2(-297,80),new Vector2(390,108),game.ShowHub,true,-1,"Blue","home",36);
            Button(body,"JOUER",new Vector2(214,83),new Vector2(570,120),game.StartRun,true,-1,"Mint","play",46);
        }
        public static RectTransform Details(Transform body,string name,float height=464)
        {return Frame(body,name,new Vector2(0,168+height*.5f),new Vector2(1016,height),"Wood",-1).rectTransform;}
        public static void Description(Transform detail,string value,Vector2 at,Vector2 size,int fontSize=29)
        {Text(detail,value,at,size,fontSize,Cream,body:true);}
        public static ScrollRect Cabinet(Transform body,int rows,float rowHeight,float bottom,bool divided=false)
        {
            var viewport=Rect(body,"Cabinet viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(34,bottom);viewport.offsetMax=new Vector2(-34,-447);
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect(viewport,"Cabinet shelves",Vector2.zero,new Vector2(0,rows*rowHeight+24),1);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);
            var furniture=content.gameObject.AddComponent<FarmCabinetGraphic>();furniture.Divided=divided;
            for(int row=0;row<rows;row++)Art(content,"Shelf",new Vector2(0,-(row+1)*rowHeight+12),new Vector2(1012,68),1).preserveAspect=false;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;scroll.decelerationRate=.12f;
            return scroll;
        }
        public static Image Progress(Transform parent,float value,Vector2 at,float width,float height=20)
        {
            Art(parent,"EnergyRail",at,new Vector2(width+8,height+8),0,true);
            var fill=Art(parent,"EnergyFill",at,new Vector2(width,height));fill.preserveAspect=false;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillAmount=Mathf.Clamp01(value);return fill;
        }
        public static void Stat(Transform p,string icon,string value,string label,Vector2 at,Vector2 size)
        {
            var box=Frame(p,label,at,size,"Blue");Icon(box.transform,icon,new Vector2(-size.x*.5f+57,3),77);
            Text(box.transform,value,new Vector2(36,17),new Vector2(size.x-115,52),38,Cream);
            Text(box.transform,label,new Vector2(36,-28),new Vector2(size.x-114,35),23,Muted,body:true);
        }
        public static void Celebrate(Transform parent,Vector2 at)
        {for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var art=Icon(parent,"spark",at,34+i%2*13);art.gameObject.AddComponent<FarmPurchaseSpark>().Initialize(new Vector2(Mathf.Cos(a),Mathf.Sin(a)),i);}}
    }
    public sealed class FarmCabinetGraphic:MonoBehaviour {public bool Divided;}
    public sealed class FarmButtonFeel:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        float target=1;Button button;Vector3 original;bool initialized;
        void Awake(){button=GetComponent<Button>();original=transform.localScale;initialized=true;}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&button.IsInteractable())target=.965f;}
        public void OnPointerUp(PointerEventData e){target=1;}
        public void OnPointerExit(PointerEventData e){target=1;}
        void Update(){transform.localScale=Vector3.Lerp(transform.localScale,original*target,1-Mathf.Exp(-26*Time.unscaledDeltaTime));}
        void OnDisable(){target=1;if(initialized)transform.localScale=original;}
    }
    public sealed class FarmMenuReveal:MonoBehaviour
    {
        CanvasGroup group;float age;
        void Awake(){group=gameObject.AddComponent<CanvasGroup>();group.alpha=0;}
        void Update(){age+=Time.unscaledDeltaTime;group.alpha=Mathf.SmoothStep(0,1,age/.16f);if(age>=.16f)enabled=false;}
    }
    public sealed class FarmPurchaseSpark:MonoBehaviour
    {
        Vector2 start,direction;RectTransform rect;Image image;float age;int index;
        public void Initialize(Vector2 dir,int id){rect=(RectTransform)transform;image=GetComponent<Image>();start=rect.anchoredPosition;direction=dir;index=id;rect.localScale=Vector3.zero;}
        void Update()
        {
            age+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(age/.48f);rect.anchoredPosition=start+new Vector2(direction.x*225,direction.y*90)*(1-Mathf.Pow(1-t,3));rect.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI);rect.localRotation=Quaternion.Euler(0,0,(index%2==0?1:-1)*t*80);image.color=new Color(1,1,1,1-t*t);if(t>=1)Destroy(gameObject);
        }
    }
}
