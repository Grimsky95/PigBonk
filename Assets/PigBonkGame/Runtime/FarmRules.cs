using System;
using System.Collections.Generic;

namespace PigBonk.Farm
{
    public sealed class FarmPigState
    {
        public int Number, Type, MaxHP;
        public int HP { get; internal set; }
    }
    [Serializable]
    public sealed class FarmSave
    {
        public int version = 1;
        public int campaignDay,billIndex,billDueDay=4,openingBalance;
        public int[] billBonuses,billChoices;
        public bool awaitingBill,billRewardPending,runOpen,bankruptNotice;
        public int pendingPigReveals,lastRunKills,lastRunHits,lastRunCrits,lastRunMoney,lastRunInterest,lastCampaignDay;
        public int skillNodes;
        public int decorOwned;
        public int[] pigKills;
        public int coins, damage, endurance, critical, income, equipped;
        public int owned = 1, totalKills, totalHits, totalCrits, bosses, bestRun, runs, earned;
        public bool chestClaimed;
        public void Sanitize()
        {
            FarmCampaign.Sanitize(this);
            skillNodes = FarmSkills.Sanitize(skillNodes);decorOwned&=63;
            pigKills = FarmPigCollection.Normalize(pigKills);
            coins = Clamp(coins, 0, 100000000); earned = Clamp(earned, 0, 100000000);
            damage = Clamp(damage, 0, 50); endurance = Clamp(endurance, 0, 50);
            critical = Clamp(critical, 0, 20); income = Clamp(income, 0, 50);
            owned = (owned & 63) | 1; equipped = Clamp(equipped, 0, 5);
            if ((owned & (1 << equipped)) == 0) equipped = 0;
            totalKills = Clamp(totalKills, 0, 10000000); totalHits = Clamp(totalHits, 0, 100000000);
            totalCrits = Clamp(totalCrits, 0, totalHits); bosses = Clamp(bosses, 0, totalKills);
            bestRun = Clamp(bestRun, 0, totalKills); runs = Clamp(runs, 0, 10000000);
        }
        static int Clamp(int x, int a, int b) => Math.Min(b, Math.Max(a, x));
    }

    public sealed class HammerSpec
    {
        public readonly string Asset, Name;
        public readonly int Damage, Cost, Price;
        public readonly double Income,AttackRate,Critical,ImpactRadius;
        public HammerSpec(string asset, string name, int damage, int cost, int price, double income = 1,double attackRate=2,double critical=.05,double impactRadius=.12)
        { Asset = asset; Name = name; Damage = damage; Cost = cost; Price = price; Income = income;AttackRate=attackRate;Critical=critical;ImpactRadius=impactRadius; }
    }

    public struct HitResult
    {
        public bool Accepted, Critical, Killed;
        public int Damage, Reward, BaseReward, GemBonus, GemKind;
    }

    // Pure rules: presentation and collision detection cannot award money twice.
    public sealed class FarmRules
    {
        public static readonly HammerSpec[] Hammers = {
            new HammerSpec("HAMMER_Wooden", "Bois", 2, 1, 0),
            new HammerSpec("HAMMER_Orange", "Bonk orange", 4, 1, 180,1,2.35,.08,.155),
            new HammerSpec("HAMMER_Steel", "Acier", 7, 1, 650,1,1.85,.06,.135),
            new HammerSpec("HAMMER_SLEDGE", "Masse", 20, 3, 1300,1,1.30,.03,.22),
            new HammerSpec("HAMMER_GOLD", "Or", 6, 1, 1900, 1.6,2,.10,.14),
            new HammerSpec("HAMMER_SPIKED", "À pointes", 30, 3, 2800,1,1.50,.07,.19)
        };
        public static readonly string[] PigAssets = Array.ConvertAll(FarmPigCollection.Species,p=>p.Asset);
        public static readonly string[] PigNames = Array.ConvertAll(FarmPigCollection.Species,p=>p.Name);
        readonly Random speciesRandom;
        public int LastUnlockedSpecies {get;private set;}=-1;
        public readonly FarmSave Save;
        public bool Active { get; private set; }
        double remainingEnergy;
        public int Energy { get => (int)Math.Ceiling(Math.Max(0,remainingEnergy-0.000001)); private set => remainingEnergy=value; }
        readonly List<FarmPigState> targets = new List<FarmPigState>();
        public IReadOnlyList<FarmPigState> Targets => targets;
        public FarmPigState Selected { get; private set; } = new FarmPigState();
        int spawned;
        public int HP { get => Selected.HP; private set => Selected.HP=value; }
        public int MaxHP => Selected.MaxHP;
        public int PigType => Selected.Type;
        public int Kills { get; private set; }
        public int Hits { get; private set; }
        public int Crits { get; private set; }
        public int Money { get; private set; }
        public int Capacity => 100 + Save.endurance * 10 + (HasSkill(2)?20:0)+(HasDecor(2)?15:0)+20*FarmCampaign.Level(Save,1);
        public HammerSpec Hammer => Hammers[Save.equipped];
        public int Damage => Hammer.Damage + Save.damage * 2 + (HasSkill(0)?2:0) + (HasSkill(4)?3:0)+(HasDecor(5)?1:0)+2*FarmCampaign.Level(Save,0);
        public double CritChance => Math.Min(1,Hammer.Critical + (HasDecor(0)?.03:0) + Save.critical * .02 + (HasSkill(3)?.05:0) + (HasSkill(7)?.05:0)+.03*FarmCampaign.Level(Save,2));
        public double Income => (1 + Save.income * .1) * Hammer.Income * (HasSkill(8)?1.2:1) * (HasDecor(3)?1.12:1)*(1+.15*FarmCampaign.Level(Save,3));
        public bool Exhausted => Energy <= 0;
        public double StrikeCost => Hammer.Cost * (HasSkill(6)?.85:1)*Math.Max(.4,1-.08*FarmCampaign.Level(Save,4));
        public double ImpactAreaMultiplier => (HasSkill(1)?1.25:1)*(HasDecor(4)?1.15:1)*(1+.15*FarmCampaign.Level(Save,5));
        public double AttackRate => Hammer.AttackRate*(HasDecor(1)?1.08:1)*(1+.08*FarmCampaign.Level(Save,6));
        public bool HasDecor(int id)=>id>=0&&id<FarmDecor.Items.Length&&(Save.decorOwned&(1<<id))!=0;
        public bool BuyDecor(int id)
        {if(Active||id<0||id>=FarmDecor.Items.Length||HasDecor(id)||Save.coins<FarmDecor.Items[id].Price)return false;Save.coins-=FarmDecor.Items[id].Price;Save.decorOwned|=1<<id;return true;}
        public int InitialPopulation => 5+(HasSkill(5)?2:0)+Math.Min(10,FarmCampaign.Level(Save,7));
        public int MaxPopulation => InitialPopulation+(HasSkill(9)?3:0);
        public bool HasSkill(int id)=>FarmSkills.Has(Save,id);
        public bool BuySkill(int id)
        {
            if(Active||!FarmSkills.Unlocked(Save,id)||HasSkill(id)||Save.coins<FarmSkills.Nodes[id].Cost)return false;
            Save.coins-=FarmSkills.Nodes[id].Cost;Save.skillNodes|=1<<id;return true;
        }
        public bool TryArrival()
        {
            if(!Active||Exhausted||targets.Count>=MaxPopulation)return false;
            var selection=Selected;Spawn();Selected=selection;return true;
        }
        public FarmRules(FarmSave save,Random random=null) { Save = save; Save.Sanitize(); speciesRandom=random??new Random(); }
        public bool Start(int population = 1)
        {
            if (Active || !FarmCampaign.CanStart(Save)) return false;
            Energy = Capacity; Kills = Hits = Crits = Money = 0; LastUnlockedSpecies=-1;
            Active = true; Save.runs++; targets.Clear(); spawned=0;
            for(int i=0;i<Math.Max(1,Math.Min(MaxPopulation,population));i++) Spawn();
            Selected=targets[0]; return true;
        }
        void Spawn()
        {
            int n = ++spawned;
            int type = FarmPigCollection.Pick(Save,speciesRandom.NextDouble());
            
            int max=Math.Max(1,(int)Math.Ceiling((10+(n-1)*2.0)*FarmPigCollection.Species[type].Health));
            Selected=new FarmPigState{Number=n,Type=type,MaxHP=max,HP=max};targets.Add(Selected);
        }
        public void Select(FarmPigState target) { if(target!=null && targets.Contains(target))Selected=target; }
        public HitResult StrikeTarget(FarmPigState target,double random01,double lootRandom01=1)
        {
            if(target!=null && (!targets.Contains(target)||target.HP<=0))return new HitResult();
            if(target!=null)Selected=target;
            else foreach(var live in targets)if(live.HP>0){Selected=live;break;}
            return Strike(target!=null,random01,lootRandom01);
        }
        public HitResult Strike(bool contact, double random01, double lootRandom01=1)
        {
            if (!Active || Exhausted || HP <= 0) return new HitResult();
            remainingEnergy = Math.Max(0, remainingEnergy-StrikeCost); Hits++; Save.totalHits++;
            var result = new HitResult { Accepted = true, GemKind = -1 };
            if (!contact) return result;
            result.Critical = random01 < CritChance;
            if (result.Critical) { Crits++; Save.totalCrits++; }
            result.Damage = Math.Max(1, (int)Math.Ceiling(Damage * (result.Critical ? 2.0 : 1) * (PigType == 4 ? .8 : 1)));
            HP = Math.Max(0, HP - result.Damage);
            if (HP == 0)
            {
                LastUnlockedSpecies=FarmPigCollection.RecordKill(Save,PigType)?FarmPigCollection.Count(Save)-1:-1;
                if(LastUnlockedSpecies>=0)FarmCampaign.QueueUnlock(Save,LastUnlockedSpecies);
                result.Killed = true; result.BaseReward = (int)Math.Ceiling((10 + (Selected.Number-1) * 2) * FarmPigCollection.Species[PigType].Reward * Income);
                result.GemKind = GemRoll(lootRandom01);
                result.GemBonus = result.GemKind<0?0:(int)Math.Ceiling(GemValues[result.GemKind]*Income);
                result.Reward = result.BaseReward+result.GemBonus;
                Money += result.Reward; Save.coins += result.Reward; Save.earned += result.Reward;
                Kills++; Save.totalKills++; if (PigType == 5) Save.bosses++;
                Save.bestRun = Math.Max(Save.bestRun, Kills);
            }
            return result;
        }
        public static readonly int[] GemValues={4,8,15,30};
        public static readonly string[] GemNames={"ÉMERAUDE","RUBIS","SAPHIR","DIAMANT"};
        public static int GemRoll(double roll)=>roll<0||roll>=.235?-1:roll<.12?0:roll<.18?1:roll<.22?2:3;
        public bool ReplacePig(FarmPigState dead)
        { if(!Active||Exhausted||dead==null||dead.HP!=0||!targets.Remove(dead))return false;Spawn();return true; }
        public bool NextPig() => ReplacePig(Selected);
        public bool End() { if (!Active) return false; Active = false; return true; }
        public int Level(int branch) => branch == 0 ? Save.damage : branch == 1 ? Save.endurance : branch == 2 ? Save.critical : Save.income;
        public int MaxLevel(int branch) => branch == 2 ? 20 : 50;
        public int UpgradeCost(int branch) => (int)Math.Ceiling((branch == 2 ? 60 : 35) * Math.Pow(1.32, Level(branch)));
        public bool Upgrade(int branch)
        {
            if (Active || branch < 0 || branch > 3 || Level(branch) >= MaxLevel(branch) || Save.coins < UpgradeCost(branch)) return false;
            Save.coins -= UpgradeCost(branch);
            switch (branch) { case 0: Save.damage++; break; case 1: Save.endurance++; break; case 2: Save.critical++; break; case 3: Save.income++; break; }
            return true;
        }
        public bool Equip(int index)
        {
            if (Active || index < 0 || index >= Hammers.Length) return false;
            if ((Save.owned & (1 << index)) == 0)
            {
                if (Save.coins < Hammers[index].Price) return false;
                Save.coins -= Hammers[index].Price; Save.owned |= 1 << index;
            }
            Save.equipped = index; return true;
        }
        public bool ClaimChest()
        {
            if (Active || Save.totalKills < 100 || Save.chestClaimed) return false;
            Save.chestClaimed = true; Save.coins += 500; Save.earned += 500; Save.owned |= 16; return true;
        }
    }
}
