using System.Collections;
using System.IO;
using System.Linq;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Data;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Room;
using FruitFlyParenting.Wheelchair;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FruitFlyParenting.Tests.PlayMode
{
    public class EndingIntegrationTests
    {
        InputDevice left;
        string checkpoint;
        float previousScale;
        GameState injected;
        GameBalanceConfig config;
        [UnitySetUp] public IEnumerator SetUp()
        {
            previousScale=Time.timeScale; config=ScriptableObject.CreateInstance<GameBalanceConfig>();
            foreach(var b in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(b.gameObject);
            yield return null; GameState.SetCurrent(null); Directory.CreateDirectory("Logs"); checkpoint=Path.GetFullPath("Logs/ending-test-"+System.Guid.NewGuid().ToString("N")+".json");
            InputSystem.RegisterLayout(@"{""name"":""Step12Controller"",""extend"":""XRController"",""controls"":[{""name"":""thumbstick"",""layout"":""Stick"",""format"":""VEC2"",""usages"":[""Primary2DAxis""]}]}");
            left=InputSystem.AddDevice("Step12Controller"); InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
            SceneManager.sceneLoaded+=Inject;
        }
        void Inject(Scene scene,LoadSceneMode mode)
        {
            if(injected!=null) { GameState.SetCurrent(injected); injected=null; }
            var infant=Object.FindAnyObjectByType<InfantRoomController>(); if(infant!=null) infant.CheckpointPath=checkpoint;
            var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>(); if(middle!=null) middle.CheckpointPath=checkpoint;
        }
        [UnityTearDown] public IEnumerator TearDown()
        {
            SceneManager.sceneLoaded-=Inject; if(left!=null){Stick(Vector2.zero);InputSystem.RemoveDevice(left);}
            foreach(var b in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(b.gameObject);
            foreach(var p in Object.FindObjectsByType<PrologueController>()) Object.Destroy(p.gameObject);
            yield return SceneManager.LoadSceneAsync("03_RoomShellTest");
            foreach(var b in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(b.gameObject);
            yield return null; GameState.SetCurrent(null); Time.timeScale=previousScale; Object.Destroy(config);
            if(File.Exists(checkpoint)) File.Delete(checkpoint);
        }
        void Stick(Vector2 value)=>InputSystem.QueueDeltaStateEvent((StickControl)left["thumbstick"],value);
        void Drive(WheelchairLocomotion chair,Vector3 target)
        { var d=chair.transform.InverseTransformDirection(target-chair.transform.position); Stick(Vector2.ClampMagnitude(new Vector2(d.x,d.z),1)); }
        static IEnumerator Until(System.Func<bool> predicate,float seconds=10)
        { float deadline=Time.realtimeSinceStartup+seconds; while(!predicate()) { Assert.Less(Time.realtimeSinceStartup,deadline); yield return null; } }
        GameState Fixture(int ending)
        {
            var s=new GameState(config,1200+ending); s.CurrentRoomId=MiddleAgeRoomController.RoomId;
            s.Stats.ApplyDelta(StatType.Health,10,"fixture");
            if(ending==1) s.ApplyYoungAdultFlags(YoungAdultFlags.GamblingBankruptcy,"youngadult_gambling",0);
            if(ending==2)
            {
                s.Stats.ApplyDelta(StatType.Love,50,"fixture"); s.Relationship.AdjustTrust(30,"fixture");
                foreach(string id in new[]{"infant_hug","infant_ball","youngadult_dinner"}) s.LogEvent(0,id.StartsWith("youngadult") ? YoungAdultRoomController.RoomId : InfantRoomController.RoomId,"item_first",id,
                    new ItemExperience { itemId=id,displayName=id=="infant_hug" ? "푹신한 포옹 의자" : id=="infant_ball" ? "친구 곁 공놀이" : "친구·연인의 저녁 식탁",tags=new[]{"관계"},autonomous=true,narrative="함께 보낸 시간" });
            }
            if(ending==6) { s.Stats.ApplyDelta(StatType.Stress,25,"fixture"); s.ApplyYoungAdultFlags(YoungAdultFlags.HighRiskContract,"test",0); }
            if(ending==7) { s.Relationship.AdjustTrust(-30,"fixture"); s.ApplyYoungAdultFlags(YoungAdultFlags.ContactBlocked,"test",0); }
            using(s.TrackImpact(1,YoungAdultRoomController.RoomId,"visit","결정적 방문")) s.Stats.ApplyDelta(StatType.Stress,-5,"test");
            s.CaptureFinalYoungAdultSnapshot(480); return s;
        }
        IEnumerator LoadEnding(int priority)
        {
            injected=Fixture(priority); yield return SceneManager.LoadSceneAsync("06_MiddleAge"); yield return null;
            var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();
            Assert.That(middle.HasStarted,Is.False);
            yield return Until(()=>middle.HasStarted,MiddleAgeRoomController.AutoStartDelay+3);
            Assert.That(middle.VisibleSubtitle,Is.EqualTo(EndingStory.Line(middle.Result,0,middle.ChildLine)));
            Time.timeScale=20;
        }
        static IEnumerator CompleteStory(MiddleAgeRoomController middle)
        {
            while(!middle.CardVisible)
            {
                yield return new WaitForSecondsRealtime(.25f);
                middle.GetComponent<TransitionView>().AdvanceDialogue();
            }
        }
        [UnityTest] public IEnumerator ThreeDistinctPresentations_WaitForPlayer_AndPreserveFinalState()
        {
            foreach(int ending in new[]{1,2,7})
            {
                yield return LoadEnding(ending);var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();var before=GameState.Current.ToSaveData();
                string first=middle.VisibleSubtitle;
                yield return new WaitForSeconds(60);
                Assert.AreEqual(first,middle.VisibleSubtitle);Assert.AreEqual(0,middle.StoryPage);Assert.IsFalse(middle.CardVisible);
                yield return CompleteStory(middle);
                Assert.IsTrue(middle.CardVisible);StringAssert.Contains(middle.Result.title,middle.Presentation.CardText);
                CollectionAssert.AreEqual(before.statValues,GameState.Current.ToSaveData().statValues);
                Assert.AreEqual(before.trust,GameState.Current.Relationship.Trust);
            }
        }
        [UnityTest] public IEnumerator GazeOpensGallery_SelectionsReuseActualRecaps_AndRestartClearsRun()
        {
            yield return LoadEnding(2); var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>(); yield return CompleteStory(middle);
            var camera=Camera.main; var button=middle.transform.Find("Ending Card").GetComponentsInChildren<GazeAction>().Single(g=>g.name=="회고 갤러리").transform;
            var ray=new Ray(camera.transform.position,button.position-camera.transform.position);
            Assert.IsFalse(Physics.RaycastAll(ray,Vector3.Distance(camera.transform.position,button.position)).Any(h=>h.collider.name=="Small Table"),"The table must not hide the gallery button.");
            camera.transform.LookAt(button);
            yield return Until(()=>middle.Presentation.GalleryVisible,5);
            Assert.AreEqual(6,middle.transform.Find("Life Gallery").GetComponentsInChildren<GazeAction>().Count(g=>g.name.StartsWith("Miniature")));
            for(int i=0;i<6;i++)
            {
                middle.Presentation.SelectRoom(i); var recap=CorridorRecapModel.Build(GameState.Current.EventLog,EndingPresentation.Rooms[i],3);
                foreach(var memory in recap.Memories) StringAssert.Contains(memory.Experience.narrative,middle.Presentation.GalleryText);
            }
            middle.Presentation.SelectRoom(1); yield return Capture("Logs/ending-gallery.png",new Vector3(12,2.1f,8),new Vector3(12,2.1f,12.1f));
            int oldSeed=GameState.Current.RunSeed;
            middle.transform.Find("Life Gallery").GetComponentsInChildren<GazeAction>().Single(g=>g.name=="다시 시작").Activate();
            yield return Until(()=>SceneManager.GetActiveScene().name=="00_Bootstrap"); yield return null;
            Assert.AreNotEqual(oldSeed,GameState.Current.RunSeed); Assert.IsNull(GameState.Current.FinalYoungAdultSnapshot);
            Assert.AreEqual(0,GameState.Current.Relationship.TotalInterventionCount); Assert.AreEqual(0,GameState.Current.Relationship.AutonomousVisitCount);
            Assert.AreEqual(YoungAdultFlags.None,GameState.Current.ToSaveData().youngAdultFlags); Assert.IsFalse(GameState.Current.HasDelinquencyRecord);
            Assert.AreEqual(50,GameState.Current.Relationship.Trust); Assert.AreEqual(0,GameState.Current.Stats.GetValue(StatType.Rebellion));
            Assert.IsFalse(GameState.Current.EventLog.Any(e=>e.eventType=="item_first"));
            var saved=JsonUtility.FromJson<GameStateSaveData>(File.ReadAllText(checkpoint)); Assert.AreEqual(GameState.Current.RunSeed,saved.runSeed);
        }
        [UnityTest] public IEnumerator FullRun_PrologueThroughFourRoomsAndCorridors_ToEndingCardAndGallery()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap"); yield return null;
            var prologue=Object.FindAnyObjectByType<PrologueController>(); var state=GameState.Current; var initial=state.ToSaveData();
            var cameraAt=Camera.main.transform.position; Stick(Vector2.up); Time.timeScale=20;
            yield return new WaitForSeconds(30); Assert.IsFalse(Object.FindAnyObjectByType<WheelchairLocomotion>().enabled);
            Assert.Less(Vector3.Distance(cameraAt,Camera.main.transform.position),.001f); CollectionAssert.AreEqual(initial.statValues,state.ToSaveData().statValues);
            Assert.AreEqual(0,state.Relationship.TotalInterventionCount);
            yield return Capture("Logs/prologue-memory-room.png",new Vector3(12,2,8),new Vector3(12,1.2f,12)); Stick(Vector2.zero);
            prologue.RequestStart();
            yield return Until(()=>SceneManager.GetActiveScene().name=="01_Infant",8); yield return Until(()=>Object.FindAnyObjectByType<PrologueController>()==null,5); Time.timeScale=20;
            Assert.AreSame(state,GameState.Current); Assert.IsTrue(state.EventLog.Any(e=>e.eventType=="prologue_complete"));
            var chair=Object.FindAnyObjectByType<WheelchairLocomotion>();
            for(int roomIndex=0;roomIndex<4;roomIndex++)
            {
                RoomTransitionController flow=roomIndex==0 ? Object.FindAnyObjectByType<InfantRoomController>().Transition :
                    roomIndex==1 ? Object.FindAnyObjectByType<ChildhoodRoomController>().Transition : roomIndex==2 ? Object.FindAnyObjectByType<AdolescenceRoomController>().Transition : Object.FindAnyObjectByType<YoungAdultRoomController>().Transition;
                yield return Until(()=>flow.SourceExitOpen,45);
                float origin=roomIndex*38,deadline=Time.realtimeSinceStartup+12;
                while(flow.Phase==TransitionPhase.Idle) { Assert.Less(Time.realtimeSinceStartup,deadline); Drive(chair,new Vector3(origin+26,0,11)); yield return null; }
                Stick(Vector2.zero); yield return Until(()=>flow.Phase==TransitionPhase.Corridor);
                Assert.Greater(flow.Corridor.Recap.Recap.Memories.Length,0);
                deadline=Time.realtimeSinceStartup+12;
                while(flow.Phase==TransitionPhase.Corridor) { Assert.Less(Time.realtimeSinceStartup,deadline); Drive(chair,new Vector3(origin+40,0,11)); yield return null; }
                Stick(Vector2.zero); yield return Until(()=>flow.Phase==TransitionPhase.Complete);
            }
            Assert.AreEqual("06_MiddleAge",state.CurrentRoomId); var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();
            float arriveDeadline=Time.realtimeSinceStartup+12;
            while(middle.Elapsed==0) { Assert.Less(Time.realtimeSinceStartup,arriveDeadline); Drive(chair,middle.ArrivalCue.TargetWorld); yield return null; }
            Stick(Vector2.zero); yield return CompleteStory(middle);
            Assert.IsTrue(state.FinalYoungAdultSnapshot.IsCaptured); Assert.IsNotNull(middle.Result);
            Assert.AreEqual(4,state.EventLog.Count(e=>e.eventType=="room_exit_snapshot"));
            foreach(var impact in EndingEvaluator.DecisiveExperiences(state.EventLog)) StringAssert.Contains(impact.label,middle.Presentation.CardText);
            middle.Presentation.ShowGallery(); for(int i=1;i<=4;i++) { middle.Presentation.SelectRoom(i); Assert.IsFalse(middle.Presentation.GalleryText.Contains("경험이 없어요")); }
            var saved=JsonUtility.FromJson<GameStateSaveData>(File.ReadAllText(checkpoint)); Assert.AreEqual(state.FinalYoungAdultSnapshot.ToLogString(),saved.finalYoungAdultSnapshot.ToLogString());
            File.WriteAllText("Logs/ending-full-playthrough.json",JsonUtility.ToJson(saved,true));
            File.WriteAllText("Logs/ending-full-playthrough.txt",string.Join("\n",state.EventLog.Where(e=>e.eventType=="room_exit_snapshot").Select(e=>e.roomId+" "+e.payload))+"\nEnding: "+middle.Result.title);
        }
        [UnityTest] public IEnumerator DialogueInput_EnterClickAndRightAAdvanceOnce_PauseBlocksInput()
        {
            yield return LoadEnding(14);Time.timeScale=1;
            var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();var view=middle.GetComponent<TransitionView>();
            var oldBackground=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.RemoveDevice(left);left=null;
            var keyboard=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();InputDevice right=null;
            try
            {
                yield return null;yield return new WaitForSecondsRealtime(.3f);
                Assert.IsTrue(DesktopControls.Current.IsDesktopMode);
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.Enter));yield return null;yield return null;
                Assert.AreEqual(1,middle.StoryPage);
                yield return new WaitForSecondsRealtime(.5f);Assert.AreEqual(1,middle.StoryPage,"Holding Enter cannot repeat dialogue.");
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;
                var comfort=FruitFlyParenting.Comfort.ComfortController.Current;comfort.SetMenuOpen(true);
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.Enter));yield return null;yield return null;Assert.AreEqual(1,middle.StoryPage);
                InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());yield return null;comfort.SetMenuOpen(false);
                InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});yield return null;
                InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)}.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));yield return null;yield return null;
                Assert.AreEqual(2,middle.StoryPage);Assert.IsFalse(DesktopControls.Current.ToolExtended);
                InputSystem.QueueStateEvent(mouse,new UnityEngine.InputSystem.LowLevel.MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});yield return null;
                InputSystem.RegisterLayout(@"{""name"":""DialogueRight"",""extend"":""XRController"",""controls"":[{""name"":""primaryButton"",""layout"":""Button""}]}");
                right=InputSystem.AddDevice("DialogueRight");InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
                yield return new WaitForSecondsRealtime(.3f);
                using(UnityEngine.InputSystem.LowLevel.StateEvent.From(right,out var press1)) { ((ButtonControl)right["primaryButton"]).WriteValueIntoEvent(1f,press1);InputSystem.QueueEvent(press1); }yield return null;yield return null;
                Assert.AreEqual(3,middle.StoryPage);Assert.IsTrue(middle.IsQuiet);Assert.IsFalse(middle.CardVisible);
                using(UnityEngine.InputSystem.LowLevel.StateEvent.From(right,out var press0)) { ((ButtonControl)right["primaryButton"]).WriteValueIntoEvent(0f,press0);InputSystem.QueueEvent(press0); }yield return new WaitForSecondsRealtime(.3f);
                view.AdvanceDialogue();Assert.IsTrue(middle.CardVisible);
                Assert.AreEqual(1,GameState.Current.EventLog.Count(e=>e.eventType=="ending_card"));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);if(right!=null)InputSystem.RemoveDevice(right);
                InputSystem.settings.backgroundBehavior=oldBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
#endif
            }
        }
        [UnityTest] public IEnumerator ResultButtonFinishesOnceWithoutChangingFinalStats()
        {
            yield return LoadEnding(14);Time.timeScale=1;
            var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();var before=GameState.Current.ToSaveData();
            Camera.main.transform.position=new Vector3(2,1.2f,10);
            Camera.main.transform.rotation=Quaternion.Euler(0,75,0);
            Object.FindObjectsByType<GazeAction>().Single(b=>b.name=="전체 건너뛰기").Activate();
            middle.FinishEnding();
            Assert.That(middle.CardVisible,Is.True);
            var card=middle.transform.Find("Ending Card");
            Assert.That(Vector3.Distance(card.position,Camera.main.transform.position),Is.EqualTo(2.5f).Within(.01f));
            Assert.That(Vector3.Dot((card.position-Camera.main.transform.position).normalized,Camera.main.transform.forward),Is.GreaterThan(.99f));
            Assert.That(GameState.Current.EventLog.Count(e=>e.eventType=="ending_card"),Is.EqualTo(1));
            CollectionAssert.AreEqual(before.statValues,GameState.Current.ToSaveData().statValues);
        }
        [UnityTest] public IEnumerator DebtResponseChangesOnlyDialogue_AndAdvancesToReply()
        {
            yield return LoadEnding(6); var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>(); Assert.AreEqual(6,middle.Result.priority);
            var before=GameState.Current.ToSaveData();middle.AdvanceStory();yield return null;
            Object.FindObjectsByType<GazeAction>().Single(a=>a.name=="Response 1").Activate();
            StringAssert.Contains("감당할 방법",middle.ChildLine); Assert.AreEqual(2,middle.StoryPage);StringAssert.Contains("감당할 방법",middle.VisibleSubtitle);
            CollectionAssert.AreEqual(before.statValues,GameState.Current.ToSaveData().statValues); Assert.AreEqual(before.trust,GameState.Current.Relationship.Trust);
            Assert.AreEqual(1,GameState.Current.EventLog.Count(e=>e.eventType=="ending_response"));
            yield return CompleteStory(middle); StringAssert.Contains(middle.ChildLine,middle.Presentation.CardText);
        }
        static IEnumerator Capture(string path,Vector3 at,Vector3 target)
        {
            var main=Camera.main; var oldPosition=main.transform.position; var oldRotation=main.transform.rotation;
            var texture=new RenderTexture(1280,720,24); var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false); var previous=RenderTexture.active;
            try
            {
                main.transform.position=at; main.transform.LookAt(target); yield return null; main.targetTexture=texture; main.Render(); RenderTexture.active=texture;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0); pixels.Apply(); var colors=pixels.GetPixels();
                Assert.Greater(colors.Max(c=>c.grayscale)-colors.Min(c=>c.grayscale),.1f); Assert.Less(colors.Count(c=>c.r>.9f && c.b>.9f && c.g<.1f),colors.Length/100);
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally { main.targetTexture=null; RenderTexture.active=previous; main.transform.SetPositionAndRotation(oldPosition,oldRotation); texture.Release(); Object.Destroy(texture); Object.Destroy(pixels); }
        }
    }
}
