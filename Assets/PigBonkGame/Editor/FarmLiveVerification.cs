using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
namespace PigBonk.Farm.Editor
{
 [InitializeOnLoad]
 public static class FarmLiveVerification
 {
  static readonly List<string> report=new List<string>();
  static bool running,previousBackground;static double started;static float previousScale=1;
  static FarmLiveVerification(){EditorApplication.update+=Poll;EditorApplication.playModeStateChanged+=State;}
  static void Poll()
  {
   if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
   if(File.Exists("PigBonk.live-verify")&&!running&&!SessionState.GetBool("PigBonkLiveRunning",false))
   {
    if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
    try{FarmSetup.Prepare();FarmSculptSetup.Prepare();FarmShopSetup.Prepare();FarmDestructionSetup.Prepare();running=true;started=EditorApplication.timeSinceStartup;report.Clear();SessionState.SetBool("PigBonkLiveRunning",true);EditorApplication.isPlaying=true;}
    catch(Exception e){End(e.ToString());}
   }
   if(SessionState.GetBool("PigBonkLiveRunning",false)&&EditorApplication.timeSinceStartup-started>180)End("Timeout");
  }
  static void State(PlayModeStateChange state)
  {
   if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("PigBonkLiveRunning",false))
   {running=true;started=EditorApplication.timeSinceStartup;var game=UnityEngine.Object.FindAnyObjectByType<FarmGame>();if(game==null){End("FarmGame absent de la scène active");return;}previousScale=Time.timeScale;previousBackground=Application.runInBackground;Application.runInBackground=true;EditorApplication.isPaused=false;game.StartCoroutine(Guard(Run(game)));}
  }
  static IEnumerator Guard(IEnumerator routine)
  {while(true){bool next;try{next=routine.MoveNext();}catch(Exception e){End(e.ToString());yield break;}if(!next)yield break;yield return routine.Current;}}
  static void Check(bool ok,string label){report.Add((ok?"PASS ":"FAIL ")+label);Debug.Log("LIVE "+report.Last());if(!ok)throw new Exception(label);}
  static IEnumerator Run(FarmGame game)
  {
   yield return null;yield return null;
   Check(game.IsValidation,"player save writes disabled during verification");
   if(File.Exists("PigBonk.preview-only"))
   {
    game.StartRun();yield return null;game.SetAim(game.Herd[0].transform.localPosition);var pictures=new List<Color[]>();
    foreach(string phase in new[]{"Lift","Swing","Impact","Rebound"})
    {float deadline=Time.realtimeSinceStartup+4;while(game.HammerPhase!=phase&&Time.realtimeSinceStartup<deadline){game.SetAim(game.Herd[0].transform.localPosition);yield return null;}pictures.Add(RenderFrame(game));yield return null;}
    typeof(FarmRules).GetProperty("Energy").SetValue(game.Rules,1);while(!game.Dropping&&game.Rules.Active)yield return null;yield return new WaitForSeconds(.25f);pictures.Add(RenderFrame(game));while(game.Rules.Active)yield return null;pictures.Add(RenderFrame(game));
    var atlas=new Texture2D(360*pictures.Count,640,TextureFormat.RGB24,false);for(int i=0;i<pictures.Count;i++)atlas.SetPixels(i*360,0,360,640,pictures[i]);atlas.Apply();File.WriteAllBytes("Validation/Motion-Review.png",atlas.EncodeToPNG());UnityEngine.Object.Destroy(atlas);
    File.Delete("PigBonk.preview-only");End(null);yield break;
   }
   if(File.Exists("PigBonk.ui-review"))
   {var review=FarmMenuChecks.Run(game);while(review.MoveNext())yield return review.Current;End(null);yield break;}
   // Import, orientation and animation samples are checked in the actual project.
   var destruction=FarmDestructionChecks.Run(game);while(destruction.MoveNext())yield return destruction.Current;
   var menus=FarmMenuChecks.Run(game);while(menus.MoveNext())yield return menus.Current;
   var shop=FarmShopChecks.Run(game);while(shop.MoveNext())yield return shop.Current;
   var collection=FarmCollectionChecks.Run(game);while(collection.MoveNext())yield return collection.Current;
   var skills=FarmSkillChecks.Run(game);while(skills.MoveNext())yield return skills.Current;
   FarmSculptChecks.Run();FarmRulesChecks.Run();FarmRigChecks.Run();FarmArcadeChecks.Run();
   foreach(var asset in FarmRules.PigAssets){var prefab=Resources.Load<GameObject>("PigBonkGame/Models/"+asset);Check(prefab.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("Upper_")||t.name.StartsWith("Lower_"))==8,asset+" has upper and lower leg joints");}
   var path=FarmNavigation.Path(new Vector3(.4f,0,2.05f),new Vector3(1.25f,0,1.1f),.27f);
   Check(path.Count>0&&path.All(p=>FarmNavigation.Clear(p,.27f)),"obstacle path uses clear waypoints");
   game.StartRun();game.SetAim(new Vector3(0,0,-1.7f));
   Check(game.Herd.Count==5&&game.Busy,"five pigs and automatic strike sequence start together");
   FarmRigChecks.CheckDamage(game);
   var pigs=game.Herd.ToArray();var distances=pigs.Select(p=>p.DistanceWalked).ToArray();
   var joystick=game.GetComponentInChildren<FarmJoystick>();
   yield return new WaitForSeconds(.12f);
   Vector3 before=game.Aim;
   var pointer=new PointerEventData(EventSystem.current){pointerId=50,button=PointerEventData.InputButton.Left,position=new Vector2(Screen.width*.5f,Screen.height*.3f)};
   joystick.OnPointerDown(pointer);pointer.position+=new Vector2(150,0);joystick.OnDrag(pointer);
   Check(joystick.AcceptInput&&joystick.Value.x>.3f,"joystick remains active during the swing");
   yield return new WaitForSeconds(.35f);joystick.OnPointerUp(pointer);
   Check(game.Aim.x>before.x+.1f,"held joystick moves aim while auto striking");
   game.SetAim(new Vector3(0,0,-1.75f));
   int initial=game.Rules.Hits;yield return new WaitForSeconds(4);
   Check(game.Rules.Hits>=initial+4,"hammer repeats without clicks");
   for(int i=0;i<pigs.Length;i++)if(pigs[i]!=null)Check(pigs[i].DistanceWalked>distances[i]+.08f,"pig "+i+" independently walks across the table");
   foreach(var pig in game.Herd)Check(FarmNavigation.Clear(pig.transform.localPosition,pig.Radius),"pig avoids props and edges");
   // Exhaust a full run faster; the normal-speed input test above already passed.
   Time.timeScale=5;
   bool observedDrop=false;int hitsAtDrop=0;float timeout=Time.realtimeSinceStartup+40;
   while(game.Rules.Active&&Time.realtimeSinceStartup<timeout)
   {if(game.Dropping&&!observedDrop){observedDrop=true;hitsAtDrop=game.Rules.Hits;Check(game.Rules.Energy==0,"drop begins at zero stamina");}yield return null;}
   Time.timeScale=previousScale;
   Check(!game.Rules.Active&&observedDrop&&game.DropComplete,"hammer settles before run summary");
   Check(game.Rules.Hits==hitsAtDrop&&game.Rules.Energy==0,"no extra strikes or negative stamina after release");
   Check(Mathf.Abs(game.HammerTransform.up.y)>.9f,"released hammer lies flat on table");
   Check(game.HammerTransform.position.y>=0&&game.HammerTransform.position.y<1,"released hammer remains at tabletop height");
   foreach(var pig in game.Herd)Check(!pig.Moving,"pigs stop at run end");
   game.Rules.Save.owned=63;
   for(int equipment=0;equipment<6;equipment++)
   {
    game.Rules.Save.equipped=equipment;game.EquipVisual();
    var fall=(IEnumerator)typeof(FarmGame).GetMethod("DropHammer",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(game,null);
    while(fall.MoveNext())yield return fall.Current;
    float lowest=float.MaxValue,highest=float.MinValue;int count=0;Vector3 sum=Vector3.zero;
    foreach(var filter in game.HammerTransform.GetComponentsInChildren<MeshFilter>())
    {Check(filter.sharedMesh.isReadable,"hammer mesh CPU data enabled: "+equipment);
     foreach(var vertex in filter.sharedMesh.vertices){var world=filter.transform.TransformPoint(vertex);lowest=Mathf.Min(lowest,world.y);highest=Mathf.Max(highest,world.y);sum+=world;count++;}}
    Check(count>0&&lowest>=-.005f&&lowest<.025f&&highest<1.5f,"hammer "+equipment+" actual mesh rests on wood, min="+lowest.ToString("F4"));
    Vector3 screen=game.View.WorldToViewportPoint(sum/Mathf.Max(1,count));
    Check(screen.z>0&&screen.x>0&&screen.x<1&&screen.y>0&&screen.y<1,"hammer "+equipment+" remains inside camera view after release");
   }
   var save=new FarmSave{equipped=3,owned=9};var rules=new FarmRules(save);rules.Start();for(int i=0;i<40&&!rules.Exhausted;i++)rules.Strike(false,1);
   Check(rules.Energy==0&&rules.Hits==34,"heavy hammer consumes final partial stamina and stops at zero");
   End(null);
  }
  static void End(string failure)
  {
   if(failure!=null){report.Add("FAIL "+failure);Debug.LogError("LIVE "+failure);}
   if(File.Exists("PigBonk.ui-review"))File.Delete("PigBonk.ui-review");
   Time.timeScale=previousScale;Application.runInBackground=previousBackground;Directory.CreateDirectory("Validation");File.WriteAllLines("Validation/Continuous-Regression.txt",report);
   SessionState.SetBool("PigBonkLiveRunning",false);if(File.Exists("PigBonk.live-verify"))File.Delete("PigBonk.live-verify");running=false;
   EditorApplication.isPlaying=false;
   if(Application.isBatchMode)EditorApplication.Exit(failure==null?0:1);
  }
  static Color[] RenderFrame(FarmGame game)
  {
   var view=game.View;var canvas=game.GetComponentInChildren<Canvas>();bool enabled=canvas.enabled;var oldTarget=view.targetTexture;var oldRect=view.rect;float oldAspect=view.aspect;var active=RenderTexture.active;
   var target=new RenderTexture(360,640,24){antiAliasing=4};var pixels=new Texture2D(360,640,TextureFormat.RGB24,false);
   try{canvas.enabled=false;view.targetTexture=target;view.rect=new Rect(0,0,1,1);view.aspect=9f/16;view.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,360,640),0,0);pixels.Apply();return pixels.GetPixels();}
   finally{canvas.enabled=enabled;view.targetTexture=oldTarget;view.rect=oldRect;view.aspect=oldAspect;RenderTexture.active=active;target.Release();UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(pixels);}
  }
 }
}
