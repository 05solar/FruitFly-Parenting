using System.Collections;
using System.Linq;
using System.IO;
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
        [UnityTest] public IEnumerator RightHandSelectionHoldsUntilGripRelease_AndUsesHandMotion()
        {
            var apple=thrower.AvailableApple;var at=thrower.RightHand.position;
            Assert.That(thrower.SetAppleEquipped(true),Is.True);
            Assert.That(thrower.Holding,Is.True);
            thrower.SampleTrackedHand(at,Quaternion.identity,true,false,.02f);
            Assert.That(thrower.Holding,Is.True,"Selecting the apple should not immediately drop it.");
            thrower.SampleTrackedHand(at,Quaternion.identity,true,true,.02f);
            thrower.SampleTrackedHand(at+Vector3.forward*.3f,Quaternion.identity,true,true,.1f);
            thrower.SampleTrackedHand(at+Vector3.forward*.6f,Quaternion.identity,true,false,.1f);
            Assert.That(apple.IsReleased,Is.True);Assert.That(thrower.Holding,Is.False);
            Assert.That(apple.GetComponent<Rigidbody>().linearVelocity.z,Is.GreaterThan(1));
            yield return new WaitForSeconds(1.1f);Assert.That(thrower.AvailableApple,Is.Not.Null);
        }
        [UnityTest] public IEnumerator PauseAndTrackingLossNeverThrow_AndSwitchingBackRestoresBaton()
        {
            thrower.SetAppleEquipped(true);var apple=thrower.AvailableApple;var at=thrower.RightHand.position;
            thrower.SampleTrackedHand(at,Quaternion.identity,true,true,.02f);
            ComfortController.Current.SetMenuOpen(true);
            thrower.SampleTrackedHand(at+Vector3.forward,Quaternion.identity,true,false,.02f);
            Assert.IsTrue(thrower.Holding);Assert.IsFalse(apple.IsReleased);Assert.IsFalse(thrower.SetAppleEquipped(false));
            ComfortController.Current.SetMenuOpen(false);
            thrower.SampleTrackedHand(at,Quaternion.identity,true,false,.02f);Assert.IsFalse(apple.IsReleased);
            thrower.SampleTrackedHand(at,Quaternion.identity,false,false,.02f);Assert.IsFalse(apple.gameObject.activeSelf);
            thrower.SampleTrackedHand(at,Quaternion.identity,true,false,.02f);Assert.IsTrue(apple.gameObject.activeSelf);Assert.IsFalse(apple.IsReleased);
            yield return null;Assert.IsTrue(thrower.SetAppleEquipped(false));Assert.IsFalse(thrower.Holding);Assert.IsFalse(apple.gameObject.activeSelf);
            Assert.IsTrue(thrower.GetComponentInChildren<LoveStickTool>(true).gameObject.activeInHierarchy);
        }
        [UnityTest] public IEnumerator AppleFollowsRightPalm_LeftHandStaysOnConsole_AndPoseIsRendered()
        {
            var seated=Object.FindAnyObjectByType<SeatedPlayerCharacter>();
            var left=seated.LeftWrist.position;var bone=seated.RightWrist.GetComponentsInChildren<Transform>().Single(t=>t.name=="Middle3.R");var rest=bone.localRotation;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));yield return null;
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return new WaitForSeconds(.35f);
            Assert.IsTrue(thrower.Holding);Assert.AreSame(thrower.RightHand,thrower.AvailableApple.transform.parent);
            Assert.Less(Vector3.Distance(thrower.AvailableApple.transform.localPosition,AppleThrower.PalmOffset),.0001f);
            Assert.Less(Vector3.Distance(left,seated.LeftWrist.position),.003f);
            Assert.That(Vector3.Distance(seated.RightWrist.position,thrower.HeldPosition),Is.InRange(.09f,.11f),"The fruit must stay within the palm's reach.");
            Assert.LessOrEqual(seated.RightWristBend,31,"The wrist must continue the forearm, not bend backwards to reach the fruit.");
            var viewport=Camera.main.WorldToViewportPoint(thrower.HeldPosition);
            Assert.That(viewport.x,Is.InRange(.1f,.9f));Assert.That(viewport.y,Is.InRange(.1f,.9f));
            Assert.Greater(Quaternion.Angle(rest,bone.localRotation),10);
            float previousHeight=float.PositiveInfinity;
            foreach(var digit in new[]{"Index","Middle","Ring","Pinky"})
            {
                var tip=seated.RightWrist.GetComponentsInChildren<Transform>().Single(t=>t.name==digit+"4.R");
                var surface=Quaternion.Inverse(seated.AppleGripFrame)*(tip.position-thrower.HeldPosition);
                Assert.That(surface.magnitude,Is.InRange(AppleProjectile.Radius,AppleProjectile.Radius+.014f),digit+" fingertip pad must meet the apple surface.");
                Assert.Less(surface.x,previousHeight-.01f,"Fingers must stay ordered rather than crossing each other.");previousHeight=surface.x;
            }
            Assert.IsFalse(thrower.GetComponentInChildren<LoveStickTool>(true).gameObject.activeInHierarchy);
            var camera=new GameObject("Apple grip review").AddComponent<Camera>();camera.fieldOfView=40;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.14f,.16f,.18f);
            var center=thrower.HeldPosition;
            camera.transform.position=center+thrower.transform.TransformDirection(new Vector3(.38f,.24f,.43f));camera.transform.LookAt(center-Vector3.up*.025f);
            var target=new RenderTexture(1000,800,24);camera.targetTexture=target;camera.aspect=1.25f;camera.Render();
            var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1000,800,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1000,800),0,0);image.Apply();Directory.CreateDirectory("Logs");File.WriteAllBytes("Logs/right-apple-grip.png",image.EncodeToPNG());
            RenderTexture.active=old;camera.targetTexture=null;
            var owner=Camera.main;var oldAspect=owner.aspect;owner.targetTexture=target;owner.aspect=1.25f;owner.Render();
            RenderTexture.active=target;image.ReadPixels(new Rect(0,0,1000,800),0,0);image.Apply();File.WriteAllBytes("Logs/right-apple-owner.png",image.EncodeToPNG());
            owner.targetTexture=null;owner.aspect=oldAspect;RenderTexture.active=old;
            var points=seated.RightWrist.GetComponentsInChildren<Transform>().Where(t=>new[]{"Index4.R","Middle4.R","Ring4.R","Pinky4.R","Thumb3.R"}.Contains(t.name));
            File.WriteAllLines("Logs/right-apple-fingers.txt",points.Select(t=>t.name+" "+thrower.RightHand.InverseTransformVector(t.position-thrower.HeldPosition).ToString("F4")));
            Object.Destroy(image);Object.Destroy(target);Object.Destroy(camera.gameObject);
        }
        [UnityTest] public IEnumerator WristRemainsAlignedAcrossControllerPoses()
        {
            var seated=Object.FindAnyObjectByType<SeatedPlayerCharacter>();
            thrower.SetAppleEquipped(true);yield return new WaitForSeconds(.4f);
            DesktopControls.Current.enabled=false;
            var positions=new[]{new Vector3(.25f,1.05f,.35f),new Vector3(.5f,.9f,.4f),new Vector3(.12f,1.3f,.3f)};
            var rotations=new[]{Vector3.zero,new Vector3(-30,40,45),new Vector3(25,-30,-60),new Vector3(0,0,170)};
            foreach(var position in positions)foreach(var rotation in rotations)
            {
                thrower.RightHand.SetPositionAndRotation(thrower.transform.TransformPoint(position),thrower.transform.rotation*Quaternion.Euler(rotation));
                for(int i=0;i<12;i++)seated.UpdatePose();
                Assert.LessOrEqual(seated.RightWristBend,31,$"Unnatural wrist at {position} / {rotation}");
                Assert.That(Vector3.Distance(seated.RightWrist.position,thrower.HeldPosition),Is.InRange(.09f,.11f));
                Assert.IsFalse(float.IsNaN(seated.RightWrist.rotation.x));
            }
        }
        [Test] public void RefinedCharacterHasValidSavedGeometryAndSkinWeights()
        {
            var prefab=Resources.Load<GameObject>("PlayerCharacter/SeatedPlayer");
            int triangles=0;
            foreach(var renderer in prefab.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh=renderer.sharedMesh;var indices=mesh.triangles;
                Assert.Less(indices.Max(),mesh.vertexCount,renderer.name+" has stale saved vertex data.");
                Assert.AreEqual(mesh.vertexCount,mesh.normals.Length);
                Assert.AreEqual(mesh.vertexCount,mesh.uv.Length);
                foreach(var weight in mesh.boneWeights)
                    Assert.That(weight.weight0+weight.weight1+weight.weight2+weight.weight3,Is.EqualTo(1).Within(.0001f));
                triangles+=indices.Length/3;
            }
            Assert.That(triangles,Is.InRange(50000,60000),"Keep the refined avatar within its VR geometry budget.");
        }
        [UnityTest] public IEnumerator OnlyRightBChangesEquipment_AndMenusBlockSwitching()
        {
            InputSystem.RegisterLayout(@"{""name"":""EquipmentController"",""extend"":""XRController"",""controls"":[{""name"":""secondaryButton"",""layout"":""Button"",""format"":""FLT""}]}");
            var left=InputSystem.AddDevice("EquipmentController");var right=InputSystem.AddDevice("EquipmentController");
            InputSystem.SetDeviceUsage(left,UnityEngine.InputSystem.CommonUsages.LeftHand);InputSystem.SetDeviceUsage(right,UnityEngine.InputSystem.CommonUsages.RightHand);
            try
            {
                yield return null;yield return null;
                // Left Y belongs to settings and must never select the apple.
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)left["secondaryButton"],1f);yield return null;yield return null;
                Assert.IsFalse(thrower.AppleEquipped);
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)left["secondaryButton"],0f);yield return null;
                ComfortController.Current.SetMenuOpen(false);
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)right["secondaryButton"],1f);yield return null;yield return null;
                Assert.IsTrue(thrower.AppleEquipped);
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)right["secondaryButton"],0f);yield return null;
                ComfortController.Current.SetMenuOpen(true);
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)right["secondaryButton"],1f);yield return null;yield return null;
                Assert.IsTrue(thrower.AppleEquipped);
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)right["secondaryButton"],0f);yield return null;
                ComfortController.Current.SetMenuOpen(false);
                InputSystem.QueueDeltaStateEvent((UnityEngine.InputSystem.Controls.ButtonControl)right["secondaryButton"],1f);yield return null;yield return null;
                Assert.IsFalse(thrower.AppleEquipped);
            }
            finally { InputSystem.RemoveDevice(left);InputSystem.RemoveDevice(right); }
        }
        [UnityTest] public IEnumerator DesktopPickupThrowDoesNotAlsoActivateBaton()
        {
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));yield return null;yield return null;
            Assert.That(thrower.Holding,Is.True);var apple=thrower.AvailableApple;
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)}.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(.5f);
            Assert.IsFalse(apple.IsReleased,"Holding the button must cock the arm, not fire the fruit.");
            Assert.Greater(thrower.DesktopWindup,.9f);
            var cocked=Camera.main.transform.InverseTransformPoint(thrower.RightHand.position);
            Assert.Less(cocked.z,0,"Overarm preparation must move the hand back beside the head.");
            CapturePitch("Logs/baseball-windup.png");
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});
            yield return null;yield return null;
            Assert.IsFalse(apple.IsReleased,"The fruit must stay in the hand until the forward release point.");
            yield return new WaitForSeconds(.27f);
            Assert.That(apple.IsReleased,Is.True);Assert.That(thrower.Holding,Is.False);
            Assert.Greater(apple.GetComponent<Rigidbody>().linearVelocity.magnitude,8);
            Assert.Greater(apple.GetComponent<Rigidbody>().angularVelocity.magnitude,5);
            CapturePitch("Logs/baseball-follow-through.png");
            Assert.That(DesktopControls.Current.ToolExtended,Is.False);
            yield return new WaitForSeconds(.2f);Assert.That(DesktopControls.Current.ToolExtended,Is.False);
        }
        [UnityTest] public IEnumerator PauseCancelsPreparedDesktopPitchWithoutThrowingOnResume()
        {
            thrower.SetAppleEquipped(true);yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)}.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(.15f);
            var apple=thrower.AvailableApple;
            ComfortController.Current.SetMenuOpen(true);yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState());yield return null;
            ComfortController.Current.SetMenuOpen(false);yield return new WaitForSeconds(.4f);
            Assert.IsTrue(thrower.Holding);Assert.IsFalse(apple.IsReleased);Assert.AreEqual(0,thrower.DesktopWindup);
        }
        static void CapturePitch(string path)
        {
            var seated=Object.FindAnyObjectByType<SeatedPlayerCharacter>();
            var camera=new GameObject("Pitch review").AddComponent<Camera>();camera.fieldOfView=45;
            camera.transform.position=seated.transform.TransformPoint(new Vector3(1.5f,1.45f,1.5f));
            camera.transform.LookAt(seated.transform.TransformPoint(new Vector3(.1f,1,.15f)));
            var target=new RenderTexture(1000,800,24);camera.targetTexture=target;camera.aspect=1.25f;camera.Render();
            var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(1000,800,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,1000,800),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
            RenderTexture.active=old;camera.targetTexture=null;Object.Destroy(image);Object.Destroy(target);Object.Destroy(camera.gameObject);
        }
    }
}
