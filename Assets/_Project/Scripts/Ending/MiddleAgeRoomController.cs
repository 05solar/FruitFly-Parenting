using System.Linq;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Data;
using FruitFlyParenting.Wheelchair;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace FruitFlyParenting.Ending
{
    public sealed class MiddleAgeRoomController : MonoBehaviour
    {
        public const string RoomId="06_MiddleAge";
        [SerializeField] GameBalanceConfig config;
        [SerializeField] Font font;
        [SerializeField] EndingDefinition[] definitions;
        [SerializeField] RoomDestination entrance;
        [SerializeField] WheelchairLocomotion chair;
        [SerializeField] RoomTransitionController incoming;
        [SerializeField] Text calendar,story;
        [SerializeField] GameObject letter,extraLetters,suitcase,key,child,magic,companions,tickets,candle,news,documents;
        [SerializeField] Transform door;
        [SerializeField] Light roomLight;
        [SerializeField] bool standalone;
        EndingPresentation presentation;
        TransitionView guidance;
        EndingArrivalCue arrivalCue;
        int storyPage;
        float sceneProgress;
        public int StoryPage => storyPage;
        public int StoryPageCount => EndingStory.PageCount;
        bool entered,seated,restarting;
        float arrivalWait;
        public const float AutoStartDelay=3f;
        GameObject debtChoice;
        public float Elapsed { get; private set; }
        public bool IsQuiet=>seated && storyPage==EndingStory.PageCount-1 && !CardVisible;
        public bool CardVisible { get; private set; }
        public bool HasStarted => seated;
        public EndingArrivalCue ArrivalCue => arrivalCue;
        public float Duration => config.middleAgeSeconds;
        public string VisibleSubtitle => guidance!=null ? guidance.Subtitle : "";
        public EndingDefinition Result { get; private set; }
        public EndingPresentation Presentation=>presentation;
        public string CheckpointPath { get; set; }
        public string ChildLine { get; private set; }
        public void Configure(GameBalanceConfig balance,Font face,EndingDefinition[] endings,RoomDestination entry,WheelchairLocomotion wheelchair,
            Text date,Text line,Transform doorHinge,Light light,GameObject[] props)
        {
            config=balance; font=face; definitions=endings; entrance=entry; chair=wheelchair; calendar=date; story=line; door=doorHinge; roomLight=light;
            letter=props[0]; extraLetters=props[1]; suitcase=props[2]; key=props[3]; child=props[4]; magic=props[5]; companions=props[6]; tickets=props[7]; candle=props[8]; news=props[9]; documents=props[10];
        }
        public void ConfigureIncoming(RoomTransitionController flow)=>incoming=flow;
        public void ConfigureStandalone()=>standalone=true;
        void OnEnable() { if(entrance!=null) entrance.Entering+=Begin; }
        void OnDisable() { if(entrance!=null) entrance.Entering-=Begin; }
        void Start()
        {
            Room.RoomArt.ApplyEnding(transform);
            Fly.FlyCharacterArt.InstallEnding(child);
            if(companions!=null)foreach(Transform companion in companions.transform)Fly.FlyCharacterArt.InstallEnding(companion.gameObject);
            if(standalone) { entrance.Prepare(); entrance.Enter(); }
        }
        void Begin()
        {
            if(entered) return; entered=true; CheckpointPath=CheckpointPath??incoming?.CheckpointPath;
            guidance=gameObject.AddComponent<TransitionView>(); guidance.Configure(font); guidance.Initialize(Camera.main);
            var state=GameState.Current;
            if(state?.FinalYoungAdultSnapshot==null) { guidance.ShowSubtitle("아직 청년기 종료 기록이 없어요.\n00_Bootstrap에서 새 이야기를 시작해 주세요."); return; }
            Result=EndingEvaluator.Evaluate(state.FinalYoungAdultSnapshot,definitions); ChildLine=Result.childLine;
            if(Result.condition==EndingCondition.Bankruptcy && (state.FinalYoungAdultSnapshot.VisitedItemIds.Contains("youngadult_letter") || state.FinalYoungAdultSnapshot.VisitedItemIds.Contains("youngadult_park")))
                ChildLine="손실은 남아 있지만 다시 이야기하고 싶어요. 다음 하루를 함께 생각해 줄래요?";
            state.LogEvent(Time.time,RoomId,"ending_selected",Result.endingId);
            new SaveSystem(config).SaveCheckpoint(state,"ending_selected",CheckpointPath);
            foreach(var light in Object.FindObjectsByType<Light>()) if(!light.transform.IsChildOf(transform)) light.enabled=false;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.012f,.015f,.02f);
            RenderSettings.reflectionIntensity=.08f;
            Camera.main.clearFlags=CameraClearFlags.SolidColor; Camera.main.backgroundColor=Color.black;
            roomLight.color=Result.lightColor; roomLight.intensity=.6f; calendar.text=Result.calendarText;
            roomLight.transform.localPosition=new Vector3(12,3.8f,15);
            arrivalCue=gameObject.AddComponent<EndingArrivalCue>();arrivalCue.Initialize(font);
            letter.SetActive(Result.letterbox!=LetterboxState.Empty); extraLetters.SetActive(Result.letterbox==LetterboxState.Overflowing);
            suitcase.SetActive(Result.suitcase!=SuitcaseState.Absent); suitcase.transform.localRotation=Quaternion.Euler(0,0,Result.suitcase==SuitcaseState.Worn ? 12 : 0);
            key.SetActive(Result.handle==HandleState.Key); child.SetActive(Result.childPresent); magic.SetActive(Result.condition==EndingCondition.MagicPromise);
            child.GetComponent<Fly.FlyCharacterArt>()?.SetEndingOutfit(Result.condition==EndingCondition.MagicPromise);
            companions.SetActive(Result.condition==EndingCondition.Gang); tickets.SetActive(Result.condition==EndingCondition.Success);
            candle.SetActive(Result.condition==EndingCondition.EmptyBirthday); news.SetActive(Result.condition==EndingCondition.FamousOutside); documents.SetActive(Result.condition==EndingCondition.Debt);
            presentation=gameObject.AddComponent<EndingPresentation>(); presentation.Initialize(font,config.endingGazeSeconds,Restart);

            if(Result.condition==EndingCondition.Debt) CreateDebtChoice();
            guidance.ShowSubtitle("편한 위치에서 이야기를 읽어 주세요.\n대사는 클릭이나 Enter, VR 오른손 A로 넘길 수 있습니다.");
        }
        void Update()
        {
            if(Result==null || CardVisible || Comfort.ComfortController.IsPaused) return;
            if(!seated)
            {
                if(Debugging.RoomTestMode.Jumping || (incoming!=null && incoming.Phase!=TransitionPhase.Complete)) return;
                arrivalWait+=Time.deltaTime;
                bool atViewingPoint=arrivalCue.Contains(chair.transform.position);
                if(!atViewingPoint && arrivalWait<AutoStartDelay) return;
                seated=true;
                arrivalCue.Complete();roomLight.intensity=5;
                // Keep user-controlled turning and head tracking while the seated scene stops forward travel.
                if(!Debugging.RoomTestMode.Enabled && atViewingPoint)
                    foreach(var provider in chair.GetComponents<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>()) provider.enabled=false;
                story.text="";
                GameState.Current.LogEvent(Time.time,RoomId,"ending_started",atViewingPoint ? "viewing_point":"automatic");
                Debug.Log("ENDING_STORY_STARTED: "+Result.endingId);
                ShowStoryPage();
            }
            Elapsed+=Time.deltaTime;
            float target=(storyPage+1f)/EndingStory.PageCount;
            sceneProgress=Mathf.MoveTowards(sceneProgress,target,Time.deltaTime*.22f);
            door.localRotation=Quaternion.Euler(0,Result.handle==HandleState.Closed ? 0 : Mathf.SmoothStep(0,70,sceneProgress),0);
            if(Result.condition==EndingCondition.Gang && storyPage==3) { child.SetActive(false);companions.SetActive(false); }
            if(Result.condition==EndingCondition.EmptyBirthday)candle.transform.localScale=new Vector3(1,Mathf.Lerp(1,.1f,sceneProgress),1);
            if(Result.condition==EndingCondition.MagicPromise)child.transform.localPosition=new Vector3(12,Mathf.Sin(sceneProgress*Mathf.PI)*.6f,17);
        }
        void ShowStoryPage()
        {
            guidance.ShowPage(EndingStory.Speaker(Result,storyPage),EndingStory.Line(Result,storyPage,ChildLine),AdvanceStory,FinishEnding,storyPage,EndingStory.PageCount);
            if(debtChoice!=null)debtChoice.SetActive(storyPage==1);
        }
        public void AdvanceStory()
        {
            if(!seated || CardVisible || Comfort.ComfortController.IsPaused)return;
            if(++storyPage>=EndingStory.PageCount) { FinishEnding();return; }
            ShowStoryPage();
        }

        public void FinishEnding()
        {
                if(!seated || CardVisible)return;
                CardVisible=true; story.text="";guidance.HideSubtitle();
                if(debtChoice!=null)debtChoice.SetActive(false);
                calendar.enabled=false;
                var collection=CollectionProgress.Current;
                collection.UnlockEnding(Result.endingId,ChildLine);
                collection.UnlockOutfit("middleage");
                if(Result.condition==EndingCondition.MagicPromise)collection.UnlockOutfit("starlight");
                presentation.Show(GameState.Current,Result,ChildLine);
                Comfort.ComfortController.Announce("엔딩 수집 · "+Result.title+"\n도감에서 이야기를 다시 읽을 수 있습니다.");
                GameState.Current.LogEvent(Time.time,RoomId,"ending_card",Result.endingId);
                new SaveSystem(config).SaveCheckpoint(GameState.Current,"ending_card",CheckpointPath);
                Debug.Log("ENDING_RESULT_SHOWN: "+Result.endingId);
        }
        public void Restart()
        {
            if(restarting) return; restarting=true;
            var bootstrap=Object.FindAnyObjectByType<GameStateBootstrap>(); bootstrap.RestartRun();
            new SaveSystem(config).SaveCheckpoint(GameState.Current,"new_run",CheckpointPath);
            Time.timeScale=1; SceneManager.LoadSceneAsync("00_Bootstrap");
        }
        void CreateDebtChoice()
        {
            var canvas=CorridorUI.Canvas("Debt Response",Camera.main.transform,new Vector3(0,-.18f,1.5f),new Vector2(1000,56),.001f,141);debtChoice=canvas.gameObject;
            string[] lines={"함께 계획을 세워 보자","대신 갚아 줄 수는 없어"};
            for(int i=0;i<2;i++)
            {
                int choice=i;
                UI.InterfaceSkin.TextButton(canvas.transform,"Response "+i,font,lines[i],new Vector2(430,52),new Vector2(i==0 ? -250:250,0),()=>
                {
                    ChildLine=choice==0 ? "내 책임부터 정리할게요. 함께 계획을 생각해 줘서 고마워요." : "내가 감당할 방법을 찾아볼게요. 이야기를 들어줘서 고마워요.";
                    GameState.Current.LogEvent(Time.time,RoomId,"ending_response",choice==0 ? "plan_together":"set_boundary");
                    new SaveSystem(config).SaveCheckpoint(GameState.Current,"ending_response",CheckpointPath);
                    AdvanceStory();
                },false);
            }
            UI.JournalUI.Adapt(canvas,new Vector2(1000,56),new Vector2(.5f,0),new Vector2(0,360),false,true);
            debtChoice.SetActive(false);
        }
        void OnDestroy() { if(debtChoice!=null)Destroy(debtChoice); }
    }
}
