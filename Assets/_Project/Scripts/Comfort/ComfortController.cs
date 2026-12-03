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
        Canvas menu, menuShade, launcher, feedback, captions, vignetteCanvas, fadeCanvas;
        UI.GameSettingsPanel settings;
        Canvas collection;
        UI.CollectionPanel collectionPanel;
        bool collectionFromSettings;
        public bool CollectionOpen => collection!=null && collection.gameObject.activeSelf;
        public UI.CollectionPanel Collection => collectionPanel;
        InputAction menuSelect;
        Text popup, caption, launcherText;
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
        public UI.PresentationPreferences Presentation { get; private set; }
        public UI.GameSettingsPanel SettingsPanel => settings;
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
            Presentation = UI.PresentationPreferences.Load(preferencesKey + ".presentation");
            AudioListener.volume = Presentation.masterVolume;
            if(!Application.isEditor && !Application.isBatchMode && Presentation.screenMode>=0 && !Environment.GetCommandLineArgs().Contains("-screen-fullscreen"))
                Screen.fullScreenMode=Presentation.screenMode==1 ? FullScreenMode.FullScreenWindow:FullScreenMode.Windowed;
            origin.transform.localPosition = originBase + Vector3.up * Preferences.heightOffset;
            chair.ComfortTurnSpeed = Preferences.turnSpeed;
            chair.UseSnapTurn = Preferences.snapTurn;
            BuildUI();
            menuInput = new InputAction("Comfort settings", InputActionType.Button, "<XRController>{LeftHand}/secondaryButton");
            menuInput.Enable();
            menuSelect = new InputAction("Select menu control", InputActionType.Button, "<XRController>{RightHand}/primaryButton");menuSelect.Enable();
            StartCoroutine(CalibrateWhenTracked());
        }
        void Update()
        {
            if (Preferences == null) return;
            if (!adjustingHeight && (menuInput.WasPressedThisFrame() || ((Application.isFocused || Application.isBatchMode) && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)))
            {
                if(CollectionOpen) CloseCollection();
                else if(MenuOpen && settings.HandleBack()) { }
                else if(!MenuOpen && TransitionView.CloseActiveHistory()) { }
                else SetMenuOpen(!MenuOpen);
                TransitionView.ConsumeInput();
            }
            if(MenuOpen && menuSelect.WasPressedThisFrame())GazeAction.PointerTarget(new Ray(viewer.transform.position,viewer.transform.forward))?.Press();
            chair.ComfortInputBlocked = MenuOpen || adjustingHeight || TransitionView.HistoryVisible;
            if (!ReferenceEquals(observed, GameState.Current))
            {
                if (observed != null) observed.Stats.OnStatChanged -= StatChanged;
                observed = GameState.Current; deltas.Clear();
                CollectionProgress.Current.ImportCompletedMemories(observed);
                if (observed != null) observed.Stats.OnStatChanged += StatChanged;
            }
            float strength = Mathf.Max(chair.ActualVelocity.magnitude / .8f, Mathf.Abs(chair.CommandedTurnSpeed) / Mathf.Max(1, Preferences.turnSpeed));
            float target = Preferences.vignette && chair.enabled && !MenuOpen ? Mathf.Clamp01(strength) * .65f : 0;
            vignetteImage.color = new Color(0, 0, 0, Mathf.MoveTowards(VignetteAlpha, target, Time.unscaledDeltaTime * 3));
            feedback.gameObject.SetActive(!MenuOpen && Time.unscaledTime < popupUntil);
            if (Time.unscaledTime >= popupUntil) deltas.Clear();
            captions.gameObject.SetActive(!MenuOpen && Time.unscaledTime < captionUntil);
            if(MenuOpen && !CollectionOpen && Time.unscaledTime<menuMessageUntil)settings.Status(menuMessage);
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
            else { Time.timeScale = previousTimeScale;if(collection!=null)collection.gameObject.SetActive(false); }
            menu.gameObject.SetActive(open); menuShade.gameObject.SetActive(open); launcher.gameObject.SetActive(!open);
            if(open) { Cursor.lockState=CursorLockMode.None;Cursor.visible=true; }
            TransitionView.ConsumeInput();
            chair.ComfortInputBlocked = open;
        }
        public void OpenCollection()
        {
            if(CollectionOpen || adjustingHeight)return;
            collectionFromSettings=MenuOpen;
            if(!MenuOpen)SetMenuOpen(true);
            if(!MenuOpen)return;
            if(collection==null)
            {
                var size=new Vector2(UI.CollectionPanel.Width,UI.CollectionPanel.Height);
                collection=Board("Collection",new Vector3(0,0,1.5f),size,160);
                collectionPanel=collection.gameObject.AddComponent<UI.CollectionPanel>();collectionPanel.Build(font,CloseCollection);
                UI.JournalUI.Adapt(collection,size,Vector2.one*.5f,Vector2.zero);
            }
            menu.gameObject.SetActive(false);
            collection.transform.SetParent(null,true);
            collection.transform.SetPositionAndRotation(viewer.transform.position+viewer.transform.forward*1.5f,viewer.transform.rotation);
            collection.gameObject.SetActive(true);collectionPanel.Refresh();TransitionView.ConsumeInput();
        }
        public void CloseCollection()
        {
            if(!CollectionOpen)return;
            collection.gameObject.SetActive(false);
            if(collectionFromSettings)menu.gameObject.SetActive(true);else SetMenuOpen(false);
            TransitionView.ConsumeInput();
        }
        public bool AllowsInterfaceAction(Transform target)
            => !MenuOpen || (CollectionOpen ? target.IsChildOf(collection.transform):target.IsChildOf(menu.transform));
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
            launcher = Board("Comfort launcher", new Vector3(-.48f, .34f, 1.5f), new Vector2(250, 42), 100);
            launcher.transform.SetParent(transform, false); launcher.transform.localPosition = new Vector3(-.55f, 1.05f, .9f);
            launcher.transform.localScale = Vector3.one * .001f;
            UI.InterfaceSkin.Button(launcher.transform, "설정", font, "설정", "settings-2", new Vector2(120,42), new Vector2(65,0), () => SetMenuOpen(true), 2, true, false, 22);
            launcherText = launcher.GetComponentInChildren<Text>();
            UI.InterfaceSkin.Button(launcher.transform,"도감",font,"도감",null,new Vector2(120,42),new Vector2(-65,0),OpenCollection,2,true,false,22);
            UI.JournalUI.Adapt(launcher, new Vector2(250,42), new Vector2(1,1), new Vector2(-16,-16));
            var menuSize=new Vector2(UI.GameSettingsPanel.Width,UI.GameSettingsPanel.Height);
            menuShade=Board("Settings dim background",new Vector3(0,0,1.7f),new Vector2(6000,6000),149);
            var shade=CorridorUI.Image(menuShade.transform,"Dim background",new Vector2(6000,6000),Vector2.zero,new Color(0,0,0,.6f));
            shade.material=overlayMaterial;
            UI.JournalUI.Adapt(menuShade,new Vector2(6000,6000),Vector2.one*.5f,Vector2.zero,true);
            menuShade.gameObject.SetActive(false);
            menu=Board("Comfort settings",new Vector3(0,0,1.5f),menuSize,150);
            settings=menu.gameObject.AddComponent<UI.GameSettingsPanel>();settings.Build(this,font);
            UI.InterfaceSkin.KeepInFront(menu.transform);UI.InterfaceSkin.KeepInFront(launcher.transform);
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
        public void SavePresentation()
        {
            Presentation.Save(preferencesKey+".presentation");AudioListener.volume=Presentation.masterVolume;
        }
        public void ResetComfort()
        {
            Preferences.snapTurn=true;Preferences.turnSpeed=30;Preferences.vignette=true;
            Preferences.Save(preferencesKey);chair.UseSnapTurn=true;chair.ComfortTurnSpeed=30;
            SetHeight(0);
        }

        void OnDestroy()
        {
            if (MenuOpen) Time.timeScale = previousTimeScale;
            if (Current == this) Current = null;
            if (observed != null) observed.Stats.OnStatChanged -= StatChanged;
            menuInput?.Dispose();menuSelect?.Dispose();
            foreach (var canvas in new[] { menu, collection, menuShade, launcher, feedback, captions, vignetteCanvas, fadeCanvas }) if (canvas != null) Destroy(canvas.gameObject);
            if (vignetteSprite != null) Destroy(vignetteSprite);
            if (vignetteTexture != null) Destroy(vignetteTexture);
        }
    }
}
