using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FruitFlyParenting.Core;
using FruitFlyParenting.Corridor;
using FruitFlyParenting.Ending;
using FruitFlyParenting.Wheelchair;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;

namespace FruitFlyParenting.Comfort
{
    [DefaultExecutionOrder(-230)]
    public sealed class ComfortController : MonoBehaviour
    {
        [SerializeField] Font font;
        [SerializeField] Material overlayMaterial;
        [SerializeField] string preferencesKey = ComfortPreferences.DefaultKey;
        WheelchairLocomotion chair;
        XROrigin origin;
        Camera viewer;
        Vector3 originBase;
        Canvas menu, launcher, feedback, captions, vignetteCanvas, fadeCanvas;
        Text values, popup, caption, menuHelp, launcherText, turnModeText, vignetteText, heightValue;
        Image vignetteImage, curtain;
        Texture2D vignetteTexture;
        Sprite vignetteSprite;
        InputAction menuInput;
        GameState observed;
        readonly Dictionary<StatType, float> deltas = new Dictionary<StatType, float>();
        float previousTimeScale, popupUntil, captionUntil;
        bool adjustingHeight;
        bool seatCalibrated;
        float trackingHeightOffset;
        string menuMessage;
        float menuMessageUntil;
        public static ComfortController Current { get; private set; }
        public static bool IsPaused => Current != null && Current.MenuOpen;
        public Material OverlayMaterial => overlayMaterial;
        public Font InterfaceFont => font;
        public ComfortPreferences Preferences { get; private set; }
        public bool MenuOpen { get; private set; }
        public float VignetteAlpha => vignetteImage != null ? vignetteImage.color.a : 0;
        public float HeightFadeAlpha => curtain != null ? curtain.color.a : 0;
        public bool AdjustingHeight => adjustingHeight;
        public string PopupText => popup != null ? popup.text : "";
        public string Caption => caption != null ? caption.text : "";
        public Transform PopupTransform => feedback.transform;
        public void Configure(Font value, Material overlay) { font = value; overlayMaterial = overlay; }
        public void UsePreferencesKey(string key) => preferencesKey = key;

        void Start()
        {
            chair = GetComponent<WheelchairLocomotion>(); origin = GetComponentInChildren<XROrigin>();
            viewer = origin.Camera; originBase = origin.transform.localPosition;
            Preferences = ComfortPreferences.Load(preferencesKey); Current = this;
            origin.transform.localPosition = originBase + Vector3.up * Preferences.heightOffset;
            chair.ComfortTurnSpeed = Preferences.turnSpeed;
            chair.UseSnapTurn = Preferences.snapTurn;
            BuildUI();
            menuInput = new InputAction("Comfort settings", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton");
            menuInput.Enable();
            StartCoroutine(CalibrateWhenTracked());
        }
        void Update()
        {
            if (Preferences == null) return;
            if (menuInput.WasPressedThisFrame() && !adjustingHeight) SetMenuOpen(!MenuOpen);
            chair.ComfortInputBlocked = MenuOpen || adjustingHeight;
            if (!ReferenceEquals(observed, GameState.Current))
            {
                if (observed != null) observed.Stats.OnStatChanged -= StatChanged;
                observed = GameState.Current; deltas.Clear();
                if (observed != null) observed.Stats.OnStatChanged += StatChanged;
            }
            float strength = Mathf.Max(chair.ActualVelocity.magnitude / .8f, Mathf.Abs(chair.CommandedTurnSpeed) / Mathf.Max(1, Preferences.turnSpeed));
            float target = Preferences.vignette && chair.enabled && !MenuOpen ? Mathf.Clamp01(strength) * .65f : 0;
            vignetteImage.color = new Color(0, 0, 0, Mathf.MoveTowards(VignetteAlpha, target, Time.unscaledDeltaTime * 3));
            feedback.gameObject.SetActive(!MenuOpen && Time.unscaledTime < popupUntil);
            if (Time.unscaledTime >= popupUntil) deltas.Clear();
            captions.gameObject.SetActive(!MenuOpen && Time.unscaledTime < captionUntil);
            if(MenuOpen)
            {
                values.text=Preferences.turnSpeed.ToString("0")+"°/초";
                turnModeText.text=Preferences.snapTurn ? "30°씩 회전" : "연속 회전";
                vignetteText.text=Preferences.vignette ? "켜짐" : "꺼짐";
                heightValue.text=(ComfortPreferences.SeatedEyeHeight+Preferences.heightOffset).ToString("0.00")+" m";
            }
            menuHelp.text = DesktopControls.Current != null && DesktopControls.Current.IsDesktopMode
                ? "클릭으로 조절 · 높이는 5 cm씩 변경됩니다" : "2초 바라보기 · 왼 스틱 자유 이동 / 오른 스틱 회전 / 오른손 전기 봉";
            if(MenuOpen && Time.unscaledTime<menuMessageUntil)menuHelp.text=menuMessage;
            launcherText.text = DesktopControls.Current != null && DesktopControls.Current.IsDesktopMode
                ? "설정" : "설정 · Y";
        }
        public void SetMenuOpen(bool open)
        {
            if (menu == null || adjustingHeight || open == MenuOpen) return;
            if (open && FindObjectsByType<TransitionView>().Any(v => v.FadeAlpha > .001f)) return;
            MenuOpen = open;
            if (open)
            {
                previousTimeScale = Time.timeScale; Time.timeScale = 0;
                // Anchor in the world once: head-gaze must move across fixed buttons.
                menu.transform.SetParent(null, true);
                menu.transform.SetPositionAndRotation(viewer.transform.position + viewer.transform.forward * 1.5f, viewer.transform.rotation);
            }
            else Time.timeScale = previousTimeScale;
            menu.gameObject.SetActive(open); launcher.gameObject.SetActive(!open);
            chair.ComfortInputBlocked = open;
        }
        public void ChangeTurn(float amount)
        {
            Preferences.turnSpeed += amount; Preferences.Save(preferencesKey); chair.ComfortTurnSpeed = Preferences.turnSpeed;
        }
        public void ToggleVignette() { Preferences.vignette = !Preferences.vignette; Preferences.Save(preferencesKey); }
        public void ToggleSnapTurn()
        {
            Preferences.snapTurn = !Preferences.snapTurn; Preferences.Save(preferencesKey);
            chair.UseSnapTurn = Preferences.snapTurn;
        }
        public void ChangeHeight(float amount) => SetHeight(Preferences.heightOffset + amount);
        public void CalibrateHeight()
        {
            if (!HeadTracked())
            { menuMessage = "자동 보정에는 헤드셋 추적이 필요해요.\n추적을 확인하거나 높이 ±5 cm 버튼을 사용하세요."; menuMessageUntil = Time.unscaledTime + 5; return; }
            if (MenuOpen && !adjustingHeight) StartCoroutine(ApplyHeight(0, true));
        }
        bool HeadTracked()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && tracked &&
                (!head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool present) || present);
        }
        IEnumerator CalibrateWhenTracked()
        {
            // Wait for a settled real pose, including delayed Link startup. Never calibrate
            // from the camera's placeholder pose or keep dragging the head back as it moves.
            float stable = 0, previousHeight = float.NaN;
            while (!seatCalibrated)
            {
                yield return null;
                if (!HeadTracked() || MenuOpen || adjustingHeight)
                { stable = 0; previousHeight = float.NaN; continue; }
                float height = transform.InverseTransformPoint(viewer.transform.position).y;
                stable = !float.IsNaN(previousHeight) && Mathf.Abs(height - previousHeight) < .02f
                    ? stable + Time.unscaledDeltaTime : 0;
                previousHeight = height;
                if (stable < .6f) continue;
                yield return ApplyHeight(Preferences.heightOffset, true);
                stable = 0;
            }
        }
        public void SetHeight(float value)
        {
            if (!MenuOpen || adjustingHeight || float.IsNaN(value) || float.IsInfinity(value)) return;
            StartCoroutine(ApplyHeight(Mathf.Clamp(value, -ComfortPreferences.HeightLimit, ComfortPreferences.HeightLimit)));
        }
        IEnumerator ApplyHeight(float value, bool calibrate = false)
        {
            adjustingHeight = true;
            for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) { curtain.color = new Color(0, 0, 0, t / .5f); yield return null; }
            curtain.color = Color.black;
            if (calibrate && HeadTracked())
            {
                float measured = transform.InverseTransformPoint(viewer.transform.position).y;
                trackingHeightOffset = ComfortPreferences.TrackingCalibrationOffset(trackingHeightOffset, measured, Preferences.heightOffset);
                seatCalibrated = true;
                Debug.Log($"Seated VR calibration: measured={measured:F3}m, trackingOffset={trackingHeightOffset:F3}m, eyeHeight={ComfortPreferences.SeatedEyeHeight + value:F3}m.");
            }
            Preferences.heightOffset = value; Preferences.Save(preferencesKey);
            // Vertical calibration only, under an opaque curtain.
            // The wheelchair root, tracked local pose and yaw are never moved here.
            origin.transform.localPosition = originBase + Vector3.up * (trackingHeightOffset + value);
            yield return null;
            for (float t = 0; t < .5f; t += Time.unscaledDeltaTime) { curtain.color = new Color(0, 0, 0, 1 - t / .5f); yield return null; }
            curtain.color = Color.clear; adjustingHeight = false;
        }
        public static void Announce(string line)
        {
            if (Current == null || Current.caption == null) return;
            Current.caption.text = line; Current.captionUntil = Time.unscaledTime + 5;
        }
        void StatChanged(StatType type, float oldValue, float newValue, string reason)
        {
            float delta = newValue - oldValue; if (Mathf.Abs(delta) < .001f) return;
            if (Time.unscaledTime >= popupUntil) deltas.Clear();
            deltas[type] = (deltas.TryGetValue(type, out float value) ? value : 0) + delta;
            popupUntil = Time.unscaledTime + 4;
            popup.text = string.Join("\n", deltas.OrderBy(p => p.Key).Select(p => FormatDelta(p.Key, p.Value)));
        }
        public static string FormatDelta(StatType type, float delta)
        {
            string name = new[] { "스트레스", "지능", "건강", "인기", "사랑", "반항" }[(int)type];
            bool beneficial = type == StatType.Stress || type == StatType.Rebellion ? delta < 0 : delta > 0;
            return $"<color={(beneficial ? "#77E4B1" : "#FFA18D")}>{(delta >= 0 ? "▲" : "▼")} {name} {delta:+0.0;-0.0;0.0}</color>";
        }
        Canvas Board(string name, Vector3 at, Vector2 size, int order) => CorridorUI.Canvas(name, viewer.transform, at, size, .001f, order);
        void BuildUI()
        {
            launcher = Board("Comfort launcher", new Vector3(-.48f, .34f, 1.5f), new Vector2(120, 42), 100);
            launcher.transform.SetParent(transform, false); launcher.transform.localPosition = new Vector3(-.55f, 1.05f, .9f);
            launcher.transform.localScale = Vector3.one * .001f;
            UI.InterfaceSkin.Button(launcher.transform, "설정", font, "설정", "settings-2", new Vector2(120,42), Vector2.zero, () => SetMenuOpen(true), 2, true, false, 22);
            launcherText = launcher.GetComponentInChildren<Text>();
            UI.JournalUI.Adapt(launcher, new Vector2(120,42), new Vector2(1,1), new Vector2(-16,-16));
            bool roomTest = Debugging.RoomTestMode.Enabled;
            var menuSize = new Vector2(820, roomTest ? 720 : 610);
            menu=Board("Comfort settings",new Vector3(0,0,1.5f),menuSize,150);
            UI.InterfaceSkin.Panel(menu.transform,"Background",menuSize,Vector2.zero);
            float top=menuSize.y*.5f;
            UI.InterfaceSkin.Label(menu.transform,"Title",font,"설정",new Vector2(700,50),new Vector2(0,top-53),32);
            UI.InterfaceSkin.Rule(menu.transform,new Vector2(700,1),new Vector2(0,top-92));
            string[] headings={"회전 방식","연속 회전 속도","이동 중 시야 축소","눈높이"};
            for(int i=0;i<4;i++)UI.InterfaceSkin.Label(menu.transform,"Setting "+i,font,headings[i],new Vector2(280,48),new Vector2(-210,top-140-i*70),24);
            var mode=UI.InterfaceSkin.Button(menu.transform,"회전 방식: 끊어서 / 연속",font,"",null,new Vector2(350,48),new Vector2(175,top-140),ToggleSnapTurn,2,true);
            turnModeText=mode.GetComponentInChildren<Text>();
            ActionButton(menu.transform,"회전 느리게 −5°",new Vector2(40,top-210),new Vector2(80,48),()=>ChangeTurn(-5),24);
            values=UI.InterfaceSkin.Label(menu.transform,"Values",font,"",new Vector2(160,48),new Vector2(175,top-210),24,UI.InterfaceSkin.Foreground,TextAnchor.MiddleCenter);
            ActionButton(menu.transform,"회전 빠르게 +5°",new Vector2(310,top-210),new Vector2(80,48),()=>ChangeTurn(5),24);
            var vignette=UI.InterfaceSkin.Button(menu.transform,"이동 중 시야 축소 켜기 / 끄기",font,"",null,new Vector2(350,48),new Vector2(175,top-280),ToggleVignette,2,true);
            vignetteText=vignette.GetComponentInChildren<Text>();
            ActionButton(menu.transform,"높이 낮추기 −5 cm",new Vector2(40,top-350),new Vector2(80,48),()=>ChangeHeight(-.05f),24);
            heightValue=UI.InterfaceSkin.Label(menu.transform,"Height value",font,"",new Vector2(160,48),new Vector2(175,top-350),24,UI.InterfaceSkin.Foreground,TextAnchor.MiddleCenter);
            ActionButton(menu.transform,"높이 높이기 +5 cm",new Vector2(310,top-350),new Vector2(80,48),()=>ChangeHeight(.05f),24);
            UI.InterfaceSkin.Button(menu.transform,"앉은 자세로 눈높이 다시 맞추기 (1.20 m)",font,"현재 자세로 눈높이 맞추기",null,new Vector2(700,46),new Vector2(0,top-420),()=>{if(!adjustingHeight)CalibrateHeight();},2,true,false,23);
            if(roomTest)
            {
                UI.InterfaceSkin.Label(menu.transform,"Room heading",font,"방 선택",new Vector2(700,30),new Vector2(0,top-478),20,UI.InterfaceSkin.Secondary);
                for(int i=0;i<Debugging.RoomTestMode.Scenes.Length;i++)
                {
                    int target=i;
                    ActionButton(menu.transform,Debugging.RoomTestMode.Labels[i]+" 방",new Vector2(-280+i*140,top-520),new Vector2(128,44),()=>Debugging.RoomTestMode.JumpTo(target),21);
                }
            }
            UI.InterfaceSkin.Button(menu.transform,"돌아가기",font,"돌아가기",null,new Vector2(240,48),new Vector2(0,-top+84),()=>{if(!adjustingHeight)SetMenuOpen(false);},2,true,true,24);
            menuHelp=UI.InterfaceSkin.Label(menu.transform,"Help",font,"",new Vector2(730,48),new Vector2(0,-top+29),17,UI.InterfaceSkin.Secondary,TextAnchor.MiddleCenter);
            UI.JournalUI.Adapt(menu,menuSize,Vector2.one*.5f,Vector2.zero);menu.gameObject.SetActive(false);
            feedback = Board("Peripheral stat changes", new Vector3(-.62f, .08f, 1.5f), new Vector2(380, 240), 90);
            popup = CorridorUI.Text(feedback.transform, "Delta arrows", font, "", new Vector2(360, 230), Vector2.zero, 27); popup.supportRichText = true;
            popup.color = Color.white; UI.JournalUI.OutlineText(popup);
            UI.JournalUI.Adapt(feedback, new Vector2(380,240), new Vector2(1,.5f), new Vector2(-24,0), false, true);
            captions = Board("Accessible event captions", new Vector3(0, -.21f, 1.5f), new Vector2(760, 70), 80);
            UI.InterfaceSkin.Panel(captions.transform, "Caption background", new Vector2(760, 70), Vector2.zero);
            caption = UI.JournalUI.Text(captions.transform, "Caption", font, "", new Vector2(720, 65), Vector2.zero, 25, Color.white, TextAnchor.MiddleCenter);
            UI.JournalUI.Adapt(captions, new Vector2(760,70), new Vector2(.5f,0), new Vector2(0,260), false, true);
            vignetteCanvas = Board("Movement vignette", new Vector3(0, 0, .7f), new Vector2(3000, 3000), 50);
            vignetteImage = CorridorUI.Image(vignetteCanvas.transform, "Soft periphery", new Vector2(3000, 3000), Vector2.zero, Color.clear);
            vignetteImage.material = overlayMaterial;
            vignetteTexture = new Texture2D(256, 256, TextureFormat.RGBA32, false); var pixels = new Color[256 * 256];
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++)
            {
                float radius = new Vector2((x - 127.5f) / 127.5f, (y - 127.5f) / 127.5f).magnitude;
                pixels[y * 256 + x] = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.32f, .65f, radius)));
            }
            vignetteTexture.SetPixels(pixels); vignetteTexture.Apply(); vignetteTexture.wrapMode = TextureWrapMode.Clamp;
            vignetteSprite = Sprite.Create(vignetteTexture, new Rect(0, 0, 256, 256), Vector2.one * .5f);
            vignetteImage.sprite = vignetteSprite;
            fadeCanvas = Board("Height calibration curtain", new Vector3(0, 0, .5f), new Vector2(6000, 6000), 1200);
            curtain = CorridorUI.Image(fadeCanvas.transform, "Curtain", new Vector2(6000, 6000), Vector2.zero, Color.clear);
            curtain.material = overlayMaterial;
            UI.JournalUI.Adapt(fadeCanvas, new Vector2(6000,6000), Vector2.one*.5f, Vector2.zero, true);
        }
        void ActionButton(Transform parent, string label, Vector2 at, Vector2 size, Action action, int fontSize = 27)
        {
            string display=label.StartsWith("회전 느리게") || label.StartsWith("높이 낮추기") ? "−" : label.StartsWith("회전 빠르게") || label.StartsWith("높이 높이기") ? "+" : label;
            UI.InterfaceSkin.Button(parent, label, font, display, null, size, at,
                () => { if (!adjustingHeight) action(); }, 2, true, false, fontSize);
        }

        void OnDestroy()
        {
            if (MenuOpen) Time.timeScale = previousTimeScale;
            if (Current == this) Current = null;
            if (observed != null) observed.Stats.OnStatChanged -= StatChanged;
            menuInput?.Dispose();
            foreach (var canvas in new[] { menu, launcher, feedback, captions, vignetteCanvas, fadeCanvas }) if (canvas != null) Destroy(canvas.gameObject);
            if (vignetteSprite != null) Destroy(vignetteSprite);
            if (vignetteTexture != null) Destroy(vignetteTexture);
        }
    }
}
