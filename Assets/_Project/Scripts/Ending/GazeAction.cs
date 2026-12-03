using System;
using System.Collections.Generic;
using FruitFlyParenting.Wheelchair;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FruitFlyParenting.Ending
{
    // Head-tracked gaze works with the existing rig: no extra controller button or camera steering.
    public sealed class GazeAction : MonoBehaviour
    {
        static readonly List<GazeAction> active = new List<GazeAction>();
        Action action;
        Image background;
        Text label;
        Color labelColor;
        float elapsed,seconds,armedAt;
        bool fired;
        bool usableWhilePaused;
        bool dwellEnabled=true;
        Color normalColor = UI.JournalUI.Sage;
        bool navigationFocus, selected, interactable = true;
        Image dwellMeter;
        int pressedFrame = -1;
        public static int InputConsumedFrame { get; private set; } = -1;
        public bool Interactable => interactable && isActiveAndEnabled && Corridor.TransitionView.AllowsInterfaceAction(transform) &&
            (Comfort.ComfortController.Current==null || Comfort.ComfortController.Current.AllowsInterfaceAction(transform));
        public float Progress=>Mathf.Clamp01(elapsed/seconds);
        public void Configure(Action callback,Image panel,float duration,bool allowWhilePaused=false,bool allowDwell=true)
        {
            action=callback; background=panel; if(panel!=null) normalColor=panel.color;
            label=GetComponentInChildren<Text>();if(label!=null)labelColor=label.color;
            seconds=Mathf.Max(.2f,duration); usableWhilePaused=allowWhilePaused; dwellEnabled=allowDwell;
            var rect=UI.JournalUI.Rect(transform,"Gaze progress",new Vector2(0,2),Vector2.zero);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,0);rect.anchoredPosition=Vector2.zero;
            dwellMeter=rect.gameObject.AddComponent<Image>();dwellMeter.color=Color.white;dwellMeter.raycastTarget=false;dwellMeter.gameObject.SetActive(false);
        }
        public void SetNavigationFocus(bool value) => navigationFocus=value;
        public void SetSelected(bool value) => selected=value;
        public void SetSurfaceColor(Color value) { normalColor=value;if(background!=null)background.color=value; }
        public void SetInteractable(bool value) { interactable=value; if(!value){elapsed=0;navigationFocus=false;} }
        public void Press() { if(pressedFrame==Time.frameCount)return; fired=false; Activate(); }
        void OnEnable() { if(!active.Contains(this)) active.Add(this); elapsed=0; fired=false; armedAt=Time.unscaledTime+.12f; }
        void OnDisable() => active.Remove(this);
        public static GazeAction PointerTarget(Ray ray)
        {
            GazeAction nearest=null; float closest=12; int overlayOrder=int.MinValue;
            foreach(var button in active)
            {
                if(button==null || !button.Interactable || (Comfort.ComfortController.IsPaused && !button.usableWhilePaused)) continue;
                var rect=(RectTransform)button.transform;
                var canvas=button.GetComponentInParent<Canvas>();
                if(canvas!=null && !canvas.enabled)continue;
                if(canvas!=null && canvas.renderMode==RenderMode.ScreenSpaceOverlay)
                {
                    if(canvas.enabled && Mouse.current!=null && canvas.sortingOrder>=overlayOrder &&
                        RectTransformUtility.RectangleContainsScreenPoint(rect,Mouse.current.position.ReadValue(),null))
                    { nearest=button; overlayOrder=canvas.sortingOrder; }
                    continue;
                }
                if(overlayOrder!=int.MinValue) continue;
                if(new Plane(rect.forward,rect.position).Raycast(ray,out float distance) && distance>0 && distance<closest && rect.rect.Contains(rect.InverseTransformPoint(ray.GetPoint(distance))))
                { closest=distance; nearest=button; }
            }
            return nearest;
        }
        public void Activate() { if(!Interactable || fired || pressedFrame==Time.frameCount || (Comfort.ComfortController.IsPaused && !usableWhilePaused)) return; fired=true; pressedFrame=InputConsumedFrame=Time.frameCount; action?.Invoke(); }
        void Update()
        {
            if(dwellMeter!=null)dwellMeter.gameObject.SetActive(false);
            if(!interactable) { if(label!=null)label.color=Color.Lerp(labelColor,normalColor,.45f); if(background!=null)background.color=normalColor;return; }
            if(Comfort.ComfortController.IsPaused && !usableWhilePaused) { elapsed=0; return; }
            var camera=Camera.main; if(camera==null || Time.unscaledTime<armedAt) return;
            bool desktop=DesktopControls.Current!=null && DesktopControls.Current.IsDesktopMode;
            var ray=desktop ? DesktopControls.InteractionRay(camera) : new Ray(camera.transform.position,camera.transform.forward);
            bool focused=PointerTarget(ray)==this;
            if(label!=null)label.color=focused || navigationFocus || selected ? Color.white:labelColor;
            if(desktop)
            {
                elapsed=0;
                if(background!=null) background.color=Color.Lerp(normalColor,Color.white,focused || navigationFocus ? .22f:selected ? .12f:0);
                if(focused && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame) { fired=false; Activate(); }
                return;
            }
            if(!focused) { elapsed=0; fired=false; } else if(!fired && dwellEnabled) elapsed+=Time.unscaledDeltaTime;
            if(background!=null) background.color=Color.Lerp(normalColor,Color.white,focused || navigationFocus ? .2f:selected ? .12f:0);
            if(dwellMeter!=null && focused && dwellEnabled && !fired) { dwellMeter.gameObject.SetActive(true);dwellMeter.rectTransform.sizeDelta=new Vector2(((RectTransform)transform).rect.width*Progress,2); }
            if(elapsed>=seconds) Activate();
        }
    }
}
