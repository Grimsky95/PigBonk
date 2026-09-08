using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace PigBonk.Farm.Editor
{
 public static class FarmDestructionChecks
 {
  static readonly List<string> report=new List<string>();
  static void Check(bool ok,string message){report.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines("Validation/Destruction-Regression.txt",report);if(!ok)throw new Exception(message);}
  public static IEnumerator Run(FarmGame game)
  {
   report.Clear();Directory.CreateDirectory("Validation");
   foreach(var pair in new[]{new[]{.01,0},new[]{.14,1},new[]{.20,2},new[]{.23,3},new[]{.4,-1},new[]{1d,-1}})
   {
    var save=new FarmSave{damage=50};var rules=new FarmRules(save);rules.Start();var target=rules.Selected;var hit=rules.StrikeTarget(target,1,pair[0]);int kind=(int)pair[1];
    Check(hit.Killed&&hit.GemKind==kind,"gem tier at random "+pair[0]);int expected=kind<0?0:FarmRules.GemValues[kind];
    Check(hit.GemBonus==expected&&hit.Reward==hit.BaseReward+expected&&rules.Money==hit.Reward&&save.coins==hit.Reward,"gem payout included exactly once: "+kind);
    Check(!rules.StrikeTarget(target,1,pair[0]).Accepted&&save.coins==hit.Reward,"dead target cannot repeat gem payout: "+kind);
    var restored=JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(save));Check(restored.coins==save.coins&&restored.earned==save.earned,"credited loot survives immediate save reload");
   }
   var bonus=new FarmRules(new FarmSave{damage=50,income=1});bonus.Start();var rich=bonus.Strike(true,1,.23);Check(rich.GemBonus==33,"income upgrades also apply to gemstones");
   var material=Resources.Load<Material>("PigBonkGame/Destruction/LootSurface");Check(material!=null&&!ShaderUtil.ShaderHasError(material.shader),"loot shader compiles");
   foreach(string name in FarmDestructionSetup.LootNames)
   {var prefab=Resources.Load<GameObject>("PigBonkGame/Destruction/Loot/"+name);var mesh=prefab.GetComponent<MeshFilter>().sharedMesh;Check(mesh.vertexCount>30&&mesh.colors.Length==mesh.vertexCount,"authored mesh and palette: "+name);Check(mesh.bounds.size.magnitude<.3f,"loot uses tabletop scale: "+name);if(name.StartsWith("Coin"))Check(mesh.bounds.size.y<.045f&&mesh.bounds.size.x>.12f,"coin lies flat with raised medallion: "+name);}
   foreach(string name in FarmRules.PigAssets)
   {var prefab=Resources.Load<GameObject>("PigBonkGame/Destruction/Fractures/"+name);var chunks=prefab.GetComponentsInChildren<MeshFilter>();Check(chunks.Length==18&&chunks.All(c=>c.sharedMesh.vertexCount>0),"eighteen actual model fragments: "+name);Check(chunks.SelectMany(c=>c.sharedMesh.colors).Distinct().Count()>2,"costume colors retained: "+name);}
   string snapshot=JsonUtility.ToJson(game.Rules.Save);var fx=game.Destruction;fx.ResetRun();var pig=game.Herd[0];
   bool review=File.Exists("PigBonk.fx-review");var frames=new List<Color[]>();
   Color[] Frame()=>(Color[])typeof(FarmLiveVerification).GetMethod("RenderFrame",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{game});
   if(review)frames.Add(Frame());
   var result=new HitResult{Killed=true,Reward=40,BaseReward=10,GemKind=3,GemBonus=30};fx.Break(pig,result);pig.gameObject.SetActive(false);
   Check(fx.LastShardCount==18&&fx.GemsSpawned==1&&fx.ActiveCount>26,"destruction launches body fragments, coins, diamond and sparks");
   float started=Time.time,until=started+3.7f;bool inside=true;float[] samples={.12f,.5f,1.15f,3.5f};int sample=0;
   while(Time.time<until){yield return null;inside&=fx.AllInsideTable;if(review&&sample<samples.Length&&Time.time-started>=samples[sample]){frames.Add(Frame());sample++;}}
   if(review){var atlas=new Texture2D(360*frames.Count,640,TextureFormat.RGB24,false);for(int i=0;i<frames.Count;i++)atlas.SetPixels(i*360,0,360,640,frames[i]);atlas.Apply();File.WriteAllBytes("Validation/Destruction-InternalReview.png",atlas.EncodeToPNG());UnityEngine.Object.Destroy(atlas);File.Delete("PigBonk.fx-review");}
   Check(inside&&fx.BounceCount>0,"fragments and loot bounce and stay on the table");
   Check(fx.ActiveCount==0&&fx.TotalCollected>0&&fx.StackCount>0,"flying loot clears and collects into visible stacks");
   Check(JsonUtility.ToJson(game.Rules.Save)==snapshot,"visual collection never duplicates the monetary reward");
   pig.gameObject.SetActive(true);fx.ResetRun();for(int i=0;i<12;i++)fx.Break(pig,new HitResult{Killed=true,Reward=150,GemKind=i%4,GemBonus=4});
   Check(fx.ActiveCount<=FarmDestruction.PoolLimit&&fx.PeakActive<=FarmDestruction.PoolLimit,"burst stress respects the effect pool limit");
   yield return new WaitForSeconds(4);Check(fx.ActiveCount==0&&fx.StackCount<=FarmDestruction.StackLimit,"burst stress settles into at most twenty-four coins");
   foreach(Transform t in fx.transform)if(t.gameObject.activeSelf&&t.name.StartsWith("Bank coin"))Check(t.localPosition.y<.17f,"coin stack remains below seventeen centimeters");
   fx.ResetRun();Check(fx.ActiveCount==0&&fx.StackCount==0,"next run resets transient effects and stacks");
   // Verify the live hammer calls the effect system, not just the isolated emitter.
   game.Rules.Save.damage=50;game.StartRun();float deadline=Time.time+9;while(game.Rules.Kills==0&&Time.time<deadline){var target=game.Herd.FirstOrDefault(p=>p!=null&&p.gameObject.activeSelf);if(target!=null){target.Moving=false;game.SetAim(target.transform.localPosition);}yield return null;}
   Check(game.Rules.Kills>0&&fx.LastShardCount==18,"actual lethal hammer impact triggers fracture effects");
   game.FinishRun();while(game.Rules.Active)yield return null;fx.ResetRun();JsonUtility.FromJsonOverwrite(snapshot,game.Rules.Save);game.ShowHub();yield return null;
   Check(game.IsValidation,"destruction validation cannot write player save");
  }
 }
}
