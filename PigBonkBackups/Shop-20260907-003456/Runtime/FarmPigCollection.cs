using System;
namespace PigBonk.Farm
{
    public sealed class PigSpecies
    {
        public readonly string Asset,Name,Description;
        public readonly double Health,Reward;
        public PigSpecies(string asset,string name,string description,double health=1,double reward=1)
        {Asset=asset;Name=name;Description=description;Health=health;Reward=reward;}
    }
    public static class FarmPigCollection
    {
        public const int Required=100;
        // Permanent save order: append new species, never move existing entries.
        public static readonly PigSpecies[] Species={
            new PigSpecies("PIG_Classic","Classique","La tirelire rose qui commence la collection."),
            new PigSpecies("PIG_TINY","Mini","Une petite tirelire vive et légère.",.65,.8),
            new PigSpecies("PIG_Heavy","Costaud","Un gabarit solide qui résiste davantage.",1.7,1.6),
            new PigSpecies("PIG_Golden","Doré","Une céramique dorée et des récompenses généreuses.",.8,4),
            new PigSpecies("PIG_Armored","Sentinelle","Casque à visière, cuirasse, lames articulées et cape grenat.",1.5,1.8),
            new PigSpecies("PIG_Boss","Boss","La grande tirelire de l’atelier.",2.8,5),
            new PigSpecies("PIG_Rainbow","Arc-en-ciel","Émail multicolore, nuages et crinière de rubans.",1.05,1.5),
            new PigSpecies("PIG_Business","Monsieur Bonk","Costume ajusté, revers, chemise, cravate et pochette.",1.2,2),
            new PigSpecies("PIG_Clown","Confetti","Costume à pois, collerette plissée et chapeau à pompon.",1.1,1.7),
            new PigSpecies("PIG_Manga","Shōnen","Tunique de combat, ceinture, bandeau et coiffure sculptée.",1.4,2.2),
            new PigSpecies("PIG_Pirate","Capitaine Groin","Tricorne, manteau, cache-œil et boucle d’oreille.",1.3,2.4),
            new PigSpecies("PIG_Astronaut","Cosmo","Combinaison pressurisée, casque et réserve d’oxygène.",1.5,2.5),
            new PigSpecies("PIG_Robot","B0-NK","Châssis segmenté, articulations mécaniques et cœur lumineux.",1.6,2.7),
            new PigSpecies("PIG_Knight","Paladin","Armure dorée, cape royale et bouclier héraldique.",1.8,3),
            new PigSpecies("PIG_Botanical","Floraison","Écailles de feuilles, nervures et couronne fleurie.",1.25,2.5),
            new PigSpecies("PIG_Dragon","Dracogroin","Ailes nervurées, cornes, écailles et queue de dragon.",2,3.5)
        };
        public static int[] Normalize(int[] counts)
        {var result=new int[Species.Length];if(counts!=null)for(int i=0;i<Math.Min(counts.Length,result.Length);i++)result[i]=Math.Max(0,Math.Min(10000000,counts[i]));return result;}
        public static int Kills(FarmSave save,int type)=>type>=0&&type<Species.Length&&save.pigKills!=null&&type<save.pigKills.Length?save.pigKills[type]:0;
        public static bool Unlocked(FarmSave save,int type)
        {if(type<0||type>=Species.Length)return false;for(int i=0;i<type;i++)if(Kills(save,i)<Required)return false;return true;}
        public static int Progress(FarmSave save,int type)=>type==0?100:Unlocked(save,type-1)?Math.Min(100,Kills(save,type-1)):0;
        public static int Count(FarmSave save){int count=0;while(count<Species.Length&&Unlocked(save,count))count++;return count;}
        public static bool RecordKill(FarmSave save,int type)
        {
            if(!Unlocked(save,type))return false;
            int before=Count(save);save.pigKills[type]=Math.Min(10000000,save.pigKills[type]+1);return Count(save)>before;
        }
        public static int Pick(FarmSave save,double random01)=>Math.Min(Count(save)-1,(int)(Math.Max(0,Math.Min(1,random01))*Count(save)));
    }
}
