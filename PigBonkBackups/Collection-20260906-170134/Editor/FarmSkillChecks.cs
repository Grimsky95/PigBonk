using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace PigBonk.Farm.Editor
{
    public static class FarmSkillChecks
    {
        static readonly List<string> report=new List<string>();
        static void Check(bool ok,string label){report.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines("Validation/Skills-Regression.txt",report);if(!ok)throw new Exception(label);}
        public static IEnumerator Run(FarmGame game)
        {
            report.Clear();Directory.CreateDirectory("Validation");
            var old=new FarmSave{damage=4,endurance=3,critical=2,income=1,coins=500};var legacy=new FarmRules(old);
            Check(legacy.Damage==10&&legacy.Capacity==130&&Math.Abs(legacy.CritChance-.09)<.00001&&old.skillNodes==0,"legacy bonuses preserved without spending coins");
            var rules=new FarmRules(new FarmSave{coins=10000});
            Check(FarmSkills.Nodes.Length==10&&FarmSkills.Nodes.Select(n=>n.Id).Distinct().Count()==10,"ten permanent unique skill IDs");
            Check(!rules.BuySkill(-1)&&!rules.BuySkill(10)&&!rules.BuySkill(9),"invalid and locked purchases rejected");
            rules.Save.coins=49;Check(!rules.BuySkill(0)&&rules.Save.coins==49,"insufficient funds do not mutate save");rules.Save.coins=10000;
            Check(rules.BuySkill(0)&&rules.Save.coins==9950&&rules.Damage==4,"root purchase applies damage and exact cost");
            Check(!rules.BuySkill(0)&&rules.Save.coins==9950,"owned skill cannot charge twice");
            Check(FarmSkills.Unlocked(rules.Save,1)&&FarmSkills.Unlocked(rules.Save,2)&&!FarmSkills.Unlocked(rules.Save,3),"root opens two children, grandchildren remain locked");
            foreach(var node in FarmSkills.Nodes.Skip(1)){int before=rules.Save.coins;Check(rules.BuySkill(node.Id)&&rules.Save.coins==before-node.Cost,"buy node "+node.Id+" exactly once");}
            Check(rules.Damage==7&&rules.Capacity==120&&Math.Abs(rules.CritChance-.15)<.00001&&Math.Abs(rules.Income-1.2)<.00001,"damage endurance critical and income bonuses apply");
            Check(Math.Abs(rules.ImpactAreaMultiplier-1.25)<.00001&&rules.InitialPopulation==7&&rules.MaxPopulation==10,"impact area and separate population bonuses apply");
            var restored=JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(rules.Save));restored.Sanitize();
            Check(restored.skillNodes==1023&&FarmSkills.Count(restored)==10&&restored.coins==rules.Save.coins,"all purchases and balance survive JSON reload");
            Check(FarmSkills.Sanitize(1<<9)==0&&FarmSkills.Sanitize(1<<20)==0,"orphan and unknown save bits sanitized");
            var cost=new FarmRules(new FarmSave{coins=1000});cost.BuySkill(0);cost.BuySkill(2);cost.BuySkill(6);cost.Start();
            int coins=cost.Save.coins;Check(!cost.BuySkill(1)&&cost.Save.coins==coins,"purchases blocked during active run");
            while(!cost.Exhausted)cost.Strike(false,1);
            Check(cost.Energy==0&&cost.Hits==142,"15 percent discount retains fractional stamina through final hit");
            rules.Start(rules.InitialPopulation);Check(rules.Targets.Count==7,"seven pigs at upgraded run start");
            Check(rules.TryArrival()&&rules.TryArrival()&&rules.TryArrival()&&!rules.TryArrival()&&rules.Targets.Count==10,"arrivals stop at ten-pig cap");
            while(!rules.Exhausted)rules.Strike(false,1);Check(!rules.TryArrival(),"no arrivals after exhaustion");rules.End();

            // Exercise the actual UI, then restore the isolated validation save before baseline regression.
            int previousCoins=game.Rules.Save.coins,previousSkills=game.Rules.Save.skillNodes;
            game.Rules.Save.coins=10000;game.ShowSkills();yield return null;
            var tree=game.GetComponentInChildren<FarmSkillTree>();
            Check(tree!=null&&tree.GetComponentsInChildren<FarmSkillIcon>().Length==10,"actual menu has ten vector icons");
            Canvas.ForceUpdateCanvases();
            foreach(var icon in tree.GetComponentsInChildren<FarmSkillIcon>())
            {
                var mesh=icon.canvasRenderer.GetMesh();Check(mesh!=null&&mesh.vertexCount>0,"rendered icon geometry: "+icon.Kind);
            }
            tree.SelectNode(9);Check(!tree.PurchaseButton.interactable,"locked node can be inspected but not purchased");
            tree.SelectNode(0);Check(tree.PurchaseButton.interactable,"root has active purchase button");tree.PurchaseButton.onClick.Invoke();yield return null;
            Check(game.Rules.HasSkill(0)&&game.Rules.Save.coins==9950&&!tree.PurchaseButton.interactable,"real purchase button applies bonus and becomes acquired");
            tree.SelectNode(1);Check(tree.PurchaseButton.interactable,"child button unlocked immediately after root purchase");
            foreach(var node in FarmSkills.Nodes.Skip(1)){tree.SelectNode(node.Id);tree.PurchaseButton.onClick.Invoke();}
            yield return null;
            Check(FarmSkills.Count(game.Rules.Save)==10,"all ten skills purchasable through actual UI");
            game.StartRun();yield return null;
            Check(game.Herd.Count==7&&Math.Abs(game.ImpactRadius*game.ImpactRadius/(.12f*.12f)-1.25f)<.0001f,"actual run starts with seven pigs and widened collision area");
            float deadline=Time.time+20;
            while(game.Herd.Count<10&&Time.time<deadline){game.SetAim(new Vector3(0,0,-1.75f));yield return null;}
            Check(game.Herd.Count==10,"actual run fills additional places over time");
            game.FinishRun();while(game.Rules.Active)yield return null;
            game.Rules.Save.coins=previousCoins;game.Rules.Save.skillNodes=previousSkills;game.ShowHub();
            Check(!game.Rules.Active&&game.IsValidation,"UI test finishes without player save writes");
            Debug.Log("FARM SKILLS PASS: "+report.Count+" checks");
        }
    }
}
