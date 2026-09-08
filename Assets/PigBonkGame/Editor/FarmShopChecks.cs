using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace PigBonk.Farm.Editor
{
 public static class FarmShopChecks
 {
  static readonly List<string> report=new List<string>();
  static void Check(bool ok,string name){report.Add((ok?"PASS ":"FAIL ")+name);File.WriteAllLines("Validation/Shop-Regression.txt",report);if(!ok)throw new Exception(name);}
  public static IEnumerator Run(FarmGame game)
  {
   report.Clear();Directory.CreateDirectory("Validation");
   var r=new FarmRules(new FarmSave{coins=10000});
   Check(!r.BuyDecor(-1)&&!r.BuyDecor(6),"invalid decor IDs rejected");
   r.Save.coins=0;Check(!r.BuyDecor(0)&&r.Save.decorOwned==0,"unaffordable decoration leaves save unchanged");r.Save.coins=10000;
   for(int i=0;i<6;i++){int before=r.Save.coins;Check(r.BuyDecor(i)&&r.Save.coins==before-FarmDecor.Items[i].Price,"decoration "+i+" charges its exact price");Check(!r.BuyDecor(i)&&r.Save.coins==before-FarmDecor.Items[i].Price,"decoration "+i+" cannot be charged twice");}
   Check(r.Damage==3&&r.Capacity==115&&Math.Abs(r.CritChance-.08)<.00001&&Math.Abs(r.AttackRate-2.16)<.00001&&Math.Abs(r.ImpactAreaMultiplier-1.15)<.00001&&Math.Abs(r.Income-1.12)<.00001,"six decoration effects apply to real rules");
   var saved=JsonUtility.FromJson<FarmSave>(JsonUtility.ToJson(r.Save));saved.Sanitize();Check(saved.decorOwned==63&&saved.coins==r.Save.coins,"decorations and coins survive reload");
   var active=new FarmRules(new FarmSave{coins=10000});active.Start();Check(!active.BuyDecor(0)&&active.Save.coins==10000,"cannot buy decor during a run");
   foreach(var hammer in FarmRules.Hammers)Check(hammer.AttackRate>0&&hammer.Damage>0&&hammer.Critical>=0&&hammer.Critical<=1&&hammer.ImpactRadius>0,"base stats valid: "+hammer.Name);
   foreach(string asset in FarmRules.Hammers.Select(h=>h.Asset).Concat(FarmDecor.Items.Select(d=>d.Asset)))
   {
    var normal=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+asset);var gray=Resources.Load<Texture2D>("PigBonkGame/Shop/Previews/"+asset+"_Gray");Check(normal!=null&&gray!=null,"both shop previews imported: "+asset);
    var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes("Assets/PigBonkGame/Resources/PigBonkGame/Shop/Previews/"+asset+"_Gray.png"));var pixels=texture.GetPixels();int visible=0;bool monochrome=true,inside=true;
    for(int k=0;k<pixels.Length;k++){var p=pixels[k];if(p.a<.1f)continue;visible++;monochrome&=Mathf.Abs(p.r-p.g)<.005f&&Mathf.Abs(p.r-p.b)<.005f;int x=k%texture.width,y=k/texture.width;if(x==0||x==texture.width-1||y==0||y==texture.height-1)inside=false;}
    Check(visible>150&&monochrome&&inside,"gray item is visible and fully framed: "+asset);UnityEngine.Object.Destroy(texture);
   }
   string snapshot=JsonUtility.ToJson(game.Rules.Save);game.Rules.Save.coins=20000;game.ShowHammers();yield return null;
   var shop=game.GetComponentInChildren<FarmShopMenu>();Check(shop!=null&&shop.GetComponentsInChildren<RawImage>().Count(i=>i.name=="Item preview")==12,"actual shop shows six hammers and six decors side by side");
   shop.SelectItem(false,2);Check(shop.ActionButton.interactable,"gray hammer can be inspected and purchased");int bank=game.Rules.Save.coins;shop.ActionButton.onClick.Invoke();yield return null;
   Check(game.Rules.Save.equipped==2&&game.Rules.Save.coins==bank-FarmRules.Hammers[2].Price,"real shop purchase equips hammer and charges once");
   shop.SelectItem(false,0);shop.ActionButton.onClick.Invoke();yield return null;Check(game.Rules.Save.equipped==0&&game.Rules.Save.coins==bank-FarmRules.Hammers[2].Price,"owned hammer equips for free");
   for(int i=0;i<6;i++){shop.SelectItem(true,i);shop.ActionButton.onClick.Invoke();yield return null;}
   Check(game.DecorRoot.childCount==6&&game.Rules.Save.decorOwned==63,"all purchased decorations appear on actual table");
   for(int i=0;i<6;i++){var p=FarmNavigation.DecorationSites[i];Check(!FarmNavigation.Clear(new Vector3(p.x,0,p.z),.1f),"navigation avoids purchased decoration "+i);}
   game.StartRun();yield return null;
   Check(game.Herd.All(p=>Mathf.Abs(p.transform.localScale.x-.45f)<.001f),"pig world size reduced by exactly 25 percent");
   Check(game.Herd.All(p=>Mathf.Abs(p.BaseSpeed-.54f)<.001f),"classic base movement speed increased by exactly 35 percent");
   var pigs=game.Herd.ToArray();var distances=pigs.Select(p=>p.DistanceWalked).ToArray();float maxStep=0,maxTurn=0;var previous=pigs.Select(p=>p.transform.localPosition).ToArray();var rotation=pigs.Select(p=>p.transform.localRotation).ToArray();float until=Time.time+7;
   while(Time.time<until)
   {game.SetAim(new Vector3(0,0,-1.75f));yield return null;for(int i=0;i<pigs.Length;i++)if(pigs[i]!=null){maxStep=Mathf.Max(maxStep,(pigs[i].transform.localPosition-previous[i]).magnitude);maxTurn=Mathf.Max(maxTurn,Quaternion.Angle(rotation[i],pigs[i].transform.localRotation));previous[i]=pigs[i].transform.localPosition;rotation[i]=pigs[i].transform.localRotation;}}
   Check(maxStep<.06f&&maxTurn<24,"movement has bounded frame displacement and rotation");
   for(int i=0;i<pigs.Length;i++)if(pigs[i]!=null)Check(pigs[i].DistanceWalked>distances[i]+.2f,"pig "+i+" moves independently around decorated table");
   Check(game.Herd.All(p=>FarmNavigation.Clear(p.transform.localPosition,p.Radius)),"pigs stay clear of props, purchased objects and table edges");
   // Force a head-on encounter, rather than relying on random paths to produce a collision.
   var encounter=game.Herd.Take(2).ToArray();int parked=0;
   foreach(var p in game.Herd){p.Moving=false;p.transform.localPosition=new Vector3((parked++%3-1)*.75f,0,1.15f);}
   var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
   for(int i=0;i<2;i++)
   {var p=encounter[i];float sign=i==0?1:-1;p.transform.localPosition=new Vector3(-sign*.55f,0,0);p.transform.localRotation=Quaternion.Euler(0,-sign*90,0);p.State.MaxHP=10000;typeof(FarmPigState).GetProperty("HP").SetValue(p.State,10000);p.Moving=true;
    var route=(List<Vector3>)typeof(FarmRoamer).GetField("path",flags).GetValue(p);route.Clear();route.Add(new Vector3(sign*1.1f,0,0));typeof(FarmRoamer).GetField("steer",flags).SetValue(p,Vector3.right*sign);typeof(FarmRoamer).GetField("moveSpeed",flags).SetValue(p,0f);typeof(FarmRoamer).GetField("yawVelocity",flags).SetValue(p,0f);}
   bool separated=true,passed=false;float closest=10;until=Time.time+7;
   while(Time.time<until&&!passed){game.SetAim(new Vector3(0,0,-1.75f));yield return null;float gap=Vector3.Distance(encounter[0].transform.localPosition,encounter[1].transform.localPosition);closest=Mathf.Min(closest,gap);separated&=gap>=encounter[0].Radius+encounter[1].Radius-.005f;passed=encounter[0].transform.localPosition.x>.25f&&encounter[1].transform.localPosition.x<-.25f;}
   Check(separated&&passed,"head-on pigs pass each other without overlap or permanent blockage; closest="+closest.ToString("F3"));
   game.FinishRun();while(game.Rules.Active)yield return null;
   JsonUtility.FromJsonOverwrite(snapshot,game.Rules.Save);game.ShowHub();yield return null;Check(game.DecorRoot.childCount==0&&game.IsValidation,"test restores baseline and never writes player save");
   Debug.Log("FARM SHOP PASS: "+report.Count+" checks");
  }
 }
}
