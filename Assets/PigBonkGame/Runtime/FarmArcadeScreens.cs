using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;
namespace PigBonk.Farm
{
    public static class FarmArcadeScreens
    {
        public static void Hub(Transform parent,FarmGame game)
        {
            var s=game.Rules.Save;var body=Background(parent,"Atelier accueil",.36f);Brand(body,s.coins);
            Text(body,"PIG BONK",new Vector2(0,-254),new Vector2(945,143),105,Cream,1);
            Text(body,"UN MARTEAU. DES COCHONS. DES FACTURES.",new Vector2(0,-357),new Vector2(950,66),27,Mint,1);
            var day=Frame(body,"Campaign reminder",new Vector2(0,-496),new Vector2(866,134),"Blue",1);
            Icon(day.transform,"bill",new Vector2(-347,5),66);
            Text(day.transform,FarmCampaign.Current(s).Name+" · $"+FarmCampaign.Current(s).Amount.ToString("N0"),new Vector2(37,26),new Vector2(644,52),35,Cream);
            Text(day.transform,"Jour "+(s.campaignDay+1)+"  ·  À payer sous "+FarmCampaign.DaysLeft(s)+" jours",new Vector2(37,-26),new Vector2(644,41),25,Muted,body:true);
            var stats=Rect(body,"Ready stats",new Vector2(0,737),new Vector2(950,120),-1);
            Stat(stats,"hammer",game.Rules.Damage.ToString(),"DÉGÂTS",new Vector2(-235,0),new Vector2(450,120));
            Stat(stats,"battery",game.Rules.Capacity.ToString(),"ENDURANCE",new Vector2(235,0),new Vector2(450,120));
            Button(body,"COMMENCER · JOUR "+(s.campaignDay+1),new Vector2(0,579),new Vector2(958,132),game.StartRun,true,-1,"Mint","play",39);
            Button(body,"Talents",new Vector2(-321,405),new Vector2(304,114),game.ShowSkills,true,-1,"Blue",null,32);
            Button(body,"Cochons",new Vector2(0,405),new Vector2(304,114),game.ShowPigs,true,-1,"Blue",null,32);
            Button(body,"Boutique",new Vector2(321,405),new Vector2(304,114),game.ShowHammers,true,-1,"Blue",null,32);
            Button(body,"Factures",new Vector2(-241,268),new Vector2(470,101),game.ShowBills,true,-1,"Blue","bill",32);
            Button(body,"Records",new Vector2(241,268),new Vector2(470,101),game.ShowRecords,true,-1,"Blue","trophy",32);
            Text(body,"Glisse pour viser · Le marteau frappe tout seul",new Vector2(0,122),new Vector2(960,62),26,Muted,-1,body:true);
        }
        public static void Summary(Transform parent,FarmGame game)
        {
            var s=game.Rules.Save;var body=Background(parent,"Bilan de la journée",.77f);Brand(body,s.coins);
            Text(body,"JOUR "+s.campaignDay+" TERMINÉ",new Vector2(0,-281),new Vector2(958,83),55,Mint,1);
            Text(body,"La récolte du jour",new Vector2(0,-367),new Vector2(929,62),31,Cream,1);
            var glow=Art(body,"glow",new Vector2(0,-613),new Vector2(542,455),1);glow.color=new Color(.85f,.52f,.15f,.13f);
            Icon(glow.transform,"coins",Vector2.zero,181);
            Text(body,"+$"+s.lastRunMoney.ToString("N0"),new Vector2(0,-813),new Vector2(963,134),85,Gold,1);
            Text(body,s.lastRunInterest>0?"Dont $"+s.lastRunInterest.ToString("N0")+" d’intérêts":"Ajoutés à ton solde",new Vector2(0,-919),new Vector2(956,57),28,Muted,1,body:true);
            Stat(body,"pigs",s.lastRunKills.ToString(),"COCHONS CASSÉS",new Vector2(-238,-130),new Vector2(454,146));
            Stat(body,"hammer",s.lastRunHits.ToString(),"FRAPPES",new Vector2(238,-130),new Vector2(454,146));
            Stat(body,"critical",s.lastRunCrits.ToString(),"CRITIQUES",new Vector2(-238,-300),new Vector2(454,146));
            Stat(body,"trophy",s.bestRun.ToString(),"RECORD",new Vector2(238,-300),new Vector2(454,146));
            Text(body,FarmCampaign.DaysLeft(s)==0?"Ta facture arrive à échéance ce soir.":"Facture à régler sous "+FarmCampaign.DaysLeft(s)+" jours",new Vector2(0,380),new Vector2(924,70),31,FarmCampaign.DaysLeft(s)==0?new Color(.93f,.39f,.24f):Mint,-1);
            Button(body,"Continuer",new Vector2(0,226),new Vector2(943,121),game.ContinueAfterRun,true,-1,"Mint","play",39);
            Text(body,"Une run = un jour",new Vector2(0,107),new Vector2(930,49),25,Muted,-1,body:true);
        }
        public static void Records(Transform parent,FarmGame game)
        {
            var s=game.Rules.Save;var body=Background(parent,"Records");Brand(body,s.coins);
            Text(body,"LES EXPLOITS DE L’ATELIER",new Vector2(0,-248),new Vector2(976,82),47,Mint,1);
            var chest=Frame(body,"Farm chest",new Vector2(0,-643),new Vector2(948,576),"Blue",1);
            Icon(chest.transform,"trophy",new Vector2(0,150),122);
            Text(chest.transform,"OBJECTIF 100",new Vector2(0,49),new Vector2(839,67),43,Cream);
            Progress(chest.transform,Mathf.Min(100,s.totalKills)/100f,new Vector2(0,-25),802,22);
            Text(chest.transform,Mathf.Min(100,s.totalKills)+" / 100 cochons · $500 + marteau en or",new Vector2(0,-93),new Vector2(846,70),28,Mint,body:true);
            Button(chest.transform,s.chestClaimed?"Coffre récupéré":s.totalKills>=100?"Ouvrir le coffre":"Casser 100 cochons",new Vector2(0,-193),new Vector2(834,105),()=>{if(game.Rules.ClaimChest()){game.Persist();game.ShowRecords();}},s.totalKills>=100&&!s.chestClaimed,0,"Mint",null,33);
            string[] icons={"pigs","trophy","hammer","critical","coins","bill"},values={s.totalKills.ToString("N0"),s.bestRun.ToString("N0"),s.totalHits.ToString("N0"),s.totalCrits.ToString("N0"),s.earned.ToString("N0"),s.billIndex.ToString()},labels={"TOTAL CASSÉS","RECORD DE RUN","FRAPPES","CRITIQUES","PIÈCES GAGNÉES","FACTURES PAYÉES"};
            for(int i=0;i<6;i++)Stat(body,icons[i],values[i],labels[i],new Vector2(i%2==0?-238:238,-79-(i/2)*165),new Vector2(454,146));
            Footer(body,game);
        }
    }
    public sealed class FarmArcadeHUD:MonoBehaviour
    {
        FarmGame game;Text wallet,energy,total;Image fill;float shown=-1;
        public Text Hint{get;private set;}
        public void Initialize(FarmGame owner)
        {
            game=owner;
            var shade=Surface(transform,"HUD shade",new Vector2(0,-108),new Vector2(1110,233),new Color(.035f,.025f,.019f,.6f),1);
            var bar=Rect(transform,"Endurance",new Vector2(-113,-73),new Vector2(774,86),1);
            fill=Progress(bar,1,new Vector2(0,20),766,22);
            energy=Text(bar,"",new Vector2(0,-28),new Vector2(768,53),31,Cream,alignment:TextAnchor.MiddleLeft);
            Button(transform,"",new Vector2(441,-65),new Vector2(89,83),game.FinishRun,true,1,"Blue","close");
            wallet=Text(transform,"",new Vector2(283,-159),new Vector2(434,55),35,Cream,1,TextAnchor.MiddleRight);
            total=Text(transform,"",new Vector2(-241,-159),new Vector2(552,55),26,Mint,1,TextAnchor.MiddleLeft,body:true);
            Hint=Text(transform,"Glisse pour viser",new Vector2(0,58),new Vector2(1000,57),25,Cream,-1,body:true);
            var shadow=Hint.gameObject.AddComponent<Shadow>();shadow.effectColor=Color.black;shadow.effectDistance=new Vector2(1,-2);
        }
        public void Refresh()
        {
            if(wallet==null)return;var r=game.Rules;wallet.text="$"+r.Save.coins.ToString("N0");energy.text="Endurance :  "+r.Energy+" / "+r.Capacity;
            total.text="JOUR "+(r.Save.campaignDay+1)+"  ·  "+r.Kills+" cassés";
            if(!r.Active){shown=-1;return;}
            float target=(float)r.Energy/r.Capacity;shown=shown<0?target:Mathf.Lerp(shown,target,1-Mathf.Exp(-18*Time.unscaledDeltaTime));fill.fillAmount=shown;fill.color=target<.2f?new Color(.9f,.32f,.16f):Gold;
        }
    }
}
