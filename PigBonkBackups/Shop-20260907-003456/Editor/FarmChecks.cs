using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PigBonk.Farm.Editor
{
    public static class FarmRulesChecks
    {
        static int count;
        static void Check(bool condition,string name){if(!condition)throw new Exception("FARM TEST FAILED: "+name);count++;}
        [MenuItem("PigBonk/Tests des règles FARM")]
        public static void Run()
        {
            count=0;var save=new FarmSave();var rules=new FarmRules(save);
            Check(rules.Start(),"start");Check(!rules.Start(),"cannot reset stamina during run");
            var miss=rules.Strike(false,0);Check(miss.Accepted&&rules.Energy==99&&rules.HP==10&&save.coins==0&&rules.Crits==0,"miss consumes energy without damage or money");
            var crit=rules.Strike(true,0);Check(crit.Critical&&crit.Damage==4&&rules.HP==6,"critical double damage");
            for(int i=0;i<3;i++)rules.Strike(true,1);
            Check(rules.HP==0&&rules.Kills==1&&save.coins==10,"kill payout");
            Check(!rules.Strike(true,0).Accepted&&save.coins==10,"dead pig cannot pay again");
            Check(rules.NextPig()&&rules.HP==12,"next pig progression");
            Check(!rules.Upgrade(0)&&!rules.Equip(1),"no purchases mid run");
            while(!rules.Exhausted)rules.Strike(false,1);
            Check(rules.Energy==0&&!rules.Strike(true,0).Accepted,"stamina floor");
            Check(rules.End()&&!rules.End()&&save.coins==10,"idempotent end");
            Check(!rules.Upgrade(0),"insufficient coins");save.coins=1000;
            Check(rules.Upgrade(0)&&save.coins==965&&rules.Damage==4,"upgrade charges exactly once");
            Check(rules.Equip(1)&&save.coins==785&&save.equipped==1,"purchase equips");
            Check(rules.Equip(0)&&rules.Equip(1)&&save.coins==785,"owned hammer free equip");
            save.owned|=8;rules.Equip(3);rules.Start();
            while(rules.Energy>=6)rules.Strike(false,1);
            var final=rules.Strike(true,0);
            Check(final.Killed&&rules.Energy==1&&!rules.Exhausted,"heavy strike awards kill before final partial stamina");
            Check(rules.NextPig()&&rules.Strike(false,1).Accepted&&rules.Energy==0&&rules.Exhausted,"final partial stamina consumed without softlock");rules.End();
            save.totalKills=100;int before=save.coins;
            Check(rules.ClaimChest()&&save.coins==before+500&&(save.owned&16)!=0,"world reward");
            Check(!rules.ClaimChest()&&save.coins==before+500,"world reward once only");
            var restored=JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(save));restored.Sanitize();
            Check(restored.coins==save.coins&&restored.damage==1&&restored.chestClaimed&&restored.equipped==3,"save round trip");
            var invalid=new FarmSave{coins=-1,critical=999,equipped=999,owned=0};invalid.Sanitize();
            Check(invalid.coins==0&&invalid.critical==20&&invalid.equipped==0&&invalid.owned==1,"invalid save normalized");
            for(int hammer=0;hammer<6;hammer++)
            {
                var campaign=new FarmRules(new FarmSave{owned=63,equipped=hammer});campaign.Start();int guard=0;
                while(!campaign.Exhausted&&guard++<1000){campaign.Strike(true,.5);if(campaign.HP==0)campaign.NextPig();}
                Check(guard<1000&&campaign.Energy>=0&&campaign.Kills>0,"complete run hammer "+hammer);
            }
            Debug.Log("FARM RULES PASS: "+count+" assertions");
        }
    }
    public sealed class FarmPlayChecks
    {
        FarmGame game; int errors;
        public FarmPlayChecks(FarmGame target){game=target;Application.logMessageReceived+=OnLog;}
        
        void OnLog(string message,string trace,LogType type){if((type==LogType.Exception||type==LogType.Error)&&!trace.Contains("UnityEditor.Search"))errors++;}
        bool Check(bool ok,string label){if(!ok){Debug.LogError("FARM PLAY FAILED: "+label);Finish(1);}else Debug.Log("FARM PLAY PASS: "+label);return ok;}
        public IEnumerator Run()
        {
            yield return new WaitForSeconds(.6f);
            if(!Check(game.Rules!=null&&game.View!=null,"world initialized"))yield break;
            yield return new WaitForSeconds(2); Capture("Farm-Hub.png");game.StartRun();yield return new WaitForSeconds(.1f);
            int hp=game.Rules.HP;game.TryStrike();game.TryStrike();
            yield return new WaitForSeconds(.7f);
            if(!Check(game.Rules.Hits==1&&game.Rules.HP<hp&&game.Rules.Energy==99,"real socket swing hits one pig once"))yield break;
            Capture("Farm-Run.png");
            int guard=0;
            while(game.Rules.Active&&guard++<105){game.TryStrike();while(game.Busy)yield return null;yield return null;}
            if(!Check(!game.Rules.Active&&game.Rules.Hits==100&&game.Rules.Kills>0,"full run to summary"))yield break;
            Capture("Farm-Summary.png");int coins=game.Rules.Save.coins;
            game.ShowHub();game.ShowSkills();Capture("Farm-Skills.png");
            if(!Check(game.Rules.Upgrade(0)&&game.Rules.Save.coins==coins-35,"earned money purchases permanent skill"))yield break;
            game.StartRun();if(!Check(game.Rules.Damage==4&&game.Rules.Energy==100,"next run stronger and refilled"))yield break;
            Debug.Log("FARM PLAY VALIDATION COMPLETE; errors="+errors);Finish(errors>0?1:0);
        }
        public void Capture(string name)
        {
            Directory.CreateDirectory("Validation");
            Camera camera=game.View;Rect oldRect=camera.rect;RenderTexture old=camera.targetTexture;
            var rt=new RenderTexture(540,960,24);camera.targetTexture=rt;camera.rect=new Rect(0,0,1,1);
            // Batch mode has no Game view compositor. Render the same canvas in world space
            // at its matching perspective size so UI is included in the offscreen capture.
            Canvas canvas=game.GetComponentInChildren<Canvas>();RectTransform rect=canvas.GetComponent<RectTransform>();
            RenderMode mode=canvas.renderMode;Vector3 pos=rect.position,scale=rect.localScale;Quaternion rotation=rect.rotation;Vector2 size=rect.sizeDelta;
            canvas.renderMode=RenderMode.WorldSpace;rect.sizeDelta=new Vector2(1080,1920);
            rect.position=camera.transform.TransformPoint(new Vector3(0,0,.4f));rect.rotation=camera.transform.rotation;
            rect.localScale=Vector3.one*(2*.4f*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad/2)/1920);
            foreach(var label in canvas.GetComponentsInChildren<UnityEngine.UI.Text>())label.font.RequestCharactersInTexture(label.text,label.fontSize,label.fontStyle);
            foreach(var label in canvas.GetComponentsInChildren<UnityEngine.UI.Text>()){label.cachedTextGenerator.Invalidate();label.FontTextureChanged();label.SetAllDirty();label.canvasRenderer.cull=false;}
            Canvas.ForceUpdateCanvases();camera.Render();RenderTexture previous=RenderTexture.active;RenderTexture.active=rt;
            var tex=new Texture2D(540,960,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,540,960),0,0);tex.Apply();
            File.WriteAllBytes("Validation/"+name,tex.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=old;camera.rect=oldRect;UnityEngine.Object.Destroy(tex);rt.Release();UnityEngine.Object.Destroy(rt);
            canvas.renderMode=mode;rect.position=pos;rect.rotation=rotation;rect.localScale=scale;rect.sizeDelta=size;
        }
        void Finish(int code){Application.logMessageReceived-=OnLog;SessionState.SetBool("FarmValidation",false);EditorApplication.Exit(code);}
    }
}


