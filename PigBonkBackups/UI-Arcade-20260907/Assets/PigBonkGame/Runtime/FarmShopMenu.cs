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
        {if(selected<0||!(decor?game.Rules.BuyDecor(selected):game.Rules.Equip(selected)))return;game.Persist();game.RefreshDecor();if(!decor)game.EquipVisual();scroll=Shelves.verticalNormalizedPosition;Draw();}
        void CloseDetails(){scroll=Shelves.verticalNormalizedPosition;selected=-1;Draw();}
        void Draw()
        {
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Shell(transform,game,2,"");
            Text(body,"MARTEAUX",new Vector2(-247,-251),new Vector2(440,47),29,Muted,1);Text(body,"DÉCORATIONS",new Vector2(247,-251),new Vector2(440,47),29,Muted,1);
            Shelves=Cabinet(body,6,320,selected<0?128:498,true);
            for(int row=0;row<6;row++)for(int column=0;column<2;column++)
            {
                int id=row;bool isDecor=column==1;bool owned=isDecor?game.Rules.HasDecor(id):(game.Rules.Save.owned&(1<<id))!=0;bool equipped=!isDecor&&game.Rules.Save.equipped==id;
                var tile=Rect(Shelves.content,(isDecor?"Decor ":"Hammer ")+id,new Vector2(column==0?-245:245,-row*320-151),new Vector2(440,306),1);
                var face=tile.gameObject.AddComponent<Image>();face.color=Color.clear;var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>SelectItem(isDecor,id));
                string asset=isDecor?FarmDecor.Items[id].Asset:FarmRules.Hammers[id].Asset;
                Text(tile,isDecor?FarmDecor.Items[id].Name:FarmRules.Hammers[id].Name,new Vector2(0,110),new Vector2(417,42),30,owned?Cream:Muted);
                Panel(tile,"Contact shadow",new Vector2(0,-98),new Vector2(isDecor?105:210,9),new Color(0,0,0,.19f),Color.clear,5);
                var art=Rect(tile,"Item preview",new Vector2(0,ShelfArtY(asset,224,-99)),new Vector2(384,224)).gameObject.AddComponent<RawImage>();art.texture=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+asset+(owned?"":"_Gray"));art.raycastTarget=false;
                var plate=Plaque(tile,equipped?"Équipé":owned?"Déjà acheté":(isDecor?FarmDecor.Items[id].Price:FarmRules.Hammers[id].Price).ToString("N0")+" pièces",new Vector2(0,-134),292,owned?Mint:Cream);
                if(decor==isDecor&&selected==id){plate.Border=Mint;plate.BorderWidth=3;plate.color=new Color(.10f,.22f,.21f);}
            }
            if(selected<0){ActionButton=null;Footer(body,game);Canvas.ForceUpdateCanvases();Shelves.verticalNormalizedPosition=scroll;return;}
            var detail=Details(body,"Shop item details",352);bool has=decor?game.Rules.HasDecor(selected):(game.Rules.Save.owned&(1<<selected))!=0;bool equippedNow=!decor&&game.Rules.Save.equipped==selected;
            Text(detail,decor?FarmDecor.Items[selected].Name:FarmRules.Hammers[selected].Name,new Vector2(0,127),new Vector2(824,58),45,Cream);
            Button(detail,"×",new Vector2(456,127),new Vector2(72,72),CloseDetails,true,0,true);
            if(decor)
            {Text(detail,FarmDecor.Items[selected].Bonus,new Vector2(0,53),new Vector2(920,84),33,Mint);Text(detail,"Sur la table après achat · Bonus permanent",new Vector2(0,-24),new Vector2(920,42),28,Muted);}
            else
            {
                var h=FarmRules.Hammers[selected];Text(detail,"CARACTÉRISTIQUES DE BASE",new Vector2(0,80),new Vector2(940,35),24,Muted);
                string[] values={h.AttackRate.ToString("0.##")+" /s",h.Damage.ToString(),h.Critical.ToString("P0"),"Ø "+(h.ImpactRadius*200).ToString("0")+" cm"};string[] names={"Vitesse","Dégâts","Critique","Impact"};
                for(int i=0;i<4;i++){float x=(i-1.5f)*232;Text(detail,values[i],new Vector2(x,31),new Vector2(224,51),40,Cream);Text(detail,names[i],new Vector2(x,-14),new Vector2(224,35),26,Muted);}
                Text(detail,h.Cost+" endurance par frappe",new Vector2(0,-57),new Vector2(910,35),25,Muted);
            }
            int price=decor?FarmDecor.Items[selected].Price:FarmRules.Hammers[selected].Price;bool can=!game.Rules.Active&&!equippedNow&&(!decor||!has)&&(has||game.Rules.Save.coins>=price);
            string label=equippedNow?"Équipé":decor&&has?"Déjà acheté":has?"Équiper":game.Rules.Save.coins<price?"Il manque "+(price-game.Rules.Save.coins)+" pièces":"Acheter  ·  "+price.ToString("N0")+" pièces";
            ActionButton=Button(detail,label,new Vector2(0,-124),new Vector2(900,76),Purchase,can);
            Footer(body,game);Canvas.ForceUpdateCanvases();Shelves.verticalNormalizedPosition=scroll;
        }
    }
}
