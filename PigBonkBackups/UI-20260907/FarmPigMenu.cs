using UnityEngine;
using UnityEngine.UI;

namespace PigBonk.Farm
{
    public sealed class FarmPigMenu : MonoBehaviour
    {
        static readonly Color Cream=new Color(.96f,.91f,.79f),Mint=new Color(.37f,.87f,.74f),Muted=new Color(.58f,.56f,.53f);
        FarmGame game;RectTransform detail;Text heading,description,status;Image progress;
        public ScrollRect ShelfScroll {get;private set;}
        public int Selected {get;private set;}
        public void Initialize(FarmGame owner)
        {
            game=owner;var root=(RectTransform)transform;var bg=gameObject.AddComponent<Image>();bg.color=new Color(.035f,.028f,.03f);
            Label(root,"L’ATELIER  /  COLLECTION",new Vector2(0,-67),new Vector2(950,40),25,Muted,true);
            Label(root,"LES COCHONS",new Vector2(0,-132),new Vector2(1000,80),52,Cream,true);
            Label(root,FarmPigCollection.Count(game.Rules.Save)+" / "+FarmPigCollection.Species.Length+" ESPÈCES DÉBLOQUÉES",new Vector2(0,-211),new Vector2(970,44),29,Mint,true);
            Label(root,"Fais glisser l’étagère pour explorer la collection.",new Vector2(0,-265),new Vector2(970,44),25,Muted,true);

            var viewport=Rect(root,"Collection viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(35,510);viewport.offsetMax=new Vector2(-35,-305);
            var cabinet=viewport.gameObject.AddComponent<RawImage>();cabinet.texture=Resources.Load<Texture2D>("PigBonkGame/Textures/Walnut");cabinet.color=new Color(.27f,.20f,.17f);cabinet.uvRect=new Rect(0,0,2,3);viewport.gameObject.AddComponent<RectMask2D>();
            var content=Rect(viewport,"Shelves",Vector2.zero,new Vector2(0,Mathf.CeilToInt(FarmPigCollection.Species.Length/3f)*325+25));content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            ShelfScroll=viewport.gameObject.AddComponent<ScrollRect>();ShelfScroll.viewport=viewport;ShelfScroll.content=content;ShelfScroll.horizontal=false;ShelfScroll.vertical=true;ShelfScroll.movementType=ScrollRect.MovementType.Clamped;ShelfScroll.scrollSensitivity=45;
            for(int row=0;row<Mathf.CeilToInt(FarmPigCollection.Species.Length/3f);row++)
            {
                var wood=Rect(content,"Walnut shelf "+row,new Vector2(0,-row*325-294),new Vector2(1020,24),top:true);var grain=wood.gameObject.AddComponent<RawImage>();grain.texture=cabinet.texture;grain.color=new Color(.64f,.43f,.28f);grain.uvRect=new Rect(0,0,2,.12f);grain.raycastTarget=false;
                var lip=Rect(wood,"Shelf lip",new Vector2(0,-12),new Vector2(1020,7));lip.gameObject.AddComponent<Image>().color=new Color(.14f,.082f,.051f);
                for(int side=-1;side<=1;side+=2){var rail=Rect(content,"Cabinet rail",new Vector2(side*493,-row*325-150),new Vector2(20,325),top:true);rail.gameObject.AddComponent<Image>().color=new Color(.20f,.125f,.075f);}
            }
            for(int id=0;id<FarmPigCollection.Species.Length;id++)
            {
                int type=id;bool unlocked=FarmPigCollection.Unlocked(game.Rules.Save,id);var species=FarmPigCollection.Species[id];
                var card=Rect(content,"Species "+id,new Vector2((id%3-1)*320,-(id/3)*325-140),new Vector2(285,280),top:true);
                var hitbox=card.gameObject.AddComponent<Image>();hitbox.color=Color.clear;
                var button=card.gameObject.AddComponent<Button>();button.targetGraphic=hitbox;button.onClick.AddListener(()=>SelectSpecies(type));
                var portrait=Rect(card,"Portrait",new Vector2(0,29),new Vector2(253,225)).gameObject.AddComponent<Image>();portrait.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);portrait.preserveAspect=true;portrait.raycastTarget=false;portrait.color=unlocked?Color.white:new Color(.035f,.028f,.037f);
                Label(card,species.Name,new Vector2(0,-92),new Vector2(284,40),25,unlocked?Cream:Muted);
                string label=unlocked?"DÉBLOQUÉ":FarmPigCollection.Unlocked(game.Rules.Save,id-1)?FarmPigCollection.Progress(game.Rules.Save,id)+" %":"VERROUILLÉ";
                Label(card,label,new Vector2(0,-128),new Vector2(280,30),21,unlocked?Mint:Muted);
            }
            detail=Rect(root,"Species details",new Vector2(0,285),new Vector2(990,350),bottom:true);detail.gameObject.AddComponent<Image>().color=new Color(.08f,.10f,.13f);
            heading=Label(detail,"",new Vector2(0,119),new Vector2(930,55),37,Cream);
            description=Label(detail,"",new Vector2(0,49),new Vector2(920,87),27,Cream);
            status=Label(detail,"",new Vector2(0,-53),new Vector2(920,85),26,Mint);
            var bar=Rect(detail,"Progress track",new Vector2(0,-126),new Vector2(880,13));bar.gameObject.AddComponent<Image>().color=new Color(.15f,.21f,.24f);
            var fill=Rect(bar,"Progress",Vector2.zero,Vector2.zero);fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;progress=fill.gameObject.AddComponent<Image>();progress.color=Mint;
            var back=Rect(root,"Return",new Vector2(0,65),new Vector2(990,82),bottom:true);var face=back.gameObject.AddComponent<Image>();face.color=new Color(.15f,.26f,.27f);var returnButton=back.gameObject.AddComponent<Button>();returnButton.targetGraphic=face;returnButton.onClick.AddListener(game.ShowHub);Label(back,"RETOUR À L’ATELIER",Vector2.zero,new Vector2(960,65),28,Cream);
            SelectSpecies(Mathf.Min(FarmPigCollection.Count(game.Rules.Save),FarmPigCollection.Species.Length-1));
        }
        public void SelectSpecies(int type)
        {
            if(type<0||type>=FarmPigCollection.Species.Length)return;Selected=type;var species=FarmPigCollection.Species[type];heading.text=species.Name.ToUpperInvariant();description.text=species.Description;
            bool unlocked=FarmPigCollection.Unlocked(game.Rules.Save,type);
            if(unlocked)status.text="APPARITION ALÉATOIRE ACTIVE  ·  "+FarmPigCollection.Kills(game.Rules.Save,type)+" CASSÉS";
            else status.text="Casse 100 « "+FarmPigCollection.Species[type-1].Name+" »\n"+FarmPigCollection.Progress(game.Rules.Save,type)+" / 100  ·  "+FarmPigCollection.Progress(game.Rules.Save,type)+" %";
            progress.rectTransform.anchorMax=new Vector2(FarmPigCollection.Progress(game.Rules.Save,type)/100f,1);
        }
        static RectTransform Rect(Transform parent,string name,Vector2 position,Vector2 size,bool top=false,bool bottom=false)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,top?1:bottom?0:.5f);r.anchoredPosition=position;r.sizeDelta=size;return r;}
        static Text Label(Transform parent,string text,Vector2 position,Vector2 size,int font,Color color,bool top=false)
        {var label=Rect(parent,text,position,size,top).gameObject.AddComponent<Text>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=font;label.text=text;label.color=color;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;}
    }
}
