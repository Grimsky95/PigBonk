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
            Texture2D tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f));tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-d)));}
            tex.Apply();sprite=Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f);texture=tex;
            pad=Circle(transform,"Joystick",260,new Color(.12f,.09f,.07f,.32f));
            knob=Circle(pad,"Thumb",86,new Color(.96f,.69f,.32f,.65f));pad.gameObject.SetActive(false);
        }
        Texture2D texture;Sprite sprite;
        RectTransform Circle(Transform parent,string name,float size,Color color)
        {
            Image img=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();img.transform.SetParent(parent,false);
            img.sprite=sprite;img.color=color;img.raycastTarget=false;img.rectTransform.sizeDelta=Vector2.one*size;return img.rectTransform;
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
        void OnDestroy() {if(sprite!=null)Destroy(sprite);if(texture!=null)Destroy(texture);}
    }
}

