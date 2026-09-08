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
            body=Shell(transform,game,0,FarmSkills.Count(game.Rules.Save)+" / 10 ACQUISES     ·     AMÉLIORATIONS PERMANENTES");
            var viewport=Rect(body,"Tree viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(30,selected<0?128:498);viewport.offsetMax=new Vector2(-30,-290);
            var grain=viewport.gameObject.AddComponent<Image>();grain.color=new Color(.047f,.062f,.082f);viewport.gameObject.AddComponent<RectMask2D>();
            var graph=Rect(viewport,"Branches",Vector2.zero,new Vector2(0,selected<0?1365:1038),1);graph.anchorMin=new Vector2(0,1);graph.anchorMax=Vector2.one;graph.pivot=new Vector2(.5f,1);
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=graph;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            foreach(var node in FarmSkills.Nodes)
            {if(node.Parent<0)continue;bool open=FarmSkills.Has(game.Rules.Save,node.Parent);Connection(graph,Point(node.Parent),Point(node.Id),open?new Color(.28f,.52f,.46f):new Color(.17f,.22f,.26f));}
            foreach(var node in FarmSkills.Nodes)
            {
                int id=node.Id;bool has=FarmSkills.Has(game.Rules.Save,id),available=FarmSkills.Unlocked(game.Rules.Save,id);Color accent=has?Mint:available?Coral:Muted;
                var box=Rect(graph,"Skill "+id,Point(id),new Vector2(160,160),1);var hit=box.gameObject.AddComponent<Image>();hit.color=Color.clear;var button=box.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.onClick.AddListener(()=>SelectNode(id));
                var face=Panel(box,"Skill medallion",Vector2.zero,Vector2.one*136,has?new Color(.085f,.19f,.19f):available?new Color(.12f,.145f,.175f):new Color(.073f,.09f,.115f),id==selected?Cream:has?new Color(.24f,.48f,.43f):available?new Color(.53f,.34f,.29f):new Color(.19f,.23f,.27f),18);
                face.BorderWidth=id==selected?3:2;
                if(has){var badge=Panel(box,"Owned badge",new Vector2(58,58),new Vector2(34,34),Mint,Ink,10);Icon(badge.transform,"check",Vector2.zero,25,Ink);}
                else if(!available){var badge=Panel(box,"Locked badge",new Vector2(58,58),new Vector2(34,34),new Color(.12f,.15f,.18f),Ink,10);Icon(badge.transform,"lock",Vector2.zero,24,Muted);}
                var icon=Rect(box,"Icon",Vector2.zero,new Vector2(96,96)).gameObject.AddComponent<FarmSkillIcon>();icon.Kind=node.Icon;icon.color=has?Mint:available?Cream:new Color(.39f,.45f,.49f);icon.raycastTarget=false;
                Text(graph,new[]{"Dégâts","Zone d’impact","Endurance","Critique","Dégâts II","Au départ","Économie","Critique II","Pièces","Capacité"}[id],Point(id)+new Vector2(0,-108),new Vector2(223,40),29,has||available?Cream:Muted,1);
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
        {
            // Branches leave the side of the parent and stop at the child's frame;
            // their strokes never run behind the node captions.
            float side=b.x>=a.x?1:-1;
            if(Mathf.Abs(b.x-a.x)<1){Vector2 exit=a+new Vector2(117,-26),elbow=new Vector2(exit.x,b.y+105);Stroke(parent,a+new Vector2(76,-8),exit,color);Stroke(parent,exit,elbow,color);Stroke(parent,elbow,b+new Vector2(0,76),color);}
            else {a+=new Vector2(side*76,-8);b+=new Vector2(0,76);Stroke(parent,a,b,color);}
        }
        static void Stroke(Transform parent,Vector2 a,Vector2 b,Color color)
        {Vector2 delta=b-a;var line=Panel(parent,"Connection",(a+b)*.5f,new Vector2(delta.magnitude,3),color,Color.clear,1.5f,1);line.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);}
    }

    // Editable SVG masters are exported at 256 px with supersampled edges.
    public sealed class FarmSkillIcon : Image
    {
        string kind;
        public string Kind
        {
            get=>kind;
            set {kind=value;sprite=Resources.Load<Sprite>("PigBonkGame/InterfaceArtwork/"+kind);preserveAspect=true;raycastTarget=false;}
        }
    }
}
