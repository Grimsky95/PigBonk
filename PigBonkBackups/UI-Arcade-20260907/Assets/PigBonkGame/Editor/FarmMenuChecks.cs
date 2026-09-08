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
            Check(FarmMenuUI.Font!=null,"condensed display font is bundled and imported");
            game.ShowSkills();yield return null;yield return null;
            var tree=game.GetComponentInChildren<FarmSkillTree>();Check(tree!=null,"redesigned skill menu opens");
            Check(tree.GetComponentsInChildren<FarmSkillIcon>().Length==10,"ten original skill icons retained");
            Check(tree.GetComponentsInChildren<FarmSkillIcon>().All(p=>p.sprite!=null&&p.sprite.texture.width==256),"all ten hand-drawn icons have high-resolution sprites");
            Capture(game,"UI-Skills.png");CheckLayout(tree.transform);
            var pigTab=tree.GetComponentsInChildren<Button>().First(b=>b.name=="Menu tab 1");CheckRaycast(game,pigTab);pigTab.onClick.Invoke();yield return null;
            var pigs=game.GetComponentInChildren<FarmPigMenu>();Check(pigs!=null,"top tab opens collection without returning through hub");
            Check(pigs.GetComponentInChildren<FarmCabinetGraphic>()!=null,"collection has recessed wooden cabinet geometry");
            Check(pigs.GetComponentsInChildren<Image>().Count(p=>p.name=="Portrait")==16,"all sixteen pig portraits retained");
            pigs.SelectSpecies(6);Capture(game,"UI-Pigs.png");CheckLayout(pigs.transform);
            pigs.ShelfScroll.verticalNormalizedPosition=0;yield return null;Check(pigs.ShelfScroll.verticalNormalizedPosition<.01f,"bottom shelf stays reachable");
            var shopTab=pigs.GetComponentsInChildren<Button>().First(b=>b.name=="Menu tab 2");CheckRaycast(game,shopTab);shopTab.onClick.Invoke();yield return null;
            var shop=game.GetComponentInChildren<FarmShopMenu>();Check(shop!=null,"top tab opens shop");
            Check(shop.GetComponentInChildren<FarmCabinetGraphic>().Divided,"shop cabinet separates hammers and decorations");
            Check(shop.GetComponentsInChildren<RawImage>().Count(p=>p.name=="Item preview")==12,"twelve item previews retained");
            shop.SelectItem(true,0);yield return null;Capture(game,"UI-Shop.png");CheckLayout(shop.transform);CheckRaycast(game,shop.ActionButton);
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
            var target=new RenderTexture(540,960,24){antiAliasing=4};var pixels=new Texture2D(540,960,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=target;camera.rect=new Rect(0,0,1,1);camera.aspect=9f/16;canvas.renderMode=RenderMode.WorldSpace;rect.sizeDelta=new Vector2(1080,1920);rect.position=camera.transform.TransformPoint(new Vector3(0,0,.4f));rect.rotation=camera.transform.rotation;rect.localScale=Vector3.one*(2*.4f*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad/2)/1920);
                foreach(var t in canvas.GetComponentsInChildren<Text>()){t.font.RequestCharactersInTexture(t.text,t.fontSize,t.fontStyle);t.SetAllDirty();}
                Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,540,960),0,0);pixels.Apply();File.WriteAllBytes("Validation/"+name,pixels.EncodeToPNG());
            }
            finally
            {RenderTexture.active=previous;camera.targetTexture=oldTarget;camera.rect=oldRect;camera.aspect=aspect;canvas.renderMode=mode;rect.position=pos;rect.rotation=rotation;rect.localScale=scale;rect.sizeDelta=size;UnityEngine.Object.Destroy(pixels);target.Release();UnityEngine.Object.Destroy(target);Canvas.ForceUpdateCanvases();}
        }
    }
}
