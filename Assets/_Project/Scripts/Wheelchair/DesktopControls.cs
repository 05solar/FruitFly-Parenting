using System.Collections.Generic;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Tool;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;
using UnityEngine.XR;

namespace FruitFlyParenting.Wheelchair
{
    // Desktop input uses the same wheelchair providers, acceleration and collision body as VR.
    [DefaultExecutionOrder(-225)]
    public sealed class DesktopControls : MonoBehaviour
    {
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        WheelchairLocomotion chair;
        Camera viewer;
        Transform hand;
        TrackedPoseDriver headTracking, handTracking;
        Collider tip;
        LoveStickTool stick;
        Vector3 headPosition, handPosition;
        Quaternion headRotation, handRotation;
        bool headWasEnabled, handWasEnabled, tipWasEnabled, stickWasEnabled;
        bool rightButtonReady;
        float yaw, pitch, reach;
        float equipmentBlend;
        Canvas help;
        public static DesktopControls Current { get; private set; }
        public static string MovementLabel => Current != null && Current.IsDesktopMode ? "방향키/WASD" : "왼손 스틱";
        public bool IsDesktopMode { get; private set; }
        public bool Looking { get; private set; }
        public Vector2 MoveInput { get; private set; }
        public Transform MovementReference => viewer != null ? viewer.transform : transform;
        public bool ToolExtended => tip != null && tip.enabled && IsDesktopMode;

        void Start()
        {
            chair = GetComponent<WheelchairLocomotion>();
            var origin = GetComponentInChildren<XROrigin>();
            if (origin == null || origin.Camera == null) { enabled = false; return; }
            viewer = origin.Camera; headTracking = viewer.GetComponent<TrackedPoseDriver>();
            var tool = GetComponentInChildren<LoveStickTool>(true);
            stick = tool;
            if (tool != null)
            {
                tip = tool.GetComponent<Collider>();
                handTracking = tool.GetComponentInParent<TrackedPoseDriver>();
                if (handTracking != null) hand = handTracking.transform;
            }
            Current = this;
            Debug.Log($"Player input ready: comfort={GetComponent<ComfortController>() != null}, tool={stick != null}.");
        }
        bool HasXR()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays) if (display.running) return true;
            // Also respect connected/tracked Input System devices while an XR display is starting.
            foreach (var device in InputSystem.devices)
                if (device is XRController || device is XRHMD) return true;
            return false;
#endif
        }
        void Update()
        {
            if (viewer == null) return;
            SetDesktopMode(!HasXR());
            MoveInput = Vector2.zero;
            if (!IsDesktopMode) { ReleaseMouseLook(); return; }
            bool focused = Application.isFocused || Application.isBatchMode;
            var mouse = Mouse.current; var keyboard = Keyboard.current;
            bool canLook=focused && !ComfortController.IsPaused && !Corridor.TransitionView.HistoryVisible && mouse!=null;
            bool escape=keyboard!=null && keyboard.escapeKey.wasPressedThisFrame;
            if(!canLook || escape)ReleaseMouseLook();
            else
            {
                if(!mouse.rightButton.isPressed){Looking=false;rightButtonReady=true;}
                // Focus changes can leave a held button in the input state. Only a new
                // press inside the client area may capture the cursor; never held state alone.
                if(rightButtonReady && mouse.rightButton.wasPressedThisFrame &&
                    new Rect(0,0,Screen.width,Screen.height).Contains(mouse.position.ReadValue()))
                {Looking=true;rightButtonReady=false;}
                ApplyCursorState();
            }
            if (focused && chair.enabled && !chair.ComfortInputBlocked && Time.timeScale > 0 && keyboard != null)
            {
                MoveInput = new Vector2(
                    (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed ? 1 : 0),
                    (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed ? 1 : 0));
            }
            if (Looking && (ComfortController.Current == null || !ComfortController.Current.AdjustingHeight))
            {
                var delta = mouse.delta.ReadValue() * (ComfortController.Current?.Presentation?.mouseSensitivity ?? 1);
                if (delta.sqrMagnitude > 0)
                {
                    yaw = Mathf.Repeat(yaw + delta.x * .12f + 180, 360) - 180;
                    pitch = Mathf.Clamp(pitch - delta.y * .12f, -80, 80);
                    viewer.transform.localRotation = headRotation * Quaternion.Euler(pitch, yaw, 0);
                }
            }
            bool useTool = focused && mouse != null && mouse.leftButton.isPressed && chair.enabled &&
                !chair.ComfortInputBlocked && !AppleThrower.BlocksToolInput && !Corridor.TransitionView.BlocksGameplayInput && Time.timeScale > 0 && GazeAction.PointerTarget(InteractionRay(viewer)) == null;
            if (tip != null) tip.enabled = useTool;
            if (stick != null) stick.enabled = useTool;
            if (hand != null)
            {
                reach = Mathf.MoveTowards(reach, useTool ? .7f : 0, Time.unscaledDeltaTime * 2);
                var ray = InteractionRay(viewer);
                var grip = viewer.transform.position + viewer.transform.right * .25f - viewer.transform.up * .3f;
                var direction = (ray.GetPoint(1.3f) - grip).normalized;
                var idleGrip = viewer.transform.position + viewer.transform.right * .23f - viewer.transform.up * .33f + viewer.transform.forward * .28f;
                var idleDirection = (viewer.transform.forward + viewer.transform.up * .55f - viewer.transform.right * .12f).normalized;
                float blend = Mathf.Clamp01(reach / .15f);
                var apples=GetComponent<AppleThrower>();
                equipmentBlend=Mathf.MoveTowards(equipmentBlend,apples!=null && apples.AppleEquipped ? 1:0,Time.unscaledDeltaTime*7);
                AppleHandPose(apples,out var localGrip,out var localRotation);
                var appleGrip=viewer.transform.TransformPoint(localGrip);
                var appleRotation=viewer.transform.rotation*localRotation;
                hand.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(idleGrip, grip + direction * reach, blend),appleGrip,equipmentBlend),
                    Quaternion.Slerp(Quaternion.Slerp(Quaternion.LookRotation(idleDirection, viewer.transform.up), Quaternion.LookRotation(direction, viewer.transform.up), blend),appleRotation,equipmentBlend));
            }
            if (help == null) BuildHelp();
        }
        static void AppleHandPose(AppleThrower apples,out Vector3 position,out Quaternion rotation)
        {
            var ready=new Vector3(.18f,-.14f,.27f);
            var cocked=new Vector3(.27f,.04f,-.12f);
            var release=new Vector3(.16f,-.015f,.42f);
            var follow=new Vector3(.02f,-.28f,.49f);
            var readyRotation=Quaternion.Euler(-12,-8,0);
            var cockedRotation=Quaternion.Euler(-75,-15,-15);
            var releaseRotation=Quaternion.Euler(5,-8,5);
            var followRotation=Quaternion.Euler(35,-22,12);
            float progress=apples?.DesktopPitchProgress??-1;
            float windup=apples?.DesktopWindup??0;
            if(progress<0 || progress<.25f)
            {
                float t=progress<0 ? windup:Mathf.Lerp(apples.PitchStartWindup,1,Mathf.SmoothStep(0,1,progress/.25f));
                position=Vector3.Lerp(ready,cocked,Mathf.SmoothStep(0,1,t));rotation=Quaternion.Slerp(readyRotation,cockedRotation,t);
            }
            else if(progress<.62f)
            {
                float t=(progress-.25f)/.37f;t*=t;
                position=Vector3.Lerp(cocked,release,t);position.y+=Mathf.Sin(t*Mathf.PI)*.07f;
                rotation=Quaternion.Slerp(cockedRotation,releaseRotation,t);
            }
            else if(progress<1)
            {
                float t=Mathf.SmoothStep(0,1,(progress-.62f)/.38f);
                position=Vector3.Lerp(release,follow,t);rotation=Quaternion.Slerp(releaseRotation,followRotation,t);
            }
            else
            {
                float t=Mathf.SmoothStep(0,1,(progress-1)/.6f);
                position=Vector3.Lerp(follow,ready,t);rotation=Quaternion.Slerp(followRotation,readyRotation,t);
            }
        }
        public static Ray InteractionRay(Camera camera)
        {
            var active = Current;
            return active != null && active.IsDesktopMode && !active.Looking && Mouse.current != null
                ? camera.ScreenPointToRay(Mouse.current.position.ReadValue()) : new Ray(camera.transform.position, camera.transform.forward);
        }
        void SetDesktopMode(bool desktop)
        {
            if (desktop == IsDesktopMode) return;
            IsDesktopMode = desktop;
            if (desktop)
            {
                headPosition = viewer.transform.localPosition; headRotation = viewer.transform.localRotation;
                yaw = pitch = reach = 0;
                if (headTracking != null) { headWasEnabled = headTracking.enabled; headTracking.enabled = false; }
                if (hand != null) { handPosition = hand.localPosition; handRotation = hand.localRotation; }
                if (handTracking != null) { handWasEnabled = handTracking.enabled; handTracking.enabled = false; }
                if (tip != null) { tipWasEnabled = tip.enabled; tip.enabled = false; }
                if (stick != null) { stickWasEnabled = stick.enabled; stick.enabled = false; }
            }
            else
            {
                MoveInput = Vector2.zero; Looking = false;
                viewer.transform.SetLocalPositionAndRotation(headPosition, headRotation);
                if (hand != null) hand.SetLocalPositionAndRotation(handPosition, handRotation);
                if (headTracking != null) headTracking.enabled = headWasEnabled;
                if (handTracking != null) handTracking.enabled = handWasEnabled;
                if (tip != null) tip.enabled = tipWasEnabled;
                if (stick != null) stick.enabled = stickWasEnabled;
            }
            ReleaseMouseLook();
            if (help != null) help.gameObject.SetActive(desktop);
            Debug.Log(desktop ? "Input mode: desktop keyboard/mouse." : "Input mode: XR tracking/controllers.");
        }
        void BuildHelp()
        {
            var comfort = GetComponent<ComfortController>();
            var font = comfort != null ? comfort.InterfaceFont : null;
            if (font == null) return;
            var root = new GameObject("Desktop controls", typeof(Canvas)); help = root.GetComponent<Canvas>();
            root.AddComponent<FruitFlyParenting.UI.DesktopJournalHelp>().Build(font);
        }
        void OnDisable()
        {
            if (IsDesktopMode && viewer != null) SetDesktopMode(false);
            ReleaseMouseLook();
            if (Current == this) Current = null;
        }
        void OnEnable() { if (viewer != null) Current = this; }
        void ApplyCursorState()
        {
            Cursor.lockState=Looking ? CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!Looking;
        }
        void ReleaseMouseLook(){Looking=false;rightButtonReady=false;ApplyCursorState();}
        void OnApplicationFocus(bool focused){if(!focused)ReleaseMouseLook();}
        void OnApplicationPause(bool paused){if(paused)ReleaseMouseLook();}
        void OnDestroy() { ReleaseMouseLook(); if (help != null) Destroy(help.gameObject); }
    }
}
