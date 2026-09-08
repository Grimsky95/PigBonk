using System;
using System.Collections.Generic;

namespace PigBonk.Farm
{
    public sealed class BillSpec
    {
        public readonly string Name, Account; public readonly int Amount;
        public BillSpec(string name,string account,int amount){Name=name;Account=account;Amount=amount;}
    }
    public sealed class BillBonus
    {
        public readonly string Name,Icon,Description;
        public BillBonus(string name,string icon,string description){Name=name;Icon=icon;Description=description;}
    }
    // A day is committed once at the end of a run. No wall-clock deadlines.
    public static class FarmCampaign
    {
        public const int Deadline=4, BonusCount=9;
        public static readonly BillBonus[] Bonuses={
            new BillBonus("Main de fer","hammer","+2 dégâts à chaque frappe."),
            new BillBonus("Second souffle","battery","+20 endurance au début de chaque run."),
            new BillBonus("Point sensible","critical","+3 points de chance de critique."),
            new BillBonus("Belle récolte","coins","+15 % de pièces sur les cochons et les gemmes."),
            new BillBonus("Geste économe","efficiency","−8 % de consommation d’endurance. Réduction cumulée limitée à 60 %."),
            new BillBonus("Onde de choc","impact","+15 % de surface d’impact du marteau."),
            new BillBonus("Bon tempo","speed","+8 % de vitesse d’attaque."),
            new BillBonus("La relève","pigs","+1 cochon au départ et +1 place sur la table."),
            new BillBonus("Épargne dorée","bank","5 % du solde au départ versés à la fin de la run, par niveau.")
        };
        static readonly string[] BillNames={"Téléphone","Eau","Électricité","Internet","Assurance","Loyer","Entretien","Fournitures"};
        static readonly int[] BillPrices={50,200,400,750,1100,1700,2600,3900};
        public static BillSpec Current(FarmSave s)
        {
            int i=Math.Max(0,s.billIndex);
            int price=i<BillPrices.Length?BillPrices[i]:(int)Math.Min(5000000,Math.Ceiling(3900*Math.Pow(1.45,Math.Min(40,i-7))/50)*50);
            return new BillSpec(BillNames[i%BillNames.Length],"PB-"+(1001+i).ToString(),price);
        }
        public static int DaysLeft(FarmSave s)=>Math.Max(0,s.billDueDay-s.campaignDay);
        public static int Level(FarmSave s,int id)=>s.billBonuses!=null&&id>=0&&id<s.billBonuses.Length?s.billBonuses[id]:0;
        public static bool CanStart(FarmSave s)=>!s.awaitingBill&&!s.billRewardPending&&!s.bankruptNotice&&s.campaignDay<s.billDueDay;
        public static void BeginRun(FarmSave s){s.runOpen=true;s.openingBalance=s.coins;}
        public static int CompleteRun(FarmSave s,int kills,int hits,int crits,int money)
        {
            if(!s.runOpen)return 0;
            s.runOpen=false;s.campaignDay=Math.Min(1000000,s.campaignDay+1);s.awaitingBill=true;
            int interest=(int)Math.Min(5000000,Math.Floor(s.openingBalance*.05*Level(s,8)));
            s.coins=Math.Min(100000000,s.coins+interest);s.earned=Math.Min(100000000,s.earned+interest);
            s.lastRunKills=kills;s.lastRunHits=hits;s.lastRunCrits=crits;s.lastRunMoney=money+interest;s.lastRunInterest=interest;
            return interest;
        }
        public static bool Pay(FarmSave s)
        {
            var bill=Current(s);
            if(s.runOpen||s.bankruptNotice||s.billRewardPending||s.coins<bill.Amount)return false;
            var candidates=new List<int>();for(int i=0;i<BonusCount;i++)if(Level(s,i)<20)candidates.Add(i);
            s.coins-=bill.Amount;s.billIndex++;s.billDueDay=s.campaignDay+Deadline;s.awaitingBill=false;
            // Stored choices survive closing the game. Reopening never rerolls them.
            var rng=new Random(unchecked(s.billIndex*7919+s.campaignDay*104729));
            var offered=new List<int>();
            while(offered.Count<3&&candidates.Count>0){int at=rng.Next(candidates.Count);offered.Add(candidates[at]);candidates.RemoveAt(at);}
            s.billChoices=offered.ToArray();s.billRewardPending=offered.Count>0;return true;
        }
        public static bool Choose(FarmSave s,int id)
        {
            if(!s.billRewardPending||s.billChoices==null||Array.IndexOf(s.billChoices,id)<0||id<0||id>=BonusCount)return false;
            s.billBonuses[id]=Math.Min(20,s.billBonuses[id]+1);s.billChoices=Array.Empty<int>();s.billRewardPending=false;return true;
        }
        public static bool Defer(FarmSave s)
        {
            if(s.runOpen||s.billRewardPending||s.campaignDay>=s.billDueDay)return false;
            s.awaitingBill=false;return true;
        }
        public static FarmSave Bankruptcy(FarmSave s)
        {
            if(s.runOpen||s.billRewardPending||s.campaignDay<s.billDueDay)return null;
            var fresh=new FarmSave{bankruptNotice=true,lastCampaignDay=s.campaignDay};fresh.Sanitize();return fresh;
        }
        public static void QueueUnlock(FarmSave s,int type){if(type>0&&type<FarmPigCollection.Species.Length)s.pendingPigReveals|=1<<type;}
        public static int NextReveal(FarmSave s){for(int i=1;i<FarmPigCollection.Species.Length;i++)if((s.pendingPigReveals&(1<<i))!=0)return i;return -1;}
        public static void AcknowledgeReveal(FarmSave s,int type){if(type>0&&type<16)s.pendingPigReveals&=~(1<<type);}
        public static void Sanitize(FarmSave s)
        {
            s.campaignDay=Math.Max(0,Math.Min(1000000,s.campaignDay));s.billIndex=Math.Max(0,Math.Min(1000000,s.billIndex));
            if(s.billDueDay<=0)s.billDueDay=s.campaignDay+Deadline;
            s.billDueDay=Math.Max(s.campaignDay,Math.Min(s.campaignDay+Deadline,s.billDueDay));
            var levels=new int[BonusCount];if(s.billBonuses!=null)for(int i=0;i<Math.Min(BonusCount,s.billBonuses.Length);i++)levels[i]=Math.Max(0,Math.Min(20,s.billBonuses[i]));
            s.billBonuses=levels;s.pendingPigReveals&=65534;s.openingBalance=Math.Max(0,Math.Min(100000000,s.openingBalance));
            var choices=new List<int>();if(s.billChoices!=null)foreach(int id in s.billChoices)if(id>=0&&id<BonusCount&&!choices.Contains(id)&&choices.Count<3)choices.Add(id);
            if(s.billRewardPending&&choices.Count==0)choices.AddRange(new[]{0,1,2});
            s.billChoices=choices.ToArray();
            if(s.campaignDay>=s.billDueDay&&!s.billRewardPending)s.awaitingBill=true;
        }
    }
}
