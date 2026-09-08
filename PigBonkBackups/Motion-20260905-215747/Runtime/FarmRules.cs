using System;

namespace PigBonk.Farm
{
    [Serializable]
    public sealed class FarmSave
    {
        public int version = 1;
        public int coins, damage, endurance, critical, income, equipped;
        public int owned = 1, totalKills, totalHits, totalCrits, bosses, bestRun, runs, earned;
        public bool chestClaimed;
        public void Sanitize()
        {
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
        public readonly double Income;
        public HammerSpec(string asset, string name, int damage, int cost, int price, double income = 1)
        { Asset = asset; Name = name; Damage = damage; Cost = cost; Price = price; Income = income; }
    }

    public struct HitResult
    {
        public bool Accepted, Critical, Killed;
        public int Damage, Reward;
    }

    // Pure rules: presentation and collision detection cannot award money twice.
    public sealed class FarmRules
    {
        public static readonly HammerSpec[] Hammers = {
            new HammerSpec("HAMMER_Wooden", "Bois", 2, 1, 0),
            new HammerSpec("HAMMER_Orange", "Bonk orange", 4, 1, 180),
            new HammerSpec("HAMMER_Steel", "Acier", 7, 1, 650),
            new HammerSpec("HAMMER_SLEDGE", "Masse", 20, 3, 1300),
            new HammerSpec("HAMMER_GOLD", "Or", 6, 1, 1900, 1.6),
            new HammerSpec("HAMMER_SPIKED", "À pointes", 30, 3, 2800)
        };
        public static readonly string[] PigAssets = { "PIG_Classic", "PIG_TINY", "PIG_Heavy", "PIG_Golden", "PIG_Armored", "PIG_Boss" };
        public static readonly string[] PigNames = { "CLASSIQUE", "MINI", "COSTAUD", "DORÉ", "BLINDÉ", "BOSS" };
        public readonly FarmSave Save;
        public bool Active { get; private set; }
        public int Energy { get; private set; }
        public int HP { get; private set; }
        public int MaxHP { get; private set; }
        public int PigType { get; private set; }
        public int Kills { get; private set; }
        public int Hits { get; private set; }
        public int Crits { get; private set; }
        public int Money { get; private set; }
        public int Capacity => 100 + Save.endurance * 10;
        public HammerSpec Hammer => Hammers[Save.equipped];
        public int Damage => Hammer.Damage + Save.damage * 2;
        public double CritChance => .05 + Save.critical * .02;
        public double Income => (1 + Save.income * .1) * Hammer.Income;
        public bool Exhausted => Energy < Hammer.Cost;
        public FarmRules(FarmSave save) { Save = save; Save.Sanitize(); }
        public bool Start()
        {
            if (Active) return false;
            Energy = Capacity; Kills = Hits = Crits = Money = 0;
            Active = true; Save.runs++; Spawn(); return true;
        }
        void Spawn()
        {
            int n = Kills + 1;
            PigType = n % 10 == 0 ? 5 : n % 7 == 0 ? 3 : n % 6 == 0 ? 4 : n % 4 == 0 ? 2 : n % 3 == 0 ? 1 : 0;
            double[] hp = { 1, .65, 1.7, .8, 1.5, 2.8 };
            MaxHP = Math.Max(1, (int)Math.Ceiling((10 + Kills * 2.0) * hp[PigType])); HP = MaxHP;
        }
        public HitResult Strike(bool contact, double random01)
        {
            if (!Active || Exhausted || HP <= 0) return new HitResult();
            Energy -= Hammer.Cost; Hits++; Save.totalHits++;
            var result = new HitResult { Accepted = true };
            if (!contact) return result;
            result.Critical = random01 < CritChance;
            if (result.Critical) { Crits++; Save.totalCrits++; }
            result.Damage = Math.Max(1, (int)Math.Ceiling(Damage * (result.Critical ? 2.0 : 1) * (PigType == 4 ? .8 : 1)));
            HP = Math.Max(0, HP - result.Damage);
            if (HP == 0)
            {
                double[] rewards = { 1, .8, 1.6, 4, 1.8, 5 };
                result.Killed = true; result.Reward = (int)Math.Ceiling((10 + Kills * 2) * rewards[PigType] * Income);
                Money += result.Reward; Save.coins += result.Reward; Save.earned += result.Reward;
                Kills++; Save.totalKills++; if (PigType == 5) Save.bosses++;
                Save.bestRun = Math.Max(Save.bestRun, Kills);
            }
            return result;
        }
        public bool NextPig() { if (!Active || HP != 0 || Exhausted) return false; Spawn(); return true; }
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
