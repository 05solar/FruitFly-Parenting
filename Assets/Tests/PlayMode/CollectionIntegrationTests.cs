using System;
using System.Collections;
using System.IO;
using System.Linq;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Data;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Fly;
using FruitFlyParenting.Room;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Tests.PlayMode
{
    public class CollectionIntegrationTests
    {
        string key,checkpoint;
        ComfortController comfort;
        GameBalanceConfig config;
        void Inject(Scene scene,LoadSceneMode mode)
        {
            foreach(var c in Object.FindObjectsByType<ComfortController>())c.UsePreferencesKey(key+".settings");
            var middle=Object.FindAnyObjectByType<MiddleAgeRoomController>();if(middle!=null)middle.CheckpointPath=checkpoint;
            var infant=Object.FindAnyObjectByType<InfantRoomController>();if(infant!=null)infant.CheckpointPath=checkpoint;
            var teen=Object.FindAnyObjectByType<AdolescenceRoomController>();if(teen!=null)teen.CheckpointPath=checkpoint;
        }
        [UnitySetUp] public IEnumerator Setup()
        {
            Time.timeScale=1;key="collection-test-"+Guid.NewGuid();checkpoint=Path.GetFullPath("Logs/"+key+".json");
            CollectionProgress.UseSessionKey(key);SceneManager.sceneLoaded+=Inject;
            config=ScriptableObject.CreateInstance<GameBalanceConfig>();
            foreach(var b in Object.FindObjectsByType<GameStateBootstrap>())Object.Destroy(b.gameObject);
            yield return null;GameState.SetCurrent(null);
            yield return SceneManager.LoadSceneAsync("03_RoomShellTest");yield return null;yield return null;
            comfort=ComfortController.Current;
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            if(ComfortController.Current!=null)ComfortController.Current.SetMenuOpen(false);
            SceneManager.sceneLoaded-=Inject;Time.timeScale=1;
            foreach(var b in Object.FindObjectsByType<GameStateBootstrap>())Object.Destroy(b.gameObject);
            yield return SceneManager.LoadSceneAsync("03_RoomShellTest");yield return null;
            GameState.SetCurrent(null);Object.Destroy(config);
            PlayerPrefs.DeleteKey(key);PlayerPrefs.DeleteKey(key+".settings");PlayerPrefs.DeleteKey(key+".settings.presentation");PlayerPrefs.Save();
            if(File.Exists(checkpoint))File.Delete(checkpoint);CollectionProgress.UseSessionKey(null);
        }
        [Test] public void DiscoveriesPersistAcrossNewRuns_RejectDuplicatesAndUnknownIds()
        {
            var collection=CollectionProgress.Current;
            Assert.IsTrue(collection.UnlockOutfit("adolescence_alternative"));Assert.IsFalse(collection.UnlockOutfit("adolescence_alternative"));
            Assert.IsFalse(collection.UnlockOutfit("unknown"));Assert.IsFalse(collection.UnlockEnding("ending_99","invalid"));
            Assert.IsTrue(collection.UnlockEnding("ending_06","내가 고른 대사"));Assert.IsFalse(collection.UnlockEnding("ending_06","덮어쓰기"));
            GameState.SetCurrent(new GameState(config,914));var reloaded=new CollectionProgress(key);
            Assert.AreEqual(1,reloaded.OutfitCount);Assert.AreEqual(1,reloaded.EndingCount);Assert.AreEqual("내가 고른 대사",reloaded.ChildLine("ending_06"));
        }
        [UnityTest] public IEnumerator CollectionModalBlocksUnderlyingControls_AndRestoresOriginalPause()
        {
            var view=comfort.gameObject.AddComponent<TransitionView>();view.Configure(comfort.InterfaceFont);view.Initialize(Camera.main);
            int advanced=0;view.ShowPage("아이","읽던 이야기",()=>advanced++,null);yield return null;
            Time.timeScale=.75f;comfort.OpenCollection();yield return null;
            Assert.IsTrue(comfort.CollectionOpen);Assert.AreEqual(0,Time.timeScale);Assert.IsTrue(comfort.MenuOpen);
            Assert.IsFalse(comfort.SettingsPanel.GetComponentsInChildren<GazeAction>(true).Any(b=>b.Interactable));
            view.AdvanceDialogue();Assert.AreEqual(0,advanced);Assert.AreEqual("???",comfort.Collection.DetailBody);Assert.IsNull(comfort.Collection.Preview.OutfitId);
            comfort.CloseCollection();Assert.IsFalse(comfort.MenuOpen);Assert.AreEqual(.75f,Time.timeScale);
            comfort.SetMenuOpen(true);comfort.OpenCollection();yield return null;comfort.CloseCollection();
            Assert.IsTrue(comfort.MenuOpen);Assert.IsTrue(comfort.SettingsPanel.gameObject.activeInHierarchy);Assert.AreEqual(0,Time.timeScale);
            comfort.SetMenuOpen(false);Assert.AreEqual(.75f,Time.timeScale);
        }
        [UnityTest] public IEnumerator CollectedEndingsReplayActualDialogue_WithoutChangingGameState()
        {
            CollectionProgress.Current.UnlockEnding("ending_06","내가 선택한 답을 기억해요.");
            comfort.OpenCollection();yield return null;var panel=comfort.Collection;panel.SelectTab(true);
            Assert.AreEqual(5,panel.SelectedIndex,"Select an acquired ending when opening the tab.");
            Assert.AreEqual(EndingCatalog.Titles[5],panel.DetailTitle);panel.ReadStory(1);panel.ReadStory(1);
            Assert.AreEqual("내가 선택한 답을 기억해요.",panel.DetailBody);
            panel.ReadStory(99);Assert.AreEqual(3,panel.StoryPage);Assert.AreEqual(1,CollectionProgress.Current.EndingCount);
            panel.SelectEntry(1);Assert.AreEqual("???",panel.DetailBody);StringAssert.DoesNotContain(EndingCatalog.Titles[1],panel.DetailBody);
        }
        [UnityTest] public IEnumerator AllFourteenEndingNumbersAreVisible_AndUnknownCardsContainOnlyQuestionMarks()
        {
            CollectionProgress.Current.UnlockEnding("ending_14","수집한 대사");
            comfort.OpenCollection();yield return null;var panel=comfort.Collection;panel.SelectTab(true);
            Assert.AreEqual(14,panel.VisibleEntryCount);
            var cards=panel.GetComponentsInChildren<GazeAction>().Where(b=>b.name.StartsWith("Collection entry ")).ToArray();
            Assert.AreEqual(14,cards.Length);
            for(int i=0;i<14;i++)
            {
                var card=cards.Single(b=>b.name=="Collection entry "+i);
                Assert.AreEqual((i+1).ToString("00"),card.transform.Find("Number").GetComponent<Text>().text);
                Assert.AreEqual(i==13 ? EndingCatalog.Titles[13]:"???",card.GetComponentInChildren<Text>().text);
                if(i<13)Assert.IsFalse(card.transform.Find("Acquired").gameObject.activeSelf);
            }
            Assert.AreNotEqual(cards[0].GetComponent<Image>().color,cards[13].GetComponent<Image>().color);
            panel.SelectEntry(0);Assert.AreEqual("???",panel.DetailBody);Assert.IsEmpty(panel.DetailTitle);
            Assert.IsEmpty(panel.transform.GetComponentsInChildren<Text>().Single(t=>t.name=="Entry status").text);
            Assert.IsEmpty(panel.transform.GetComponentsInChildren<Text>().Single(t=>t.name=="Entry description").text);
            panel.SelectTab(false);panel.SelectEntry(3);Assert.AreEqual("???",panel.DetailBody);Assert.IsNull(panel.Preview.OutfitId);
        }
        [UnityTest] public IEnumerator EveryCollectedOutfitUsesRealModel_AndPreviewNeverUnlocksOthers()
        {
            foreach(var entry in OutfitCatalog.All)CollectionProgress.Current.UnlockOutfit(entry.Id);
            comfort.OpenCollection();yield return null;var panel=comfort.Collection;
            Directory.CreateDirectory("Logs");
            for(int i=0;i<OutfitCatalog.All.Length;i++)
            {
                var entry=OutfitCatalog.All[i];panel.SelectEntry(i);yield return null;yield return null;
                Assert.AreEqual(entry.Id,panel.Preview.OutfitId);Assert.IsNotNull(panel.Preview.Model);
                var model=panel.Preview.Model.transform;
                if(model.Find("Alternative")!=null)
                { Assert.AreEqual(entry.Alternative,model.Find("Alternative").gameObject.activeSelf);Assert.AreEqual(!entry.Alternative,model.Find("Uniform").gameObject.activeSelf); }
                Assert.IsNotEmpty(model.GetComponentsInChildren<Renderer>());
                // RenderTexture evidence catches dark/empty model previews as well as clipping.
                var raw=panel.GetComponentInChildren<RawImage>();var target=(RenderTexture)raw.texture;
                var old=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
                File.WriteAllBytes("Logs/collection-"+entry.Id+".png",image.EncodeToPNG());Object.Destroy(image);RenderTexture.active=old;
            }
            Assert.AreEqual(7,CollectionProgress.Current.OutfitCount);Assert.AreEqual(0,CollectionProgress.Current.EndingCount);
        }
        [UnityTest] public IEnumerator LiveTeenActorSwitchesVisibleGarments_WithTheSameModelAsCollection()
        {
            var actor=new GameObject("Costume test actor");var clothes=actor.AddComponent<AdolescenceCostumeView>();
            var normal=new GameObject("Old uniform");normal.transform.SetParent(actor.transform);var hidden=new GameObject("Old alternative");hidden.transform.SetParent(actor.transform);clothes.Configure(normal,hidden);
            var art=actor.AddComponent<FlyCharacterArt>();art.Install(LifeStage.Adolescence);
            clothes.Apply(false);yield return null;Assert.AreEqual("adolescence_uniform",art.CurrentOutfitId);
            clothes.Apply(true);yield return null;Assert.AreEqual("adolescence_alternative",art.CurrentOutfitId);
            Assert.IsFalse(art.Visual.Find("Uniform").gameObject.activeSelf);Assert.IsTrue(art.Visual.Find("Alternative").gameObject.activeSelf);
            Assert.IsNotNull(art.Visual.Find("Alternative/Asset Cap"));Assert.AreEqual(0,CollectionProgress.Current.OutfitCount,"Preview actors cannot grant discoveries.");
            Object.Destroy(actor);
        }
        [UnityTest] public IEnumerator ActualEndingUnlocksOnlyAfterCompletion_AndSurvivesNewGame()
        {
            var state=new GameState(config,1001);state.CurrentRoomId=MiddleAgeRoomController.RoomId;
            state.ApplyYoungAdultFlags(YoungAdultFlags.GamblingBankruptcy,"youngadult_gambling",0);state.CaptureFinalYoungAdultSnapshot(480);GameState.SetCurrent(state);
            yield return SceneManager.LoadSceneAsync("06_MiddleAge");yield return null;
            var room=Object.FindAnyObjectByType<MiddleAgeRoomController>();float deadline=Time.realtimeSinceStartup+8;
            while(!room.HasStarted) { Assert.Less(Time.realtimeSinceStartup,deadline);yield return null; }
            Assert.AreEqual(0,CollectionProgress.Current.EndingCount);room.FinishEnding();room.FinishEnding();
            Assert.AreEqual(1,CollectionProgress.Current.EndingCount);Assert.IsTrue(CollectionProgress.Current.HasEnding(room.Result.endingId));
            Assert.AreEqual(room.ChildLine,CollectionProgress.Current.ChildLine(room.Result.endingId));Assert.IsTrue(CollectionProgress.Current.HasOutfit("middleage"));
            Assert.IsFalse(CollectionProgress.Current.HasOutfit("starlight"));
            GameState.SetCurrent(new GameState(config,1002));Assert.AreEqual(1,new CollectionProgress(key).EndingCount);
        }
        [UnityTest] public IEnumerator RealRoomEntryCollectsOnlyTheWornOutfit_IncludingHiddenVariant()
        {
            GameState.SetCurrent(new GameState(config,3001));
            yield return SceneManager.LoadSceneAsync("01_Infant");yield return null;yield return null;
            Assert.IsTrue(CollectionProgress.Current.HasOutfit("infant"));Assert.AreEqual(1,CollectionProgress.Current.OutfitCount);
            var state=new GameState(config,3002);state.Stats.ApplyDelta(StatType.Stress,80,"fixture");
            state.CaptureRoomExitStress(LifeStage.Infant,0);state.CaptureRoomExitStress(LifeStage.Childhood,0);GameState.SetCurrent(state);
            yield return SceneManager.LoadSceneAsync("04_Adolescence");yield return null;yield return null;
            Assert.IsTrue(state.AdolescenceHiddenCostume);
            Assert.IsTrue(CollectionProgress.Current.HasOutfit("adolescence_alternative"));Assert.IsFalse(CollectionProgress.Current.HasOutfit("adolescence_uniform"));
            var art=Object.FindAnyObjectByType<AdolescenceRoomController>().Fly.GetComponent<FlyCharacterArt>();
            Assert.AreEqual("adolescence_alternative",art.CurrentOutfitId);
        }
    }
}
