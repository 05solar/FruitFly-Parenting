using System;
using UnityEngine;

namespace FruitFlyParenting.UI
{
    [Serializable]
    public sealed class PresentationPreferences
    {
        public int version = 1;
        public int textSize = 1;
        public float dialogueOpacity = .95f;
        public float masterVolume = 1;
        public float mouseSensitivity = 1;
        public bool showControlHints = true;
        public int screenMode = -1; // -1 keeps the platform/launcher choice until explicitly changed.
        public int DialogueFontSize => new[] { 28, 32, 36 }[Mathf.Clamp(textSize, 0, 2)];
        public void Sanitize()
        {
            textSize = Mathf.Clamp(textSize, 0, 2);
            screenMode = Mathf.Clamp(screenMode, -1, 1);
            dialogueOpacity = Valid(dialogueOpacity, .95f, .75f, 1);
            masterVolume = Valid(masterVolume, 1, 0, 1);
            mouseSensitivity = Valid(mouseSensitivity, 1, .5f, 2);
        }
        static float Valid(float value, float fallback, float min, float max)
            => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
        public static PresentationPreferences Load(string key)
        {
            try
            {
                var value = JsonUtility.FromJson<PresentationPreferences>(PlayerPrefs.GetString(key, ""));
                if (value == null || value.version != 1) return new PresentationPreferences();
                value.Sanitize(); return value;
            }
            catch (ArgumentException) { return new PresentationPreferences(); }
        }
        public void Save(string key)
        { Sanitize(); PlayerPrefs.SetString(key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
    }
}
