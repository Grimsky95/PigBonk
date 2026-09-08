using UnityEngine;
using UnityEngine.UI;
using static PigBonk.Farm.FarmMenuUI;

namespace PigBonk.Farm
{
    public static class FarmArcadeScreens
    {
        static void Pig(Transform parent,string asset,Vector2 at,float size)
        {
            var image=Rect(parent,asset,at,Vector2.one*size).gameObject.AddComponent<Image>();image.sprite=Resources.Load<Sprite>("PigBonkGame/Portraits/"+asset);image.preserveAspect=true;image.raycastTarget=false;
        }
        public static void Hub(Transform parent,FarmGame game)
        {
            var body=Background(parent,"Atelier accueil");Brand(body,game.Rules.Save.coins);
            Art(body,"Ribbon",new Vector2(0,-222),new Vector2(960,145),1);
            Text(body,"PRÊT À TOUT CASSER ?",new Vector2(0,-215),new Vector2(850,75),47,Cream,1);
            var hero=Frame(body,"La bande de l’atelier",new Vector2(0,-594),new Vector2(976,538),"Wood",1);
            Text(hero.transform,"PETITS COCHONS. GROS BONKS.",new Vector2(0,207),new Vector2(844,64),32,Cream);
            Art(hero.transform,"Shelf",new Vector2(0,-127),new Vector2(900,65)).preserveAspect=false;
            int count=FarmPigCollection.Count(game.Rules.Save);int other=Mathf.Clamp(count-1,0,15);
            Pig(hero.transform,FarmPigCollection.Species[other].Asset,new Vector2(-257,-1),352);
            Pig(hero.transform,"PIG_Classic",new Vector2(0,6),481);
            var tool=Rect(hero.transform,"Equipped hammer preview",new Vector2(279,-2),new Vector2(351,283)).gameObject.AddComponent<RawImage>();tool.texture=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+game.Rules.Hammer.Asset);tool.raycastTarget=false;
            Icon(hero.transform,"spark",new Vector2(-153,113),42);Icon(hero.transform,"spark",new Vector2(172,71),26);
            Text(hero.transform,game.Rules.Hammer.Name,new Vector2(0,-186),new Vector2(808,60),36,Gold);
            var stats=Rect(body,"Ready stats",new Vector2(0,-943),new Vector2(976,126),1);
            Stat(stats,"hammer",game.Rules.Damage.ToString(),"DÉGÂTS",new Vector2(-248,0),new Vector2(476,126));
            Stat(stats,"battery",game.Rules.Capacity.ToString(),"ENDURANCE",new Vector2(248,0),new Vector2(476,126));
            var play=Button(body,"COMMENCER UNE RUN",new Vector2(0,713),new Vector2(980,155),game.StartRun,true,-1,"Mint","play",43);
            string[] names={"AMÉLIORATIONS","LES COCHONS","BOUTIQUE"},assets={"hammer","pigs","shop"};
            UnityEngine.Events.UnityAction[] actions={game.ShowSkills,game.ShowPigs,game.ShowHammers};
            for(int i=0;i<3;i++)
            {
                var tile=Frame(body,names[i],new Vector2((i-1)*326,466),new Vector2(310,262),i==1?"Coral":"Blue",-1);tile.raycastTarget=true;
                var b=tile.gameObject.AddComponent<Button>();b.targetGraphic=tile;b.transition=Selectable.Transition.None;b.onClick.AddListener(actions[i]);tile.gameObject.AddComponent<FarmButtonFeel>();
                Icon(tile.transform,assets[i],new Vector2(0,31),139);Text(tile.transform,names[i],new Vector2(0,-85),new Vector2(284,48),25,Cream);
                string value=i==0?FarmSkills.Count(game.Rules.Save)+" / 10":i==1?count+" / 16":"Équipe-toi !";
                Text(tile.transform,value,new Vector2(0,-45),new Vector2(267,35),23,Muted,body:true);
            }
            Button(body,"PROGRESSION & RECORDS",new Vector2(0,238),new Vector2(972,114),game.ShowRecords,true,-1,"Blue","trophy",32);
            Text(body,"Glisse pour viser. Le marteau fait le reste.",new Vector2(0,113),new Vector2(945,49),26,Muted,-1,body:true);
        }
        public static void Summary(Transform parent,FarmGame game)
        {
            var body=Background(parent,"Bilan arcade");Brand(body,game.Rules.Save.coins);
            Art(body,"Ribbon",new Vector2(0,-270),new Vector2(984,173),1);Text(body,"BIEN JOUÉ !",new Vector2(0,-263),new Vector2(829,85),61,Cream,1);
            var hero=Frame(body,"Run reward",new Vector2(0,-666),new Vector2(958,557),"Wood",1);
            Icon(hero.transform,"coins",new Vector2(0,88),283);Icon(hero.transform,"spark",new Vector2(-217,125),64);Icon(hero.transform,"spark",new Vector2(229,35),41);
            Text(hero.transform,"+"+game.Rules.Money.ToString("N0"),new Vector2(0,-101),new Vector2(829,98),79,Gold);
            Text(hero.transform,"PIÈCES GAGNÉES",new Vector2(0,-183),new Vector2(796,60),31,Cream);
            Stat(body,"pigs",game.Rules.Kills.ToString(),"COCHONS CASSÉS",new Vector2(-247,-94),new Vector2(476,158));
            Stat(body,"hammer",game.Rules.Hits.ToString(),"FRAPPES",new Vector2(247,-94),new Vector2(476,158));
            Stat(body,"critical",game.Rules.Crits.ToString(),"CRITIQUES",new Vector2(-247,-278),new Vector2(476,158));
            Stat(body,"trophy",game.Rules.Save.bestRun.ToString(),"RECORD",new Vector2(247,-278),new Vector2(476,158));
            Button(body,"ENCORE UNE !",new Vector2(0,355),new Vector2(962,139),game.StartRun,true,-1,"Mint","play",45);
            Button(body,"RETOUR À L’ATELIER",new Vector2(0,204),new Vector2(962,112),game.ShowHub,true,-1,"Blue","home",34);
            Text(body,"Tes gains sont sauvegardés.",new Vector2(0,84),new Vector2(940,52),26,Muted,-1,body:true);
        }
        public static void Records(Transform parent,FarmGame game)
        {
            var s=game.Rules.Save;var body=Background(parent,"Records arcade");Brand(body,s.coins);
            Art(body,"Ribbon",new Vector2(0,-249),new Vector2(980,160),1);Text(body,"LES EXPLOITS DE L’ATELIER",new Vector2(0,-244),new Vector2(848,82),43,Cream,1);
            var chest=Frame(body,"Farm chest",new Vector2(0,-660),new Vector2(960,595),"Wood",1);
            Icon(chest.transform,"trophy",new Vector2(-291,136),202);
            Text(chest.transform,"OBJECTIF 100",new Vector2(91,186),new Vector2(568,67),43,Cream);
            Text(chest.transform,"Un bonk après l’autre !",new Vector2(96,119),new Vector2(570,56),28,Muted,body:true);
            Text(chest.transform,Mathf.Min(100,s.totalKills)+" / 100 cochons",new Vector2(94,52),new Vector2(585,56),34,Gold);
            Progress(chest.transform,Mathf.Min(100,s.totalKills)/100f,new Vector2(0,-34),830,29);
            Text(chest.transform,"500 pièces + marteau en or",new Vector2(0,-105),new Vector2(845,62),31,Cream);
            Button(chest.transform,s.chestClaimed?"COFFRE RÉCUPÉRÉ":s.totalKills>=100?"OUVRIR LE COFFRE":"CASSER 100 COCHONS",new Vector2(0,-204),new Vector2(857,114),()=>{if(game.Rules.ClaimChest()){game.Persist();game.ShowRecords();}},s.totalKills>=100&&!s.chestClaimed,0,"Mint",null,34);
            string[] icons={"pigs","trophy","hammer","critical","coins","power"},values={s.totalKills.ToString("N0"),s.bestRun.ToString("N0"),s.totalHits.ToString("N0"),s.totalCrits.ToString("N0"),s.earned.ToString("N0"),s.bosses.ToString("N0")},labels={"TOTAL CASSÉS","RECORD DE RUN","FRAPPES","CRITIQUES","PIÈCES GAGNÉES","BOSS CASSÉS"};
            for(int i=0;i<6;i++)Stat(body,icons[i],values[i],labels[i],new Vector2(i%2==0?-247:247,-86-(i/2)*163),new Vector2(476,147));
            Footer(body,game);
        }
    }
    public sealed class FarmArcadeHUD:MonoBehaviour
    {
        FarmGame game;Text wallet,energy,total;Image fill;float shown=-1;int oldCoins=-1,oldEnergy=-1,oldKills=-1,oldMoney=-1;
        public Text Hint{get;private set;}
        public void Initialize(FarmGame owner)
        {
            game=owner;
            var purse=Frame(transform,"Run wallet",new Vector2(-259,-77),new Vector2(502,101),"Blue",1);Icon(purse.transform,"coin",new Vector2(-180,3),79);
            wallet=Text(purse.transform,"0",new Vector2(36,4),new Vector2(362,64),39,Gold);
            Button(transform,"Quitter",new Vector2(359,-75),new Vector2(300,97),game.FinishRun,true,1,"Blue",null,31);
            var board=Frame(transform,"Endurance board",new Vector2(0,-204),new Vector2(1018,143),"Blue",1);
            Icon(board.transform,"battery",new Vector2(-441,0),104);
            Text(board.transform,"ENDURANCE",new Vector2(-209,31),new Vector2(339,44),28,Cream);
            energy=Text(board.transform,"100 / 100",new Vector2(274,31),new Vector2(372,44),29,Cream);
            fill=Progress(board.transform,1,new Vector2(35,-23),814,32);
            var run=Frame(transform,"Run streak",new Vector2(0,-321),new Vector2(754,81),"Blue",1);
            Icon(run.transform,"pigs",new Vector2(-304,0),63);total=Text(run.transform,"",new Vector2(24,1),new Vector2(612,48),28,Cream);
            var tip=Frame(transform,"Aim hint",new Vector2(0,98),new Vector2(1000,91),"Blue",-1);
            Hint=Text(tip.transform,"Glisse pour viser • Frappe automatique",new Vector2(0,1),new Vector2(911,63),25,Cream,body:true);
        }
        public void Refresh()
        {
            if(wallet==null)return;var r=game.Rules;
            if(r.Save.coins!=oldCoins){oldCoins=r.Save.coins;wallet.text=oldCoins.ToString("N0");}
            if(!r.Active){shown=-1;return;}
            if(oldEnergy!=r.Energy){oldEnergy=r.Energy;energy.text=r.Energy+" / "+r.Capacity;}
            if(oldKills!=r.Kills||oldMoney!=r.Money){oldKills=r.Kills;oldMoney=r.Money;total.text=r.Kills+" cassés   •   +"+r.Money+" pièces";}
            float target=(float)r.Energy/r.Capacity;shown=shown<0?target:Mathf.Lerp(shown,target,1-Mathf.Exp(-14*Time.unscaledDeltaTime));fill.fillAmount=shown;fill.color=target<.2f?Coral:Color.white;
        }
    }
}
