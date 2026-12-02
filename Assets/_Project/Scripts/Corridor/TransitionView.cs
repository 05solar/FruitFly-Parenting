using System;
using FruitFlyParenting.Ending;
using FruitFlyParenting.UI;
using FruitFlyParenting.Wheelchair;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FruitFlyParenting.Corridor
{
    public sealed class TransitionView : MonoBehaviour
    {
        [SerializeField] Font font;
        Canvas hud, fade;
        Text subtitle, speaker, hint;
        Image curtain;
        GazeAction skip;
        Action advance, skipAll;
        InputAction nextInput;
        static TransitionView activeDialogue;
        static int consumedFrame=-1;
        float armedAt;
        int lastAdvanceFrame=-1;
        public static bool BlocksGameplayInput => activeDialogue!=null || consumedFrame==Time.frameCount;
        public bool WaitingForInput => advance!=null;
        public float FadeAlpha => curtain!=null ? curtain.color.a : 0;
        public string Subtitle => subtitle!=null ? subtitle.text : "";
        public void Configure(Font value)=>font=value;
        public void Initialize(Camera viewer)
        {
            if(curtain!=null)return;
            hud=CorridorUI.Canvas("Transition Subtitle",viewer.transform,new Vector3(0,-.4f,1.5f),new Vector2(1000,156),.001f,140);
            JournalUI.Panel(hud.transform,"Dialogue background",new Vector2(1000,156),Vector2.zero,new Color32(12,13,16,235),2);
            speaker=InterfaceSkin.Label(hud.transform,"Speaker",font,"",new Vector2(890,28),new Vector2(0,51),21,InterfaceSkin.Secondary);
            subtitle=InterfaceSkin.Label(hud.transform,"Subtitle",font,"",new Vector2(890,85),new Vector2(0,-3),28);
            subtitle.resizeTextForBestFit=true;subtitle.resizeTextMinSize=24;subtitle.resizeTextMaxSize=28;
            hint=InterfaceSkin.Label(hud.transform,"Continue hint",font,"",new Vector2(890,28),new Vector2(0,-58),18,InterfaceSkin.Secondary,TextAnchor.MiddleRight);
            skip=InterfaceSkin.TextButton(hud.transform,"전체 건너뛰기",font,"전체 건너뛰기",new Vector2(200,40),new Vector2(390,106),SkipDialogue,false);
            skip.gameObject.SetActive(false);
            JournalUI.Adapt(hud,new Vector2(1000,156),new Vector2(.5f,0),new Vector2(0,54),false,true);
            hud.gameObject.SetActive(false);
            fade=CorridorUI.Canvas("Comfort Fade",viewer.transform,new Vector3(0,0,.5f),new Vector2(6000,6000),.001f,1000);
            curtain=CorridorUI.Image(fade.transform,"Curtain",new Vector2(6000,6000),Vector2.zero,Color.clear);
            if(Comfort.ComfortController.Current!=null)curtain.material=Comfort.ComfortController.Current.OverlayMaterial;
            JournalUI.Adapt(fade,new Vector2(6000,6000),Vector2.one*.5f,Vector2.zero,true);
            nextInput=new InputAction("Next dialogue",InputActionType.Button,"<XRController>{RightHand}/primaryButton");nextInput.Enable();
        }
        public void ShowPage(string who,string line,Action next,Action skipSequence)
        {
            activeDialogue=this;advance=next;skipAll=skipSequence;armedAt=Time.unscaledTime+.2f;
            speaker.text=who;subtitle.text=line;hud.gameObject.SetActive(true);
            skip.gameObject.SetActive(skipSequence!=null);
        }
        public void AdvanceDialogue()
        {
            if(advance==null || Comfort.ComfortController.IsPaused || Time.unscaledTime<armedAt || lastAdvanceFrame==Time.frameCount)return;
            lastAdvanceFrame=consumedFrame=Time.frameCount;
            var callback=advance;advance=null;callback();
        }
        public void SkipDialogue()
        {
            if(skipAll==null || Comfort.ComfortController.IsPaused)return;
            consumedFrame=Time.frameCount;var callback=skipAll;skipAll=null;advance=null;callback();
        }
        void Update()
        {
            if(!WaitingForInput || Comfort.ComfortController.IsPaused || FadeAlpha>.001f)return;
            bool desktop=DesktopControls.Current!=null && DesktopControls.Current.IsDesktopMode;
            hint.text=desktop ? "클릭 / Enter  다음" : "오른손 A  다음";
            if(!(Application.isFocused || Application.isBatchMode))return;
            bool press=desktop && Keyboard.current!=null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
            if(desktop && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame && GazeAction.PointerTarget(DesktopControls.InteractionRay(Camera.main))==null)press=true;
            if(!desktop && nextInput!=null && nextInput.WasPressedThisFrame())
            {
                var target=GazeAction.PointerTarget(new Ray(Camera.main.transform.position,Camera.main.transform.forward));
                if(target!=null) { target.Activate();return; }
                press=true;
            }
            if(press)AdvanceDialogue();
        }
        public void SetFade(float value)=>curtain.color=new Color(0,0,0,Mathf.Clamp01(value));
        public void ShowSubtitle(string value)
        {
            if(WaitingForInput)return;
            speaker.text="";hint.text="";skip.gameObject.SetActive(false);hud.gameObject.SetActive(true);subtitle.text=value;
        }
        public void HideSubtitle()
        {
            advance=null;skipAll=null;if(activeDialogue==this)activeDialogue=null;
            if(hud!=null)hud.gameObject.SetActive(false);
        }
        void OnDestroy()
        {
            if(activeDialogue==this)activeDialogue=null;nextInput?.Dispose();
            if(hud!=null)Destroy(hud.gameObject);if(fade!=null)Destroy(fade.gameObject);
        }
    }
}