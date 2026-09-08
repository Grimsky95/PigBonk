namespace PigBonk.Farm
{
 public sealed class DecorSpec
 {
  public readonly string Name,Bonus,Asset;public readonly int Price;
  public DecorSpec(string asset,string name,int price,string bonus){Asset=asset;Name=name;Price=price;Bonus=bonus;}
 }
 public static class FarmDecor
 {
  public static readonly DecorSpec[] Items={
   new DecorSpec("Clover","Trèfle chanceux",240,"+3 points de chance de critique."),
   new DecorSpec("Clock","Réveil Groin-Groin",380,"+8 % de vitesse d’attaque pour tous les marteaux."),
   new DecorSpec("Thermos","Thermos du courage",280,"+15 endurance au début de chaque run."),
   new DecorSpec("Chest","Coffret de fortune",450,"+12 % de pièces gagnées sur les cochons."),
   new DecorSpec("Crystal","Lampe cristal",340,"+15 % de surface d’impact du marteau."),
   new DecorSpec("Anvil","Enclume miniature",300,"+1 dégât à chaque frappe.")
  };
 }
}
