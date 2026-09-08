using System;
namespace PigBonk.Farm
{
    public sealed class FarmSkill
    {
        public readonly int Id, Parent, Cost;
        public readonly string Name, ShortName, Description, Icon;
        public FarmSkill(int id,int parent,int cost,string name,string shortName,string description,string icon)
        {Id=id;Parent=parent;Cost=cost;Name=name;ShortName=shortName;Description=description;Icon=icon;}
    }
    // IDs are permanent save keys. Append future nodes without renumbering existing nodes.
    public static class FarmSkills
    {
        public static readonly FarmSkill[] Nodes = {
            new FarmSkill(0,-1,50,"Premier bonk","DÉGÂTS I","+2 dégâts à chaque frappe.","hammer"),
            new FarmSkill(1,0,100,"Onde de choc","IMPACT","+25 % de surface de contact du marteau. Le rayon de détection augmente pour toucher plus facilement un cochon.","impact"),
            new FarmSkill(2,0,100,"Second souffle","ENDURANCE","+20 endurance au début de chaque run.","battery"),
            new FarmSkill(3,1,160,"Point faible","CRITIQUE I","+5 points de chance de critique. Un coup critique inflige le double de dégâts.","critical"),
            new FarmSkill(4,1,180,"Poigne de fer","DÉGÂTS II","+3 dégâts supplémentaires à chaque frappe.","power"),
            new FarmSkill(5,2,150,"Toute la bande","DÉPART","+2 cochons dès le départ : 7 au lieu de 5. Le plafond passe aussi à 7 pour les accueillir.","pigs"),
            new FarmSkill(6,2,200,"Geste précis","ÉCONOMIE","−15 % d’endurance consommée par frappe, avec tous les marteaux.","efficiency"),
            new FarmSkill(7,3,300,"Instinct critique","CRITIQUE II","+5 points de chance de critique supplémentaires.","critical2"),
            new FarmSkill(8,4,250,"Tirelire rentable","PIÈCES","+20 % de pièces gagnées en cassant les cochons.","coins"),
            new FarmSkill(9,5,220,"Grande tablée","CAPACITÉ","+3 places sur la table : jusqu’à 10 cochons. Une nouvelle arrivée toutes les 6 secondes remplit les places libres.","table")
        };
        public const int Mask=(1<<10)-1;
        public static bool Has(FarmSave save,int id)=>id>=0&&id<Nodes.Length&&(save.skillNodes&(1<<id))!=0;
        public static bool Unlocked(FarmSave save,int id)=>id>=0&&id<Nodes.Length&&(Nodes[id].Parent<0||Has(save,Nodes[id].Parent));
        public static int Count(FarmSave save){int count=0;foreach(var node in Nodes)if(Has(save,node.Id))count++;return count;}
        public static int Sanitize(int bits)
        {
            bits&=Mask;
            foreach(var node in Nodes)if(node.Parent>=0&&(bits&(1<<node.Parent))==0)bits&=~(1<<node.Id);
            return bits;
        }
    }
}
