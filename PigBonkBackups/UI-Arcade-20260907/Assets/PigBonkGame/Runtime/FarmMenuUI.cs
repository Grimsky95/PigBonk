using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace PigBonk.Farm
{
    // Shared portrait menu furniture. All geometry stays sharp at the Canvas resolution.
    public static class FarmMenuUI
    {
        public static readonly Color Ink=new Color(.035f,.047f,.064f), Navy=new Color(.065f,.105f,.16f),
            Mint=new Color(.37f,.87f,.74f), Coral=new Color(1,.49f,.39f), Cream=new Color(.96f,.91f,.80f),
            Muted=new Color(.56f,.60f,.61f), Edge=new Color(.30f,.37f,.38f);
        [System.Serializable] sealed class ArtEntry { public string asset; public float floor; }
        [System.Serializable] sealed class ArtCatalog { public ArtEntry[] items; }
        static ArtCatalog artCatalog;
        public static float ShelfArtY(string asset,float height,float baseline)
        {
            if(artCatalog==null){var data=Resources.Load<TextAsset>("PigBonkGame/MenuArtBounds");artCatalog=data!=null?JsonUtility.FromJson<ArtCatalog>(data.text):new ArtCatalog();}
            float floor=.15f;if(artCatalog.items!=null)foreach(var item in artCatalog.items)if(item.asset==asset){floor=item.floor;break;}
            return baseline+height*(.5f-floor);
        }
        static Font font;
        public static Font Font => font!=null?font:(font=Resources.Load<Font>("PigBonkGame/Fonts/BarlowCondensed-SemiBold"));
        public static RectTransform Rect(Transform p,string n,Vector2 at,Vector2 size,int anchor=0)
        {var r=new GameObject(n,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(.5f,anchor==1?1:anchor==-1?0:.5f);r.anchoredPosition=at;r.sizeDelta=size;return r;}
        public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        public static Text Text(Transform p,string value,Vector2 at,Vector2 size,int fontSize,Color color,int anchor=0,TextAnchor alignment=TextAnchor.MiddleCenter)
        {var t=Rect(p,value,at,size,anchor).gameObject.AddComponent<Text>();t.text=value;t.font=Font!=null?Font:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=fontSize;t.color=color;t.alignment=alignment;t.raycastTarget=false;return t;}
        public static Image Icon(Transform p,string kind,Vector2 at,float size,Color color)
        {var image=Rect(p,kind,at,Vector2.one*size).gameObject.AddComponent<Image>();image.sprite=Resources.Load<Sprite>("PigBonkGame/InterfaceArtwork/"+kind);image.color=color;image.preserveAspect=true;image.raycastTarget=false;return image;}
        public static FarmMenuPanel Panel(Transform p,string name,Vector2 at,Vector2 size,Color fill,Color border,float radius=8,int anchor=0)
        {var panel=Rect(p,name,at,size,anchor).gameObject.AddComponent<FarmMenuPanel>();panel.color=fill;panel.Border=border;panel.Radius=radius;panel.raycastTarget=false;return panel;}
        public static Button Button(Transform p,string name,Vector2 at,Vector2 size,UnityAction action,bool enabled=true,int anchor=0,bool plain=false)
        {
            var panel=Panel(p,name,at,size,plain?Color.clear:enabled?Mint:Navy,Color.clear,plain?0:12,anchor);panel.raycastTarget=true;
            var b=panel.gameObject.AddComponent<Button>();b.targetGraphic=panel;b.interactable=enabled;b.onClick.AddListener(action);
            var colors=b.colors;colors.highlightedColor=new Color(1.15f,1.15f,1.15f);colors.pressedColor=new Color(.7f,.9f,.85f);b.colors=colors;
            Text(panel.transform,name,Vector2.zero,size-new Vector2(18,8),36,enabled?(plain?Cream:Ink):Muted);return b;
        }
        public static RectTransform Shell(Transform owner,FarmGame game,int page,string subtitle)
        {
            var body=Rect(owner,"Atelier menu",Vector2.zero,Vector2.zero);Stretch(body);
            var bg=body.gameObject.AddComponent<Image>();bg.color=Ink;
            Panel(body,"Top bar",new Vector2(0,-108),new Vector2(1080,216),Ink,Color.clear,0,1);
            Text(body,"PIG BONK",new Vector2(-327,-65),new Vector2(360,65),46,Cream,1,TextAnchor.MiddleLeft);
            var bank=Panel(body,"Coin purse",new Vector2(340,-63),new Vector2(326,76),new Color(.085f,.11f,.145f),Color.clear,12,1);
            Icon(bank.transform,"coin",new Vector2(-113,0),52,Coral);
            Text(bank.transform,game.Rules.Save.coins.ToString("N0"),new Vector2(15,0),new Vector2(240,66),46,Cream);
            string[] names={"Compétences","Cochons","Boutique"};UnityAction[] actions={game.ShowSkills,game.ShowPigs,game.ShowHammers};
            for(int i=0;i<3;i++)
            {
                int id=i;var b=Button(body,names[i],new Vector2((i-1)*330,-160),new Vector2(322,82),actions[i],true,1,true);b.name="Menu tab "+id;
                var t=b.GetComponentInChildren<Text>();t.fontSize=44;t.color=i==page?Cream:Muted;
                if(i==page)Panel(body,"Active tab",new Vector2((i-1)*330,-208),new Vector2(128,4),Mint,Color.clear,2,1);
            }
            Text(body,subtitle,new Vector2(0,-251),new Vector2(980,47),29,Muted,1);
            return body;
        }
        public static void Footer(Transform body,FarmGame game)
        {
            Panel(body,"Footer",new Vector2(0,55),new Vector2(1080,110),new Color(.014f,.018f,.023f),Color.clear,0,-1);
            Button(body,"←  Atelier",new Vector2(-355,55),new Vector2(300,86),game.ShowHub,true,-1,true);
            Button(body,"Jouer  →",new Vector2(365,55),new Vector2(260,76),game.StartRun,true,-1);
        }
        public static RectTransform Details(Transform body,string name,float height)
        {
            var p=Panel(body,name,new Vector2(0,119+height*.5f),new Vector2(1000,height),new Color(.065f,.09f,.125f),new Color(.18f,.23f,.27f),14,-1);
            return p.rectTransform;
        }
        public static ScrollRect Cabinet(Transform body,int rows,float rowHeight,float bottom,bool divided=false)
        {
            var viewport=Rect(body,"Cabinet viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(30,bottom);viewport.offsetMax=new Vector2(-30,-290);
            viewport.gameObject.AddComponent<Image>().color=new Color(.09f,.075f,.065f);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect(viewport,"Cabinet shelves",Vector2.zero,new Vector2(0,rows*rowHeight+26),1);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            var furniture=content.gameObject.AddComponent<FarmCabinetGraphic>();furniture.Rows=rows;furniture.RowHeight=rowHeight;furniture.Divided=divided;furniture.raycastTarget=false;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;scroll.decelerationRate=.10f;
            return scroll;
        }
        public static FarmMenuPanel Plaque(Transform p,string label,Vector2 at,float width,Color color)
        {
            var plate=Panel(p,"Shelf plaque",at,new Vector2(width,48),new Color(.07f,.09f,.11f),new Color(.21f,.24f,.25f),7);
            Text(plate.transform,label,Vector2.zero,new Vector2(width-22,39),28,color);
            return plate;
        }
        public static void Progress(Transform parent,float value,Vector2 at,float width,Color color)
        {
            Panel(parent,"Progress rail",at,new Vector2(width,5),new Color(.10f,.15f,.18f),Color.clear,2);
            float filled=width*Mathf.Clamp01(value);if(filled>0)Panel(parent,"Progress fill",at+Vector2.left*(width-filled)*.5f,new Vector2(filled,5),color,Color.clear,2);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FarmMenuPanel:MaskableGraphic
    {
        public Color Border=Color.clear;public float Radius=8,BorderWidth=2;
        static Texture mask;
        public override Texture mainTexture=>mask!=null?mask:(mask=Resources.Load<Texture2D>("PigBonkGame/InterfaceArtwork/PanelMask"));
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            if(Border.a>0){Slice(vh,r,Radius,Border);r.xMin+=BorderWidth;r.xMax-=BorderWidth;r.yMin+=BorderWidth;r.yMax-=BorderWidth;}
            Slice(vh,r,Mathf.Max(0,Radius-BorderWidth),color);
        }
        static void Slice(VertexHelper vh,Rect r,float radius,Color tint)
        {
            if(tint.a<=0||r.width<=0||r.height<=0)return;
            float c=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);
            float[] x={r.xMin,r.xMin+c,r.xMax-c,r.xMax},y={r.yMin,r.yMin+c,r.yMax-c,r.yMax},uv={0,.25f,.75f,1};
            for(int row=0;row<3;row++)for(int col=0;col<3;col++)
            {int n=vh.currentVertCount;vh.AddVert(new Vector2(x[col],y[row]),tint,new Vector2(uv[col],uv[row]));vh.AddVert(new Vector2(x[col],y[row+1]),tint,new Vector2(uv[col],uv[row+1]));vh.AddVert(new Vector2(x[col+1],y[row+1]),tint,new Vector2(uv[col+1],uv[row+1]));vh.AddVert(new Vector2(x[col+1],y[row]),tint,new Vector2(uv[col+1],uv[row]));vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FarmCabinetGraphic:MaskableGraphic
    {
        public int Rows=6;public float RowHeight=340;public bool Divided;Texture texture;
        public override Texture mainTexture=>texture!=null?texture:(texture=Resources.Load<Texture2D>("PigBonkGame/InterfaceArtwork/CabinetGrain"));
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float l=r.xMin,rr=r.xMax,top=r.yMax,h=Rows*RowHeight+26;
            // Broad matte panels and narrow shelf lips leave the objects in focus.
            Quad(vh,l,top-h,rr,top,new Color(.16f,.14f,.125f));
            for(int row=0;row<Rows;row++)
            {
                float y=top-row*RowHeight,shelf=y-RowHeight+45;
                Quad(vh,l+16,y-RowHeight,rr-16,y,new Color(.25f,.215f,.185f));
                Shade(vh,l+16,y-84,rr-16,y,new Color(0,0,0,0),new Color(0,0,0,.28f));
                Poly(vh,new Vector2(l+16,y),new Vector2(l+32,y-20),new Vector2(l+32,shelf+18),new Vector2(l+16,shelf),new Color(.21f,.18f,.15f));
                Poly(vh,new Vector2(rr-16,y),new Vector2(rr-32,y-20),new Vector2(rr-32,shelf+18),new Vector2(rr-16,shelf),new Color(.15f,.13f,.115f));
                Poly(vh,new Vector2(l+32,shelf+18),new Vector2(rr-32,shelf+18),new Vector2(rr-16,shelf),new Vector2(l+16,shelf),new Color(.37f,.31f,.25f));
                Quad(vh,l+16,shelf-20,rr-16,shelf,new Color(.28f,.23f,.19f));
                Quad(vh,l+16,shelf-2,rr-16,shelf,new Color(.44f,.37f,.30f));
                Shade(vh,l+16,shelf-48,rr-16,shelf-20,new Color(0,0,0,0),new Color(0,0,0,.35f));
            }
            Quad(vh,l,top-h,l+16,top,new Color(.31f,.26f,.22f));Quad(vh,rr-16,top-h,rr,top,new Color(.25f,.21f,.18f));
            if(Divided){Quad(vh,-8,top-h,8,top,new Color(.31f,.26f,.22f));Quad(vh,8,top-h,12,top,new Color(.13f,.115f,.10f));}
            Quad(vh,l,top-12,rr,top,new Color(.34f,.285f,.23f));
        }
        void Quad(VertexHelper v,float l,float b,float r,float t,Color c)=>Poly(v,new Vector2(l,b),new Vector2(r,b),new Vector2(r,t),new Vector2(l,t),c);
        void Poly(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {int i=v.currentVertCount;foreach(var p in new[]{a,b,c,d})v.AddVert(p,color,new Vector2(p.x/480,p.y/480));v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
        void Shade(VertexHelper v,float l,float b,float r,float t,Color low,Color high)
        {int i=v.currentVertCount;v.AddVert(new Vector2(l,b),low,Vector2.zero);v.AddVert(new Vector2(r,b),low,Vector2.zero);v.AddVert(new Vector2(r,t),high,Vector2.zero);v.AddVert(new Vector2(l,t),high,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
    }
}
