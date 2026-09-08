using UnityEngine;
using UnityEngine.UI;

namespace PigBonk.Farm
{
    public sealed class FarmSkillTree : MonoBehaviour
    {
        static readonly Color Background=new Color(.035f,.06f,.105f,1);
        static readonly Color Card=new Color(.065f,.105f,.17f,1);
        static readonly Color Mint=new Color(.27f,.90f,.76f,1);
        static readonly Color Coral=new Color(1f,.49f,.39f,1);
        static readonly Color Ink=new Color(.91f,.95f,1f,1);
        static readonly Color Muted=new Color(.48f,.57f,.68f,1);
        static readonly Vector2[] Positions={new Vector2(0,490),new Vector2(-245,245),new Vector2(245,245),new Vector2(-375,0),new Vector2(-125,0),new Vector2(125,0),new Vector2(375,0),new Vector2(-375,-245),new Vector2(-125,-245),new Vector2(125,-245)};
        FarmGame game; RectTransform body; int selected;
        public int Selected=>selected;
        public Button PurchaseButton {get;private set;}
        public void Initialize(FarmGame owner){game=owner;Draw();}
        public void SelectNode(int id){if(id<0||id>=FarmSkills.Nodes.Length)return;selected=id;Draw();}
        public void BuySelected(){if(game.Rules.BuySkill(selected)){game.Persist();Draw();}}

        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Rect(transform,"Skill tree",Vector2.zero,Vector2.zero);Stretch(body);
            var bg=body.gameObject.AddComponent<Image>();bg.color=Background;
            Text(body,"L’ATELIER  /  PROGRESSION",new Vector2(-160,-68),new Vector2(730,42),24,Muted,top:true);
            Text(body,"ARBRE DE COMPÉTENCES",new Vector2(0,-130),new Vector2(1020,76),48,Ink,top:true);
            Text(body,FarmSkills.Count(game.Rules.Save)+" / 10 ACQUISES",new Vector2(-255,-205),new Vector2(470,44),27,Mint,top:true);
            Text(body,game.Rules.Save.coins+" PIÈCES",new Vector2(285,-205),new Vector2(470,44),30,Coral,top:true);
            Text(body,"Achète un nœud pour ouvrir ses branches.",new Vector2(0,-265),new Vector2(1000,50),28,Muted,top:true);
            var graph=Rect(body,"Branches",new Vector2(0,75),new Vector2(1040,1230));
            foreach(var node in FarmSkills.Nodes)
            {
                if(node.Parent<0)continue;
                Vector2 a=Positions[node.Parent],b=Positions[node.Id];
                bool open=FarmSkills.Has(game.Rules.Save,node.Parent);
                Connection(graph,a,b,open?Mint:new Color(.16f,.24f,.33f,1));
            }
            foreach(var node in FarmSkills.Nodes)
            {
                int id=node.Id;bool has=FarmSkills.Has(game.Rules.Save,id),unlocked=FarmSkills.Unlocked(game.Rules.Save,id);
                Color accent=has?Mint:unlocked?Coral:Muted;
                var box=Rect(graph,"Skill "+id,Positions[id],new Vector2(142,142));
                var face=box.gameObject.AddComponent<Image>();face.color=has?new Color(.075f,.23f,.23f):Card;
                var outline=box.gameObject.AddComponent<Outline>();outline.effectColor=id==selected?Ink:accent;outline.effectDistance=new Vector2(id==selected?4:2,-(id==selected?4:2));
                var button=box.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>SelectNode(id));
                var icon=Rect(box,"Icon",new Vector2(0,7),new Vector2(90,90)).gameObject.AddComponent<FarmSkillIcon>();icon.Kind=node.Icon;icon.color=accent;icon.raycastTarget=false;
                Text(box,has?"ACQUIS":unlocked?node.Cost+" P":"VERROUILLÉ",new Vector2(0,-51),new Vector2(140,28),has||unlocked?20:17,accent);
                Text(graph,node.ShortName,Positions[id]+new Vector2(0,-100),new Vector2(230,40),23,has||unlocked?Ink:Muted);
            }
            Text(graph,"ACQUIS",new Vector2(370,-245),new Vector2(205,34),23,Mint);
            Text(graph,"DISPONIBLE",new Vector2(370,-283),new Vector2(205,34),23,Coral);
            Text(graph,"À DÉBLOQUER",new Vector2(370,-321),new Vector2(205,34),21,Muted);

            var detail=Rect(body,"Skill details",new Vector2(0,370),new Vector2(990,420),bottom:true);
            detail.gameObject.AddComponent<Image>().color=Card;
            var skill=FarmSkills.Nodes[selected];bool owned=FarmSkills.Has(game.Rules.Save,selected),available=FarmSkills.Unlocked(game.Rules.Save,selected);
            Text(detail,skill.Name.ToUpperInvariant(),new Vector2(0,153),new Vector2(920,55),36,Ink);
            Text(detail,skill.Description,new Vector2(0,60),new Vector2(910,125),28,Ink);
            string requirement=owned?"Bonus permanent actif":available?"Débloque ses branches après l’achat":"Requiert : "+FarmSkills.Nodes[skill.Parent].Name;
            Text(detail,requirement,new Vector2(0,-44),new Vector2(910,47),25,owned?Mint:Muted);
            bool affordable=game.Rules.Save.coins>=skill.Cost;
            string action=owned?"COMPÉTENCE ACQUISE":!available?"BRANCHE VERROUILLÉE":affordable?"ACHETER  ·  "+skill.Cost+" PIÈCES":"IL MANQUE "+(skill.Cost-game.Rules.Save.coins)+" PIÈCES";
            PurchaseButton=Button(detail,action,new Vector2(0,-137),new Vector2(890,90),BuySelected,available&&!owned&&affordable&&!game.Rules.Active);
            Button(body,"RETOUR À L’ATELIER",new Vector2(0,78),new Vector2(990,90),game.ShowHub,true,true);
        }
        static void Connection(Transform parent,Vector2 a,Vector2 b,Color color)
        {
            Vector2 delta=b-a;var line=Rect(parent,"Connection",(a+b)*.5f,new Vector2(delta.magnitude,4));
            line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            var graphic=line.gameObject.AddComponent<Image>();graphic.color=color;graphic.raycastTarget=false;
        }
        static RectTransform Rect(Transform parent,string name,Vector2 position,Vector2 size,bool top=false,bool bottom=false)
        {var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,top?1:bottom?0:.5f);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;}
        static void Stretch(RectTransform rect){rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        static Text Text(Transform parent,string value,Vector2 position,Vector2 size,int fontSize,Color color,bool top=false)
        {var text=Rect(parent,value,position,size,top).gameObject.AddComponent<Text>();text.text=value;text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=fontSize;text.color=color;text.alignment=TextAnchor.MiddleCenter;text.raycastTarget=false;return text;}
        static Button Button(Transform parent,string label,Vector2 position,Vector2 size,UnityEngine.Events.UnityAction action,bool active,bool bottom=false)
        {var rect=Rect(parent,label,position,size,bottom:bottom);var image=rect.gameObject.AddComponent<Image>();image.color=active?new Color(.12f,.41f,.39f):new Color(.14f,.19f,.26f);var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.interactable=active;button.onClick.AddListener(action);Text(rect,label,Vector2.zero,size-Vector2.one*12,28,active?Ink:Muted);return button;}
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
