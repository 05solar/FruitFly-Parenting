using System;
using System.Collections;
using System.Linq;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Ending;
using FruitFlyParenting.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Tests.PlayMode
{
    public sealed class PresentationIntegrationTests
    {
        ComfortController comfort;
        string key;
        float volume;
        Keyboard keyboard;
        InputSettings.BackgroundBehavior oldBackground;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode oldEditorInput;
#endif
        void Inject(Scene scene,LoadSceneMode mode)
        { foreach(var controller in Object.FindObjectsByType<ComfortController>())controller.UsePreferencesKey(key); }
        [UnitySetUp] public IEnumerator Setup()
        {
            key="presentation-test-"+Guid.NewGuid();volume=AudioListener.volume;Time.timeScale=1;
            oldBackground=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            oldEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            keyboard=InputSystem.AddDevice<Keyboard>();SceneManager.sceneLoaded+=Inject;
            foreach(var bootstrap in Object.FindObjectsByType<GameStateBootstrap>())Object.Destroy(bootstrap.gameObject);
            yield return null;yield return SceneManager.LoadSceneAsync("03_RoomShellTest");yield return null;yield return null;
            comfort=ComfortController.Current;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(comfort!=null && comfort.MenuOpen)comfort.SetMenuOpen(false);
            SceneManager.sceneLoaded-=Inject;PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+".presentation");PlayerPrefs.Save();
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);InputSystem.settings.backgroundBehavior=oldBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=oldEditorInput;
#endif
            AudioListener.volume=volume;Time.timeScale=1;
            foreach(var view in Object.FindObjectsByType<TransitionView>())Object.Destroy(view);
            yield return null;
        }
        static GazeAction Control(Transform root,string name)=>root.GetComponentsInChildren<GazeAction>().Single(b=>b.name==name);
        [UnityTest] public IEnumerator SettingsPersistAcrossScenes_AndResetOnlySelectedCategory()
        {
            comfort.SetMenuOpen(true);yield return null;
            var panel=comfort.SettingsPanel;panel.SelectTab(2);
            Control(panel.transform,"글자 크기 +").Press();Assert.AreEqual(2,comfort.Presentation.textSize);
            Control(panel.transform,"대화 배경 농도 −").Press();Assert.AreEqual(.90f,comfort.Presentation.dialogueOpacity,.001f);
            panel.SelectTab(1);Control(panel.transform,"전체 음량 −").Press();Assert.AreEqual(.9f,AudioListener.volume,.001f);
            Control(panel.transform,"마우스 감도 +").Press();Assert.AreEqual(1.1f,comfort.Presentation.mouseSensitivity,.001f);
            comfort.SetMenuOpen(false);
            yield return SceneManager.LoadSceneAsync("03_RoomShellTest");yield return null;comfort=ComfortController.Current;
            Assert.AreEqual(2,comfort.Presentation.textSize);Assert.AreEqual(.9f,AudioListener.volume,.001f);
            comfort.SetMenuOpen(true);yield return null;panel=comfort.SettingsPanel;panel.SelectTab(2);
            Control(panel.transform,"기본값 복원").Press();Assert.IsTrue(panel.ConfirmationOpen);panel.CancelConfirmation();Assert.AreEqual(2,comfort.Presentation.textSize);
            yield return null;Control(panel.transform,"기본값 복원").Press();panel.Confirm();
            Assert.AreEqual(1,comfort.Presentation.textSize);Assert.AreEqual(.95f,comfort.Presentation.dialogueOpacity,.001f);Assert.AreEqual(.9f,AudioListener.volume,.001f);
        }
        [UnityTest] public IEnumerator LongDialoguePagesPreserveText_HistoryDoesNotAdvance_AndSkipRunsOnce()
        {
            var view=comfort.gameObject.AddComponent<TransitionView>();view.Configure(comfort.InterfaceFont);view.Initialize(Camera.main);
            comfort.Presentation.textSize=2;comfort.SavePresentation();
            string line=string.Join(" ",Enumerable.Repeat("아이는 잠시 생각한 뒤, 자신의 선택을 천천히 이야기했습니다.",12));
            int advanced=0,skipped=0;
            view.ShowPage("아이",line,()=>advanced++,()=>skipped++,0,4);yield return new WaitForSecondsRealtime(.25f);
            Assert.Greater(view.PageChunkCount,1);Assert.AreEqual(1,view.TranscriptCount);
            view.OpenHistory();view.AdvanceDialogue();view.SkipDialogue();Assert.AreEqual(0,advanced);Assert.AreEqual(0,skipped);
            Object.FindObjectsByType<GazeAction>().First(b=>b.name=="설정").Activate();Assert.IsFalse(comfort.MenuOpen,"History must block controls underneath it.");
            view.CloseHistory();yield return null;
            string read="";
            for(int i=0;i<view.PageChunkCount;i++)
            {read+=view.VisibleText;yield return new WaitForSecondsRealtime(.17f);view.AdvanceDialogue();}
            Assert.AreEqual(line,read);Assert.AreEqual(1,advanced);
            view.ShowPage("아이","다음 이야기입니다.",()=>advanced++,()=>skipped++,1,4);yield return new WaitForSecondsRealtime(.25f);
            view.SkipDialogue();view.SkipDialogue();Assert.AreEqual(1,skipped);Assert.AreEqual(1,advanced);
        }
        [UnityTest] public IEnumerator EscapeAndKeyboardNavigationRestorePauseWithoutAdvancingStory()
        {
            var view=comfort.gameObject.AddComponent<TransitionView>();view.Configure(comfort.InterfaceFont);view.Initialize(Camera.main);
            int advanced=0;view.ShowPage("아이","천천히 읽어 주세요.",()=>advanced++,null);
            yield return new WaitForSecondsRealtime(.3f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return null;yield return null;
            Assert.IsTrue(comfort.MenuOpen);Assert.AreEqual(0,Time.timeScale);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            var navigation=comfort.SettingsPanel.GetComponent<InterfaceNavigation>();navigation.Focus(Control(comfort.SettingsPanel.transform,"Settings tab 2"));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));yield return null;yield return null;
            Assert.AreEqual(2,comfort.SettingsPanel.SelectedTab);Assert.AreEqual(0,advanced);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return null;yield return null;
            Assert.IsFalse(comfort.MenuOpen);Assert.AreEqual(1,Time.timeScale);Assert.AreEqual(0,advanced);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            view.OpenHistory();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));yield return null;yield return null;
            Assert.IsFalse(view.HistoryOpen);Assert.IsFalse(comfort.MenuOpen);Assert.AreEqual(0,advanced);
        }
        [UnityTest] public IEnumerator LargestTextFitsPreviewAndStoryWithoutBestFitShrinking()
        {
            comfort.SetMenuOpen(true);yield return null;comfort.SettingsPanel.SelectTab(2);
            comfort.Presentation.textSize=2;comfort.SavePresentation();yield return null;
            var preview=comfort.SettingsPanel.GetComponentsInChildren<Text>().Single(t=>t.name=="Preview body");
            Assert.AreEqual(36,preview.fontSize);Assert.IsFalse(preview.resizeTextForBestFit);
            Assert.LessOrEqual(preview.preferredHeight,preview.rectTransform.rect.height);
            comfort.SetMenuOpen(false);
            var view=comfort.gameObject.AddComponent<TransitionView>();view.Configure(comfort.InterfaceFont);view.Initialize(Camera.main);
            view.ShowPage("아이","아주 큰 글자로 읽어도 본문이 잘리지 않고, 입력할 때까지 기다립니다.",()=>{},null);yield return null;
            var body=GameObject.Find("Transition Subtitle").GetComponentsInChildren<Text>().Single(t=>t.name=="Subtitle");
            Assert.AreEqual(36,body.fontSize);Assert.LessOrEqual(body.preferredHeight,body.rectTransform.rect.height);
            yield return new WaitForSecondsRealtime(.5f);Assert.IsTrue(view.WaitingForInput);
        }
        [UnityTest] public IEnumerator WorldSpaceMenuRemainsReadableInFrontOfNearbyGeometry()
        {
            var device=InputSystem.AddDevice<UnityEngine.InputSystem.XR.XRController>();
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",Color.magenta);
            blocker.GetComponent<Renderer>().sharedMaterial=material;
            var camera=Camera.main;var target=new RenderTexture(640,400,24);var pixels=new Texture2D(640,400,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                yield return null;yield return null;comfort.SetMenuOpen(true);yield return null;
                blocker.transform.SetPositionAndRotation(camera.transform.position+camera.transform.forward*.6f,camera.transform.rotation);
                blocker.transform.localScale=new Vector3(4,4,.05f);
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,640,400),0,0);pixels.Apply();
                System.IO.File.WriteAllBytes("Logs/presentation-vr-occlusion.png",pixels.EncodeToPNG());
                Assert.Less(pixels.GetPixel(320,200).r,.3f,"Nearby geometry must not cover the menu surface.");
                Assert.Greater(pixels.GetPixels().Count(c=>c.r>.65f && c.g>.65f && c.b>.65f),80,"Text must remain visible with the overlay material.");
            }
            finally
            {
                camera.targetTexture=null;RenderTexture.active=previous;target.Release();Object.Destroy(target);Object.Destroy(pixels);
                Object.Destroy(blocker);Object.Destroy(material);InputSystem.RemoveDevice(device);
            }
        }
    }
}
