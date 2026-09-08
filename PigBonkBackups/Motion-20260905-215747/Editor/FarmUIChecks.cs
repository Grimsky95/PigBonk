using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PigBonk.Farm.Editor
{
    public static class FarmUIChecks
    {
        static readonly List<string> report = new List<string>();
        static bool Check(bool condition, string message)
        {
            report.Add((condition ? "PASS " : "FAIL ") + message);
            Debug.Log("FARM UI " + report[report.Count-1]);
            if (!condition) Finish(1);
            return condition;
        }
        static RaycastResult HitAt(Vector2 position)
        {
            var data = new PointerEventData(EventSystem.current) { position=position };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data,hits);
            return hits.Count > 0 ? hits[0] : new RaycastResult();
        }
        public static IEnumerator Run(FarmGame game)
        {
            report.Clear();
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            var canvas=game.GetComponentInChildren<Canvas>();
            var rect=canvas.GetComponent<RectTransform>();
            if(!Check(canvas.renderMode==RenderMode.ScreenSpaceCamera,"production ScreenSpaceCamera canvas, no capture conversion"))yield break;
            if(!Check(Mathf.Approximately(FarmGame.InterfaceScale(960),.5f) && Mathf.Approximately(FarmGame.InterfaceScale(480),.25f) && Mathf.Approximately(FarmGame.InterfaceScale(1920),1f),"scaling at 480 / 960 / 1920 pixels"))yield break;
            if(!Check(Mathf.Abs(rect.rect.width-1080)<6 && Mathf.Abs(rect.rect.height-1920)<6,"actual canvas dimensions: "+rect.rect.size+", scale="+canvas.scaleFactor+", camera="+game.View.pixelRect))yield break;
            Button play=null;
            foreach(var b in canvas.GetComponentsInChildren<Button>())if(b.name=="COMMENCER UNE RUN")play=b;
            if(!Check(play!=null,"start button exists"))yield break;
            Vector2 screen=RectTransformUtility.WorldToScreenPoint(game.View,play.transform.position);
            var hit=HitAt(screen);
            if(!Check(hit.gameObject==play.gameObject && game.View.pixelRect.Contains(screen),"start button reachable through GraphicRaycaster inside viewport"))yield break;
            var click=new PointerEventData(EventSystem.current){position=screen,button=PointerEventData.InputButton.Left,pointerId=1};
            ExecuteEvents.ExecuteHierarchy(hit.gameObject,click,ExecuteEvents.pointerClickHandler);
            if(!Check(game.Rules.Active,"pointer click starts run"))yield break;
            yield return null;
            screen=game.View.pixelRect.center; hit=HitAt(screen);
            if(!Check(hit.gameObject!=null && hit.gameObject.GetComponent<FarmJoystick>()!=null,"touch area reachable in Game view"))yield break;
            var pointer=new PointerEventData(EventSystem.current){position=screen,button=PointerEventData.InputButton.Left,pointerId=2,pointerPressRaycast=hit};
            ExecuteEvents.Execute(hit.gameObject,pointer,ExecuteEvents.pointerDownHandler);
            pointer.position+=new Vector2(12,0);
            ExecuteEvents.Execute(hit.gameObject,pointer,ExecuteEvents.dragHandler);
            if(!Check(hit.gameObject.GetComponent<FarmJoystick>().Value.x>0,"pointer drag moves joystick"))yield break;
            yield return null;
            ExecuteEvents.Execute(hit.gameObject,pointer,ExecuteEvents.pointerUpHandler);
            float deadline=Time.realtimeSinceStartup+5;
            while(game.Busy && Time.realtimeSinceStartup<deadline)yield return null;
            if(!Check(!game.Busy && game.Rules.Hits==1 && game.Rules.Energy==99,"pointer release strikes and consumes stamina"))yield break;
            game.FinishRun();yield return null;game.ShowHub();yield return null;
            Button skills=null;foreach(var b in canvas.GetComponentsInChildren<Button>())if(b.name=="AMÉLIORATIONS")skills=b;
            screen=RectTransformUtility.WorldToScreenPoint(game.View,skills.transform.position);hit=HitAt(screen);
            if(!Check(hit.gameObject==skills.gameObject,"hub buttons remain clickable after run"))yield break;
            ExecuteEvents.ExecuteHierarchy(hit.gameObject,new PointerEventData(EventSystem.current){position=screen,button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
            bool page=false;foreach(var label in canvas.GetComponentsInChildren<Text>())if(label.text=="FORCE  ·  NIV. 0")page=true;
            if(!Check(page,"pointer click opens upgrades"))yield break;
            Finish(0);
        }
        static void Finish(int code)
        {
            Directory.CreateDirectory("Validation");File.WriteAllLines("Validation/UI-Regression.txt",report);
            SessionState.SetBool("FarmValidation",false);SessionState.SetBool("FarmUIValidation",false);EditorApplication.Exit(code);
        }
    }
}
