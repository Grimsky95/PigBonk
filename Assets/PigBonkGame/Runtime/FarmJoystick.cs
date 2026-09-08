using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace PigBonk.Farm {
    public sealed class FarmJoystick : MonoBehaviour,IPointerDownHandler,IDragHandler,IPointerUpHandler
    {
        public Vector2 Value {get;private set;}
        public bool AcceptInput=true;
        public event Action Released;
        int? pointer;
        RectTransform pad,knob;
        const float Radius=100;
        void Awake()
        {
            pad=Circle(transform,"Joystick",220,new Color(.47f,.37f,.25f,.40f),"joystick");
            knob=Circle(pad,"Thumb",78,new Color(.88f,.64f,.30f,.7f),"thumb");pad.gameObject.SetActive(false);
        }
        RectTransform Circle(Transform parent,string name,float size,Color color,string asset)
        {
            var img=FarmMenuUI.Art(parent,asset,Vector2.zero,Vector2.one*size);img.name=name;img.color=color;return img.rectTransform;
        }
        public void OnPointerDown(PointerEventData e)
        {
            if(!AcceptInput||pointer.HasValue||e.button!=PointerEventData.InputButton.Left) return;
            pointer=e.pointerId;RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out Vector2 p);
            pad.anchoredPosition=p;knob.anchoredPosition=Vector2.zero;Value=Vector2.zero;pad.gameObject.SetActive(true);
        }
        public void OnDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pad,e.position,e.pressEventCamera,out Vector2 p);
            Value=Vector2.ClampMagnitude(p/Radius,1);knob.anchoredPosition=Value*Radius;
        }
        public void OnPointerUp(PointerEventData e) {if(pointer!=e.pointerId) return;Cancel();Released?.Invoke();}
        public void Cancel() {pointer=null;Value=Vector2.zero;if(pad!=null)pad.gameObject.SetActive(false);}
        void OnDisable()=>Cancel();

    }
}

