using System.Collections;
using System.Linq;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Debugging;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Room;
using FruitFlyParenting.Wheelchair;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace FruitFlyParenting.Tests.PlayMode
{
    public sealed class RoomTestModeTests
    {
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;
            foreach(var bootstrap in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(bootstrap.gameObject);
            yield return null;
            RoomTestMode.Enabled=true;
            yield return SceneManager.LoadSceneAsync("00_Bootstrap");
            yield return Until(()=>SceneManager.GetActiveScene().name=="01_Infant" && Object.FindAnyObjectByType<PrologueController>()==null);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(ComfortController.Current!=null) ComfortController.Current.SetMenuOpen(false);
            yield return SceneManager.LoadSceneAsync("03_RoomShellTest");
            RoomTestMode.Enabled=false;
            foreach(var bootstrap in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(bootstrap.gameObject);
            Time.timeScale=1; yield return null;
        }
        static IEnumerator Until(System.Func<bool> condition)
        {
            float deadline=Time.realtimeSinceStartup+25;
            while(!condition()) { Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline)); yield return null; }
            yield return null;
        }
        static void Place(WheelchairLocomotion chair,Vector3 point)
        {
            var collider=chair.GetComponent<CharacterController>(); collider.enabled=false;
            chair.transform.position=point; collider.enabled=true; Physics.SyncTransforms();
        }
        [UnityTest] public IEnumerator AllRoomsAreSelectableUnlockedAndRemainMovable()
        {
            var bootstrap=Object.FindAnyObjectByType<GameStateBootstrap>();
            Assert.That(new SaveSystem(bootstrap.Config).GetDefaultSaveFilePath(),Is.EqualTo(RoomTestMode.SavePath));
            var normal=new RoomTimeline(bootstrap.Config);
            Assert.That(normal.DoorOpen,Is.False,"The normal story must still wait for its exit time.");
            var tour=new RoomTimeline(bootstrap.Config,true); tour.Advance(3600);
            Assert.That(tour.DoorOpen && tour.EffectsEnabled && !tour.ExitOnly,Is.True);
            foreach(int index in new[]{4,3,2,1,0})
            {
                var comfort=ComfortController.Current; comfort.SetMenuOpen(true);
                var buttons=GameObject.Find("Comfort settings").GetComponentsInChildren<GazeAction>();
                Assert.That(buttons.Count(b=>RoomTestMode.Labels.Any(label=>b.name==label+" 방")),Is.EqualTo(5));
                buttons.Single(b=>b.name==RoomTestMode.Labels[index]+" 방").Activate();
                yield return Until(()=>!RoomTestMode.Jumping && SceneManager.GetActiveScene().name==RoomTestMode.Scenes[index]);
                var chair=Object.FindAnyObjectByType<WheelchairLocomotion>();
                Assert.That(chair.enabled && chair.GetComponent<ContinuousMoveProvider>().enabled,Is.True);
                Assert.That(Time.timeScale,Is.EqualTo(1));
                if(index==4)
                {
                    var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();
                    Assert.That(middle.Result,Is.Not.Null);
                    yield return new WaitForSeconds(.2f);
                    Assert.That(middle.HasStarted,Is.False,"The story must wait outside the lit marker.");
                    Assert.That(middle.ArrivalCue,Is.Not.Null);
                    Assert.That(middle.ArrivalCue.Contains(chair.transform.position),Is.False);
                    Assert.That(RenderSettings.ambientLight.maxColorComponent,Is.LessThan(.03f));
                    yield return Until(()=>middle.HasStarted);
                    Assert.That(middle.Elapsed>0 && middle.ArrivalCue.Reached,Is.True,"The story must start automatically without moving into the marker.");
                    Assert.That(middle.VisibleSubtitle,Is.EqualTo(EndingStory.Line(middle.Result,0,middle.ChildLine)));
                    Assert.That(chair.GetComponent<ContinuousMoveProvider>().enabled,Is.True,"Room-test mode keeps travel available during the story.");
                    Assert.That(middle.CardVisible,Is.False);
                }
                else
                {
                    var room=Object.FindObjectsByType<RoomController>().Single(r=>r.gameObject.activeInHierarchy);
                    Assert.That(room.GrowthTimeline.Elapsed,Is.LessThan(10));
                    Assert.That(room.GrowthTimeline.DoorOpen,Is.True);
                    var doors=room.GetComponentsInChildren<Collider>(true).Where(c=>c.name=="East Door" || c.name.EndsWith("Exit Door"));
                    Assert.That(doors.Any(),Is.True);
                    Assert.That(doors.All(c=>!c.gameObject.activeInHierarchy),Is.True,"Exit collision must be gone.");
                    var exit=Object.FindObjectsByType<RoomTransitionController>().Single(t=>t.Route.fromStage==room.Stage);
                    Assert.That(exit.SourceExitOpen,Is.True);
                }
            }
            // Verify an unlocked door also allows the normal corridor route, not only scene selection.
            var infant=Object.FindAnyObjectByType<InfantRoomController>();
            var flow=infant.Transition; var player=Object.FindAnyObjectByType<WheelchairLocomotion>();
            Place(player,flow.Corridor.transform.TransformPoint(new Vector3(.6f,0,0)));
            Assert.That(infant.TryBeginExit(player),Is.True);
            yield return Until(()=>flow.Phase==TransitionPhase.Corridor);
            Assert.That(flow.Destination.ReadyForEntry,Is.True);
            Assert.That(flow.Corridor.EndDoor.activeSelf,Is.False);
            Place(player,flow.Corridor.transform.TransformPoint(new Vector3(flow.Corridor.Length+.7f,0,0)));
            Assert.That(flow.TryEnterNextRoom(player),Is.True);
            yield return Until(()=>flow.Phase==TransitionPhase.Complete);
            Assert.That(Object.FindAnyObjectByType<ChildhoodRoomController>().Transition.SourceExitOpen,Is.True);
            // Also reproduce the user's continuous corridor route into the ending,
            // where the destination controller has an incoming transition reference.
            RoomTestMode.JumpTo(3);
            yield return Until(()=>!RoomTestMode.Jumping && SceneManager.GetActiveScene().name=="05_YoungAdult");
            player=Object.FindAnyObjectByType<WheelchairLocomotion>();
            var adult=Object.FindAnyObjectByType<YoungAdultRoomController>();flow=adult.Transition;
            Place(player,flow.Corridor.transform.TransformPoint(new Vector3(.6f,0,0)));
            Assert.That(flow.TryEnterCorridor(player),Is.True);
            yield return Until(()=>flow.Phase==TransitionPhase.Corridor);
            Place(player,flow.Corridor.transform.TransformPoint(new Vector3(flow.Corridor.Length+.7f,0,0)));
            Assert.That(flow.TryEnterNextRoom(player),Is.True);
            yield return Until(()=>flow.Phase==TransitionPhase.Complete);
            var ending=Object.FindAnyObjectByType<MiddleAgeRoomController>();
            Assert.That(ending.ArrivalCue.Contains(player.transform.position),Is.False);
            yield return Until(()=>ending.HasStarted);
            Assert.That(ending.VisibleSubtitle,Is.EqualTo(EndingStory.Line(ending.Result,0,ending.ChildLine)));
        }
    }
}
