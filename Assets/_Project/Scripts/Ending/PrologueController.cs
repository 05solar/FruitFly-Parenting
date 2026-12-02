using System.Collections;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Data;
using FruitFlyParenting.Wheelchair;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace FruitFlyParenting.Ending
{
    public sealed class PrologueController : MonoBehaviour
    {
        [SerializeField] GameBalanceConfig config;
        [SerializeField] Font font;
        [SerializeField] GameObject[] outlines;
        [SerializeField] Transform egg;
        [SerializeField] Light heartbeat;
        [SerializeField] GameObject hatchling;
        TransitionView view;
        int page;
        bool loading;
        public float Elapsed { get; private set; }
        public void Configure(GameBalanceConfig balance,Font face,GameObject[] walls,Transform shell,Light light,GameObject child)
        { config=balance; font=face; outlines=walls; egg=shell; heartbeat=light; hatchling=child; }
        void Start()
        {
            Time.timeScale=1;
            var chair=Object.FindAnyObjectByType<WheelchairLocomotion>(); chair.enabled=false;
            foreach(var provider in chair.GetComponents<LocomotionProvider>()) provider.enabled=false;
            foreach(var renderer in chair.GetComponentsInChildren<Renderer>()) renderer.enabled=false;
            Camera.main.clearFlags=CameraClearFlags.SolidColor; Camera.main.backgroundColor=Color.black;
            hatchling.SetActive(false);
            GameState.Current.CurrentRoomId="00_Prologue"; GameState.Current.LogEvent(Time.time,"00_Prologue","prologue_start","no_interventions");
            view=gameObject.AddComponent<TransitionView>(); view.Configure(font); view.Initialize(Camera.main);
            ShowPage();
            foreach(var wall in outlines) wall.SetActive(false);
            if(Debugging.RoomTestMode.Enabled) RequestStart();
        }
        void Update()
        {
            if(loading || Comfort.ComfortController.IsPaused)return;
            Elapsed+=Time.deltaTime;
            heartbeat.intensity=4+Mathf.Sin(Elapsed*2)*.5f;
            egg.gameObject.SetActive(page==0);hatchling.SetActive(page>0);
            foreach(var wall in outlines)wall.SetActive(page>0);
        }
        void ShowPage()
        {
            string[] lines={"작은 알 하나가 놓여 있습니다. 이제 한 아이의 삶을 함께 지켜보려 합니다.",
                "아이가 스스로 알을 깨고 나옵니다. 어떤 경험을 할지, 곁에서 얼마나 도울지 선택해 주세요.",
                "아이의 선택과 당신의 개입이 함께 다음 시간을 만듭니다. 첫 번째 방으로 들어가 볼까요?"};
            view.ShowPage("",lines[page],()=>{if(++page<lines.Length)ShowPage();else RequestStart();},RequestStart,page,lines.Length);
        }
        public void RequestStart()
        {
            if(loading || Comfort.ComfortController.IsPaused || Time.timeScale<=0) return;
            StartCoroutine(EnterInfant(true));
        }
        IEnumerator EnterInfant(bool skipped)
        {
            loading=true;
            view.HideSubtitle();
            float duration=Mathf.Max(.5f,config.roomFadeSeconds);
            for(float t=0;t<duration;t+=Comfort.ComfortController.IsPaused ? 0 : Time.unscaledDeltaTime) { view.SetFade(t/duration); yield return null; }
            view.SetFade(1); GameState.Current.LogEvent(Time.time,"00_Prologue","prologue_complete",skipped ? "skipped" : "hatched");
            DontDestroyOnLoad(gameObject);
            yield return SceneManager.LoadSceneAsync("01_Infant");
            var arrival=gameObject.AddComponent<TransitionView>(); arrival.Configure(font); arrival.Initialize(Camera.main); arrival.SetFade(1);
            for(float t=0;t<duration;t+=Comfort.ComfortController.IsPaused ? 0 : Time.unscaledDeltaTime) { arrival.SetFade(1-t/duration); yield return null; }
            Destroy(gameObject);
        }

    }
}
