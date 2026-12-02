using System;
using System.Collections;
using System.IO;
using FruitFlyParenting.Comfort;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Wheelchair;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace FruitFlyParenting.Debugging
{
    // Opt-in room inspection: normal launches keep the story's timing and save file.
    public sealed class RoomTestMode : MonoBehaviour
    {
        public static bool Enabled { get; set; }
        public static bool Jumping { get; private set; }
        static string sessionId = Guid.NewGuid().ToString("N");
        public static readonly string[] Scenes = { "01_Infant", "03_Childhood", "04_Adolescence", "05_YoungAdult", "06_MiddleAge" };
        public static readonly string[] Labels = { "영유아", "아동", "청소년", "청년", "중년" };
        public static string SavePath => Enabled ? Path.Combine(Application.persistentDataPath, "room-test-" + sessionId + ".json") : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-open-rooms") >= 0;
            Jumping = false;
            sessionId = Guid.NewGuid().ToString("N");
        }

        public static void JumpTo(int index)
        {
            if (!Enabled || Jumping || index < 0 || index >= Scenes.Length || GameState.Current == null) return;
            Jumping = true;
            var runner = new GameObject("Room test transition").AddComponent<RoomTestMode>();
            DontDestroyOnLoad(runner.gameObject);
            runner.StartCoroutine(runner.Travel(index));
        }

        IEnumerator Travel(int index)
        {
            var comfort = ComfortController.Current;
            var font = comfort.InterfaceFont;
            comfort.SetMenuOpen(false);
            Freeze();
            var fade = gameObject.AddComponent<TransitionView>();
            fade.Configure(font); fade.Initialize(Camera.main);
            for (float t = 0; t < .4f; t += Time.unscaledDeltaTime) { fade.SetFade(t / .4f); yield return null; }
            fade.SetFade(1);
            if (index == 4 && GameState.Current.FinalYoungAdultSnapshot == null)
                GameState.Current.CaptureFinalYoungAdultSnapshot(Time.time);
            GameState.Current.CurrentRoomId = Scenes[index];
            yield return SceneManager.LoadSceneAsync(Scenes[index]);
            var arrival = gameObject.AddComponent<TransitionView>();
            arrival.Configure(font); arrival.Initialize(Camera.main); arrival.SetFade(1);
            // Let scene Start methods initialize their own providers before freezing the arrival.
            yield return null;
            var restore = Freeze();
            for (float t = 0; t < .4f; t += Time.unscaledDeltaTime) { arrival.SetFade(1 - t / .4f); yield return null; }
            arrival.SetFade(0); restore();
            Debug.Log("ROOM_TEST_ENTERED: " + Scenes[index]);
            Jumping = false;
            Destroy(gameObject);
        }

        static Action Freeze()
        {
            var chair = FindAnyObjectByType<WheelchairLocomotion>();
            var providers = chair.GetComponents<LocomotionProvider>();
            var enabled = new bool[providers.Length];
            bool chairEnabled = chair.enabled;
            for (int i = 0; i < providers.Length; i++) { enabled[i] = providers[i].enabled; providers[i].enabled = false; }
            chair.enabled = false;
            return () => { chair.enabled = chairEnabled; for (int i = 0; i < providers.Length; i++) providers[i].enabled = enabled[i]; };
        }
    }
}
