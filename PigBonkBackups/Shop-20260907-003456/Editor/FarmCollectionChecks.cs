using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
namespace PigBonk.Farm.Editor
{
    public static class FarmCollectionChecks
    {
        static readonly List<string> report=new List<string>();
        static void Check(bool ok,string message){report.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines("Validation/Collection-Regression.txt",report);if(!ok)throw new Exception(message);}
        public static IEnumerator Run(FarmGame game)
        {
            report.Clear();Directory.CreateDirectory("Validation");
            var save=new FarmSave{totalKills=83,coins=1234,damage=2};save.Sanitize();
            Check(save.pigKills.Length==16&&save.totalKills==83&&save.coins==1234&&save.damage==2,"old save retains totals, coins and upgrades; species tracking starts clean");
            Check(FarmPigCollection.Count(save)==1&&FarmPigCollection.Unlocked(save,0),"only Classic initially unlocked");
            for(int i=0;i<30;i++)FarmPigCollection.RecordKill(save,0);
            Check(FarmPigCollection.Progress(save,1)==30&&!FarmPigCollection.Unlocked(save,1),"30 Classics killed means 30 percent toward Mini");
            Check(!FarmPigCollection.RecordKill(save,1)&&save.pigKills[1]==0,"locked species cannot progress");
            for(int i=30;i<99;i++)FarmPigCollection.RecordKill(save,0);
            Check(FarmPigCollection.Count(save)==1,"99 kills do not unlock early");
            Check(FarmPigCollection.RecordKill(save,0)&&FarmPigCollection.Count(save)==2,"hundredth Classic unlocks exactly the Mini");
            Check(!FarmPigCollection.RecordKill(save,0)&&FarmPigCollection.Progress(save,2)==0,"extra Classics do not progress the next species");
            for(int i=0;i<30;i++)FarmPigCollection.RecordKill(save,1);
            Check(FarmPigCollection.Progress(save,2)==30,"30 Minis progress the Costaud independently");
            var restored=JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(save));restored.Sanitize();
            Check(restored.pigKills[0]==101&&restored.pigKills[1]==30&&FarmPigCollection.Count(restored)==2,"per-species progress persists across save reload");
            for(int i=0;i<1000;i++)CheckPick(save,i/999.0);
            Check(FarmPigCollection.Pick(save,0)==0&&FarmPigCollection.Pick(save,1)==1,"random draw includes old and new species at both bounds");
            var malformed=new FarmSave{pigKills=new[]{-5,999999999}};malformed.Sanitize();
            Check(malformed.pigKills.Length==16&&malformed.pigKills[0]==0&&FarmPigCollection.Count(malformed)==1,"malformed counts are bounded and cannot bypass the chain");
            var lethalSave=new FarmSave{pigKills=new int[16]};lethalSave.pigKills[0]=99;var lethal=new FarmRules(lethalSave,new System.Random(12));lethal.Start();
            var hp=typeof(FarmPigState).GetProperty("HP");hp.SetValue(lethal.Selected,3);lethal.Strike(true,1);
            Check(lethalSave.pigKills[0]==99,"nonlethal hit does not increment collection");
            var target=lethal.Selected;var hit=lethal.Strike(true,1);
            Check(hit.Killed&&lethalSave.pigKills[0]==100&&lethal.LastUnlockedSpecies==1,"actual lethal strike unlocks new species at 100");
            Check(!lethal.StrikeTarget(target,1).Accepted&&lethalSave.pigKills[0]==100,"dead target cannot increment progress twice");
            var all=new FarmSave{pigKills=Enumerable.Repeat(100,16).ToArray()};var rules=new FarmRules(all,new System.Random(78));var seen=new HashSet<int>();
            for(int i=0;i<128;i++){rules.Start(5);foreach(var pig in rules.Targets)seen.Add(pig.Type);rules.End();}
            Check(seen.Count==16,"all sixteen unlocked species can spawn in actual rules");
            var fresh=new FarmRules(new FarmSave(),new System.Random(19));fresh.Start(5);
            Check(fresh.Targets.All(p=>p.Type==0),"new runs never spawn locked species");
            foreach(var species in FarmPigCollection.Species)
            {
                var portrait=Resources.Load<Sprite>("PigBonkGame/Portraits/"+species.Asset);
                Check(portrait!=null&&portrait.rect.width>=256,"collection portrait imported: "+species.Asset);
                var model=Resources.Load<GameObject>("PigBonkGame/Models/"+species.Asset);
                Check(model!=null&&model.GetComponentInChildren<Animation>()!=null,"animated model available: "+species.Asset);
                if(Array.IndexOf(FarmPigCollection.Species,species)>=6||species.Asset=="PIG_Armored")
                {
                    Check(model.GetComponentsInChildren<SkinnedMeshRenderer>().Length==1,"costume consolidated into one skinned renderer: "+species.Asset);
                    Check(model.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Any(m=>m!=null&&m.name.StartsWith("PB_")),"authored costume materials imported: "+species.Asset);
                }
            }
            game.ShowPigs();yield return null;Canvas.ForceUpdateCanvases();
            var menu=game.GetComponentInChildren<FarmPigMenu>();
            Check(menu!=null&&menu.GetComponentsInChildren<Image>().Count(i=>i.name=="Portrait")==16,"actual collection shelf contains all sixteen species");
            Check(menu.ShelfScroll.content.rect.height>menu.ShelfScroll.viewport.rect.height&&menu.ShelfScroll.vertical,"shelves scroll in portrait layout");
            menu.SelectSpecies(1);Check(menu.Selected==1&&menu.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("0 / 100")),"next species displays its progress and requirement");
            menu.SelectSpecies(15);Check(menu.Selected==15,"last locked species can be inspected");
            menu.ShelfScroll.verticalNormalizedPosition=0;yield return null;Check(menu.ShelfScroll.verticalNormalizedPosition<.01f,"last shelf is reachable by scrolling");
            game.ShowHub();yield return null;
            Check(game.GetComponentsInChildren<Text>().Any(t=>t.text=="LES COCHONS"),"hub exposes collection entry");
            Check(game.IsValidation,"collection tests never write player save");
            Debug.Log("FARM COLLECTION PASS: "+report.Count+" checks");
        }
        static void CheckPick(FarmSave save,double random){int pick=FarmPigCollection.Pick(save,random);if(pick<0||pick>1)throw new Exception("locked species picked");}
    }
}
