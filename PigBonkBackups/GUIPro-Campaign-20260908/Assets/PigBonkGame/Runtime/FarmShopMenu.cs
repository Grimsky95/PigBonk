using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;

namespace PigBonk.Farm
{
    public sealed class FarmShopMenu:MonoBehaviour
    {
        FarmGame game;RectTransform body;bool decor;int selected=-1;float scroll=1;
        public Button ActionButton{get;private set;}public ScrollRect Shelves{get;private set;}
        public void Initialize(FarmGame owner){game=owner;Draw();}
        public void SelectItem(bool isDecor,int id){if(id<0||id>=6)return;scroll=Shelves.verticalNormalizedPosition;decor=isDecor;selected=id;Draw();}
        public void Purchase()
        {if(selected<0||!(decor?game.Rules.BuyDecor(selected):game.Rules.Equip(selected)))return;game.Persist();game.RefreshDecor();if(!decor)game.EquipVisual();scroll=Shelves.verticalNormalizedPosition;Draw();Celebrate(ActionButton.transform,Vector2.zero);}
        void CloseDetails(){scroll=Shelves.verticalNormalizedPosition;selected=-1;Draw();}
        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Shell(transform,game,2,"");
            Text(body,"MARTEAUX",new Vector2(-248,-407),new Vector2(430,46),30,Cream,1);Text(body,"DÉCORATIONS",new Vector2(248,-407),new Vector2(430,46),30,Cream,1);
            Shelves=Cabinet(body,6,362,selected<0?172:662,true);
            for(int row=0;row<6;row++)for(int column=0;column<2;column++)
            {
                int id=row;bool isDecor=column==1;bool owned=isDecor?game.Rules.HasDecor(id):(game.Rules.Save.owned&(1<<id))!=0;bool equipped=!isDecor&&game.Rules.Save.equipped==id;
                bool chosen=selected==id&&decor==isDecor;
                var tile=Frame(Shelves.content,(isDecor?"Decor ":"Hammer ")+id,new Vector2(column==0?-247:247,-row*362-172),new Vector2(470,332),chosen?"Coral":equipped?"Mint":owned?"Blue":"Locked",1);
                tile.raycastTarget=true;var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=tile;button.transition=Selectable.Transition.None;button.onClick.AddListener(()=>SelectItem(isDecor,id));tile.gameObject.AddComponent<FarmButtonFeel>();
                string asset=isDecor?FarmDecor.Items[id].Asset:FarmRules.Hammers[id].Asset;
                Text(tile.transform,isDecor?FarmDecor.Items[id].Name:FarmRules.Hammers[id].Name,new Vector2(0,111),new Vector2(412,64),31,Cream);
                var art=Rect(tile.transform,"Item preview",new Vector2(0,0),new Vector2(410,249)).gameObject.AddComponent<RawImage>();art.texture=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+asset+(owned?"":"_Gray"));art.raycastTarget=false;
                string caption=equipped?"Équipé":owned?"Déjà acheté":(isDecor?FarmDecor.Items[id].Price:FarmRules.Hammers[id].Price).ToString("N0");
                if(!owned)Icon(tile.transform,"coin",new Vector2(-120,-121),45);else if(equipped)Icon(tile.transform,"check",new Vector2(-95,-121),37);
                Text(tile.transform,caption,new Vector2(owned?10:26,-121),new Vector2(365,47),31,owned?Cream:Gold);
            }
            if(selected>=0)DrawDetails();else ActionButton=null;
            Footer(body,game);Canvas.ForceUpdateCanvases();Shelves.verticalNormalizedPosition=scroll;
        }
        void DrawDetails()
        {
            var detail=Details(body,"Shop item details",476);bool has=decor?game.Rules.HasDecor(selected):(game.Rules.Save.owned&(1<<selected))!=0;bool equippedNow=!decor&&game.Rules.Save.equipped==selected;
            Text(detail,decor?FarmDecor.Items[selected].Name:FarmRules.Hammers[selected].Name,new Vector2(0,172),new Vector2(816,73),43,Cream);
            Close(detail,new Vector2(447,184),CloseDetails);
            if(decor)
            {
                Icon(detail,"spark",new Vector2(-386,45),88);
                Text(detail,FarmDecor.Items[selected].Bonus,new Vector2(38,61),new Vector2(730,112),33,Mint);
                Text(detail,"Posé sur ta table • Bonus permanent",new Vector2(0,-47),new Vector2(906,48),26,Muted,body:true);
            }
            else
            {
                var h=FarmRules.Hammers[selected];Text(detail,"CARACTÉRISTIQUES DE BASE",new Vector2(0,113),new Vector2(820,38),24,Muted,body:true);
                string[] values={h.AttackRate.ToString("0.##")+" /s",h.Damage.ToString(),h.Critical.ToString("P0"),"Ø "+(h.ImpactRadius*200).ToString("0")+" cm"};string[] labels={"Vitesse","Dégâts","Critique","Impact"},icons={"efficiency","hammer","critical","impact"};
                for(int i=0;i<4;i++)
                {
                    float x=(i-1.5f)*228;Icon(detail,icons[i],new Vector2(x,54),61);
                    Text(detail,values[i],new Vector2(x,-1),new Vector2(213,49),37,Cream);
                    Text(detail,labels[i],new Vector2(x,-47),new Vector2(213,38),25,Muted,body:true);
                }
                Text(detail,h.Cost+" endurance par frappe",new Vector2(0,-94),new Vector2(810,36),23,Muted,body:true);
            }
            int price=decor?FarmDecor.Items[selected].Price:FarmRules.Hammers[selected].Price;bool can=!game.Rules.Active&&!equippedNow&&(!decor||!has)&&(has||game.Rules.Save.coins>=price);
            string label=equippedNow?"Équipé":decor&&has?"Déjà acheté":has?"Équiper":game.Rules.Save.coins<price?"Il manque "+(price-game.Rules.Save.coins).ToString("N0")+" pièces":"Acheter • "+price.ToString("N0")+" pièces";
            ActionButton=Button(detail,label,new Vector2(0,-173),new Vector2(902,107),Purchase,can,0,"Mint",null,36);
        }
    }
}
