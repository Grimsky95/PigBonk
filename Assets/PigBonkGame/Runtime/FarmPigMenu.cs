using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;
namespace PigBonk.Farm
{
    public sealed class FarmPigMenu:MonoBehaviour
    {
        FarmGame game;RectTransform body,detail;RectTransform[] tiles=new RectTransform[16];
        public ScrollRect ShelfScroll{get;private set;}public int Selected{get;private set;}=-1;
        public void Initialize(FarmGame owner)
        {
            game=owner;body=Shell(transform,game,1,FarmPigCollection.Count(game.Rules.Save)+" / 16 espèces découvertes");
            ShelfScroll=Cabinet(body,6,348,148);
            for(int id=0;id<16;id++)
            {
                int type=id;var s=FarmPigCollection.Species[id];bool has=FarmPigCollection.Unlocked(game.Rules.Save,id),next=!has&&FarmPigCollection.Unlocked(game.Rules.Save,id-1);
                var tile=Rect(ShelfScroll.content,"Species "+id,new Vector2((id%3-1)*324,-(id/3)*348-165),new Vector2(314,320),1);tiles[id]=tile;
                var hit=tile.gameObject.AddComponent<Image>();hit.color=Color.clear;var b=tile.gameObject.AddComponent<Button>();b.targetGraphic=hit;b.transition=Selectable.Transition.None;b.onClick.AddListener(()=>SelectSpecies(type));tile.gameObject.AddComponent<FarmButtonFeel>();
                Text(tile,has||next?s.Name:"???",new Vector2(0,121),new Vector2(290,50),29,has?Cream:Muted);
                if(has){var progress=Progress(tile,Mathf.Min(100,FarmPigCollection.Kills(game.Rules.Save,id))/100f,new Vector2(0,88),180,9);progress.color=Green;}
                var image=Rect(tile,"Portrait",new Vector2(0,-5),new Vector2(290,249)).gameObject.AddComponent<Image>();image.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+s.Asset);image.preserveAspect=true;image.raycastTarget=false;image.color=has?Color.white:new Color(.065f,.06f,.057f);
                var plaque=Frame(tile,"Collection plaque",new Vector2(0,-132),new Vector2(269,59),next?"Mint":"Blue");
                Text(plaque.transform,has?"Débloqué":next?FarmPigCollection.Progress(game.Rules.Save,id)+" %":"Verrouillé",new Vector2(0,2),new Vector2(250,43),27,has?Mint:Muted);
                if(next)Progress(tile,FarmPigCollection.Progress(game.Rules.Save,id)/100f,new Vector2(0,-96),174,9);
            }
            Footer(body,game);
        }
        void CloseDetails(){Selected=-1;if(detail!=null){detail.gameObject.SetActive(false);Destroy(detail.gameObject);}}
        public void SelectSpecies(int type)
        {
            if(type<0||type>=16)return;CloseDetails();Selected=type;bool has=FarmPigCollection.Unlocked(game.Rules.Save,type);var species=FarmPigCollection.Species[type];
            detail=Popup(body,tiles[type],"Species details",532,752);
            Text(detail,species.Name,new Vector2(-16,201),new Vector2(610,63),40,Mint);Close(detail,new Vector2(322,216),CloseDetails);
            var art=Rect(detail,"Selected pig",new Vector2(-238,54),new Vector2(232,232)).gameObject.AddComponent<Image>();art.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);art.preserveAspect=true;art.raycastTarget=false;art.color=has?Color.white:new Color(.21f,.19f,.17f);
            Text(detail,species.Description,new Vector2(112,83),new Vector2(410,122),27,Cream,body:true);
            Text(detail,"Résistance ×"+species.Health.ToString("0.##")+"\nButin ×"+species.Reward.ToString("0.##"),new Vector2(112,-12),new Vector2(410,87),27,Mint,body:true);
            var fill=Progress(detail,has?1:FarmPigCollection.Progress(game.Rules.Save,type)/100f,new Vector2(0,-98),640,18);fill.color=has?Green:Gold;
            Text(detail,has?"Disponible en partie\n"+FarmPigCollection.Kills(game.Rules.Save,type)+" cochons cassés":"Casse 100 « "+FarmPigCollection.Species[type-1].Name+" »\n"+FarmPigCollection.Progress(game.Rules.Save,type)+" / 100",new Vector2(0,-178),new Vector2(649,100),28,Cream,body:true);
        }
    }
}
