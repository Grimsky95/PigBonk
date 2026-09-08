using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace PigBonk.Farm.Editor
{
    [InitializeOnLoad]
    public static class FarmReworkVerification
    {
        const string Flag="PigBonk.rework-verify",Report="Validation/GUIPro-Campaign-Regression.txt";
        static readonly List<string> lines=new List<string>();static bool running,background;static double started;static string playerSave,backupSave;static float timeScale;
        static FarmReworkVerification(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=State;}
        static void Poll()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            if(File.Exists(Flag)&&!running&&!SessionState.GetBool("FarmReworkRunning",false))
            {
                if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
                lines.Clear();Directory.CreateDirectory("Validation");running=true;started=EditorApplication.timeSinceStartup;SessionState.SetBool("FarmReworkRunning",true);
                EditorApplication.isPlaying=true;
            }
            if(running&&EditorApplication.timeSinceStartup-started>240)End("Verification timed out");
        }
        static void State(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("FarmReworkRunning",false))return;
            running=true;started=EditorApplication.timeSinceStartup;var game=UnityEngine.Object.FindAnyObjectByType<FarmGame>();
            if(game==null){End("FarmGame missing");return;}
            background=Application.runInBackground;timeScale=Time.timeScale;Application.runInBackground=true;Time.timeScale=1;EditorApplication.isPaused=false;
            playerSave=PlayerPrefs.GetString("PigBonk.Farm.v1","");backupSave=PlayerPrefs.GetString("PigBonk.Farm.v1.backup","");
            game.StartCoroutine(Guard(Run(game)));
        }
        static IEnumerator Guard(IEnumerator routine)
        {
            while(true){bool next;try{next=routine.MoveNext();}catch(Exception e){End(e.ToString());yield break;}if(!next)yield break;yield return routine.Current;}
        }
        static void Check(bool valid,string label){lines.Add((valid?"PASS ":"FAIL ")+label);File.WriteAllLines(Report,lines);if(!valid)throw new Exception(label);}
        static void End(string error)
        {
            if(error!=null){lines.Add("FAIL "+error);Debug.LogError(error);}
            File.WriteAllLines(Report,lines);SessionState.SetBool("FarmReworkRunning",false);running=false;
            if(File.Exists(Flag))File.Delete(Flag);Application.runInBackground=background;Time.timeScale=timeScale;EditorApplication.isPlaying=false;
        }
        static void Reset(FarmGame game)
        {JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new FarmSave()),game.Rules.Save);game.Rules.Save.Sanitize();}
        static void RulesChecks()
        {
            var s=new FarmSave{coins=50,skillNodes=3,owned=7,pigKills=new int[16]};s.Sanitize();
            Check(s.billDueDay==4&&s.campaignDay==0&&s.coins==50&&s.skillNodes==3&&s.owned==7,"legacy progress preserved; first deadline starts at day four");
            for(int day=1;day<=4;day++)
            {
                FarmCampaign.BeginRun(s);FarmCampaign.CompleteRun(s,2,10,1,25);FarmCampaign.CompleteRun(s,2,10,1,25);
                Check(s.campaignDay==day&&FarmCampaign.DaysLeft(s)==4-day,"one completed run advances exactly one day: "+day);
                Check(FarmCampaign.Defer(s)==(day<4),"deferral only before the fourth-day deadline: "+day);
            }
            Check(!FarmCampaign.CanStart(s),"day five cannot bypass the unpaid bill");
            Check(FarmCampaign.Pay(s)&&s.coins==0&&s.billIndex==1&&s.billDueDay==8,"last-day payment accepted and fresh four-day deadline");
            Check(FarmCampaign.Current(s).Amount==200&&s.billChoices.Length==3&&s.billChoices.Distinct().Count()==3,"water bill increases to 200; three distinct rewards");
            var restored=JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(s));restored.Sanitize();
            Check(restored.billRewardPending&&restored.billChoices.SequenceEqual(s.billChoices),"pending reward choices survive reload without reroll");
            Check(!FarmCampaign.CanStart(restored)&&!FarmCampaign.Pay(restored),"pending reward prevents another run and a duplicate payment");
            int chosen=s.billChoices[0];Check(FarmCampaign.Choose(s,chosen)&&s.billBonuses[chosen]==1&&!FarmCampaign.Choose(s,chosen),"exactly one bonus applied, once");
            Check(FarmCampaign.CanStart(s),"selecting bonus allows the next run");
            var poor=new FarmSave{coins=10,campaignDay=4,billDueDay=4,skillNodes=1023,owned=63,equipped=5,decorOwned=63,totalKills=500,billBonuses=Enumerable.Repeat(2,9).ToArray(),pigKills=Enumerable.Repeat(200,16).ToArray()};poor.Sanitize();
            Check(!FarmCampaign.Pay(poor)&&poor.coins==10,"insufficient money never buys or deducts a bill");
            var fresh=FarmCampaign.Bankruptcy(poor);
            Check(fresh!=null&&fresh.coins==0&&fresh.skillNodes==0&&fresh.owned==1&&fresh.decorOwned==0&&fresh.totalKills==0&&fresh.billBonuses.Sum()==0&&FarmPigCollection.Count(fresh)==1,"bankruptcy resets all campaign progression");
            Check(fresh.bankruptNotice&&fresh.campaignDay==0&&fresh.billDueDay==4,"bankruptcy notice precedes fresh day-one campaign");
            var interest=new FarmSave{coins=1000};interest.Sanitize();interest.billBonuses[8]=1;FarmCampaign.BeginRun(interest);FarmCampaign.CompleteRun(interest,0,1,0,0);FarmCampaign.CompleteRun(interest,0,1,0,0);
            Check(interest.coins==1050&&interest.lastRunInterest==50&&interest.campaignDay==1,"interest uses opening balance and is credited exactly once");
            var q=new FarmSave();q.Sanitize();FarmCampaign.QueueUnlock(q,1);FarmCampaign.QueueUnlock(q,2);FarmCampaign.QueueUnlock(q,1);
            Check(FarmCampaign.NextReveal(q)==1,"new species reveals queue in order without duplicates");FarmCampaign.AcknowledgeReveal(q,1);
            Check(FarmCampaign.NextReveal(q)==2,"acknowledging first reveal keeps the second one");
            var basis=new FarmRules(new FarmSave());var buff=new FarmSave();buff.Sanitize();for(int i=0;i<9;i++)buff.billBonuses[i]=1;var boosted=new FarmRules(buff);
            Check(boosted.Damage==basis.Damage+2&&boosted.Capacity==basis.Capacity+20&&boosted.CritChance>basis.CritChance,"damage, stamina and critical bonuses affect live rules");
            Check(boosted.AttackRate>basis.AttackRate&&boosted.StrikeCost<basis.StrikeCost&&boosted.ImpactAreaMultiplier>basis.ImpactAreaMultiplier&&boosted.Income>basis.Income,"speed, efficiency, area and income bonuses affect live rules");
            Check(boosted.InitialPopulation==basis.InitialPopulation+1&&boosted.MaxPopulation==basis.MaxPopulation+1,"population bonus affects initial and maximum pigs");
            Check(Mathf.Abs(Mathf.DeltaAngle(FarmGame.FacingYaw(new Vector3(-1,0,.2f),0),FarmGame.FacingYaw(new Vector3(1,0,.2f),0)))>170,"aim orientation turns around the virtual table center");
            Check(FarmGame.FacingYaw(new Vector3(0,0,.2f),73)==73,"orientation remains stable at the center");
        }
        static Transform Menus(FarmGame game)=>game.transform.Find("FARM Interface/Safe area/Menus");
        static void Layout(Transform root)
        {
            Canvas.ForceUpdateCanvases();var overflow=new List<string>();
            foreach(var t in root.GetComponentsInChildren<Text>())
                if(!string.IsNullOrWhiteSpace(t.text)&&t.preferredHeight>t.rectTransform.rect.height+4)overflow.Add(t.text.Replace("\n"," / ")+" ["+t.preferredHeight.ToString("0")+">"+t.rectTransform.rect.height.ToString("0")+"]");
            Check(overflow.Count==0,"text fits "+root.name+": "+string.Join("; ",overflow));
        }
        static void Raycast(FarmGame game,Button button)
        {
            Canvas.ForceUpdateCanvases();var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(game.View,button.transform.position)},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"pointer reaches "+button.name);
        }
        static void Capture(FarmGame game,string name)
        {
            typeof(FarmMenuChecks).GetMethod("Capture",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{game,"GUIPro-"+name+".png"});
        }
        static IEnumerator Run(FarmGame game)
        {
            yield return null;yield return null;Check(game.IsValidation,"test session cannot write player saves");RulesChecks();
            foreach(string icon in new[]{"hammer","critical","pigs","bank","speed","battery","impact","FrameBlue","button","surface","joystick","coin","spark","vignette"})
                Check(FarmMenuUI.Sprite(icon)!=null,"GUI Pro imported sprite: "+icon);
            Reset(game);game.Rules.Save.coins=1200;game.Rules.Save.skillNodes=7;
            for(int i=0;i<4;i++)game.Rules.Save.pigKills[i]=100;game.Rules.Save.pigKills[4]=30;
            game.ShowHub();yield return null;Capture(game,"Hub");Layout(Menus(game));
            var play=Menus(game).GetComponentsInChildren<Button>().First(b=>b.name.StartsWith("COMMENCER"));Raycast(game,play);
            var feel=play.GetComponent<FarmButtonFeel>();feel.OnPointerDown(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left});yield return new WaitForSecondsRealtime(.1f);Check(play.transform.localScale.x<.99f,"GUI Pro button depresses smoothly");feel.OnPointerUp(null);
            game.ShowSkills();yield return null;var tree=game.GetComponentInChildren<FarmSkillTree>();Check(tree.GetComponentsInChildren<FarmSkillIcon>().Length==10,"ten original skill branches retained");
            Capture(game,"Skills");Layout(tree.transform);int coins=game.Rules.Save.coins;tree.SelectNode(3);yield return null;Capture(game,"SkillPopup");Layout(tree.transform);Raycast(game,tree.PurchaseButton);
            Check(game.Rules.Save.coins==coins&&tree.GetComponentInChildren<FarmPopupAnchor>()!=null,"selecting talent opens anchored details without buying");
            tree.BuySelected();Check(game.Rules.HasSkill(3)&&game.Rules.Save.coins<coins,"talent purchase still applies and unlocks branches");
            game.ShowPigs();yield return null;var pigs=game.GetComponentInChildren<FarmPigMenu>();Check(pigs.GetComponentsInChildren<Image>().Count(x=>x.name=="Portrait")==16,"all sixteen species remain on shelves");Capture(game,"Pigs");Layout(pigs.transform);
            pigs.SelectSpecies(5);yield return null;Capture(game,"PigPopup");Layout(pigs.transform);pigs.ShelfScroll.verticalNormalizedPosition=0;yield return null;Check(pigs.ShelfScroll.verticalNormalizedPosition<.02f,"last shelf reachable");
            game.ShowHammers();yield return null;var shop=game.GetComponentInChildren<FarmShopMenu>();Check(shop.GetComponentsInChildren<RawImage>().Length==12,"six hammers and six decorations retained");Capture(game,"Shop");Layout(shop.transform);
            shop.SelectItem(false,1);yield return null;Capture(game,"HammerPopup");Layout(shop.transform);Raycast(game,shop.ActionButton);shop.Purchase();Check(game.Rules.Save.equipped==1,"shop purchase equips hammer");
            shop.SelectItem(true,0);yield return null;Capture(game,"DecorPopup");Layout(shop.transform);
            game.ShowRecords();yield return null;Capture(game,"Records");Layout(Menus(game));
            Reset(game);game.StartRun();yield return null;Check(game.Rules.Active&&game.Herd.Count==5,"existing run starts with five pigs");
            foreach(var pig in game.Herd){pig.Moving=false;pig.transform.localPosition=new Vector3(.8f,0,1.5f);}
            var points=new[]{new Vector3(-1.3f,0,-1.3f),new Vector3(1.3f,0,-1.3f),new Vector3(1.4f,0,1.9f),new Vector3(-1.4f,0,1.9f)};
            var yaw=new List<float>();int before=game.Rules.Hits;
            foreach(var point in points){game.SetAim(point);yield return new WaitForSeconds(1.25f);yaw.Add(game.HammerYaw);Check(Vector3.Distance(game.Aim,point)<.001f,"aim reaches table position "+point);}
            Check(Mathf.Abs(Mathf.DeltaAngle(yaw[0],yaw[1]))>55&&Mathf.Abs(Mathf.DeltaAngle(yaw[1],yaw[2]))>70,"hand rotates progressively from face to side and rear");
            Check(game.Rules.Hits>before+4,"hammer cycles repeatedly while moving");
            game.SetAim(new Vector3(0,0,-1.55f));yield return new WaitForSeconds(1);
            Capture(game,"Run");Layout(game.GetComponentInChildren<FarmArcadeHUD>().transform);
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=game.View.pixelRect.center},hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponent<FarmJoystick>()!=null,"HUD leaves table center available to joystick");
            bool full=false,windup=false,reset=false;var rotations=new List<Quaternion>();float until=Time.realtimeSinceStartup+1.6f;
            while(Time.realtimeSinceStartup<until){if(game.HammerPhase=="Impact"&&game.StrikeProgress>.999f)full=true;if(game.HammerPhase=="Windup")windup=true;if(game.HammerPhase=="Rebound"&&game.StrikeProgress<.001f)reset=true;rotations.Add(game.HammerTransform.rotation);yield return null;}
            Check(full&&reset&&windup,"orange countdown completes at impact, resets, and backswing is present");
            Check(rotations.Select(x=>Mathf.RoundToInt(x.eulerAngles.x)).Distinct().Count()>10,"hammer has continuously interpolated poses");
            Check(game.LastImpact=="table","empty marked area produces wood impact");
            // Place one target under the reticle, then observe a true pig hit.
            var victim=game.Herd[0];victim.transform.localPosition=game.ImpactPoint;victim.Moving=false;int hp=victim.State.HP;until=Time.realtimeSinceStartup+2;
            while(victim.State.HP==hp&&Time.realtimeSinceStartup<until)yield return null;
            Check(victim.State.HP<hp&&game.LastImpact=="pig","marked pig receives damage at hammer contact");
            typeof(FarmRules).GetProperty("Energy").SetValue(game.Rules,1);until=Time.realtimeSinceStartup+5;
            while(game.Rules.Active&&Time.realtimeSinceStartup<until)yield return null;
            Check(!game.Rules.Active&&game.DropComplete&&game.Rules.Energy==0,"exhausted hammer drops and settles before run ends");
            Check(game.Rules.Save.campaignDay==1&&game.Rules.Save.awaitingBill,"run result advances one day and requires bill decision");
            Capture(game,"Summary");Layout(Menus(game));game.ContinueAfterRun();yield return null;game.Rules.Save.coins=80;game.ShowBills();yield return null;Capture(game,"Bill");Layout(Menus(game));
            var pay=Menus(game).GetComponentsInChildren<Button>().First(x=>x.name.StartsWith("Payer"));Raycast(game,pay);pay.onClick.Invoke();yield return null;Check(game.Rules.Save.billRewardPending,"bill button opens reward choice");Capture(game,"Bonuses");Layout(Menus(game));
            int option=game.Rules.Save.billChoices[0];game.ChooseBillBonus(option);yield return null;Check(!game.Rules.Save.billRewardPending&&FarmCampaign.Level(game.Rules.Save,option)==1,"card choice returns to workshop with bonus");
            FarmCampaign.QueueUnlock(game.Rules.Save,1);FarmCampaign.QueueUnlock(game.Rules.Save,2);game.ContinueAfterRun();yield return null;Capture(game,"Unlock");Layout(Menus(game));game.AcknowledgePig(1);yield return null;Check(FarmCampaign.NextReveal(game.Rules.Save)==2,"UI continues through multiple new pig reveals");
            game.Rules.Save.pendingPigReveals=0;game.Rules.Save.campaignDay=4;game.Rules.Save.billDueDay=4;game.Rules.Save.awaitingBill=true;game.DeferBill();yield return null;Capture(game,"Bankruptcy");Layout(Menus(game));Check(game.Rules.Save.bankruptNotice&&game.Rules.Save.coins==0,"last-day refusal shows actual bankruptcy flow");
            game.AcceptBankruptcy();yield return null;Check(FarmCampaign.CanStart(game.Rules.Save),"fresh game can start after bankruptcy acknowledgement");
            Check(PlayerPrefs.GetString("PigBonk.Farm.v1","")==playerSave&&PlayerPrefs.GetString("PigBonk.Farm.v1.backup","")==backupSave,"real player save and backup remain byte-for-byte unchanged");
            End(null);
        }
    }
}
