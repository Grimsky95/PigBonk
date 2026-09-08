using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;
namespace PigBonk.Farm
{
    public static class FarmCampaignScreens
    {
        public static void Bill(Transform parent,FarmGame game)
        {
            var s=game.Rules.Save;var spec=FarmCampaign.Current(s);int days=FarmCampaign.DaysLeft(s);
            var body=Background(parent,"Facture",.49f);Brand(body,s.coins);
            Text(body,"LES COMPTES DE L’ATELIER",new Vector2(0,-231),new Vector2(938,74),40,Mint,1);
            var paper=Frame(body,"Invoice paper",new Vector2(0,-10),new Vector2(746,1078),"Cream");
            var ink=new Color(.16f,.095f,.045f);var red=new Color(.45f,.10f,.06f);
            Text(paper.transform,"BUREAU DES COMPTES · PIG BONK",new Vector2(0,449),new Vector2(616,58),24,ink,body:true);
            Text(paper.transform,spec.Name,new Vector2(0,361),new Vector2(610,104),62,ink);
            Text(paper.transform,"FACTURE "+spec.Account,new Vector2(0,275),new Vector2(614,44),24,ink,body:true);
            Divider(paper.transform,new Vector2(0,225),628,new Color(.44f,.30f,.17f));
            Text(paper.transform,"Merci de régler avant l’échéance.\nUne facture impayée entraîne la faillite.",new Vector2(0,151),new Vector2(610,107),27,red,body:true);
            Text(paper.transform,"MONTANT À PAYER",new Vector2(0,26),new Vector2(616,58),29,red);
            Text(paper.transform,"$"+spec.Amount.ToString("N0"),new Vector2(0,-75),new Vector2(633,125),87,ink);
            Divider(paper.transform,new Vector2(0,-164),628,new Color(.44f,.30f,.17f));
            Text(paper.transform,days==0?"DERNIÈRE ÉCHÉANCE":"DÉLAI RESTANT",new Vector2(0,-238),new Vector2(616,55),29,red);
            Text(paper.transform,days==0?"Ce soir":days+" jour"+(days>1?"s":""),new Vector2(0,-319),new Vector2(616,88),57,ink);
            Text(paper.transform,"1 RUN = 1 JOUR   ·   ÉCHÉANCE : JOUR "+s.billDueDay,new Vector2(0,-434),new Vector2(638,61),22,ink,body:true);
            bool can=s.coins>=spec.Amount;
            Text(body,can?"Règle la facture pour choisir un bonus.":"Il manque $"+(spec.Amount-s.coins).ToString("N0")+" pour payer.",new Vector2(0,314),new Vector2(965,61),28,can?Cream:Mint,-1,body:true);
            Button(body,days==0?"Déclarer faillite":"Pas encore",new Vector2(-241,203),new Vector2(464,110),game.DeferBill,true,-1,days==0?"Coral":"Blue",null,32);
            Button(body,"Payer $"+spec.Amount.ToString("N0"),new Vector2(241,203),new Vector2(464,110),game.PayBill,can,-1,"Mint",null,34);
            Text(body,days==0?"Sans paiement, la progression sera remise à zéro.":"Tu peux faire "+days+" run"+(days>1?"s":"")+" avant la dernière échéance.",new Vector2(0,86),new Vector2(960,68),25,Muted,-1,body:true);
        }
        public static void Rewards(Transform parent,FarmGame game)
        {
            var s=game.Rules.Save;var body=Background(parent,"Choisir un bonus",.75f);Brand(body,s.coins);
            Text(body,"FACTURE PAYÉE",new Vector2(0,-272),new Vector2(960,92),55,Mint,1);
            Text(body,"CHOISIS UN BONUS",new Vector2(0,-388),new Vector2(960,88),48,Cream,1);
            Text(body,"Un seul choix · Actif pour les prochaines runs",new Vector2(0,-475),new Vector2(956,65),26,Muted,1,body:true);
            // Three cards remain side by side, within the portrait safe area.
            for(int i=0;i<s.billChoices.Length;i++)
            {
                int id=s.billChoices[i];var bonus=FarmCampaign.Bonuses[id];
                var card=Frame(body,"Bonus card "+id,new Vector2((i-(s.billChoices.Length-1)*.5f)*330,-22),new Vector2(314,686),"Mint");
                Text(card.transform,bonus.Name,new Vector2(0,254),new Vector2(270,95),33,Mint);
                Icon(card.transform,bonus.Icon,new Vector2(0,119),126);
                Divider(card.transform,new Vector2(0,20),250,new Color(.31f,.24f,.15f));
                Text(card.transform,bonus.Description,new Vector2(0,-94),new Vector2(260,189),27,Cream,body:true);
                Text(card.transform,"NIVEAU "+(FarmCampaign.Level(s,id)+1),new Vector2(0,-225),new Vector2(260,44),24,Muted,body:true);
                Button(card.transform,"Choisir",new Vector2(0,-286),new Vector2(262,78),()=>game.ChooseBillBonus(id),true,0,"Mint",null,29);
            }
            Text(body,"Prochaine facture : "+FarmCampaign.Current(s).Name+" · $"+FarmCampaign.Current(s).Amount.ToString("N0")+"\nNouveau délai : 4 jours",new Vector2(0,331),new Vector2(950,105),28,Muted,-1,body:true);
        }
        public static void Unlock(Transform parent,FarmGame game,int id)
        {
            var species=FarmPigCollection.Species[id];var body=Background(parent,"Nouveau cochon",.83f);
            Text(body,"NOUVEAU COCHON !",new Vector2(0,-258),new Vector2(964,86),53,Mint,1);
            Text(body,species.Name,new Vector2(0,-355),new Vector2(960,100),65,Cream,1);
            var halo=Art(body,"glow",new Vector2(0,-684),new Vector2(894,756),1);halo.color=new Color(.86f,.64f,.29f,.52f);halo.gameObject.AddComponent<FarmUnlockGlow>();
            var pig=Rect(body,"Unlocked portrait",new Vector2(0,-674),new Vector2(618,559),1).gameObject.AddComponent<Image>();pig.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);pig.preserveAspect=true;pig.raycastTarget=false;
            var panel=Frame(body,"Pig properties",new Vector2(0,-222),new Vector2(932,431),"Blue");
            Text(panel.transform,"Résistance  ×"+species.Health.ToString("0.##")+"      Butin  ×"+species.Reward.ToString("0.##"),new Vector2(0,137),new Vector2(853,78),32,Mint);
            Divider(panel.transform,new Vector2(0,76),844,new Color(.29f,.22f,.14f));
            Text(panel.transform,species.Description,new Vector2(0,0),new Vector2(834,118),29,Cream,body:true);
            Text(panel.transform,"Apparaît désormais aléatoirement en partie.\nPeut libérer pièces, gemmes et diamants.",new Vector2(0,-127),new Vector2(849,110),26,Muted,body:true);
            Button(body,"Bienvenue dans la bande !",new Vector2(0,230),new Vector2(943,119),()=>game.AcknowledgePig(id),true,-1,"Mint",null,36);
        }
        public static void Bankruptcy(Transform parent,FarmGame game)
        {
            var body=Background(parent,"Faillite",.86f);
            Icon(body,"bill",new Vector2(0,389),139);
            Text(body,"FAILLITE",new Vector2(0,222),new Vector2(949,123),81,new Color(.76f,.36f,.19f));
            Text(body,"La facture n’a pas été payée à temps.",new Vector2(0,94),new Vector2(934,78),33,Cream,body:true);
            Text(body,"La campagne s’arrête au jour "+game.Rules.Save.lastCampaignDay+".\n\nPièces, talents, achats, cochons débloqués et bonus ont été remis à zéro.",new Vector2(0,-102),new Vector2(871,254),31,Muted,body:true);
            Button(body,"Repartir au jour 1",new Vector2(0,-365),new Vector2(901,122),game.AcceptBankruptcy,true,0,"Mint",null,39);
        }
    }
    public sealed class FarmUnlockGlow:MonoBehaviour
    {void Update(){transform.localRotation=Quaternion.Euler(0,0,Time.unscaledTime*8);transform.localScale=Vector3.one*(1+Mathf.Sin(Time.unscaledTime*1.8f)*.04f);}}
}
