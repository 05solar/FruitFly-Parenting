using System.Collections;
using System.Linq;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Core;
using FruitFlyParenting.Data;
using FruitFlyParenting.Debugging;
using FruitFlyParenting.Fly;
using FruitFlyParenting.Room;
using FruitFlyParenting.Tool;
using FruitFlyParenting.Wheelchair;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace FruitFlyParenting.Tests.PlayMode
{
    public class AppleThrowIntegrationTests
    {
        FlyAgent fly;NavMeshAgent agent;ItemSlot slot;ItemDefinition definition;AppleThrower thrower;
        Keyboard keys;Mouse mouse;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editorInput;
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;
            background=InputSystem.settings.backgroundBehavior;editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keys=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            foreach(var bootstrap in Object.FindObjectsByType<GameStateBootstrap>())Object.Destroy(bootstrap.gameObject);
            yield return null;yield return SceneManager.LoadSceneAsync("03_RoomShellTest");yield return null;yield return null;
            RoomTestMode.Enabled=true;
            fly=Object.FindAnyObjectByType<FlyAgent>();agent=fly.GetComponent<NavMeshAgent>();fly.enabled=false;agent.isStopped=true;agent.ResetPath();
            slot=Object.FindAnyObjectByType<RoomController>().ItemSlots.Single(s=>s.ItemId=="slot_nc");
            definition=ScriptableObject.CreateInstance<ItemDefinition>();definition.itemId=slot.ItemId;definition.tags=new[]{TagDefinitions.Rest};slot.AssignDefinition(definition);
            thrower=Object.FindAnyObjectByType<AppleThrower>();
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(ComfortController.Current!=null)ComfortController.Current.SetMenuOpen(false);
            foreach(var apple in Object.FindObjectsByType<AppleProjectile>())Object.Destroy(apple.gameObject);
            Object.Destroy(definition);RoomTestMode.Enabled=false;
            InputSystem.RemoveDevice(keys);InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;
            yield return null;
        }
        IEnumerator UseFurniture()
        {
            Assert.That(slot.TryGetNavigationPoint(new Vector3(12,0,14),agent.agentTypeID,out var at),Is.True);
            Assert.That(agent.Warp(at+Vector3.up*agent.baseOffset),Is.True);
            yield return new WaitForFixedUpdate();yield return new WaitForSeconds(2.2f);
            Assert.That(slot.IsBeingUsedBy(fly),Is.True);
        }
        AppleProjectile Apple(Vector3 at)
        {var go=new GameObject("Test apple",typeof(Rigidbody),typeof(SphereCollider),typeof(AppleProjectile));go.transform.position=at;return go.GetComponent<AppleProjectile>();}
        [UnityTest] public IEnumerator ThrownCollisionRewardsCurrentFurnitureExactlyOnce()
        {
            yield return UseFurniture();
            var center=fly.GetComponent<Collider>().bounds.center;
            var apple=Apple(center+Vector3.back*.8f);apple.Release(Vector3.forward*5);
            yield return new WaitForSeconds(.5f);
            Assert.That(GameState.Current.Preferences.GetItemAffinity(slot.ItemId),Is.EqualTo(.08f).Within(.0001));
            Assert.That(GameState.Current.EventLog.Count(e=>e.eventType=="apple_reward"),Is.EqualTo(1));
            Assert.That(GameState.Current.Preferences.GetPreference(TagDefinitions.Rest),Is.Zero);
        }
        [UnityTest] public IEnumerator HeldDroppedPausedAndUnoccupiedHitsDoNotReward()
        {
            yield return UseFurniture();
            var held=Apple(fly.transform.position);Assert.That(held.TryHit(fly),Is.False);Object.Destroy(held.gameObject);
            var dropped=Apple(fly.transform.position);dropped.Release(Vector3.zero);Assert.That(dropped.TryHit(fly),Is.False);Object.Destroy(dropped.gameObject);
            ComfortController.Current.SetMenuOpen(true);
            var paused=Apple(fly.transform.position);paused.Release(Vector3.forward*4);Assert.That(paused.TryHit(fly),Is.False);Object.Destroy(paused.gameObject);
            ComfortController.Current.SetMenuOpen(false);
            agent.Warp(new Vector3(12,.3f,11));yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            var away=Apple(fly.transform.position);away.Release(Vector3.forward*4);Assert.That(away.TryHit(fly),Is.False);
            Assert.That(GameState.Current.Preferences.GetItemAffinity(slot.ItemId),Is.Zero);
        }
        [UnityTest] public IEnumerator LeftGripMustBeNearAppleAndReleaseUsesHandMotion()
        {
            var apple=thrower.AvailableApple;var at=apple.transform.position;
            thrower.SampleTrackedHand(at+Vector3.right,Quaternion.identity,true,true,.02f);
            Assert.That(thrower.Holding,Is.False);
            thrower.SampleTrackedHand(at,Quaternion.identity,true,false,.02f);
            thrower.SampleTrackedHand(at,Quaternion.identity,true,true,.02f);
            Assert.That(thrower.Holding,Is.True);
            thrower.SampleTrackedHand(at+Vector3.forward*.3f,Quaternion.identity,true,true,.1f);
            thrower.SampleTrackedHand(at+Vector3.forward*.6f,Quaternion.identity,true,false,.1f);
            Assert.That(apple.IsReleased,Is.True);Assert.That(thrower.Holding,Is.False);
            Assert.That(apple.GetComponent<Rigidbody>().linearVelocity.z,Is.GreaterThan(1));
            yield return new WaitForSeconds(1.1f);Assert.That(thrower.AvailableApple,Is.Not.Null);
        }
        [UnityTest] public IEnumerator DesktopPickupThrowDoesNotAlsoActivateBaton()
        {
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));yield return null;yield return null;
            Assert.That(thrower.Holding,Is.True);var apple=thrower.AvailableApple;
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)}.WithButton(MouseButton.Left));
            yield return null;yield return null;
            Assert.That(apple.IsReleased,Is.True);Assert.That(thrower.Holding,Is.False);
            Assert.That(DesktopControls.Current.ToolExtended,Is.False);
            yield return new WaitForSeconds(.2f);Assert.That(DesktopControls.Current.ToolExtended,Is.False);
        }
    }
}
