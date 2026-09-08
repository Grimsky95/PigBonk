using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace PigBonk.Farm
{
    public static class FarmMenuUI
    {
        public static readonly Color Ink=new Color(.045f,.035f,.029f),Navy=new Color(.105f,.083f,.067f),
            Mint=new Color(.73f,.53f,.28f),Coral=new Color(.47f,.23f,.16f),Cream=new Color(.95f,.90f,.79f),
            Muted=new Color(.60f,.54f,.45f),Gold=new Color(.89f,.63f,.25f),Green=new Color(.41f,.57f,.32f);
        static readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        static readonly Dictionary<string,string> art=new Dictionary<string,string>{
            {"FrameBlue","Popoup01~03_White_Bg"},{"FrameMint","Popoup01~03_White_Bg"},{"FrameCoral","Popoup01~03_White_Bg"},{"FrameLocked","Popoup01~03_White_Bg"},{"FrameWood","Popoup01~03_White_Bg"},{"FrameCream","Popoup01~03_White_Bg"},
            {"button","Button03_White_Bg"},{"surface","PanelFrame02_Round_White_bg"},{"square","BasicFrame_Square"},{"card","CardFrame08_White"},
            {"Ribbon","Label_Ribbon_White_Bg"},{"Shelf","Label_Round02_White"},{"EnergyRail","Slider_Basic01_Bg"},{"EnergyFill","Slider_Basic01_Fill_White"},
            {"vignette","Background_ScreenDimed_Black"},{"glow","fx_glow"},{"spark","fx_star_white"},{"arrow","BubbleFrame01_White_Arrow"},
            {"hammer","Pictoicon_Hammer"},{"power","Pictoicon_Fix"},{"impact","Pictoicon_Target"},{"battery","Pictoicon_Battery_3"},
            {"critical","Pictoicon_Boom"},{"critical2","Pictoicon_Boom"},{"pigs","Pictoicon_Piggy"},{"efficiency","Pictoicon_Battery_1"},
            {"coins","Pictoicon_Moneybag"},{"coin","Pictoicon_Coin_Star"},{"table","Pictoicon_Stack"},{"check","Pictoicon_Check"},
            {"lock","Pictoicon_Lock"},{"shop","Pictoicon_Shop_1"},{"home","Pictoicon_Home_0"},{"trophy","Pictoicon_Trophy_0"},
            {"play","Pictoicon_Arrow_Forward"},{"back","Pictoicon_Arrow_Backward"},{"close","PictoIcon_Close"},{"gem","Pictoicon_Gem_Diamond"},
            {"bank","Pictoicon_Bank"},{"speed","Pictoicon_Timer"},{"bill","Pictoicon_Paper_1"},{"water","Pictoicon_Water"},{"bolt","Icon_Bolt"},
            {"joystick","Play_Joystick_bg"},{"thumb","Play_Joystick_handle"}
        };
        static Font font,bodyFont;
        public static Font Font=>font!=null?font:(font=Resources.Load<Font>("PigBonkGame/Fonts/LilitaOne-Regular"));
        public static Font BodyFont=>bodyFont!=null?bodyFont:(bodyFont=Resources.Load<Font>("PigBonkGame/Fonts/NunitoSans-ExtraBold"));
        public static Sprite Sprite(string name)
        {
            if(sprites.TryGetValue(name,out var result))return result;
            string resource=art.TryGetValue(name,out var mapped)?mapped:name;
            if(name.EndsWith("_Normal")||name.EndsWith("_Pressed")||name.EndsWith("_Disabled"))resource=art["button"];
            result=Resources.Load<Sprite>("PigBonkGame/GUIPro/"+resource);
            if(result==null)Debug.LogError("GUI Pro sprite missing: "+resource);
            sprites[name]=result;return result;
        }
        public static RectTransform Rect(Transform p,string name,Vector2 at,Vector2 size,int anchor=0)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(.5f,anchor==1?1:anchor==-1?0:.5f);r.anchoredPosition=at;r.sizeDelta=size;return r;}
        public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        public static Text Text(Transform p,string value,Vector2 at,Vector2 size,int fontSize,Color color,int anchor=0,TextAnchor alignment=TextAnchor.MiddleCenter,bool body=false)
        {
            var t=Rect(p,value,at,size,anchor).gameObject.AddComponent<Text>();t.text=value;t.font=body?BodyFont:Font;t.fontSize=fontSize;t.color=color;t.alignment=alignment;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            return t;
        }
        public static Image Art(Transform p,string asset,Vector2 at,Vector2 size,int anchor=0,bool sliced=false)
        {
            var image=Rect(p,asset,at,size,anchor).gameObject.AddComponent<Image>();image.sprite=Sprite(asset);image.raycastTarget=false;
            image.type=sliced?Image.Type.Sliced:Image.Type.Simple;image.preserveAspect=!sliced;image.pixelsPerUnitMultiplier=1.6f;return image;
        }
        public static Image Icon(Transform p,string asset,Vector2 at,float size)
        {var icon=Art(p,asset,at,Vector2.one*size);icon.color=Gold;return icon;}
        public static Image Surface(Transform p,string name,Vector2 at,Vector2 size,Color color,int anchor=0)
        {var f=Art(p,"surface",at,size,anchor,true);f.name=name;f.color=color;return f;}
        public static Image Frame(Transform p,string name,Vector2 at,Vector2 size,string style="Blue",int anchor=0)
        {
            Color edge=style=="Mint"?Mint:style=="Coral"?Gold:style=="Cream"?new Color(.39f,.26f,.13f):new Color(.25f,.19f,.125f);
            Color fill=style=="Wood"?new Color(.16f,.105f,.07f):style=="Cream"?new Color(.80f,.64f,.44f):style=="Locked"?new Color(.075f,.065f,.055f):Navy;
            var f=Art(p,"Frame"+style,at,size,anchor,true);f.name=name;f.color=edge;f.pixelsPerUnitMultiplier=2.5f;
            var inner=Surface(f.transform,"Panel surface",new Vector2(0,3),size-new Vector2(5,10),fill);inner.pixelsPerUnitMultiplier=2.5f;
            return f;
        }
        public static Button Button(Transform p,string label,Vector2 at,Vector2 size,UnityAction action,bool enabled=true,int anchor=0,string style="Mint",string icon=null,int fontSize=34)
        {
            var image=Art(p,"button",at,size,anchor,true);image.name=label;image.raycastTarget=true;image.pixelsPerUnitMultiplier=1.8f;
            Color baseColor=style=="Mint"?new Color(.64f,.43f,.20f):style=="Coral"?new Color(.39f,.17f,.105f):new Color(.22f,.18f,.14f);
            var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.interactable=enabled;b.transition=Selectable.Transition.ColorTint;
            b.colors=new ColorBlock{normalColor=baseColor,highlightedColor=baseColor*1.22f,selectedColor=baseColor,pressedColor=baseColor*.73f,disabledColor=new Color(.15f,.14f,.12f),colorMultiplier=1,fadeDuration=.09f};
            b.onClick.AddListener(action);b.gameObject.AddComponent<FarmButtonFeel>();
            Text(b.transform,label,new Vector2(icon==null?0:22,5),size-new Vector2(icon==null?40:104,20),fontSize,enabled?Cream:Muted).name="Button label";
            if(icon!=null)Icon(b.transform,icon,new Vector2(-size.x*.5f+size.y*.48f,6),size.y*.47f);
            return b;
        }
        public static void Close(Transform p,Vector2 at,UnityAction action)=>Button(p,"",at,new Vector2(64,64),action,true,0,"Blue","close");
        public static RectTransform Background(Transform owner,string name="Atelier menu",float dim=.95f)
        {
            var body=Rect(owner,name,Vector2.zero,Vector2.zero);Stretch(body);
            var bg=body.gameObject.AddComponent<Image>();bg.sprite=Sprite("square");bg.color=new Color(.060f,.037f,.022f,dim);bg.raycastTarget=true;
            var vignette=Art(body,"vignette",Vector2.zero,Vector2.zero);Stretch(vignette.rectTransform);vignette.preserveAspect=false;vignette.color=new Color(1,1,1,.4f);
            body.gameObject.AddComponent<FarmMenuReveal>();return body;
        }
        public static void Brand(Transform body,int coins)
        {
            Text(body,"PIG BONK",new Vector2(-312,-62),new Vector2(364,66),42,Cream,1,TextAnchor.MiddleLeft);
            var wallet=Surface(body,"Coin purse",new Vector2(318,-61),new Vector2(354,81),new Color(.24f,.195f,.16f),1);
            Text(wallet.transform,"$"+coins.ToString("N0"),new Vector2(0,2),new Vector2(308,59),39,Cream);
        }
        public static RectTransform Shell(Transform owner,FarmGame game,int page,string subtitle)
        {
            var body=Background(owner);Brand(body,game.Rules.Save.coins);
            string[] names={"Factures","Talents","Cochons","Boutique"};UnityAction[] actions={game.ShowBills,game.ShowSkills,game.ShowPigs,game.ShowHammers};
            for(int i=0;i<4;i++)
            {
                int active=page+1;float x=(i-1.5f)*248;
                var r=Rect(body,"Menu tab "+i,new Vector2(x,-160),new Vector2(238,88),1);
                var hit=r.gameObject.AddComponent<Image>();hit.sprite=Sprite("surface");hit.color=Color.clear;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.onClick.AddListener(actions[i]);
                Text(r,names[i],Vector2.zero,new Vector2(232,60),34,i==active?Cream:Muted);
                if(i==active)Divider(r,new Vector2(0,-37),198,Gold,5);
            }
            Divider(body,new Vector2(0,-216),980,new Color(.27f,.19f,.115f),2,1);
            string[] heads={"L’ART DU BONK","LES COCHONS","LE COMPTOIR"};
            Text(body,heads[page],new Vector2(0,-267),new Vector2(960,65),41,Mint,1);
            Text(body,subtitle,new Vector2(0,-325),new Vector2(970,52),25,Muted,1,body:true);
            return body;
        }
        public static void Divider(Transform p,Vector2 at,float width,Color color,float height=2,int anchor=0)
        {var line=Art(p,"square",at,new Vector2(width,height),anchor);line.preserveAspect=false;line.color=color;}
        public static void Footer(Transform body,FarmGame game)
        {
            var bar=Surface(body,"Footer",new Vector2(0,66),new Vector2(1120,148),Ink,-1);
            Button(bar.transform,"Atelier",new Vector2(-306,0),new Vector2(378,93),game.ShowHub,true,0,"Blue","home",33);
            Button(bar.transform,"Continuer",new Vector2(214,0),new Vector2(566,93),game.StartRun,true,0,"Mint","play",36);
        }
        public static RectTransform Details(Transform body,string name,float height=464)
        {return Frame(body,name,new Vector2(0,168+height*.5f),new Vector2(760,height),"Blue",-1).rectTransform;}
        public static RectTransform Popup(RectTransform body,RectTransform target,string name,float height=476,float width=740)
        {
            var panel=Frame(body,name,Vector2.zero,new Vector2(width,height),"Mint");panel.raycastTarget=true;
            panel.gameObject.AddComponent<FarmPopupAnchor>().Initialize(body,target);
            return panel.rectTransform;
        }
        public static void Description(Transform d,string value,Vector2 at,Vector2 size,int fontSize=28)=>Text(d,value,at,size,fontSize,Cream,body:true);
        public static ScrollRect Cabinet(Transform body,int rows,float rowHeight,float bottom,bool divided=false)
        {
            var viewport=Rect(body,"Cabinet viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(32,bottom);viewport.offsetMax=new Vector2(-32,-362);
            var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect(viewport,"Cabinet shelves",Vector2.zero,new Vector2(0,rows*rowHeight+24),1);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);
            content.gameObject.AddComponent<FarmCabinetGraphic>().Divided=divided;
            for(int row=0;row<rows;row++)
            {
                Surface(content,"Timber backing",new Vector2(0,-row*rowHeight-rowHeight*.5f),new Vector2(1006,rowHeight-16),new Color(.17f,.10f,.055f),1);
                var shelf=Art(content,"Shelf",new Vector2(0,-(row+1)*rowHeight+5),new Vector2(1020,29),1,true);shelf.color=new Color(.31f,.20f,.105f);
            }
            if(divided){var beam=Surface(content,"Cabinet divider",new Vector2(0,-rows*rowHeight*.5f),new Vector2(18,rows*rowHeight),new Color(.25f,.16f,.085f),1);}
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;scroll.decelerationRate=.12f;return scroll;
        }
        public static Image Progress(Transform p,float value,Vector2 at,float width,float height=20)
        {
            var rail=Art(p,"EnergyRail",at,new Vector2(width+5,height+5),0,true);rail.color=new Color(.29f,.24f,.20f);
            var fill=Art(p,"EnergyFill",at,new Vector2(width,height));fill.color=Gold;fill.preserveAspect=false;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillAmount=Mathf.Clamp01(value);return fill;
        }
        public static void Stat(Transform p,string icon,string value,string label,Vector2 at,Vector2 size)
        {
            var box=Surface(p,label,at,size,new Color(.10f,.075f,.05f));Icon(box.transform,icon,new Vector2(-size.x*.5f+52,4),58);
            Text(box.transform,value,new Vector2(30,16),new Vector2(size.x-106,49),36,Cream);
            Text(box.transform,label,new Vector2(30,-26),new Vector2(size.x-106,34),22,Muted,body:true);
        }
        public static void Celebrate(Transform p,Vector2 at)
        {for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var item=Icon(p,"spark",at,30+i%2*11);item.gameObject.AddComponent<FarmPurchaseSpark>().Initialize(new Vector2(Mathf.Cos(a),Mathf.Sin(a)),i);}}
    }
    public sealed class FarmCabinetGraphic:MonoBehaviour {public bool Divided;}
    public sealed class FarmPopupAnchor:MonoBehaviour
    {
        RectTransform body,target,rect;
        public void Initialize(RectTransform owner,RectTransform item){body=owner;target=item;rect=(RectTransform)transform;Place();}
        public void Place()
        {
            if(body==null||target==null)return;
            Vector2 p=body.InverseTransformPoint(target.position);float h=rect.sizeDelta.y,w=rect.sizeDelta.x;
            float top=body.rect.yMax-235,bottom=body.rect.yMin+156;
            float below=p.y-target.rect.height*.5f-h*.5f-20;
            float y=below-h*.5f>=bottom?below:p.y+target.rect.height*.5f+h*.5f+20;
            rect.anchoredPosition=new Vector2(Mathf.Clamp(p.x,body.rect.xMin+w*.5f+22,body.rect.xMax-w*.5f-22),Mathf.Clamp(y,bottom+h*.5f,top-h*.5f));
        }
        void LateUpdate()=>Place();
    }
    public sealed class FarmButtonFeel:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        float target=1;Button button;Vector3 original;
        void Awake(){button=GetComponent<Button>();original=transform.localScale;}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left&&button.IsInteractable())target=.965f;}
        public void OnPointerUp(PointerEventData e){target=1;}public void OnPointerExit(PointerEventData e){target=1;}
        void Update(){transform.localScale=Vector3.Lerp(transform.localScale,original*target,1-Mathf.Exp(-28*Time.unscaledDeltaTime));}
        void OnDisable(){target=1;transform.localScale=original;}
    }
    public sealed class FarmMenuReveal:MonoBehaviour
    {
        CanvasGroup group;float age;
        void Awake(){group=gameObject.AddComponent<CanvasGroup>();group.alpha=0;}
        void Update(){age+=Time.unscaledDeltaTime;group.alpha=Mathf.SmoothStep(0,1,age/.18f);if(age>=.18f)enabled=false;}
    }
    public sealed class FarmPurchaseSpark:MonoBehaviour
    {
        Vector2 start,direction;RectTransform rect;Image image;float age;int index;
        public void Initialize(Vector2 dir,int id){rect=(RectTransform)transform;image=GetComponent<Image>();start=rect.anchoredPosition;direction=dir;index=id;}
        void Update(){age+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(age/.48f);rect.anchoredPosition=start+new Vector2(direction.x*180,direction.y*70)*(1-Mathf.Pow(1-t,3));rect.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI);image.color=new Color(.96f,.73f,.34f,1-t*t);if(t>=1)Destroy(gameObject);}
    }
}

