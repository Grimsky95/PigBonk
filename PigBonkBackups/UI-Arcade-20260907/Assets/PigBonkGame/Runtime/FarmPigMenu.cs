using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;

namespace PigBonk.Farm
{
    public sealed class FarmPigMenu:MonoBehaviour
    {
        FarmGame game;Text heading,description,status;RectTransform detail;FarmMenuPanel[] plaques;Image[] portraits;
        public ScrollRect ShelfScroll {get;private set;}
        public int Selected {get;private set;}=-1;
        public void Initialize(FarmGame owner)
        {
            game=owner;var body=Shell(transform,game,1,FarmPigCollection.Count(game.Rules.Save)+" / 16 DÉBLOQUÉS     ·     LA COLLECTION");
            ShelfScroll=Cabinet(body,6,340,128);var content=ShelfScroll.content;plaques=new FarmMenuPanel[16];portraits=new Image[16];
            for(int id=0;id<FarmPigCollection.Species.Length;id++)
            {
                int type=id;var species=FarmPigCollection.Species[id];bool unlocked=FarmPigCollection.Unlocked(game.Rules.Save,id),next=!unlocked&&FarmPigCollection.Unlocked(game.Rules.Save,id-1);
                var tile=Rect(content,"Species "+id,new Vector2((id%3-1)*310,-(id/3)*340-170),new Vector2(290,316),1);
                var face=tile.gameObject.AddComponent<Image>();face.color=Color.clear;var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>SelectSpecies(type));
                Panel(tile,"Contact shadow",new Vector2(0,-99),new Vector2(id==1?62:112,9),new Color(0,0,0,.22f),Color.clear,5);
                var art=Rect(tile,"Portrait",new Vector2(0,ShelfArtY(species.Asset,242,-100)),new Vector2(256,242)).gameObject.AddComponent<Image>();art.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);art.preserveAspect=true;art.raycastTarget=false;art.color=unlocked?Color.white:new Color(.045f,.049f,.065f);portraits[id]=art;
                string caption=unlocked?species.Name:next?"À DÉCOUVRIR":"?";
                Text(tile,caption,new Vector2(0,120),new Vector2(265,38),29,unlocked?Cream:Muted);
                if(unlocked||next)Progress(tile,unlocked?1:FarmPigCollection.Progress(game.Rules.Save,id)/100f,new Vector2(0,94),160,unlocked?Mint:Coral);
                string label=unlocked?"Débloqué":next?FarmPigCollection.Progress(game.Rules.Save,id)+" %":"Verrouillé";
                plaques[id]=Plaque(tile,label,new Vector2(0,-135),222,unlocked?Cream:Muted);
            }
            detail=Details(body,"Species details",280);
            heading=Text(detail,"",new Vector2(0,99),new Vector2(824,58),43,Cream);
            description=Text(detail,"",new Vector2(0,33),new Vector2(918,67),30,Muted);
            status=Text(detail,"",new Vector2(0,-59),new Vector2(924,78),32,Mint);
            Button(detail,"×",new Vector2(456,102),new Vector2(72,72),CloseDetails,true,0,true);
            detail.gameObject.SetActive(false);
            Footer(body,game);
        }
        void CloseDetails()
        {Selected=-1;detail.gameObject.SetActive(false);ShelfScroll.viewport.offsetMin=new Vector2(30,128);foreach(var plate in plaques){plate.Border=Edge;plate.BorderWidth=2;plate.color=new Color(.07f,.09f,.11f);plate.SetVerticesDirty();}}
        public void SelectSpecies(int type)
        {
            if(type<0||type>=FarmPigCollection.Species.Length)return;Selected=type;
            detail.gameObject.SetActive(true);ShelfScroll.viewport.offsetMin=new Vector2(30,426);
            for(int i=0;i<plaques.Length;i++){plaques[i].Border=i==type?Mint:Edge;plaques[i].BorderWidth=i==type?3:2;plaques[i].color=i==type?new Color(.10f,.22f,.21f):new Color(.07f,.09f,.11f);plaques[i].SetVerticesDirty();}
            var species=FarmPigCollection.Species[type];heading.text=species.Name;description.text=species.Description;
            if(FarmPigCollection.Unlocked(game.Rules.Save,type))status.text="Disponible en partie   ·   "+FarmPigCollection.Kills(game.Rules.Save,type)+" cassés";
            else status.text="Casse 100 « "+FarmPigCollection.Species[type-1].Name+" »\n"+FarmPigCollection.Progress(game.Rules.Save,type)+" / 100   ·   "+FarmPigCollection.Progress(game.Rules.Save,type)+" %";
        }
    }
}
