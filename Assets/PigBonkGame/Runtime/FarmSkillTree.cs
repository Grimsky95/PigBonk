using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;
namespace PigBonk.Farm
{
    public sealed class FarmSkillTree:MonoBehaviour
    {
        static readonly Vector2[] Positions={new Vector2(0,-120),new Vector2(-228,-424),new Vector2(228,-424),new Vector2(-348,-728),new Vector2(-116,-728),new Vector2(116,-728),new Vector2(348,-728),new Vector2(-348,-1032),new Vector2(-116,-1032),new Vector2(116,-1032)};
        static readonly string[] Names={"Dégâts","Impact","Endurance","Critique","Dégâts II","Au départ","Économie","Critique II","Pièces","Capacité"};
        FarmGame game;RectTransform body;RectTransform[] nodes=new RectTransform[10];int selected=-1;float scrollPosition=1;ScrollRect scroll;
        public int Selected=>selected;public Button PurchaseButton{get;private set;}
        public void Initialize(FarmGame owner){game=owner;Draw();}
        public void SelectNode(int id){if(id<0||id>=10)return;SaveScroll();selected=id;Draw();}
        public void BuySelected(){if(selected>=0&&game.Rules.BuySkill(selected)){game.Persist();SaveScroll();Draw();Celebrate(PurchaseButton.transform,Vector2.zero);}}
        void SaveScroll(){if(scroll!=null)scrollPosition=scroll.verticalNormalizedPosition;}
        void CloseDetails(){SaveScroll();selected=-1;Draw();}
        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Shell(transform,game,0,FarmSkills.Count(game.Rules.Save)+" / 10 talents acquis");
            var viewport=Rect(body,"Tree viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(30,150);viewport.offsetMax=new Vector2(-30,-368);
            viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();
            var graph=Rect(viewport,"Branches",Vector2.zero,new Vector2(0,1248),1);graph.anchorMin=new Vector2(0,1);graph.anchorMax=new Vector2(1,1);graph.pivot=new Vector2(.5f,1);
            scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=graph;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            foreach(var n in FarmSkills.Nodes)if(n.Parent>=0)Connection(graph,Positions[n.Parent],Positions[n.Id],game.Rules.HasSkill(n.Parent));
            foreach(var n in FarmSkills.Nodes)
            {
                int id=n.Id;bool has=game.Rules.HasSkill(id),available=FarmSkills.Unlocked(game.Rules.Save,id);
                if(available&&!has){var glow=Art(graph,"glow",Positions[id],new Vector2(244,244),1);glow.color=new Color(.9f,.58f,.18f,.25f);}
                var face=Frame(graph,"Skill "+id,Positions[id],new Vector2(157,157),selected==id?"Coral":has?"Mint":available?"Blue":"Locked",1);nodes[id]=face.rectTransform;
                face.raycastTarget=true;var b=face.gameObject.AddComponent<Button>();b.targetGraphic=face;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>SelectNode(id));face.gameObject.AddComponent<FarmButtonFeel>();
                var icon=Rect(face.transform,"Icon",new Vector2(0,3),new Vector2(90,90)).gameObject.AddComponent<FarmSkillIcon>();icon.Kind=n.Icon;icon.color=has?Cream:available?Gold:Muted*.58f;
                if(has)Icon(face.transform,"check",new Vector2(61,-55),27);
                if(!available)Icon(face.transform,"lock",new Vector2(59,-55),24).color=Muted;
                Text(graph,Names[id],Positions[id]+new Vector2(0,-111),new Vector2(216,48),28,Cream,1);
                Text(graph,has?"Acquis":available?"$"+n.Cost:"Verrouillé",Positions[id]+new Vector2(0,-155),new Vector2(216,36),25,has?Mint:available?Gold:Muted,1,body:true);
            }
            Footer(body,game);Canvas.ForceUpdateCanvases();scroll.verticalNormalizedPosition=scrollPosition;Canvas.ForceUpdateCanvases();
            if(selected>=0)DrawDetails();else PurchaseButton=null;
        }
        string StatValue(FarmRules r,int id)
        {
            switch(id){case 0:case 4:return r.Damage.ToString();case 1:return "+"+((r.ImpactAreaMultiplier-1)*100).ToString("0")+" %";
                case 2:return r.Capacity.ToString();case 3:case 7:return r.CritChance.ToString("P0");case 5:return r.InitialPopulation.ToString();
                case 6:return r.StrikeCost.ToString("0.##");case 8:return "×"+r.Income.ToString("0.##");default:return r.MaxPopulation.ToString();}
        }
        void DrawDetails()
        {
            var n=FarmSkills.Nodes[selected];bool has=game.Rules.HasSkill(selected),unlocked=FarmSkills.Unlocked(game.Rules.Save,selected),can=unlocked&&!has&&game.Rules.Save.coins>=n.Cost;
            var d=Popup(body,nodes[selected],"Skill details",456,714);
            Text(d,n.Name,new Vector2(-14,164),new Vector2(578,66),38,Mint);Close(d,new Vector2(307,180),CloseDetails);
            Divider(d,new Vector2(0,113),650,new Color(.29f,.22f,.14f));
            Text(d,n.Description,new Vector2(0,54),new Vector2(632,101),27,Cream,body:true);
            var after=new FarmRules(JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(game.Rules.Save)));after.Save.skillNodes|=1<<selected;
            Text(d,Names[selected],new Vector2(-169,-38),new Vector2(278,47),26,Muted,alignment:TextAnchor.MiddleLeft,body:true);
            Text(d,has?StatValue(game.Rules,selected):StatValue(game.Rules,selected)+"  →  "+StatValue(after,selected),new Vector2(139,-38),new Vector2(318,47),31,Cream,alignment:TextAnchor.MiddleRight);
            Text(d,has?"Bonus permanent actif":unlocked?"Débloque les talents reliés":"Requiert : "+FarmSkills.Nodes[n.Parent].Name,new Vector2(0,-98),new Vector2(640,44),23,Muted,body:true);
            string label=has?"Déjà acquis":!unlocked?"Verrouillé":can?"Acheter · $"+n.Cost:"$"+n.Cost+" · Solde insuffisant";
            PurchaseButton=Button(d,label,new Vector2(0,-166),new Vector2(634,89),BuySelected,can,0,"Mint",null,30);
        }
        static void Connection(Transform p,Vector2 a,Vector2 b,bool open)
        {
            Vector2 from=a+new Vector2(0,-76),to=b+new Vector2(0,78),knee=new Vector2(a.x,(a.y+b.y)*.5f);
            if(Mathf.Abs(a.x-b.x)<1){knee.x+=110;from=a+new Vector2(76,0);}
            Stroke(p,from,knee,open);Stroke(p,knee,to,open);
        }
        static void Stroke(Transform p,Vector2 a,Vector2 b,bool open){var delta=b-a;var line=Art(p,"square",(a+b)*.5f,new Vector2(delta.magnitude,open?4:3),1);line.preserveAspect=false;line.color=open?Gold:new Color(.31f,.25f,.18f);line.name="Connection";line.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);}
    }
    public sealed class FarmSkillIcon:Image
    {
        string kind;public string Kind{get=>kind;set{kind=value;sprite=FarmMenuUI.Sprite(kind);preserveAspect=true;raycastTarget=false;}}
    }
}
