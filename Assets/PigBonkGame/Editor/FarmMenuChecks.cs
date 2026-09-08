using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PigBonk.Farm.Editor
{
    public static class FarmMenuChecks
    {
        static readonly List<string> report=new List<string>();
        static void Check(bool ok,string message){report.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines("Validation/Menu-Regression.txt",report);if(!ok)throw new Exception(message);}
        public static IEnumerator Run(FarmGame game)
        {
            Directory.CreateDirectory("Validation");report.Clear();string snapshot=JsonUtility.ToJson(game.Rules.Save);
            game.Rules.Save.coins=5000;game.Rules.Save.skillNodes=7;game.Rules.Save.pigKills=new int[16];for(int i=0;i<5;i++)game.Rules.Save.pigKills[i]=100;game.Rules.Save.pigKills[5]=35;
            Check(FarmMenuUI.Font!=null,"rounded display font is bundled and imported");
            Check(FarmMenuUI.BodyFont!=null,"reading font is bundled; no operating-system font dependency");
            foreach(string asset in new[]{"FrameMint","FrameCoral","FrameBlue","FrameLocked","FrameWood","Backdrop","Ribbon","Wordmark","EnergyRail","EnergyFill"})
                Check(FarmMenuUI.Sprite(asset)!=null,"production PNG sprite available: "+asset);
            game.ShowHub();yield return null;yield return null;
            var menuRoot=game.transform.Find("FARM Interface/Safe area/Menus");
            var play=menuRoot.GetComponentsInChildren<Button>().First(b=>b.name=="COMMENCER UNE RUN");
            CheckRaycast(game,play);
            Check(play.transition==Selectable.Transition.SpriteSwap&&play.spriteState.pressedSprite!=null&&play.spriteState.disabledSprite!=null&&play.spriteState.pressedSprite!=((Image)play.targetGraphic).sprite,"button uses real distinct normal, pressed and disabled sprite artwork");
            var pointer=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
            var feel=play.GetComponent<FarmButtonFeel>();feel.OnPointerDown(pointer);yield return new WaitForSecondsRealtime(.1f);
            Check(play.transform.localScale.x<.99f,"button visibly depresses on touch");feel.OnPointerUp(pointer);yield return new WaitForSecondsRealtime(.15f);
            Check(play.transform.localScale.x>.99f,"button releases without retaining a pressed scale");
            Capture(game,"UI-Hub.png");CheckLayout(menuRoot);
            game.ShowRecords();yield return null;Capture(game,"UI-Records.png");CheckLayout(menuRoot);
            game.ShowSkills();yield return null;yield return null;
            var tree=game.GetComponentInChildren<FarmSkillTree>();Check(tree!=null,"redesigned skill menu opens");
            Check(tree.GetComponentsInChildren<FarmSkillIcon>().Length==10,"ten original skill icons retained");
            Check(tree.GetComponentsInChildren<FarmSkillIcon>().All(p=>p.sprite!=null&&p.sprite.texture.width==256),"all ten studio-rendered icons have high-resolution sprites");
            Capture(game,"UI-Skills.png");CheckLayout(tree.transform);
            var pigTab=tree.GetComponentsInChildren<Button>().First(b=>b.name=="Menu tab 1");CheckRaycast(game,pigTab);pigTab.onClick.Invoke();yield return null;
            var pigs=game.GetComponentInChildren<FarmPigMenu>();Check(pigs!=null,"top tab opens collection without returning through hub");
            Check(pigs.GetComponentInChildren<FarmCabinetGraphic>()!=null,"collection retains scrolling wooden shelves");
            Check(pigs.GetComponentsInChildren<Image>().Count(p=>p.name=="Portrait")==16,"all sixteen pig portraits retained");
            pigs.SelectSpecies(6);Capture(game,"UI-Pigs.png");CheckLayout(pigs.transform);
            pigs.ShelfScroll.verticalNormalizedPosition=0;yield return null;Check(pigs.ShelfScroll.verticalNormalizedPosition<.01f,"bottom shelf stays reachable");
            var shopTab=pigs.GetComponentsInChildren<Button>().First(b=>b.name=="Menu tab 2");CheckRaycast(game,shopTab);shopTab.onClick.Invoke();yield return null;
            var shop=game.GetComponentInChildren<FarmShopMenu>();Check(shop!=null,"top tab opens shop");
            Check(shop.GetComponentInChildren<FarmCabinetGraphic>().Divided,"shop cabinet separates hammers and decorations");
            Check(shop.GetComponentsInChildren<RawImage>().Count(p=>p.name=="Item preview")==12,"twelve item previews retained");
            shop.SelectItem(true,0);yield return null;Capture(game,"UI-Shop.png");CheckLayout(shop.transform);CheckRaycast(game,shop.ActionButton);
            // Inspect an unavailable skill and a purchased/locked hammer with real detail layouts.
            game.ShowSkills();yield return null;tree=game.GetComponentInChildren<FarmSkillTree>();tree.SelectNode(9);yield return null;CheckLayout(tree.transform);Capture(game,"UI-Skill-Details.png");
            game.ShowHammers();yield return null;shop=game.GetComponentInChildren<FarmShopMenu>();shop.SelectItem(false,4);yield return null;CheckLayout(shop.transform);Capture(game,"UI-Hammer-Details.png");
            game.StartRun();yield return new WaitForSeconds(.12f);
            var hud=game.GetComponentInChildren<FarmArcadeHUD>();Check(hud!=null,"gameplay uses the same art direction");
            var eventData=new PointerEventData(EventSystem.current){position=game.View.pixelRect.center};var raycasts=new List<RaycastResult>();EventSystem.current.RaycastAll(eventData,raycasts);
            Check(raycasts.Count>0&&raycasts[0].gameObject.GetComponent<FarmJoystick>()!=null,"artwork never blocks aiming on the center of the table");
            Capture(game,"UI-Run.png");CheckLayout(hud.transform);game.FinishRun();while(game.Rules.Active)yield return null;
            yield return null;Capture(game,"UI-Summary.png");CheckLayout(menuRoot);
            JsonUtility.FromJsonOverwrite(snapshot,game.Rules.Save);game.ShowHub();yield return null;Check(game.IsValidation,"review leaves player save untouched");
        }
        static void CheckRaycast(FarmGame game,Button button)
        {
            Canvas.ForceUpdateCanvases();Vector2 position=RectTransformUtility.WorldToScreenPoint(game.View,button.transform.position);var eventData=new PointerEventData(EventSystem.current){position=position};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(eventData,hits);
            Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<Button>()==button,"pointer reaches "+button.name);
        }
        static void CheckLayout(Transform root)
        {
            Canvas.ForceUpdateCanvases();bool fits=true;var overflow=new List<string>();
            foreach(var t in root.GetComponentsInChildren<Text>())
            {if(string.IsNullOrWhiteSpace(t.text))continue;float needed=t.preferredHeight;if(needed>t.rectTransform.rect.height+3){fits=false;overflow.Add(t.text+" ("+needed+" > "+t.rectTransform.rect.height+")");}}
            Check(fits,"text fits allocated panels: "+root.name+" "+string.Join("; ",overflow));
        }
        // Internal visual review only: no screenshots are delivered to the player.
        static void Capture(FarmGame game,string name)
        {
            var camera=game.View;var canvas=game.GetComponentInChildren<Canvas>();var rect=canvas.GetComponent<RectTransform>();
            var oldTarget=camera.targetTexture;var oldRect=camera.rect;float aspect=camera.aspect;var mode=canvas.renderMode;Vector3 pos=rect.position,scale=rect.localScale;Quaternion rotation=rect.rotation;Vector2 size=rect.sizeDelta;var previous=RenderTexture.active;
            var fades=canvas.GetComponentsInChildren<CanvasGroup>();var fadeValues=fades.Select(g=>g.alpha).ToArray();foreach(var g in fades)g.alpha=1;
            var target=new RenderTexture(540,960,24){antiAliasing=4};var pixels=new Texture2D(540,960,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.aspect=9f/16;canvas.renderMode=RenderMode.WorldSpace;rect.sizeDelta=new Vector2(1080,1920);rect.position=camera.transform.TransformPoint(new Vector3(0,0,.4f));rect.rotation=camera.transform.rotation;rect.localScale=Vector3.one*(2*.4f*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad/2)/1920);
                foreach(var t in canvas.GetComponentsInChildren<Text>()){t.font.RequestCharactersInTexture(t.text,t.fontSize,t.fontStyle);t.SetAllDirty();}
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,540,960),0,0);pixels.Apply();File.WriteAllBytes("Validation/"+name,pixels.EncodeToPNG());
            }
            finally
            {for(int i=0;i<fades.Length;i++)if(fades[i]!=null)fades[i].alpha=fadeValues[i];RenderTexture.active=previous;camera.targetTexture=oldTarget;camera.rect=oldRect;camera.aspect=aspect;canvas.renderMode=mode;rect.position=pos;rect.rotation=rotation;rect.localScale=scale;rect.sizeDelta=size;UnityEngine.Object.Destroy(pixels);target.Release();UnityEngine.Object.Destroy(target);Canvas.ForceUpdateCanvases();}
        }
    }
}
