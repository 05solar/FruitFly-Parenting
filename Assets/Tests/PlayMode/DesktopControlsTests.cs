using System;
using System.Collections;
using System.Linq;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Core;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Fly;
using FruitFlyParenting.Tool;
using FruitFlyParenting.Wheelchair;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace FruitFlyParenting.Tests.PlayMode
{
    public sealed class DesktopControlsTests
    {
        Keyboard keys; Mouse mouse; XRController controller;
        DesktopControls desktop; WheelchairLocomotion chair; ComfortController comfort;
        GameObject openMovementFloor;
        string key;
        InputSettings.BackgroundBehavior previousBackground;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
#endif
        void Loaded(Scene scene, LoadSceneMode mode)
        { foreach(var value in Object.FindObjectsByType<ComfortController>()) value.UsePreferencesKey(key); }
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1; key="desktop-test-"+Guid.NewGuid();
            previousBackground=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keys=InputSystem.AddDevice<Keyboard>(); mouse=InputSystem.AddDevice<Mouse>();
            SceneManager.sceneLoaded+=Loaded;
            foreach(var state in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(state.gameObject);
            yield return null; yield return SceneManager.LoadSceneAsync("03_RoomShellTest"); yield return null; yield return null;
            Object.FindAnyObjectByType<FlyAgent>().gameObject.SetActive(false);
            chair=Object.FindAnyObjectByType<WheelchairLocomotion>(); desktop=chair.GetComponent<DesktopControls>(); comfort=chair.GetComponent<ComfortController>();
            Assert.That(desktop.IsDesktopMode,Is.True);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(openMovementFloor!=null) Object.Destroy(openMovementFloor);
            if(comfort!=null && comfort.MenuOpen) comfort.SetMenuOpen(false);
            // Stop the real room before disposing the persistent state used by the prologue test.
            if(SceneManager.GetActiveScene().name!="03_RoomShellTest")
            {
                yield return SceneManager.LoadSceneAsync("03_RoomShellTest"); yield return null;
                desktop=Object.FindAnyObjectByType<DesktopControls>();
            }
            SceneManager.sceneLoaded-=Loaded;
            if(controller!=null) InputSystem.RemoveDevice(controller);
            InputSystem.RemoveDevice(keys); InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior=previousBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;
#endif
            PlayerPrefs.DeleteKey(key); Time.timeScale=1; Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            if(desktop!=null) Object.Destroy(desktop.gameObject);
            foreach(var state in Object.FindObjectsByType<GameStateBootstrap>()) Object.Destroy(state.gameObject);
            yield return null;
        }
        [UnityTest] public IEnumerator EnterStartsPrologueOnceAndRespectsSettingsPause()
        {
            yield return SceneManager.LoadSceneAsync("00_Bootstrap"); yield return null; yield return null;
            chair=Object.FindAnyObjectByType<WheelchairLocomotion>(); desktop=chair.GetComponent<DesktopControls>(); comfort=chair.GetComponent<ComfortController>();
            var prologue=Object.FindAnyObjectByType<PrologueController>();
            var state=GameState.Current;
            comfort.SetMenuOpen(true);
            float elapsed=prologue.Elapsed;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Enter)); yield return null; yield return null;
            Assert.That(prologue.Elapsed,Is.EqualTo(elapsed));
            Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("00_Bootstrap"));
            InputSystem.QueueStateEvent(keys,new KeyboardState()); yield return null;
            comfort.SetMenuOpen(false);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Enter)); yield return null; yield return null;
            prologue.RequestStart(); // Repeated input must not launch a second scene transition.
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            float deadline=Time.realtimeSinceStartup+10;
            while(SceneManager.GetActiveScene().name!="01_Infant" || prologue!=null)
            { Assert.That(Time.realtimeSinceStartup,Is.LessThan(deadline)); yield return null; }
            Assert.That(state.EventLog.Count(e=>e.eventType=="prologue_complete"),Is.EqualTo(1));
            Assert.That(GameState.Current,Is.SameAs(state));
            Assert.That(Object.FindAnyObjectByType<WheelchairLocomotion>().enabled,Is.True);
        }

        [UnityTest] public IEnumerator KeyboardMovesSidewaysWithoutTurningAndRespectsWallsAndPause()
        {
            var start=chair.transform.position;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.UpArrow)); yield return new WaitForSeconds(1);
            Assert.That(Vector3.Distance(start,chair.transform.position),Is.GreaterThan(.9f),"Desktop travel should accelerate to the PC speed.");
            Assert.That(chair.GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>().moveSpeed,Is.EqualTo(4.8f).Within(.001f));
            InputSystem.QueueStateEvent(keys,new KeyboardState()); yield return null; yield return null;
            start=chair.transform.position; yield return new WaitForSeconds(.2f);
            Assert.That(Vector3.Distance(start,chair.transform.position),Is.LessThan(.001f));
            var rotation=chair.transform.rotation;
            start=chair.transform.position;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.RightArrow)); yield return new WaitForSeconds(1);
            Assert.That(Vector3.Dot(chair.transform.position-start,chair.transform.right),Is.GreaterThan(.9f));
            Assert.That(Quaternion.Angle(rotation,chair.transform.rotation),Is.LessThan(.01f));
            comfort.SetMenuOpen(true); start=chair.transform.position; rotation=chair.transform.rotation;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W,Key.D)); yield return new WaitForSecondsRealtime(.2f);
            Assert.That(chair.transform.position,Is.EqualTo(start)); Assert.That(Quaternion.Angle(rotation,chair.transform.rotation),Is.LessThan(.01f));
            comfort.SetMenuOpen(false);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position=chair.transform.position+chair.transform.forward*.8f+Vector3.up;
            wall.transform.rotation=chair.transform.rotation; wall.transform.localScale=new Vector3(4,2,.2f);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W)); yield return new WaitForSeconds(1.5f);
            Assert.That(Vector3.Distance(start,chair.transform.position),Is.LessThan(.45f));
            Object.Destroy(wall);
        }
        [UnityTest] public IEnumerator KeyboardTravelFollowsViewAndDiagonalSpeedIsCapped()
        {
            // Measure free travel away from the furnished collision-test room.
            openMovementFloor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            openMovementFloor.transform.position=new Vector3(100,-.1f,100);
            openMovementFloor.transform.localScale=new Vector3(40,.2f,40);
            chair.transform.position=new Vector3(100,chair.transform.position.y,100);
            Physics.SyncTransforms();
            var heading=chair.transform.rotation;
            var view=desktop.MovementReference;
            view.localRotation=Quaternion.Euler(40,90,0);
            var start=chair.transform.position;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W)); yield return new WaitForSeconds(1);
            var forward=Vector3.ProjectOnPlane(view.forward,Vector3.up).normalized;
            Assert.That(Vector3.Dot(chair.transform.position-start,forward),Is.GreaterThan(.9f));
            Assert.That(Mathf.Abs(chair.transform.position.y-start.y),Is.LessThan(.01f));
            Assert.That(Quaternion.Angle(heading,chair.transform.rotation),Is.LessThan(.01f));
            // Compare steady-state distances over equal simulated durations in open floor.
            yield return new WaitForSeconds(.6f); // 0.8 m/s at 0.6 m/s^2 takes 1.34 s to reach full speed.
            start=chair.transform.position; float began=Time.time;
            yield return new WaitForSeconds(.25f);
            float straightRate=Vector3.Distance(start,chair.transform.position)/(Time.time-began);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W,Key.D)); yield return null; yield return null;
            start=chair.transform.position; began=Time.time;
            yield return new WaitForSeconds(.25f);
            float diagonalRate=Vector3.Distance(start,chair.transform.position)/(Time.time-began);
            Assert.That(diagonalRate,Is.EqualTo(straightRate).Within(straightRate*.1f));
            InputSystem.QueueStateEvent(keys,new KeyboardState()); yield return null; yield return null;
            start=chair.transform.position; yield return new WaitForSeconds(.2f);
            Assert.That(Vector3.Distance(start,chair.transform.position),Is.LessThan(.001f));
        }
        [UnityTest] public IEnumerator EquipmentShowsLeftJoystickAndBatonWithoutChangingPhysics()
        {
            var art=chair.GetComponent<PlayerEquipmentArt>();
            Assert.That(art,Is.Not.Null);Assert.That(art.Joystick,Is.Not.Null);
            var visual=chair.transform.Find(PlayerEquipmentArt.ChairName);
            Assert.That(visual.GetComponentsInChildren<Collider>(),Is.Empty);
            Assert.That(chair.GetComponent<CharacterController>().radius,Is.EqualTo(.4f).Within(.001f));
            var viewport=Camera.main.WorldToViewportPoint(art.Joystick.TransformPoint(new Vector3(0,.12f,0)));
            Assert.That(viewport.z,Is.GreaterThan(.05f));
            Assert.That(viewport.x,Is.InRange(.1f,.48f),"Joystick must be on the left in the seated forward view.");
            Assert.That(viewport.y,Is.InRange(.08f,.65f),"Joystick must remain above the bottom of the screen.");
            var neutral=art.Joystick.localRotation;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.UpArrow));yield return new WaitForSeconds(.25f);
            Assert.That(Quaternion.Angle(neutral,art.Joystick.localRotation),Is.GreaterThan(10));
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return new WaitForSeconds(.3f);
            Assert.That(Quaternion.Angle(neutral,art.Joystick.localRotation),Is.LessThan(1));
            var tool=chair.GetComponentInChildren<LoveStickTool>(true);
            Assert.That(tool.GetComponent<Collider>().enabled,Is.False,"Idle art must not activate contact.");
            var baton=tool.transform.parent.Find("Electric Baton Art");
            Assert.That(baton,Is.Not.Null);Assert.That(baton.GetComponentsInChildren<Collider>(),Is.Empty);
            var tip=Camera.main.WorldToViewportPoint(baton.TransformPoint(new Vector3(0,0,.52f)));
            Assert.That(tip.x,Is.InRange(.5f,.95f));Assert.That(tip.y,Is.InRange(.1f,.8f));
            int count=chair.GetComponentsInChildren<Renderer>().Length;art.Install();
            Assert.That(chair.GetComponentsInChildren<Renderer>().Length,Is.EqualTo(count));
            var camera=Camera.main;var oldTarget=camera.targetTexture;float oldAspect=camera.aspect;
            var target=new RenderTexture(1600,900,24);camera.targetTexture=target;camera.aspect=1600f/900f;
            yield return null;camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
            System.IO.File.WriteAllBytes("Logs/player-equipment-seated.png",image.EncodeToPNG());
            RenderTexture.active=previous;camera.targetTexture=oldTarget;camera.aspect=oldAspect;
            Object.Destroy(image);Object.Destroy(target);
        }
        [UnityTest] public IEnumerator SeatedCharacterStaysOnChairAndPreservesTrackedView()
        {
            var seated=chair.GetComponentInChildren<SeatedPlayerCharacter>();
            Assert.That(seated,Is.Not.Null);
            Assert.That(seated.GetComponentsInChildren<Collider>(),Is.Empty);
            Assert.That(seated.GetComponentsInChildren<Rigidbody>(),Is.Empty);
            Assert.That(seated.OwnerCamera,Is.EqualTo(Camera.main));
            var bones=seated.GetComponentsInChildren<Transform>();
            var hip=bones.First(t=>t.name=="UpperLeg.L");
            var knee=bones.First(t=>t.name=="LowerLeg.L");
            var pelvis=chair.transform.InverseTransformPoint(hip.position);
            var foot=chair.transform.InverseTransformPoint(seated.LeftFoot.position);
            Assert.That(pelvis.y,Is.InRange(.55f,.65f),"Pelvis must sit on the cushion.");
            Assert.That(foot.y,Is.InRange(.07f,.19f),"Shoes must sit at the footplates.");
            Assert.That(foot.z,Is.InRange(.25f,.55f));
            Assert.That(Vector3.Angle(hip.position-knee.position,seated.LeftFoot.position-knee.position),Is.InRange(70,115));
            var joystick=chair.GetComponent<PlayerEquipmentArt>().Joystick;
            Assert.That(Vector3.Distance(seated.LeftWrist.position,joystick.TransformPoint(SeatedPlayerCharacter.ConsoleWristOffset)),Is.LessThan(.005f));
            var consoleGripRotation=Quaternion.Inverse(joystick.rotation)*seated.LeftWrist.rotation;
            float leftUpperLength=Vector3.Distance(seated.LeftUpperArm.position,seated.LeftForearm.position);
            float leftForearmLength=Vector3.Distance(seated.LeftForearm.position,seated.LeftWrist.position);
            // Check both ends of the console's tilt range without stretching the arm.
            foreach(var tilt in new[] {new Vector3(16,0,-16),new Vector3(-16,0,16)})
            {
                joystick.localRotation=Quaternion.Euler(tilt);seated.UpdatePose();
                Assert.That(Vector3.Distance(seated.LeftWrist.position,joystick.TransformPoint(SeatedPlayerCharacter.ConsoleWristOffset)),Is.LessThan(.005f));
                Assert.That(Quaternion.Angle(Quaternion.Inverse(joystick.rotation)*seated.LeftWrist.rotation,consoleGripRotation),Is.LessThan(.1f),"Closed grip must follow the joystick tilt.");
                Assert.That(Vector3.Distance(seated.LeftUpperArm.position,seated.LeftForearm.position),Is.EqualTo(leftUpperLength).Within(.001f));
                Assert.That(Vector3.Distance(seated.LeftForearm.position,seated.LeftWrist.position),Is.EqualTo(leftForearmLength).Within(.001f));
            }
            joystick.localRotation=Quaternion.identity;seated.UpdatePose();
            Vector3 cameraPosition=Camera.main.transform.localPosition;
            float upperLength=Vector3.Distance(seated.RightUpperArm.position,seated.RightForearm.position);
            float forearmLength=Vector3.Distance(seated.RightForearm.position,seated.RightWrist.position);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.UpArrow));yield return new WaitForSeconds(.3f);
            InputSystem.QueueStateEvent(keys,new KeyboardState());yield return null;yield return null;
            Assert.That(Vector3.Distance(pelvis,chair.transform.InverseTransformPoint(hip.position)),Is.LessThan(.001f));
            Assert.That(Vector3.Distance(foot,chair.transform.InverseTransformPoint(seated.LeftFoot.position)),Is.LessThan(.001f));
            InputSystem.QueueStateEvent(mouse,new MouseState {position=new Vector2(Screen.width*.75f,Screen.height*.6f)}.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(.45f);
            Assert.That(Vector3.Distance(seated.RightUpperArm.position,seated.RightForearm.position),Is.EqualTo(upperLength).Within(.001f));
            Assert.That(Vector3.Distance(seated.RightForearm.position,seated.RightWrist.position),Is.EqualTo(forearmLength).Within(.001f));
            Assert.That(Camera.main.transform.localPosition,Is.EqualTo(cameraPosition));
            InputSystem.QueueStateEvent(mouse,new MouseState());yield return null;
            // Capture an actual downward owner-camera view; head must never fill the screen.
            var camera=Camera.main;var oldRotation=camera.transform.localRotation;var oldAspect=camera.aspect;
            camera.transform.localRotation=Quaternion.Euler(48,0,0);
            var target=new RenderTexture(1600,900,24);camera.targetTexture=target;camera.aspect=1600f/900;
            yield return null;camera.Render();var previous=RenderTexture.active;RenderTexture.active=target;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
            System.IO.File.WriteAllBytes("Logs/player-character-first-person.png",image.EncodeToPNG());
            RenderTexture.active=previous;camera.targetTexture=null;camera.aspect=oldAspect;camera.transform.localRotation=oldRotation;
            Object.Destroy(image);Object.Destroy(target);
            Assert.That(seated.HeadRenderers.All(r=>r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.On),Is.True,"Restore head for exterior cameras.");
        }

        [UnityTest] public IEnumerator RightDragLooksWithoutSteeringAndEscapeReleasesMouse()
        {
            var camera=Camera.main; var body=chair.transform.rotation; var view=camera.transform.localRotation;
            InputSystem.QueueStateEvent(mouse,new MouseState {delta=new Vector2(200,-100)}.WithButton(MouseButton.Right));
            yield return null; yield return null;
            Assert.That(Quaternion.Angle(view,camera.transform.localRotation),Is.GreaterThan(5));
            Assert.That(Quaternion.Angle(body,chair.transform.rotation),Is.LessThan(.01f));
            Assert.That(desktop.Looking,Is.True);
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Escape)); yield return null; yield return null;
            Assert.That(desktop.Looking,Is.False); Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));
        }
        [UnityTest] public IEnumerator ClicksSettingsWithoutActivatingTheTool()
        {
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.F9)); yield return null; yield return null;
            Assert.That(comfort.MenuOpen,Is.False,"F9 no longer opens settings.");
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            yield return new WaitForSecondsRealtime(1.1f);
            var launcher=GameObject.Find("Comfort launcher").GetComponentInChildren<GazeAction>();
            var launcherPosition=RectTransformUtility.WorldToScreenPoint(null,launcher.transform.position);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=launcherPosition}.WithButton(MouseButton.Left)); yield return null; yield return null;
            Assert.That(comfort.MenuOpen,Is.True); Assert.That(desktop.ToolExtended,Is.False);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=launcherPosition}); yield return null;
            yield return new WaitForSecondsRealtime(1.1f);
            var button=GameObject.Find("Comfort settings").GetComponentsInChildren<GazeAction>().Single(a=>a.name.StartsWith("회전 느리게"));
            var buttonCanvas=button.GetComponentInParent<UnityEngine.Canvas>();
            Vector2 position=RectTransformUtility.WorldToScreenPoint(buttonCanvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : Camera.main,button.transform.position);
            float before=comfort.Preferences.turnSpeed;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}.WithButton(MouseButton.Left)); yield return null; yield return null;
            Assert.That(comfort.Preferences.turnSpeed,Is.EqualTo(before-5)); Assert.That(desktop.ToolExtended,Is.False);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}.WithButton(MouseButton.Left)); yield return null; yield return null;
            Assert.That(comfort.Preferences.turnSpeed,Is.EqualTo(before-10),"Clicking the same button again must not require moving off it.");
        }
        [UnityTest] public IEnumerator IdleAndRightButtonReleaseAlwaysFreeTheCursor()
        {
            Assert.IsFalse(desktop.Looking);Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
            Cursor.lockState=CursorLockMode.Confined;Cursor.visible=false;
            yield return null;yield return null;
            Assert.AreEqual(CursorLockMode.None,Cursor.lockState);Assert.IsTrue(Cursor.visible);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(100,100)}.WithButton(MouseButton.Right));
            yield return null;yield return null;Assert.IsTrue(desktop.Looking);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(100,100)});
            yield return null;yield return null;
            Assert.IsFalse(desktop.Looking);Assert.AreEqual(CursorLockMode.None,Cursor.lockState);Assert.IsTrue(Cursor.visible);
        }
        [UnityTest] public IEnumerator FocusLossAndVrSwitchRequireANewRightClick()
        {
            var down=new MouseState{position=new Vector2(100,100)}.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse,down);yield return null;yield return null;Assert.IsTrue(desktop.Looking);
            desktop.SendMessage("OnApplicationFocus",false);
            Assert.AreEqual(CursorLockMode.None,Cursor.lockState);Assert.IsFalse(desktop.Looking);
            desktop.SendMessage("OnApplicationFocus",true);yield return null;yield return null;
            Assert.IsFalse(desktop.Looking,"Held input must not recapture on focus return.");
            InputSystem.QueueStateEvent(mouse,new MouseState());yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,down);yield return null;yield return null;Assert.IsTrue(desktop.Looking);
            controller=InputSystem.AddDevice<XRController>();yield return null;yield return null;
            Assert.IsFalse(desktop.Looking);Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
            InputSystem.RemoveDevice(controller);controller=null;yield return null;yield return null;
            Assert.IsFalse(desktop.Looking,"Returning from VR must not capture a held button.");
            desktop.enabled=false;Assert.AreEqual(CursorLockMode.None,Cursor.lockState);Assert.IsTrue(Cursor.visible);
        }
        [UnityTest] public IEnumerator RightPressOutsideWindowDoesNotCaptureWhenPointerEnters()
        {
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(-20,100)}.WithButton(MouseButton.Right));
            yield return null;yield return null;Assert.IsFalse(desktop.Looking);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(100,100)}.WithButton(MouseButton.Right));
            yield return null;yield return null;Assert.IsFalse(desktop.Looking);Assert.AreEqual(CursorLockMode.None,Cursor.lockState);
        }
        [UnityTest] public IEnumerator MouseToolMakesOnePhysicalContactPerPress()
        {
            var fly=Object.FindObjectsByType<FlyAgent>(FindObjectsInactive.Include).First();
            fly.gameObject.SetActive(true); fly.enabled=false;
            var nav=fly.GetComponent<UnityEngine.AI.NavMeshAgent>(); nav.enabled=false;
            var tool=chair.GetComponentInChildren<LoveStickTool>(true);
            var position=new Vector2(Screen.width*.7f,Screen.height*.6f);
            int count=GameState.Current.Relationship.TotalInterventionCount;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(.4f);
            var body=fly.GetComponent<Collider>();
            fly.transform.position += tool.transform.position-body.bounds.center; Physics.SyncTransforms();
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.That(GameState.Current.Relationship.TotalInterventionCount,Is.EqualTo(count+1));
            yield return new WaitForSeconds(.1f);
            Assert.That(GameState.Current.Relationship.TotalInterventionCount,Is.EqualTo(count+1));
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=position}.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(.4f);
            fly.transform.position += tool.transform.position-body.bounds.center; Physics.SyncTransforms();
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.That(GameState.Current.Relationship.TotalInterventionCount,Is.EqualTo(count+2));
        }
        [UnityTest] public IEnumerator ToolIsContactBasedAndVrDevicesTakePriorityOverKeyboard()
        {
            var move=chair.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>();
            float desktopSpeed=move.moveSpeed;
            var tool=chair.GetComponentInChildren<LoveStickTool>(true); var tracked=Camera.main.GetComponent<TrackedPoseDriver>();
            Assert.That(tool.GetComponent<Collider>().enabled,Is.False); Assert.That(tracked.enabled,Is.False);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=new Vector2(Screen.width*.7f,Screen.height*.6f)}.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(.3f); Assert.That(desktop.ToolExtended,Is.True); Assert.That(tool.enabled,Is.True);
            InputSystem.QueueStateEvent(mouse,new MouseState()); yield return null; yield return null;
            Assert.That(tool.enabled,Is.False); Assert.That(desktop.ToolExtended,Is.False);
            controller=InputSystem.AddDevice<XRController>(); yield return null; yield return null;
            Assert.That(desktop.IsDesktopMode,Is.False); Assert.That(tracked.enabled,Is.True); Assert.That(tool.enabled,Is.True);
            Assert.That(move.moveSpeed,Is.EqualTo(1.6f).Within(.001f),"XR restores the seated VR travel speed after the movement-speed increase.");
            var start=chair.transform.position;
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.UpArrow)); yield return new WaitForSeconds(.2f);
            Assert.That(Vector3.Distance(start,chair.transform.position),Is.LessThan(.001f));
            InputSystem.RemoveDevice(controller); controller=null; yield return null; yield return null;
            Assert.That(desktop.IsDesktopMode,Is.True);
            Assert.That(move.moveSpeed,Is.EqualTo(desktopSpeed).Within(.001f));
        }
    }
}
