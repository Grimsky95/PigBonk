using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PigBonk.Farm.Editor
{
    public static class FarmMotionChecks
    {
        static readonly List<string> report=new List<string>();
        static bool Check(bool condition,string message)
        {report.Add((condition?"PASS ":"FAIL ")+message);Debug.Log("FARM MOTION "+report[report.Count-1]);if(!condition)Finish(1);return condition;}
        public static IEnumerator Run(FarmGame game)
        {
            yield return null;yield return null;Canvas.ForceUpdateCanvases();
            var canvas=game.GetComponentInChildren<Canvas>();var rect=canvas.GetComponent<RectTransform>();
            if(!Check(canvas.renderMode==RenderMode.ScreenSpaceCamera&&Mathf.Abs(rect.rect.width-1080)<6,"production UI retains correct size"))yield break;
            Button play=null;foreach(var button in canvas.GetComponentsInChildren<Button>())if(button.name=="COMMENCER UNE RUN")play=button;
            var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(game.View,play.transform.position)};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
            if(!Check(hits.Count>0&&hits[0].gameObject==play.gameObject,"start button raycast"))yield break;
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
            if(!Check(game.Rules.Active&&game.Herd.Count==5&&game.Rules.Targets.Count==5,"five independent pigs spawned"))yield break;
            Vector3 before=game.Herd[0].transform.localPosition;
            yield return new WaitForSeconds(1);
            if(!Check((game.Herd[0].transform.localPosition-before).magnitude>.015f,"pigs move during run"))yield break;
            foreach(var pig in game.Herd)
            {if(!Check(pig.transform.localScale.x==.6f&&Mathf.Abs(pig.transform.localPosition.x)<=1.05f&&pig.transform.localPosition.z>=-1.4f&&pig.transform.localPosition.z<=1.6f,"small pig stays on table: "+pig.State.Number))yield break;pig.Moving=false;}
            // Freeze positions only for the collision regression, not for the movement assertion.
            var target=game.Herd[0];int originalHP=target.State.HP,otherHP=game.Herd[1].State.HP;
            game.SetAim(target.transform.localPosition);game.TryStrike();game.TryStrike();
            while(game.Busy)yield return null;
            if(!Check(game.LastImpact=="pig"&&game.LastContactNumber==target.State.Number&&target.State.HP<originalHP&&game.Rules.Hits==1,"arc contacts the chosen pig once"))yield break;
            if(!Check(game.Herd[1].State.HP==otherHP,"other pig keeps its own HP"))yield break;
            int coins=game.Rules.Save.coins;originalHP=target.State.HP;
            game.SetAim(new Vector3(0,0,-1.7f));game.TryStrike();while(game.Busy)yield return null;
            if(!Check(game.LastImpact=="table"&&target.State.HP==originalHP&&game.Rules.Save.coins==coins&&game.Rules.Energy==98,"wood impact consumes one stamina without pig damage or reward"))yield break;
            game.SetAim(target.transform.localPosition);
            int guard=0;while(target.State.HP>0&&guard++<10){game.TryStrike();while(game.Busy)yield return null;}
            if(!Check(game.Rules.Kills==1&&game.Rules.Save.coins>coins&&game.Herd.Count==5&&game.Rules.Targets.Count==5,"destroyed pig is rewarded and replaced without growing population"))yield break;
            foreach(var pig in game.Herd)pig.Moving=true;
            yield return new WaitForSeconds(.5f);
            new FarmPlayChecks(game).Capture("Farm-Moving-Herd.png");
            game.FinishRun();
            foreach(var pig in game.Herd)if(!Check(!pig.Moving,"movement stops after run"))yield break;
            var rules=new FarmRules(new FarmSave());rules.Start(5);var a=rules.Targets[0];var b=rules.Targets[1];
            rules.StrikeTarget(a,1);rules.StrikeTarget(b,1);
            if(!Check(a.HP==8&&b.HP==10,"switching target preserves individual damage"))yield break;
            while(a.HP>0)rules.StrikeTarget(a,1);coins=rules.Save.coins;
            if(!Check(!rules.StrikeTarget(a,1).Accepted&&rules.Save.coins==coins,"dead target cannot award twice"))yield break;
            if(!Check(rules.ReplacePig(a)&&!rules.ReplacePig(a)&&rules.Targets.Count==5,"replacement cannot duplicate target"))yield break;
            Finish(0);
        }
        static void Finish(int code)
        {Directory.CreateDirectory("Validation");File.WriteAllLines("Validation/Motion-Regression.txt",report);SessionState.SetBool("FarmMotionValidation",false);SessionState.SetBool("FarmValidation",false);EditorApplication.Exit(code);}
    }
}
