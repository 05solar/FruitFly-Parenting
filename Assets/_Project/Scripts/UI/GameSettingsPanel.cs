using System;
using System.Collections.Generic;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Ending;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFlyParenting.UI
{
    public sealed class GameSettingsPanel : MonoBehaviour
    {
        ComfortController owner;
        Font font;
        RectTransform main, content, dialog;
        Text heading, description, footer, confirmation, controls;
        readonly List<GameObject> pages = new List<GameObject>();
        readonly List<GazeAction> tabs = new List<GazeAction>();
        readonly List<Action> refresh = new List<Action>();
        readonly string[] titles = { "편안함", "화면 · 소리", "대화", "조작 안내", "방 선택" };
        readonly string[] descriptions = { "앉은 자세와 움직임을 편안하게 조절하세요.", "화면 표시와 소리, 마우스 반응을 조절하세요.", "읽기 편한 크기와 배경을 선택하세요.", "PC와 VR의 기본 조작을 확인하세요.", "원하는 시기의 방에서 바로 테스트하세요." };
        Action confirm, cancel;
        float confirmUntil;
        int tab;
        FullScreenMode previousMode;
        int previousWidth, previousHeight;
        public int SelectedTab => tab;
        public bool ConfirmationOpen => dialog != null && dialog.gameObject.activeSelf;
        public const float Width = 1100, Height = 730;

        public void Build(ComfortController controller, Font face)
        {
            owner=controller;font=face;
            main=JournalUI.Rect(transform,"Settings content",new Vector2(Width,Height),Vector2.zero);
            JournalUI.Panel(main,"Opaque surface",new Vector2(Width,Height),Vector2.zero,new Color32(22,24,27,255),4);
            JournalUI.Panel(main,"Navigation surface",new Vector2(258,Height),new Vector2(-421,0),new Color32(17,19,22,255),4);
            InterfaceSkin.Label(main,"Title",font,"설정",new Vector2(210,52),new Vector2(-397,294),34);
            InterfaceSkin.Label(main,"Pause state",font,"일시정지",new Vector2(210,32),new Vector2(-397,248),19,InterfaceSkin.Secondary);
            int count=Debugging.RoomTestMode.Enabled ? 5:4;
            for(int i=0;i<count;i++)
            {
                int index=i;
                var b=InterfaceSkin.Button(main,"Settings tab "+i,font,titles[i],null,new Vector2(218,52),new Vector2(-421,168-i*64),()=>SelectTab(index),2,true,false,24);
                var label=b.GetComponentInChildren<Text>();label.alignment=TextAnchor.MiddleLeft;label.rectTransform.anchoredPosition=new Vector2(10,0);
                tabs.Add(b);
            }
            InterfaceSkin.Button(main,"수집 도감",font,"수집 도감",null,new Vector2(218,46),new Vector2(-421,-238),owner.OpenCollection,2,true,false,22);
            InterfaceSkin.Button(main,"게임 종료",font,"게임 종료",null,new Vector2(218,46),new Vector2(-421,-302),AskQuit,2,true,false,20);
            heading=InterfaceSkin.Label(main,"Category title",font,"",new Vector2(730,50),new Vector2(118,291),29);
            description=InterfaceSkin.Label(main,"Category description",font,"",new Vector2(730,40),new Vector2(118,246),20,InterfaceSkin.Secondary);
            InterfaceSkin.Rule(main,new Vector2(730,1),new Vector2(118,211));
            content=JournalUI.Rect(main,"Category pages",new Vector2(730,440),new Vector2(118,-20));
            for(int i=0;i<count;i++)pages.Add(JournalUI.Rect(content,"Page "+titles[i],new Vector2(730,440),Vector2.zero).gameObject);
            BuildComfort(pages[0].transform);BuildDisplay(pages[1].transform);BuildDialogue(pages[2].transform);BuildControls(pages[3].transform);
            if(count>4)BuildRooms(pages[4].transform);
            InterfaceSkin.Rule(main,new Vector2(730,1),new Vector2(118,-258));
            footer=InterfaceSkin.Label(main,"Status",font,"변경한 설정은 자동 저장됩니다",new Vector2(405,48),new Vector2(-45,-297),18,InterfaceSkin.Secondary);
            InterfaceSkin.Button(main,"기본값 복원",font,"기본값 복원",null,new Vector2(150,48),new Vector2(224,-299),AskReset,2,true,false,20);
            InterfaceSkin.Button(main,"돌아가기",font,"돌아가기",null,new Vector2(164,48),new Vector2(400,-299),()=>owner.SetMenuOpen(false),2,true,true,22);
            controls=InterfaceSkin.Label(main,"Menu controls",font,"",new Vector2(730,28),new Vector2(118,-343),16,InterfaceSkin.Secondary);
            gameObject.AddComponent<InterfaceNavigation>();
            BuildConfirmation();SelectTab(0);
        }
        Text Label(Transform parent,string name,string text,Vector2 size,Vector2 at,int point=24,Color? color=null,TextAnchor alignment=TextAnchor.MiddleLeft)
            => InterfaceSkin.Label(parent,name,font,text,size,at,point,color,alignment);
        void Row(Transform parent,string label,string help,float y)
        {
            Label(parent,label,label,new Vector2(420,36),new Vector2(-154,y+13),24);
            Label(parent,label+" explanation",help,new Vector2(430,30),new Vector2(-149,y-23),17,InterfaceSkin.Secondary);
        }
        Text Value(Transform parent,string name,float y) => Label(parent,name,"",new Vector2(160,46),new Vector2(230,y),22,null,TextAnchor.MiddleCenter);
        void Stepper(Transform parent,string name,float y,Action lower,Action higher)
        {
            InterfaceSkin.Button(parent,name+" −",font,"−",null,new Vector2(42,46),new Vector2(122,y),lower,2,true,false,25);
            InterfaceSkin.Button(parent,name+" +",font,"+",null,new Vector2(42,46),new Vector2(338,y),higher,2,true,false,25);
        }
        void Limits(Transform page,string name,float value,float min,float max)
        {
            page.Find(name+" −").GetComponent<GazeAction>().SetInteractable(value>min+.001f);
            page.Find(name+" +").GetComponent<GazeAction>().SetInteractable(value<max-.001f);
        }
        void BuildComfort(Transform page)
        {
            Row(page,"회전 방식","끊어서 회전하면 시야가 30°씩 바뀝니다.",168);
            var turn=InterfaceSkin.Button(page,"회전 방식: 끊어서 / 연속",font,"",null,new Vector2(258,46),new Vector2(230,168),owner.ToggleSnapTurn,2,true,false,22).GetComponentInChildren<Text>();
            Row(page,"연속 회전 속도","연속 회전 모드에서 적용됩니다.",77);
            Stepper(page,"회전 속도",77,()=>owner.ChangeTurn(-5),()=>owner.ChangeTurn(5));
            // Preserve meaningful action names used by accessibility and integration tooling.
            page.Find("회전 속도 −").name="회전 느리게 −5°";page.Find("회전 속도 +").name="회전 빠르게 +5°";
            var speed=Value(page,"Turn speed",77);
            Row(page,"이동 중 시야 축소","움직일 때 주변 시야를 부드럽게 어둡게 합니다.",-14);
            var vignette=InterfaceSkin.Button(page,"이동 중 시야 축소 켜기 / 끄기",font,"",null,new Vector2(258,46),new Vector2(230,-14),owner.ToggleVignette,2,true,false,22).GetComponentInChildren<Text>();
            Row(page,"앉은 눈높이","한 번에 5 cm씩 조절합니다.",-105);
            Stepper(page,"눈높이",-105,()=>owner.ChangeHeight(-.05f),()=>owner.ChangeHeight(.05f));
            var height=Value(page,"Height value",-105);
            InterfaceSkin.Button(page,"앉은 자세로 눈높이 다시 맞추기 (1.20 m)",font,"현재 자세로 눈높이 맞추기",null,new Vector2(730,44),new Vector2(0,-192),owner.CalibrateHeight,2,true,false,21);
            refresh.Add(()=>{turn.text=owner.Preferences.snapTurn ? "끊어서 회전":"연속 회전";speed.text=owner.Preferences.turnSpeed.ToString("0")+"° / 초";vignette.text=owner.Preferences.vignette ? "켜짐":"꺼짐";height.text=(ComfortPreferences.SeatedEyeHeight+owner.Preferences.heightOffset).ToString("0.00")+" m";});
        }
        void BuildDisplay(Transform page)
        {
            Row(page,"화면 모드","PC 창과 전체 화면 사이를 전환합니다.",168);
            var mode=InterfaceSkin.Button(page,"화면 모드",font,"",null,new Vector2(258,46),new Vector2(230,168),ChangeDisplay,2,true,false,22);
            Row(page,"전체 음량","게임의 모든 소리를 함께 조절합니다.",67);
            Stepper(page,"전체 음량",67,()=>Change(p=>p.masterVolume-=.1f),()=>Change(p=>p.masterVolume+=.1f));var volume=Value(page,"Volume value",67);
            Row(page,"마우스 감도","우클릭으로 둘러볼 때의 시점 속도입니다.",-34);
            Stepper(page,"마우스 감도",-34,()=>Change(p=>p.mouseSensitivity-=.1f),()=>Change(p=>p.mouseSensitivity+=.1f));var mouse=Value(page,"Mouse value",-34);
            Row(page,"조작 안내 표시","PC 화면 하단의 단축키 안내를 표시합니다.",-135);
            var hints=InterfaceSkin.Button(page,"조작 안내 표시",font,"",null,new Vector2(258,46),new Vector2(230,-135),()=>Change(p=>p.showControlHints=!p.showControlHints),2,true,false,22).GetComponentInChildren<Text>();
            refresh.Add(()=>{Limits(page,"전체 음량",owner.Presentation.masterVolume,0,1);Limits(page,"마우스 감도",owner.Presentation.mouseSensitivity,.5f,2);mode.GetComponentInChildren<Text>().text=Screen.fullScreen ? "전체 화면":"창 모드";mode.SetInteractable(Wheelchair.DesktopControls.Current!=null && Wheelchair.DesktopControls.Current.IsDesktopMode);volume.text=Mathf.RoundToInt(owner.Presentation.masterVolume*100)+"%";mouse.text=owner.Presentation.mouseSensitivity.ToString("0.0")+"×";hints.text=owner.Presentation.showControlHints ? "켜짐":"꺼짐";});
        }
        void BuildDialogue(Transform page)
        {
            Row(page,"글자 크기","대화 본문과 대화 기록에 적용됩니다.",168);
            Stepper(page,"글자 크기",168,()=>Change(p=>p.textSize--),()=>Change(p=>p.textSize++));var size=Value(page,"Text size value",168);
            Row(page,"대화 배경 농도","밝은 장면에서도 본문을 읽기 쉽게 합니다.",77);
            Stepper(page,"대화 배경 농도",77,()=>Change(p=>p.dialogueOpacity-=.05f),()=>Change(p=>p.dialogueOpacity+=.05f));var opacity=Value(page,"Opacity value",77);
            Label(page,"Preview heading","미리보기",new Vector2(730,28),new Vector2(0,4),17,InterfaceSkin.Secondary);
            var preview=JournalUI.Panel(page,"Dialogue preview",new Vector2(730,190),new Vector2(0,-116),Color.black,2);
            Label(preview.transform,"Preview speaker","아이",new Vector2(670,30),new Vector2(0,60),20,InterfaceSkin.Secondary);
            var text=Label(preview.transform,"Preview body","오늘은 내가 좋아하는 일을 해 볼래요.\n곁에서 지켜봐 줄 거죠?",new Vector2(670,118),new Vector2(0,-11),32);
            refresh.Add(()=>{Limits(page,"글자 크기",owner.Presentation.textSize,0,2);Limits(page,"대화 배경 농도",owner.Presentation.dialogueOpacity,.75f,1);size.text=new[]{"작게","보통","크게"}[owner.Presentation.textSize];opacity.text=Mathf.RoundToInt(owner.Presentation.dialogueOpacity*100)+"%";text.fontSize=owner.Presentation.DialogueFontSize;preview.color=new Color(.025f,.03f,.04f,owner.Presentation.dialogueOpacity);});
        }
        void BuildControls(Transform page)
        {
            Label(page,"PC heading","키보드 · 마우스",new Vector2(345,36),new Vector2(-192,166),24);
            Label(page,"VR heading","VR 컨트롤러",new Vector2(345,36),new Vector2(192,166),24);
            string[] pc={"WASD / 방향키\n상하좌우 이동","마우스 오른쪽 드래그\n시점 둘러보기","E  /  왼쪽 클릭\n장비 전환  /  던지기·도구 사용","Enter / 클릭  ·  Esc\n다음 대사  ·  설정 열기·닫기"};
            string[] vr={"왼쪽 스틱\n상하좌우 이동","오른쪽 스틱\n방향 회전","오른손 B · 장비 전환\n오른손 그립 · 쥐었다 놓아 던지기","오른손 A  ·  왼손 Y\n다음·선택  ·  설정 열기·닫기"};
            for(int i=0;i<4;i++)
            {Label(page,"PC control "+i,pc[i],new Vector2(345,76),new Vector2(-192,90-i*90),21);Label(page,"VR control "+i,vr[i],new Vector2(345,76),new Vector2(192,90-i*90),21);}
        }
        void BuildRooms(Transform page)
        {
            for(int i=0;i<Debugging.RoomTestMode.Scenes.Length;i++)
            {int target=i;InterfaceSkin.Button(page,Debugging.RoomTestMode.Labels[i]+" 방",font,Debugging.RoomTestMode.Labels[i]+" 방으로 이동",null,new Vector2(730,62),new Vector2(0,154-i*80),()=>Debugging.RoomTestMode.JumpTo(target),2,true,false,24);}
        }
        void Change(Action<PresentationPreferences> change) { change(owner.Presentation);owner.SavePresentation(); }
        public void SelectTab(int index)
        {
            tab=Mathf.Clamp(index,0,pages.Count-1);heading.text=titles[tab];description.text=descriptions[tab];
            for(int i=0;i<pages.Count;i++){pages[i].SetActive(i==tab);tabs[i].SetSelected(i==tab);}
            GetComponent<InterfaceNavigation>()?.Focus(null);Refresh();
        }
        public void Refresh()
        {
            foreach(var action in refresh)action();
            if(controls!=null)controls.text=Wheelchair.DesktopControls.Current!=null && Wheelchair.DesktopControls.Current.IsDesktopMode
                ? "Tab / 방향키  선택     Enter  확인     Esc  돌아가기":"오른손 A  선택     왼손 Y  돌아가기     2초 바라보기로 선택";
        }
        public void Status(string message) { if(footer!=null)footer.text=message; }
        void Update()
        {
            Refresh();
            if(ConfirmationOpen && confirmUntil>0)
            {confirmation.text="이 화면 설정을 유지할까요?\n"+Mathf.CeilToInt(confirmUntil-Time.unscaledTime)+"초 후 이전 화면으로 돌아갑니다.";if(Time.unscaledTime>=confirmUntil)CancelConfirmation();}
        }
        void BuildConfirmation()
        {
            dialog=JournalUI.Rect(transform,"Confirm setting",new Vector2(700,300),Vector2.zero);
            JournalUI.Panel(dialog,"Confirmation background",new Vector2(700,300),Vector2.zero,new Color32(22,24,27,255),4);
            confirmation=Label(dialog,"Confirmation text","",new Vector2(600,140),new Vector2(0,45),26);
            InterfaceSkin.Button(dialog,"확인",font,"확인",null,new Vector2(260,52),new Vector2(145,-90),Confirm,2,true,true,23);
            InterfaceSkin.Button(dialog,"취소",font,"취소",null,new Vector2(260,52),new Vector2(-145,-90),CancelConfirmation,2,true,false,23);
            dialog.gameObject.SetActive(false);
        }
        void Ask(string message,Action accept,Action reject=null,float timeout=0)
        {confirm=accept;cancel=reject;confirmUntil=timeout>0 ? Time.unscaledTime+timeout:0;confirmation.text=message;main.gameObject.SetActive(false);dialog.gameObject.SetActive(true);GetComponent<InterfaceNavigation>().Focus(null);}
        public bool HandleBack() { if(!ConfirmationOpen)return false;CancelConfirmation();return true; }
        public void Confirm() { var action=confirm;Dismiss();action?.Invoke(); }
        public void CancelConfirmation() { var action=cancel;Dismiss();action?.Invoke(); }
        void Dismiss() { confirm=null;cancel=null;confirmUntil=0;dialog.gameObject.SetActive(false);main.gameObject.SetActive(true);GetComponent<InterfaceNavigation>().Focus(null); }
        void OnDisable() { if(ConfirmationOpen)CancelConfirmation(); }
        void AskReset()
        {
            if(tab>=3){Status("이 항목에는 초기화할 설정이 없습니다");return;}
            Ask((tab==1 ? "음량·감도·조작 안내":titles[tab])+" 설정을 기본값으로 되돌릴까요?\n게임 진행 기록은 유지됩니다.",()=>
            {
                if(tab==0)owner.ResetComfort();
                else if(tab==1)Change(p=>{p.masterVolume=1;p.mouseSensitivity=1;p.showControlHints=true;});
                else Change(p=>{p.textSize=1;p.dialogueOpacity=.95f;});
                Status("기본값으로 복원했습니다");
            });
        }
        void AskQuit() => Ask("게임을 종료할까요?\n마지막 자동 저장 이후의 진행은 저장되지 않을 수 있습니다.",()=>Application.Quit());
        void ChangeDisplay()
        {
            previousMode=Screen.fullScreenMode;previousWidth=Screen.width;previousHeight=Screen.height;
            int desired=Screen.fullScreen ? 0:1;
            if(Screen.fullScreen)Screen.SetResolution(1280,800,FullScreenMode.Windowed);
            else Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            Ask("이 화면 설정을 유지할까요?",()=>{Change(p=>p.screenMode=desired);Status("화면 설정을 적용했습니다");},()=>Screen.SetResolution(previousWidth,previousHeight,previousMode),10);
        }
    }
}
