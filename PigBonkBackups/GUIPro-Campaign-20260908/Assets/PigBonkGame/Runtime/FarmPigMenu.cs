using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;

namespace PigBonk.Farm
{
    public sealed class FarmPigMenu:MonoBehaviour
    {
        FarmGame game;Text heading,description,status;RectTransform detail;Image[] frames;string[] styles;Image detailPortrait;Image progressFill;
        public ScrollRect ShelfScroll{get;private set;}
        public int Selected{get;private set;}=-1;
        public void Initialize(FarmGame owner)
        {
            game=owner;var body=Shell(transform,game,1,FarmPigCollection.Count(game.Rules.Save)+" / 16 découverts  •  Casse-les pour agrandir la bande !");
            ShelfScroll=Cabinet(body,6,372,172);var content=ShelfScroll.content;frames=new Image[16];styles=new string[16];
            for(int id=0;id<FarmPigCollection.Species.Length;id++)
            {
                int type=id;var species=FarmPigCollection.Species[id];bool unlocked=FarmPigCollection.Unlocked(game.Rules.Save,id),next=!unlocked&&FarmPigCollection.Unlocked(game.Rules.Save,id-1);
                styles[id]=unlocked?"Mint":next?"Coral":"Locked";
                var tile=Frame(content,"Species "+id,new Vector2((id%3-1)*324,-(id/3)*372-177),new Vector2(310,342),styles[id],1);frames[id]=tile;
                tile.raycastTarget=true;var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=tile;button.transition=Selectable.Transition.None;button.onClick.AddListener(()=>SelectSpecies(type));tile.gameObject.AddComponent<FarmButtonFeel>();
                string name=unlocked||next?species.Name:"À découvrir";
                Text(tile.transform,name,new Vector2(0,112),new Vector2(266,58),31,unlocked||next?Cream:Muted);
                var art=Rect(tile.transform,"Portrait",new Vector2(0,5),new Vector2(292,278)).gameObject.AddComponent<Image>();art.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);art.preserveAspect=true;art.raycastTarget=false;art.color=unlocked?Color.white:new Color(.19f,.24f,.32f);
                if(!unlocked)Icon(tile.transform,"lock",new Vector2(105,-55),44);
                if(next){Progress(tile.transform,FarmPigCollection.Progress(game.Rules.Save,id)/100f,new Vector2(0,-92),226,15);}
                else if(unlocked)Icon(tile.transform,"check",new Vector2(-106,-119),36);
                Text(tile.transform,unlocked?"Débloqué":next?FarmPigCollection.Progress(game.Rules.Save,id)+" %":"Verrouillé",new Vector2(unlocked?8:0,-120),new Vector2(254,41),28,unlocked?Cream:Muted);
            }
            detail=Details(body,"Species details",412);
            var artDetail=Rect(detail,"Selected pig",new Vector2(-364,100),new Vector2(196,196));detailPortrait=artDetail.gameObject.AddComponent<Image>();detailPortrait.preserveAspect=true;detailPortrait.raycastTarget=false;
            heading=Text(detail,"",new Vector2(64,134),new Vector2(604,66),44,Cream);
            description=Text(detail,"",new Vector2(71,54),new Vector2(626,98),26,Muted,body:true);
            progressFill=Progress(detail,0,new Vector2(0,-48),858,23);
            status=Text(detail,"",new Vector2(0,-126),new Vector2(894,100),28,Cream,body:true);
            Close(detail,new Vector2(447,154),CloseDetails);detail.gameObject.SetActive(false);Footer(body,game);
        }
        void CloseDetails()
        {Selected=-1;detail.gameObject.SetActive(false);ShelfScroll.viewport.offsetMin=new Vector2(34,172);for(int i=0;i<frames.Length;i++)frames[i].sprite=Sprite("Frame"+styles[i]);}
        public void SelectSpecies(int type)
        {
            if(type<0||type>=FarmPigCollection.Species.Length)return;Selected=type;
            detail.gameObject.SetActive(true);ShelfScroll.viewport.offsetMin=new Vector2(34,596);
            for(int i=0;i<frames.Length;i++)frames[i].sprite=Sprite("Frame"+(i==type?"Coral":styles[i]));
            var species=FarmPigCollection.Species[type];heading.text=species.Name;description.text=species.Description;
            bool unlocked=FarmPigCollection.Unlocked(game.Rules.Save,type);
            detailPortrait.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);detailPortrait.color=unlocked?Color.white:new Color(.24f,.29f,.37f);
            progressFill.fillAmount=unlocked?1:FarmPigCollection.Progress(game.Rules.Save,type)/100f;
            status.text=unlocked?"Dans la bande !  •  Disponible en partie\n"+FarmPigCollection.Kills(game.Rules.Save,type)+" cochons cassés":"Casse 100 « "+FarmPigCollection.Species[type-1].Name+" »\n"+FarmPigCollection.Progress(game.Rules.Save,type)+" / 100  •  "+FarmPigCollection.Progress(game.Rules.Save,type)+" %";
        }
    }
}
