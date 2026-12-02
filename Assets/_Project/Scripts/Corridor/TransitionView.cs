using System;
using System.Collections.Generic;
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
        Canvas hud, fade, history;
        Camera viewer;
        Text subtitle, speaker, hint, pageNumber, historyBody, historySpeaker, historyNumber;
        Image curtain, background;
        GazeAction skip, historyButton, nextButton, historyPrevious, historyNext;
        Action advance, skipAll;
        InputAction nextInput;
        static TransitionView activeDialogue;
        static int consumedFrame=-1;
        float armedAt;
        int lastAdvanceFrame=-1, chunk, storyIndex, storyCount, historyIndex;
        string fullLine="";
        List<string> chunks=new List<string>{""};
        readonly List<KeyValuePair<string,string>> transcript=new List<KeyValuePair<string,string>>();
        readonly List<KeyValuePair<string,string>> historyPages=new List<KeyValuePair<string,string>>();
        public static bool BlocksGameplayInput => activeDialogue!=null || consumedFrame==Time.frameCount || GazeAction.InputConsumedFrame==Time.frameCount;
        public static void ConsumeInput() => consumedFrame=Time.frameCount;
        public static bool HistoryVisible => activeDialogue!=null && activeDialogue.HistoryOpen;
        public static bool AllowsInterfaceAction(Transform target) => !HistoryVisible || Comfort.ComfortController.IsPaused || target.IsChildOf(activeDialogue.history.transform);
        public static bool CloseActiveHistory() { if(activeDialogue==null || !activeDialogue.HistoryOpen)return false;activeDialogue.CloseHistory();return true; }
        public bool WaitingForInput => advance!=null;
        public bool HistoryOpen => history!=null && history.gameObject.activeSelf;
        public int TranscriptCount => transcript.Count;
        public int PageChunkCount => chunks.Count;
        public float FadeAlpha => curtain!=null ? curtain.color.a : 0;
        public string Subtitle => fullLine;
        public string VisibleText => subtitle!=null ? subtitle.text : "";
        public void Configure(Font value)=>font=value;
        public void Initialize(Camera camera)
        {
            if(curtain!=null)return;viewer=camera;
            var dimensions=new Vector2(1100,260);
            hud=CorridorUI.Canvas("Transition Subtitle",viewer.transform,new Vector3(0,-.35f,1.65f),dimensions,.001f,140);
            background=JournalUI.Panel(hud.transform,"Dialogue background",dimensions,Vector2.zero,new Color32(10,12,15,240),2);
            speaker=InterfaceSkin.Label(hud.transform,"Speaker",font,"",new Vector2(1000,32),new Vector2(0,96),22,InterfaceSkin.Secondary);
            subtitle=InterfaceSkin.Label(hud.transform,"Subtitle",font,"",new Vector2(1000,142),new Vector2(0,7),32);
            subtitle.alignment=TextAnchor.UpperLeft;subtitle.lineSpacing=1.12f;
            InterfaceSkin.Rule(hud.transform,new Vector2(1000,1),new Vector2(0,-80));
            pageNumber=InterfaceSkin.Label(hud.transform,"Page number",font,"",new Vector2(250,32),new Vector2(-375,-105),18,InterfaceSkin.Secondary);
            hint=InterfaceSkin.Label(hud.transform,"Continue hint",font,"",new Vector2(260,32),new Vector2(252,-105),18,InterfaceSkin.Secondary,TextAnchor.MiddleRight);
            nextButton=InterfaceSkin.TextButton(hud.transform,"다음 대사",font,"다음  ›",new Vector2(100,40),new Vector2(450,-104),AdvanceDialogue,false);
            skip=InterfaceSkin.TextButton(hud.transform,"전체 건너뛰기",font,"전체 건너뛰기",new Vector2(190,40),new Vector2(455,159),SkipDialogue,false);
            historyButton=InterfaceSkin.TextButton(hud.transform,"대화 기록",font,"대화 기록",new Vector2(180,40),new Vector2(-460,159),OpenHistory,false);
            historyButton.GetComponentInChildren<Text>().alignment=TextAnchor.MiddleLeft;
            JournalUI.Adapt(hud,dimensions,new Vector2(.5f,0),new Vector2(0,34),false,true);
            hud.gameObject.SetActive(false);BuildHistory();InterfaceSkin.KeepInFront(hud.transform);InterfaceSkin.KeepInFront(history.transform);
            fade=CorridorUI.Canvas("Comfort Fade",viewer.transform,new Vector3(0,0,.5f),new Vector2(6000,6000),.001f,1000);
            curtain=CorridorUI.Image(fade.transform,"Curtain",new Vector2(6000,6000),Vector2.zero,Color.clear);
            if(Comfort.ComfortController.Current!=null)curtain.material=Comfort.ComfortController.Current.OverlayMaterial;
            JournalUI.Adapt(fade,new Vector2(6000,6000),Vector2.one*.5f,Vector2.zero,true);
            nextInput=new InputAction("Next dialogue",InputActionType.Button,"<XRController>{RightHand}/primaryButton");nextInput.Enable();
            ApplyPreferences();
        }
        public void ShowPage(string who,string line,Action next,Action skipSequence,int index=-1,int total=0)
        {
            if(activeDialogue!=null && activeDialogue!=this)activeDialogue.HideSubtitle();
            activeDialogue=this;advance=next;skipAll=skipSequence;armedAt=Time.unscaledTime+.2f;
            storyIndex=index;storyCount=total;fullLine=line??"";chunk=0;
            speaker.text=string.IsNullOrWhiteSpace(who) ? "이야기":who;
            transcript.Add(new KeyValuePair<string,string>(speaker.text,fullLine));if(transcript.Count>64)transcript.RemoveAt(0);
            ApplyPreferences();Reflow();Anchor(hud,-.35f);hud.gameObject.SetActive(true);
            nextButton.gameObject.SetActive(true);historyButton.gameObject.SetActive(true);skip.gameObject.SetActive(skipSequence!=null);
            CloseHistory();
        }
        void Anchor(Canvas canvas,float down)
        {
            if(DesktopControls.Current!=null && DesktopControls.Current.IsDesktopMode)return;
            canvas.transform.SetParent(null,true);
            canvas.transform.SetPositionAndRotation(viewer.transform.position+viewer.transform.forward*1.65f+viewer.transform.up*down,viewer.transform.rotation);
        }
        void ApplyPreferences()
        {
            var preferences=Comfort.ComfortController.Current?.Presentation;
            int size=preferences?.DialogueFontSize??32;
            bool changed=subtitle.fontSize!=size;subtitle.fontSize=size;historyBody.fontSize=size;
            background.color=new Color(.025f,.03f,.04f,preferences?.dialogueOpacity??.95f);
            if(changed) { Reflow();if(HistoryOpen)RebuildHistory(); }
        }
        void Reflow()
        {
            chunks=DialoguePagination.Split(fullLine,subtitle);chunk=Mathf.Clamp(chunk,0,chunks.Count-1);ShowChunk();
        }
        void ShowChunk()
        {
            subtitle.text=chunks[chunk];
            pageNumber.text=storyCount>0 ? (storyIndex+1).ToString("00")+" / "+storyCount.ToString("00") : "";
            if(chunks.Count>1)pageNumber.text+=(pageNumber.text.Length>0 ? "   ·   ":"")+(chunk+1)+" / "+chunks.Count;
        }
        public void AdvanceDialogue()
        {
            if(advance==null || HistoryOpen || Comfort.ComfortController.IsPaused || Time.unscaledTime<armedAt || lastAdvanceFrame==Time.frameCount)return;
            lastAdvanceFrame=consumedFrame=Time.frameCount;
            if(chunk+1<chunks.Count){chunk++;ShowChunk();armedAt=Time.unscaledTime+.15f;return;}
            var callback=advance;advance=null;callback();
        }
        public void SkipDialogue()
        {
            if(skipAll==null || HistoryOpen || Comfort.ComfortController.IsPaused)return;
            consumedFrame=Time.frameCount;var callback=skipAll;skipAll=null;advance=null;callback();
        }
        void Update()
        {
            if(subtitle==null)return;ApplyPreferences();
            if(!WaitingForInput || Comfort.ComfortController.IsPaused || FadeAlpha>.001f)return;
            bool desktop=DesktopControls.Current!=null && DesktopControls.Current.IsDesktopMode;
            hint.text=desktop ? "클릭 / Enter":"오른손 A";
            if(!(Application.isFocused || Application.isBatchMode) || consumedFrame==Time.frameCount || GazeAction.InputConsumedFrame==Time.frameCount)return;
            if(desktop && Keyboard.current!=null && Keyboard.current.hKey.wasPressedThisFrame) { if(HistoryOpen)CloseHistory();else OpenHistory();return; }
            if(HistoryOpen)
            {
                if(!desktop && nextInput.WasPressedThisFrame())GazeAction.PointerTarget(new Ray(viewer.transform.position,viewer.transform.forward))?.Press();
                return;
            }
            bool press=desktop && Keyboard.current!=null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
            if(desktop && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame && GazeAction.PointerTarget(DesktopControls.InteractionRay(viewer))==null)press=true;
            if(!desktop && nextInput!=null && nextInput.WasPressedThisFrame())
            {
                var target=GazeAction.PointerTarget(new Ray(viewer.transform.position,viewer.transform.forward));
                if(target!=null) { target.Press();return; }
                press=true;
            }
            if(press)AdvanceDialogue();
        }
        void BuildHistory()
        {
            history=CorridorUI.Canvas("Dialogue history",viewer.transform,new Vector3(0,0,1.65f),new Vector2(1040,620),.001f,145);
            JournalUI.Panel(history.transform,"History background",new Vector2(1040,620),Vector2.zero,new Color32(18,20,23,255),4);
            InterfaceSkin.Label(history.transform,"History title",font,"대화 기록",new Vector2(920,48),new Vector2(0,247),32);
            InterfaceSkin.Label(history.transform,"History description",font,"이번 장면에서 읽은 대사입니다. 이야기는 진행되지 않습니다.",new Vector2(920,36),new Vector2(0,199),19,InterfaceSkin.Secondary);
            InterfaceSkin.Rule(history.transform,new Vector2(920,1),new Vector2(0,164));
            historySpeaker=InterfaceSkin.Label(history.transform,"Recorded speaker",font,"",new Vector2(920,40),new Vector2(0,122),23,InterfaceSkin.Secondary);
            historyBody=InterfaceSkin.Label(history.transform,"Recorded dialogue",font,"",new Vector2(920,264),new Vector2(0,-44),32);historyBody.alignment=TextAnchor.UpperLeft;
            historyPrevious=InterfaceSkin.Button(history.transform,"이전 기록",font,"‹  이전",null,new Vector2(150,48),new Vector2(-385,-248),()=>BrowseHistory(-1),2,false,false,21);
            historyNext=InterfaceSkin.Button(history.transform,"다음 기록",font,"다음  ›",null,new Vector2(150,48),new Vector2(-215,-248),()=>BrowseHistory(1),2,false,false,21);
            historyNumber=InterfaceSkin.Label(history.transform,"Record number",font,"",new Vector2(180,40),new Vector2(0,-248),19,InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            InterfaceSkin.Button(history.transform,"기록 닫기",font,"이야기로 돌아가기",null,new Vector2(270,48),new Vector2(325,-248),CloseHistory,2,false,true,21);
            history.gameObject.AddComponent<InterfaceNavigation>();
            JournalUI.Adapt(history,new Vector2(1040,620),Vector2.one*.5f,Vector2.zero,false,true);history.gameObject.SetActive(false);
        }
        public void OpenHistory()
        {
            if(!WaitingForInput || Comfort.ComfortController.IsPaused || transcript.Count==0)return;
            RebuildHistory();historyIndex=historyPages.Count-1;RenderHistory();Anchor(history,0);
            history.gameObject.SetActive(true);hud.gameObject.SetActive(false);ConsumeInput();
        }
        void RebuildHistory()
        {
            historyPages.Clear();foreach(var entry in transcript)foreach(var page in DialoguePagination.Split(entry.Value,historyBody))historyPages.Add(new KeyValuePair<string,string>(entry.Key,page));
            historyIndex=Mathf.Clamp(historyIndex,0,historyPages.Count-1);if(historyPages.Count>0)RenderHistory();
        }
        public void BrowseHistory(int direction) { historyIndex=Mathf.Clamp(historyIndex+direction,0,historyPages.Count-1);RenderHistory();ConsumeInput(); }
        void RenderHistory()
        {historySpeaker.text=historyPages[historyIndex].Key;historyBody.text=historyPages[historyIndex].Value;historyNumber.text=(historyIndex+1)+" / "+historyPages.Count;historyPrevious.SetInteractable(historyIndex>0);historyNext.SetInteractable(historyIndex+1<historyPages.Count);}
        public void CloseHistory() { if(history!=null)history.gameObject.SetActive(false);if(WaitingForInput)hud.gameObject.SetActive(true);ConsumeInput(); }
        public void SetFade(float value)=>curtain.color=new Color(0,0,0,Mathf.Clamp01(value));
        public void ShowSubtitle(string value)
        {
            if(WaitingForInput)return;
            speaker.text="안내";hint.text="";fullLine=value??"";chunk=0;storyCount=0;Reflow();
            skip.gameObject.SetActive(false);historyButton.gameObject.SetActive(false);nextButton.gameObject.SetActive(false);hud.gameObject.SetActive(true);
        }
        public void HideSubtitle()
        {
            advance=null;skipAll=null;if(activeDialogue==this)activeDialogue=null;
            if(hud!=null)hud.gameObject.SetActive(false);if(history!=null)history.gameObject.SetActive(false);
        }
        void OnDestroy()
        {
            if(activeDialogue==this)activeDialogue=null;nextInput?.Dispose();
            if(hud!=null)Destroy(hud.gameObject);if(fade!=null)Destroy(fade.gameObject);if(history!=null)Destroy(history.gameObject);
        }
    }
}
