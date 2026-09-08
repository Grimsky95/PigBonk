using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;

namespace PigBonk.Farm
{
    public sealed class FarmSkillTree:MonoBehaviour
    {
        static readonly Vector2[] Positions={new Vector2(0,-135),new Vector2(-234,-380),new Vector2(234,-380),new Vector2(-351,-625),new Vector2(-117,-625),new Vector2(117,-625),new Vector2(351,-625),new Vector2(-351,-870),new Vector2(-117,-870),new Vector2(117,-870)};
        FarmGame game;RectTransform body;int selected=-1;
        public int Selected=>selected;
        public Button PurchaseButton{get;private set;}
        public void Initialize(FarmGame owner){game=owner;Draw();}
        public void SelectNode(int id){if(id<0||id>=FarmSkills.Nodes.Length)return;selected=id;Draw();}
        public void BuySelected(){if(selected>=0&&game.Rules.BuySkill(selected)){game.Persist();Draw();}}
        void CloseDetails(){selected=-1;Draw();}
        Vector2 Point(int id)=>new Vector2(Positions[id].x,Positions[id].y*(selected<0?1.3f:1));
        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Shell(transform,game,0,FarmSkills.Count(game.Rules.Save)+" / 10 ACQUISES     ·     FAIS GRANDIR TON ATELIER");
            var viewport=Rect(body,"Tree viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(30,selected<0?128:498);viewport.offsetMax=new Vector2(-30,-290);
            var grain=viewport.gameObject.AddComponent<RawImage>();grain.texture=Resources.Load<Texture2D>("PigBonkGame/Textures/Walnut");grain.color=new Color(.14f,.20f,.26f);grain.uvRect=new UnityEngine.Rect(0,0,2,2);viewport.gameObject.AddComponent<RectMask2D>();
            var graph=Rect(viewport,"Branches",Vector2.zero,new Vector2(0,selected<0?1365:1038),1);graph.anchorMin=new Vector2(0,1);graph.anchorMax=Vector2.one;graph.pivot=new Vector2(.5f,1);
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=graph;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            foreach(var node in FarmSkills.Nodes)
            {if(node.Parent<0)continue;bool open=FarmSkills.Has(game.Rules.Save,node.Parent);Connection(graph,Point(node.Parent),Point(node.Id),open?Mint:new Color(.25f,.32f,.36f));}
            foreach(var node in FarmSkills.Nodes)
            {
                int id=node.Id;bool has=FarmSkills.Has(game.Rules.Save,id),available=FarmSkills.Unlocked(game.Rules.Save,id);Color accent=has?Mint:available?Coral:Muted;
                var box=Rect(graph,"Skill "+id,Point(id),new Vector2(160,160),1);var hit=box.gameObject.AddComponent<Image>();hit.color=Color.clear;var button=box.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.onClick.AddListener(()=>SelectNode(id));
                var face=Panel(box,"Skill medallion",Vector2.zero,Vector2.one*(id==0?132:130),has?new Color(.08f,.21f,.22f):available?new Color(.032f,.045f,.06f):Navy,id==selected?Cream:has||available?accent:new Color(.27f,.33f,.36f),id==0?12:14);
                if(id==0)face.transform.localRotation=Quaternion.Euler(0,0,45);
                face.Glow=id==selected?accent:!has&&available?new Color(Coral.r,Coral.g,Coral.b,.72f):Color.clear;
                var icon=Rect(box,"Icon",Vector2.zero,new Vector2(82,82)).gameObject.AddComponent<FarmSkillIcon>();icon.Kind=node.Icon;icon.color=has?Mint:available?Cream:Muted;icon.raycastTarget=false;
                Text(graph,node.ShortName,Point(id)+new Vector2(0,-108),new Vector2(223,40),29,has||available?Cream:Muted,1);
                Text(graph,has?"Acquis":available?node.Cost+" pièces":"Verrouillé",Point(id)+new Vector2(0,-141),new Vector2(214,34),25,has||available?accent:Muted,1);
            }
            if(selected<0){PurchaseButton=null;Footer(body,game);return;}
            var detail=Details(body,"Skill details",352);var skill=FarmSkills.Nodes[selected];bool owned=FarmSkills.Has(game.Rules.Save,selected),unlocked=FarmSkills.Unlocked(game.Rules.Save,selected),affordable=game.Rules.Save.coins>=skill.Cost;
            Text(detail,skill.Name,new Vector2(0,127),new Vector2(824,60),45,Cream);
            Button(detail,"×",new Vector2(456,127),new Vector2(72,72),CloseDetails,true,0,true);
            Text(detail,skill.Description,new Vector2(0,45),new Vector2(914,102),31,Cream);
            Text(detail,owned?"Bonus permanent actif":unlocked?"L’achat ouvre les branches suivantes":"Requiert : "+FarmSkills.Nodes[skill.Parent].Name,new Vector2(0,-50),new Vector2(912,45),28,owned?Mint:Muted);
            string action=owned?"Compétence acquise":!unlocked?"Branche verrouillée":affordable?"Acheter  ·  "+skill.Cost+" pièces":"Il manque "+(skill.Cost-game.Rules.Save.coins)+" pièces";
            PurchaseButton=Button(detail,action,new Vector2(0,-124),new Vector2(900,76),BuySelected,unlocked&&!owned&&affordable&&!game.Rules.Active);
            Footer(body,game);
        }
        static void Connection(Transform parent,Vector2 a,Vector2 b,Color color)
        {Vector2 delta=b-a;var line=Rect(parent,"Connection",(a+b)*.5f,new Vector2(delta.magnitude,3),1);line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);var im=line.gameObject.AddComponent<Image>();im.color=color;im.raycastTarget=false;}
    }

    // Original vector pictograms, rendered at the Canvas resolution without texture dependencies.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FarmSkillIcon : MaskableGraphic
    {
        public string Kind;
        VertexHelper mesh;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh=vh;mesh.Clear();
            switch(Kind)
            {
                case "hammer": Hammer();break;
                case "power": Hammer();Line(-.38f,.38f,-.26f,.22f);Line(.12f,.46f,.12f,.32f);break;
                case "impact":Ring(0,-.22f,.38f,.11f);Line(-.35f,-.02f,-.44f,.09f);Line(.35f,-.02f,.44f,.09f);Hammer(.75f);break;
                case "battery":Box(-.27f,-.36f,.27f,.31f);Line(-.1f,.4f,.1f,.4f);Bolt();break;
                case "efficiency":Ring(0,0,.39f,.39f);Bolt();Line(.31f,.38f,.41f,.18f);break;
                case "critical":Star(0,0,.42f);break;
                case "critical2":Star(-.09f,-.05f,.32f);Star(.29f,.30f,.15f);break;
                case "pigs":Pig(-.14f,-.09f,.30f);Pig(.20f,.18f,.20f);break;
                case "table":Box(-.41f,-.13f,.41f,.10f);Line(-.32f,-.13f,-.32f,-.4f);Line(.32f,-.13f,.32f,-.4f);Line(0,.20f,0,.46f);Line(-.13f,.33f,.13f,.33f);break;
                case "coins":Ring(-.13f,-.12f,.25f,.25f);Ring(.15f,.14f,.25f,.25f);Line(.15f,.02f,.15f,.26f);break;
            }
        }
        void Hammer(float s=1){Line(-.14f*s,-.37f*s,.13f*s,.19f*s,.10f*s);Poly(new Vector2(-.22f,.30f)*s,new Vector2(.28f,.08f)*s,new Vector2(.40f,.29f)*s,new Vector2(-.10f,.49f)*s);}
        void Bolt(){Poly(new Vector2(.04f,.26f),new Vector2(-.18f,-.04f),new Vector2(-.01f,-.04f),new Vector2(-.05f,-.29f),new Vector2(.19f,.07f),new Vector2(.02f,.07f));}
        void Pig(float x,float y,float r){Ring(x,y,r,r*.68f);Ring(x+r*.8f,y-r*.13f,r*.32f,r*.32f);Line(x-r*.3f,y-r*.6f,x-r*.3f,y-r*.92f);Line(x+r*.3f,y-r*.6f,x+r*.3f,y-r*.92f);Line(x+r*.2f,y+r*.6f,x+r*.12f,y+r*.95f);}
        void Star(float x,float y,float radius){for(int i=0;i<8;i++){float a=i*Mathf.PI/4,b=a+Mathf.PI/8,c=a+Mathf.PI/4;Line(x+Mathf.Cos(a)*radius,y+Mathf.Sin(a)*radius,x+Mathf.Cos(b)*radius*.48f,y+Mathf.Sin(b)*radius*.48f,.035f);Line(x+Mathf.Cos(b)*radius*.48f,y+Mathf.Sin(b)*radius*.48f,x+Mathf.Cos(c)*radius,y+Mathf.Sin(c)*radius,.035f);}}
        void Ring(float x,float y,float rx,float ry){for(int i=0;i<32;i++){float a=i*Mathf.PI/16,b=(i+1)*Mathf.PI/16;Line(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry,x+Mathf.Cos(b)*rx,y+Mathf.Sin(b)*ry,.037f);}}
        void Box(float left,float bottom,float right,float top){Line(left,bottom,left,top);Line(left,top,right,top);Line(right,top,right,bottom);Line(right,bottom,left,bottom);}
        void Line(float x,float y,float u,float v,float width=.05f){Vector2 a=new Vector2(x,y),b=new Vector2(u,v),n=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;Poly(a+n,b+n,b-n,a-n);}
        void Poly(params Vector2[] points){int start=mesh.currentVertCount;var rect=rectTransform.rect;foreach(var p in points)mesh.AddVert(new Vector3(rect.center.x+p.x*rect.width,rect.center.y+p.y*rect.height),color,Vector2.zero);for(int i=1;i<points.Length-1;i++)mesh.AddTriangle(start,start+i,start+i+1);}
    }
}
