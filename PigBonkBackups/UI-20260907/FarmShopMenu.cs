using UnityEngine;
using UnityEngine.UI;
namespace PigBonk.Farm
{
 public sealed class FarmShopMenu:MonoBehaviour
 {
  FarmGame game;RectTransform body;bool decor;int selected;float scroll=1;
  public Button ActionButton{get;private set;} public ScrollRect Shelves{get;private set;}
  static readonly Color Cream=new Color(.96f,.91f,.8f),Mint=new Color(.35f,.85f,.73f),Muted=new Color(.6f,.57f,.54f);
  public void Initialize(FarmGame owner){game=owner;Draw();}
  public void SelectItem(bool isDecor,int id){if(id<0||id>=6)return;scroll=Shelves.verticalNormalizedPosition;decor=isDecor;selected=id;Draw();}
  public void Purchase()
  {bool success=decor?game.Rules.BuyDecor(selected):game.Rules.Equip(selected);if(!success)return;game.Persist();game.RefreshDecor();if(!decor)game.EquipVisual();scroll=Shelves.verticalNormalizedPosition;Draw();}
  void Draw()
  {
   if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
   body=Rect(transform,"Shop",Vector2.zero,Vector2.zero);body.anchorMin=Vector2.zero;body.anchorMax=Vector2.one;body.offsetMin=body.offsetMax=Vector2.zero;body.gameObject.AddComponent<Image>().color=new Color(.04f,.032f,.035f);
   Text(body,"BOUTIQUE DE L’ATELIER",new Vector2(0,-92),new Vector2(1000,80),46,Cream,true);
   Text(body,game.Rules.Save.coins+" PIÈCES",new Vector2(0,-169),new Vector2(1000,50),32,Mint,true);
   Text(body,"MARTEAUX",new Vector2(-247,-235),new Vector2(470,50),29,Cream,true);Text(body,"DÉCORATIONS",new Vector2(247,-235),new Vector2(470,50),29,Cream,true);
   var viewport=Rect(body,"Shop viewport",Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(35,585);viewport.offsetMax=new Vector2(-35,-277);
   var background=viewport.gameObject.AddComponent<RawImage>();background.texture=Resources.Load<Texture2D>("PigBonkGame/Textures/Walnut");background.color=new Color(.29f,.22f,.19f);background.uvRect=new Rect(0,0,2,3);viewport.gameObject.AddComponent<RectMask2D>();
   var content=Rect(viewport,"Shop shelves",Vector2.zero,new Vector2(0,1605));content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
   Shelves=viewport.gameObject.AddComponent<ScrollRect>();Shelves.viewport=viewport;Shelves.content=content;Shelves.horizontal=false;Shelves.movementType=ScrollRect.MovementType.Clamped;Shelves.scrollSensitivity=45;
   for(int row=0;row<6;row++)
   {
    var shelf=Rect(content,"Shelf",new Vector2(0,-row*265-252),new Vector2(1020,16),true);shelf.gameObject.AddComponent<Image>().color=new Color(.31f,.19f,.12f);
    for(int column=0;column<2;column++)
    {
     int id=row;bool isDecor=column==1;bool owned=isDecor?game.Rules.HasDecor(id):(game.Rules.Save.owned&(1<<id))!=0;bool equipped=!isDecor&&game.Rules.Save.equipped==id;
     var tile=Rect(content,(isDecor?"Decor ":"Hammer ")+id,new Vector2(column==0?-247:247,-row*265-122),new Vector2(467,247),true);var face=tile.gameObject.AddComponent<Image>();face.color=decor==isDecor&&selected==id?new Color(.20f,.42f,.37f,.35f):Color.clear;
     var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=face;button.onClick.AddListener(()=>SelectItem(isDecor,id));
     string asset=isDecor?FarmDecor.Items[id].Asset:FarmRules.Hammers[id].Asset;
     var art=Rect(tile,"Item preview",new Vector2(0,31),new Vector2(380,162)).gameObject.AddComponent<RawImage>();art.texture=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+asset+(owned?"":"_Gray"));art.raycastTarget=false;
     Text(tile,isDecor?FarmDecor.Items[id].Name:FarmRules.Hammers[id].Name,new Vector2(0,-65),new Vector2(455,40),26,Cream);
     Text(tile,equipped?"ÉQUIPÉ":owned?"DÉJÀ ACHETÉ":(isDecor?FarmDecor.Items[id].Price:FarmRules.Hammers[id].Price)+" PIÈCES",new Vector2(0,-105),new Vector2(455,37),24,owned?Mint:Cream);
    }
   }
   var divider=Rect(content,"Cabinet divider",new Vector2(0,-795),new Vector2(16,1590),true);divider.gameObject.AddComponent<Image>().color=new Color(.20f,.12f,.08f);
   var detail=Rect(body,"Shop item details",new Vector2(0,333),new Vector2(990,450),bottom:true);detail.gameObject.AddComponent<Image>().color=new Color(.075f,.095f,.12f);
   bool has=decor?game.Rules.HasDecor(selected):(game.Rules.Save.owned&(1<<selected))!=0;bool active=!decor&&selected==game.Rules.Save.equipped;
   string title=decor?FarmDecor.Items[selected].Name:FarmRules.Hammers[selected].Name;
   Text(detail,title.ToUpperInvariant(),new Vector2(0,172),new Vector2(950,56),36,Cream);
   if(decor)
   {Text(detail,FarmDecor.Items[selected].Bonus,new Vector2(0,70),new Vector2(920,100),31,Mint);Text(detail,"Décoration posée sur la table après achat.\nBonus permanent, cumulable avec les compétences.",new Vector2(0,-32),new Vector2(920,96),26,Cream);}
   else
   {var h=FarmRules.Hammers[selected];Text(detail,"CARACTÉRISTIQUES DE BASE · AVANT BONUS",new Vector2(0,119),new Vector2(950,39),23,Muted);
    Text(detail,h.AttackRate.ToString("0.##")+" coups/s     ·     "+h.Damage+" dégâts\n"+h.Critical.ToString("P0")+" critique     ·     Impact Ø "+(h.ImpactRadius*200).ToString("0")+" cm\n"+h.Cost+" endurance / frappe",new Vector2(0,28),new Vector2(940,133),30,Cream);}
   int price=decor?FarmDecor.Items[selected].Price:FarmRules.Hammers[selected].Price;bool can=!game.Rules.Active&&!active&&(!decor||!has)&&(has||game.Rules.Save.coins>=price);
   string label=active?"ÉQUIPÉ":decor&&has?"DÉJÀ ACHETÉ":has?"ÉQUIPER":game.Rules.Save.coins<price?"IL MANQUE "+(price-game.Rules.Save.coins)+" PIÈCES":"ACHETER · "+price+" PIÈCES";
   ActionButton=Button(detail,label,new Vector2(0,-148),new Vector2(900,90),Purchase,can);
   Button(body,"RETOUR À L’ATELIER",new Vector2(0,62),new Vector2(990,80),game.ShowHub,true,true);
   Canvas.ForceUpdateCanvases();Shelves.verticalNormalizedPosition=scroll;
  }
  static RectTransform Rect(Transform p,string name,Vector2 at,Vector2 size,bool top=false,bool bottom=false){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=new Vector2(.5f,top?1:bottom?0:.5f);r.anchoredPosition=at;r.sizeDelta=size;return r;}
  static Text Text(Transform p,string value,Vector2 at,Vector2 size,int font,Color color,bool top=false){var t=Rect(p,value,at,size,top).gameObject.AddComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=value;t.fontSize=font;t.color=color;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;return t;}
  static Button Button(Transform p,string label,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action,bool enabled,bool bottom=false){var r=Rect(p,label,at,size,bottom:bottom);var im=r.gameObject.AddComponent<Image>();im.color=enabled?new Color(.14f,.4f,.35f):new Color(.15f,.19f,.23f);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=im;b.interactable=enabled;b.onClick.AddListener(action);Text(r,label,Vector2.zero,size,28,enabled?Cream:Muted);return b;}
 }
}
