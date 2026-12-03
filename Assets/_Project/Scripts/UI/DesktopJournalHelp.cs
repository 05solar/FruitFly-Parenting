using FruitFlyParenting.Comfort;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FruitFlyParenting.UI
{
    public sealed class DesktopJournalHelp : MonoBehaviour
    {
        RectTransform expanded;
        Text footer;
        bool open;
        public void Build(Font font)
        {
            var canvas = GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 110;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440,900); scaler.matchWidthOrHeight = .5f;
            var strip = JournalUI.Rect(transform,"Control shortcuts",new Vector2(960,32),Vector2.zero);
            JournalUI.Dock(strip,new Vector2(.5f,0),new Vector2(0,10));
            footer = JournalUI.Text(strip,"Shortcuts",font,"",new Vector2(924,32),Vector2.zero,18,Color.white,TextAnchor.MiddleCenter);
            JournalUI.OutlineText(footer);
            var root = JournalUI.Rect(transform,"Expanded controls",new Vector2(510,374),Vector2.zero);
            JournalUI.Dock(root,new Vector2(1,1),new Vector2(-28,-126)); expanded=root;
            JournalUI.Panel(root,"Help background",new Vector2(510,374),Vector2.zero,Color.black,0);
            JournalUI.Text(root,"Title",font,"조작법",new Vector2(454,40),new Vector2(0,141),28,Color.white);
            string[] keys={"방향키 / WASD","마우스 오른쪽 드래그","마우스 왼쪽 버튼","E","Esc","우측 상단 설정"};
            string[] actions={"화면 기준 상하좌우 이동","시점 회전","사과: 누른 채 준비 → 놓아서 던지기","전기봉 / 사과 전환","설정 열기 / 닫기","설정 · 일시정지"};
            for(int i=0;i<keys.Length;i++)
            {
                float y=84-i*44;
                JournalUI.Text(root,"Key",font,keys[i],new Vector2(216,36),new Vector2(-114,y),19,Color.white);
                JournalUI.Text(root,"Action",font,actions[i],new Vector2(250,36),new Vector2(115,y),18,Color.white);
            }
            root.gameObject.SetActive(false);
        }
        void Update()
        {
            if(Keyboard.current!=null && Keyboard.current.f1Key.wasPressedThisFrame) open=!open;
            expanded.gameObject.SetActive(open && !ComfortController.IsPaused && !Corridor.TransitionView.BlocksGameplayInput);
            footer.text = ComfortController.IsPaused || Corridor.TransitionView.BlocksGameplayInput || (ComfortController.Current?.Presentation!=null && !ComfortController.Current.Presentation.showControlHints) ? "" :
                (Tool.AppleThrower.BlocksToolInput ? "좌클릭 유지 → 놓기  사과 던지기     ·     E  전기봉으로 전환     ·     F1  도움말" :
                "WASD  이동     ·     우클릭  시점     ·     E  사과로 전환     ·     F1  도움말");
            if(Debugging.PlaytestRecorder.Current!=null && !ComfortController.IsPaused) footer.text+="     ·     F6 / F7  기록";
        }
    }
}
