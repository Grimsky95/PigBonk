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
        public static FarmMenuPanel Panel(Transform p,string name,Vector2 at,Vector2 size,Color fill,Color border,float radius=8,int anchor=0)
        {var panel=Rect(p,name,at,size,anchor).gameObject.AddComponent<FarmMenuPanel>();panel.color=fill;panel.Border=border;panel.Radius=radius;panel.raycastTarget=false;return panel;}
        public static Button Button(Transform p,string name,Vector2 at,Vector2 size,UnityAction action,bool enabled=true,int anchor=0,bool plain=false)
        {
            var panel=Panel(p,name,at,size,plain?Color.clear:enabled?new Color(.09f,.23f,.23f):Navy,plain?Color.clear:enabled?Mint*.75f:Edge,plain?0:9,anchor);panel.raycastTarget=true;
            var b=panel.gameObject.AddComponent<Button>();b.targetGraphic=panel;b.interactable=enabled;b.onClick.AddListener(action);
            var colors=b.colors;colors.highlightedColor=new Color(1.15f,1.15f,1.15f);colors.pressedColor=new Color(.7f,.9f,.85f);b.colors=colors;
            Text(panel.transform,name,Vector2.zero,size-new Vector2(18,8),36,enabled?Cream:Muted);return b;
        }
        public static RectTransform Shell(Transform owner,FarmGame game,int page,string subtitle)
        {
            var body=Rect(owner,"Atelier menu",Vector2.zero,Vector2.zero);Stretch(body);
            var bg=body.gameObject.AddComponent<Image>();bg.color=Ink;
            Panel(body,"Top bar",new Vector2(0,-108),new Vector2(1080,216),new Color(.018f,.021f,.028f),Color.clear,0,1);
            Text(body,"PIG BONK",new Vector2(-327,-65),new Vector2(360,65),46,Cream,1,TextAnchor.MiddleLeft);
            var bank=Panel(body,"Coin purse",new Vector2(340,-63),new Vector2(326,82),new Color(.15f,.17f,.19f),Color.clear,40,1);
            Text(bank.transform,"●",new Vector2(-123,0),new Vector2(34,50),32,Coral);
            Text(bank.transform,game.Rules.Save.coins.ToString("N0"),new Vector2(15,0),new Vector2(240,66),46,Cream);
            string[] names={"Compétences","Cochons","Boutique"};UnityAction[] actions={game.ShowSkills,game.ShowPigs,game.ShowHammers};
            for(int i=0;i<3;i++)
            {
                int id=i;var b=Button(body,names[i],new Vector2((i-1)*330,-160),new Vector2(322,82),actions[i],true,1,true);b.name="Menu tab "+id;
                var t=b.GetComponentInChildren<Text>();t.fontSize=44;t.color=i==page?Cream:Muted;
                if(i==page){var underline=Panel(body,"Active tab",new Vector2((i-1)*330,-208),new Vector2(245,5),Mint,Color.clear,0,1);underline.Glow=new Color(Mint.r,Mint.g,Mint.b,.25f);}
            }
            Text(body,subtitle,new Vector2(0,-251),new Vector2(980,47),29,Muted,1);
            return body;
        }
        public static void Footer(Transform body,FarmGame game)
        {
            Panel(body,"Footer",new Vector2(0,55),new Vector2(1080,110),new Color(.014f,.018f,.023f),Color.clear,0,-1);
            Button(body,"←  Atelier",new Vector2(-355,55),new Vector2(300,86),game.ShowHub,true,-1,true);
            Button(body,"Jouer  →",new Vector2(365,55),new Vector2(280,86),game.StartRun,true,-1,true);
        }
        public static RectTransform Details(Transform body,string name,float height)
        {
            var p=Panel(body,name,new Vector2(0,119+height*.5f),new Vector2(1000,height),new Color(.045f,.068f,.09f),Color.clear,0,-1);
            Panel(p.transform,"Detail separator",new Vector2(0,height*.5f),new Vector2(990,2),Edge,Color.clear,0);
            return p.rectTransform;
        }
        public static ScrollRect Cabinet(Transform body,int rows,float rowHeight,float bottom,bool divided=false)
        {
            var viewport=Rect(body,"Cabinet viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(30,bottom);viewport.offsetMax=new Vector2(-30,-290);
            viewport.gameObject.AddComponent<Image>().color=new Color(.07f,.045f,.034f);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect(viewport,"Cabinet shelves",Vector2.zero,new Vector2(0,rows*rowHeight+26),1);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            var furniture=content.gameObject.AddComponent<FarmCabinetGraphic>();furniture.Rows=rows;furniture.RowHeight=rowHeight;furniture.Divided=divided;furniture.raycastTarget=false;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;scroll.decelerationRate=.10f;
            return scroll;
        }
        public static FarmMenuPanel Plaque(Transform p,string label,Vector2 at,float width,Color color)
        {
            var plate=Panel(p,"Shelf plaque",at,new Vector2(width,43),new Color(.052f,.078f,.098f),new Color(.28f,.31f,.30f),4);
            Text(plate.transform,label,Vector2.zero,new Vector2(width-22,39),28,color);
            foreach(int side in new[]{-1,1})Panel(plate.transform,"Rivet",new Vector2(side*(width*.5f-8),0),new Vector2(4,4),Edge,Color.clear,2);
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
        public Color Border=Color.clear,Glow=Color.clear;public float Radius=8,BorderWidth=1.4f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            if(Glow.a>0)for(int i=12;i>0;i--){var g=r;float spread=i*2;g.xMin-=spread;g.xMax+=spread;g.yMin-=spread;g.yMax+=spread;var c=Glow;c.a*=.038f*(1-i/15f);Rounded(vh,g,Radius+spread,c);}
            if(Border.a>0){Rounded(vh,r,Radius,Border);r.xMin+=BorderWidth;r.xMax-=BorderWidth;r.yMin+=BorderWidth;r.yMax-=BorderWidth;}
            Rounded(vh,r,Mathf.Max(0,Radius-BorderWidth),color);
        }
        static void Rounded(VertexHelper vh,Rect r,float radius,Color c)
        {
            if(c.a<=0||r.width<=0||r.height<=0)return;radius=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);int start=vh.currentVertCount;
            vh.AddVert(r.center,c,Vector2.zero);const int count=24;
            for(int corner=0;corner<4;corner++)for(int j=0;j<6;j++)
            {float a=(corner*90+j*18)*Mathf.Deg2Rad;Vector2 center=new Vector2(corner==0||corner==3?r.xMax-radius:r.xMin+radius,corner<2?r.yMax-radius:r.yMin+radius);vh.AddVert(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,c,Vector2.zero);}
            for(int i=0;i<count;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%count);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FarmCabinetGraphic:MaskableGraphic
    {
        public int Rows=6;public float RowHeight=340;public bool Divided;Texture texture;
        public override Texture mainTexture=>texture!=null?texture:(texture=Resources.Load<Texture2D>("PigBonkGame/Textures/Walnut"));
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float l=r.xMin,rr=r.xMax,top=r.yMax,h=Rows*RowHeight+26;
            Quad(vh,l,top-h,rr,top,new Color(.32f,.25f,.20f));
            for(int row=0;row<Rows;row++)
            {
                float y=top-row*RowHeight;
                for(int plank=0;plank<9;plank++)
                {float x=l+26+plank*(r.width-52)/9;Quad(vh,x,y-RowHeight,x+(r.width-52)/9-2,y,new Color(.52f+plank%2*.045f,.40f+plank%2*.03f,.31f));}
                // Recessed back, side returns, shelf top, beveled front edge and cast shadow.
                Shade(vh,l+27,y-110,rr-27,y,new Color(0,0,0,0),new Color(0,0,0,.65f));
                Poly(vh,new Vector2(l+24,y),new Vector2(l+57,y-35),new Vector2(l+57,y-RowHeight+50),new Vector2(l+24,y-RowHeight+20),new Color(.34f,.24f,.17f));
                Poly(vh,new Vector2(rr-24,y),new Vector2(rr-57,y-35),new Vector2(rr-57,y-RowHeight+50),new Vector2(rr-24,y-RowHeight+20),new Color(.22f,.15f,.11f));
                float shelf=y-RowHeight+45;
                Poly(vh,new Vector2(l+53,shelf+25),new Vector2(rr-53,shelf+25),new Vector2(rr-22,shelf),new Vector2(l+22,shelf),new Color(.73f,.57f,.41f));
                Quad(vh,l+22,shelf-25,rr-22,shelf,new Color(.53f,.39f,.26f));
                Quad(vh,l+22,shelf-3,rr-22,shelf,new Color(.89f,.68f,.47f));
                Quad(vh,l+22,shelf-30,rr-22,shelf-25,new Color(.19f,.13f,.09f));
                Shade(vh,l+23,shelf-62,rr-23,shelf-30,new Color(0,0,0,0),new Color(0,0,0,.55f));
            }
            Quad(vh,l,top-h,l+24,top,new Color(.55f,.39f,.27f));Quad(vh,rr-24,top-h,rr,top,new Color(.48f,.33f,.23f));
            Quad(vh,l+24,top-h,l+28,top,new Color(.91f,.69f,.47f));Quad(vh,rr-28,top-h,rr-24,top,new Color(.19f,.14f,.09f));
            if(Divided){Quad(vh,-13,top-h,13,top,new Color(.58f,.42f,.28f));Quad(vh,-16,top-h,-12,top,new Color(.86f,.63f,.42f));Quad(vh,13,top-h,21,top,new Color(.17f,.12f,.09f));}
            Quad(vh,l,top-20,rr,top,new Color(.67f,.48f,.32f));Quad(vh,l,top-24,rr,top-20,new Color(.16f,.11f,.075f));
        }
        void Quad(VertexHelper v,float l,float b,float r,float t,Color c)=>Poly(v,new Vector2(l,b),new Vector2(r,b),new Vector2(r,t),new Vector2(l,t),c);
        void Poly(VertexHelper v,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {int i=v.currentVertCount;foreach(var p in new[]{a,b,c,d})v.AddVert(p,color,new Vector2(p.y/480,p.x/480));v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
        void Shade(VertexHelper v,float l,float b,float r,float t,Color low,Color high)
        {int i=v.currentVertCount;v.AddVert(new Vector2(l,b),low,Vector2.zero);v.AddVert(new Vector2(r,b),low,Vector2.zero);v.AddVert(new Vector2(r,t),high,Vector2.zero);v.AddVert(new Vector2(l,t),high,Vector2.zero);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
    }
}
