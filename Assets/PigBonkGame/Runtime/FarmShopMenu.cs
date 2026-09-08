using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;
namespace PigBonk.Farm
{
    public sealed class FarmShopMenu:MonoBehaviour
    {
        FarmGame game;RectTransform body,target;bool decor;int selected=-1;float scroll=1;
        public Button ActionButton{get;private set;}public ScrollRect Shelves{get;private set;}
        public void Initialize(FarmGame owner){game=owner;Draw();}
        public void SelectItem(bool isDecor,int id){if(id<0||id>=6)return;scroll=Shelves.verticalNormalizedPosition;decor=isDecor;selected=id;Draw();}
        public void Purchase(){if(selected<0||!(decor?game.Rules.BuyDecor(selected):game.Rules.Equip(selected)))return;game.Persist();game.RefreshDecor();if(!decor)game.EquipVisual();scroll=Shelves.verticalNormalizedPosition;Draw();Celebrate(ActionButton.transform,Vector2.zero);}
        void CloseDetails(){scroll=Shelves.verticalNormalizedPosition;selected=-1;Draw();}
        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Shell(transform,game,2,"");
            Text(body,"MARTEAUX",new Vector2(-249,-327),new Vector2(435,44),27,Muted,1);
            Text(body,"OBJETS & BONUS",new Vector2(249,-327),new Vector2(435,44),27,Muted,1);
            Shelves=Cabinet(body,6,326,148,true);
            for(int row=0;row<6;row++)for(int col=0;col<2;col++)
            {
                int id=row;bool isDecor=col==1;bool has=isDecor?game.Rules.HasDecor(id):(game.Rules.Save.owned&(1<<id))!=0,equipped=!isDecor&&game.Rules.Save.equipped==id;
                var tile=Rect(Shelves.content,(isDecor?"Decor ":"Hammer ")+id,new Vector2(col==0?-248:248,-row*326-153),new Vector2(476,304),1);
                var hit=tile.gameObject.AddComponent<Image>();hit.color=Color.clear;var b=tile.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>SelectItem(isDecor,id));tile.gameObject.AddComponent<FarmButtonFeel>();
                if(selected==id&&decor==isDecor){target=tile;var glow=Art(tile,"glow",new Vector2(0,5),new Vector2(433,267));glow.color=new Color(.8f,.48f,.1f,.25f);}
                Text(tile,isDecor?FarmDecor.Items[id].Name:FarmRules.Hammers[id].Name,new Vector2(0,118),new Vector2(428,50),29,has?Cream:Muted);
                string asset=isDecor?FarmDecor.Items[id].Asset:FarmRules.Hammers[id].Asset;
                var image=Rect(tile,"Item preview",new Vector2(0,10),new Vector2(417,219)).gameObject.AddComponent<RawImage>();image.texture=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+asset+(has?"":"_Gray"));image.raycastTarget=false;image.color=has?Color.white:new Color(.46f,.44f,.41f);
                var plaque=Frame(tile,"Price plaque",new Vector2(0,-119),new Vector2(333,66),equipped?"Mint":"Blue");
                string caption=equipped?"Équipé":has?"Déjà acheté":"$"+(isDecor?FarmDecor.Items[id].Price:FarmRules.Hammers[id].Price).ToString("N0");
                Text(plaque.transform,caption,new Vector2(0,3),new Vector2(307,48),29,equipped?Cream:Mint);
            }
            Footer(body,game);Canvas.ForceUpdateCanvases();Shelves.verticalNormalizedPosition=scroll;Canvas.ForceUpdateCanvases();
            if(selected>=0)DrawDetails();else ActionButton=null;
        }
        void DrawDetails()
        {
            bool has=decor?game.Rules.HasDecor(selected):(game.Rules.Save.owned&(1<<selected))!=0,equipped=!decor&&game.Rules.Save.equipped==selected;
            var d=Popup(body,target,"Shop item details",decor?426:610,760);
            float top=decor?151:243;
            Text(d,decor?FarmDecor.Items[selected].Name:FarmRules.Hammers[selected].Name,new Vector2(-18,top),new Vector2(614,62),39,Mint);Close(d,new Vector2(330,top+10),CloseDetails);
            Divider(d,new Vector2(0,top-46),680,new Color(.29f,.22f,.14f));
            if(decor)
            {
                Text(d,FarmDecor.Items[selected].Bonus,new Vector2(0,33),new Vector2(661,119),31,Cream,body:true);
                Text(d,"Sur la table · Bonus permanent",new Vector2(0,-73),new Vector2(659,47),24,Muted,body:true);
            }
            else
            {
                Text(d,"CARACTÉRISTIQUES DE BASE",new Vector2(0,163),new Vector2(660,35),23,Muted,body:true);
                var h=FarmRules.Hammers[selected];
                string[] labels={"Vitesse d’attaque","Dégâts","Chance de critique","Zone d’impact"},icons={"speed","hammer","critical","impact"},values={h.AttackRate.ToString("0.##")+" coups/s",h.Damage.ToString(),h.Critical.ToString("P0"),"Ø "+(h.ImpactRadius*200).ToString("0")+" cm"};
                for(int i=0;i<4;i++)
                {
                    float y=105-i*62;Icon(d,icons[i],new Vector2(-310,y),35);
                    Text(d,labels[i],new Vector2(-100,y),new Vector2(345,48),26,Muted,alignment:TextAnchor.MiddleLeft,body:true);
                    Text(d,values[i],new Vector2(218,y),new Vector2(211,48),31,Cream,alignment:TextAnchor.MiddleRight);
                }
                Text(d,h.Cost+" endurance par frappe · Hors bonus",new Vector2(0,-157),new Vector2(661,44),23,Muted,body:true);
            }
            int price=decor?FarmDecor.Items[selected].Price:FarmRules.Hammers[selected].Price;
            bool can=!game.Rules.Active&&!equipped&&(!decor||!has)&&(has||game.Rules.Save.coins>=price);
            string label=equipped?"Équipé":decor&&has?"Déjà acheté":has?"Équiper":game.Rules.Save.coins>=price?"Acheter · $"+price.ToString("N0"):"$"+price.ToString("N0")+" · Solde insuffisant";
            ActionButton=Button(d,label,new Vector2(0,decor?-151:-244),new Vector2(674,90),Purchase,can,0,"Mint",null,31);
        }
    }
}
