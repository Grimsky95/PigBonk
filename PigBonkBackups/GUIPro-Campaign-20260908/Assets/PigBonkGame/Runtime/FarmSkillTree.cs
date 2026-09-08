using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;

namespace PigBonk.Farm
{
    public sealed class FarmSkillTree:MonoBehaviour
    {
        static readonly Vector2[] Positions={new Vector2(0,-134),new Vector2(-232,-446),new Vector2(232,-446),new Vector2(-348,-758),new Vector2(-116,-758),new Vector2(116,-758),new Vector2(348,-758),new Vector2(-348,-1070),new Vector2(-116,-1070),new Vector2(116,-1070)};
        static readonly string[] Names={"Dégâts","Zone d’impact","Endurance","Critique","Dégâts II","Au départ","Économie","Critique II","Pièces","Capacité"};
        static readonly string[] Bonus={"+2 dégâts","+25 %","+20","+5 %","+3 dégâts","+2 cochons","−15 %","+5 %","+20 %","+3 places"};
        FarmGame game;RectTransform body;int selected=-1;float scrollPosition=1;ScrollRect scroll;
        public int Selected=>selected;public Button PurchaseButton{get;private set;}
        public void Initialize(FarmGame owner){game=owner;Draw();}
        public void SelectNode(int id){if(id<0||id>=FarmSkills.Nodes.Length)return;SaveScroll();selected=id;Draw();}
        public void BuySelected(){if(selected>=0&&game.Rules.BuySkill(selected)){game.Persist();SaveScroll();Draw();Celebrate(PurchaseButton.transform,Vector2.zero);}}
        void SaveScroll(){if(scroll!=null)scrollPosition=scroll.verticalNormalizedPosition;}
        void CloseDetails(){SaveScroll();selected=-1;Draw();}
        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Shell(transform,game,0,FarmSkills.Count(game.Rules.Save)+" / 10 acquis  •  Chaque bonk te rend plus fort.");
            var viewport=Rect(body,"Tree viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(34,selected<0?172:662);viewport.offsetMax=new Vector2(-34,-447);
            viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();
            var graph=Rect(viewport,"Branches",Vector2.zero,new Vector2(0,1268),1);graph.anchorMin=new Vector2(0,1);graph.anchorMax=new Vector2(1,1);graph.pivot=new Vector2(.5f,1);
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=graph;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            foreach(var node in FarmSkills.Nodes)if(node.Parent>=0)Connection(graph,Positions[node.Parent],Positions[node.Id],FarmSkills.Has(game.Rules.Save,node.Parent));
            foreach(var node in FarmSkills.Nodes)
            {
                int id=node.Id;bool has=FarmSkills.Has(game.Rules.Save,id),available=FarmSkills.Unlocked(game.Rules.Save,id);
                var face=Frame(graph,"Skill "+id,Positions[id],new Vector2(180,180),id==selected?"Coral":has?"Mint":available?"Coral":"Locked",1);
                face.raycastTarget=true;var b=face.gameObject.AddComponent<Button>();b.targetGraphic=face;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>SelectNode(id));face.gameObject.AddComponent<FarmButtonFeel>();
                var icon=Rect(face.transform,"Icon",new Vector2(0,9),new Vector2(137,137)).gameObject.AddComponent<FarmSkillIcon>();icon.Kind=node.Icon;icon.color=has||available?Color.white:new Color(.49f,.55f,.61f);
                Text(face.transform,Bonus[id],new Vector2(0,-56),new Vector2(157,34),24,Cream);
                if(has||!available)
                {
                    var badge=Frame(face.transform,has?"Owned badge":"Locked badge",new Vector2(72,71),new Vector2(51,51),has?"Mint":"Blue");Icon(badge.transform,has?"check":"lock",Vector2.zero,43);
                }
                Text(graph,Names[id],Positions[id]+new Vector2(0,-118),new Vector2(227,44),29,Cream,1);
                Text(graph,has?"Acquis":available?node.Cost+" pièces":"Verrouillé",Positions[id]+new Vector2(0,-160),new Vector2(224,36),24,has?Mint:available?Gold:Muted,1,body:true);
            }
            if(selected>=0)DrawDetails();else PurchaseButton=null;
            Footer(body,game);Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=scrollPosition;
        }
        void DrawDetails()
        {
            var detail=Details(body,"Skill details",476);var skill=FarmSkills.Nodes[selected];bool owned=FarmSkills.Has(game.Rules.Save,selected),unlocked=FarmSkills.Unlocked(game.Rules.Save,selected),affordable=game.Rules.Save.coins>=skill.Cost;
            Icon(detail,skill.Icon,new Vector2(-383,145),111);
            Text(detail,skill.Name,new Vector2(37,167),new Vector2(686,66),42,Cream);Close(detail,new Vector2(447,184),CloseDetails);
            Text(detail,owned?"BONUS ACTIF":unlocked?"BONUS PERMANENT":"À DÉBLOQUER",new Vector2(29,114),new Vector2(656,40),23,owned?Mint:Gold,body:true);
            Text(detail,skill.Description,new Vector2(0,24),new Vector2(894,126),28,Cream,body:true);
            Text(detail,owned?"Plus fort à chaque nouvelle partie !":unlocked?"L’achat ouvre les branches suivantes":"Requiert : "+FarmSkills.Nodes[skill.Parent].Name,new Vector2(0,-85),new Vector2(883,50),25,Muted,body:true);
            string action=owned?"Compétence acquise":!unlocked?"Branche verrouillée":affordable?"Acheter • "+skill.Cost+" pièces":"Il manque "+(skill.Cost-game.Rules.Save.coins)+" pièces";
            PurchaseButton=Button(detail,action,new Vector2(0,-173),new Vector2(902,107),BuySelected,unlocked&&!owned&&affordable&&!game.Rules.Active,0,"Mint",null,35);
        }
        static void Connection(Transform parent,Vector2 a,Vector2 b,bool open)
        {
            float side=b.x>=a.x?1:-1;
            if(Mathf.Abs(b.x-a.x)<1)
            {Vector2 exit=a+new Vector2(112,0),elbow=new Vector2(exit.x,b.y+121);Stroke(parent,a+new Vector2(83,0),exit,open);Stroke(parent,exit,elbow,open);Stroke(parent,elbow,b+new Vector2(0,84),open);}
            else Stroke(parent,a+new Vector2(side*84,-5),b+new Vector2(0,84),open);
        }
        static void Stroke(Transform p,Vector2 a,Vector2 b,bool open)
        {
            Vector2 d=b-a;var line=Art(p,"EnergyFill",(a+b)*.5f,new Vector2(d.magnitude,open?7:6),1,true);line.color=open?Color.white:new Color(.48f,.56f,.62f,.75f);line.preserveAspect=false;line.name="Connection";line.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }
    }
    public sealed class FarmSkillIcon:Image
    {
        string kind;public string Kind{get=>kind;set{kind=value;sprite=FarmMenuUI.Sprite(kind);preserveAspect=true;raycastTarget=false;}}
    }
}
