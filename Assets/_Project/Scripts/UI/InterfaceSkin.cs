using System;
using System.Collections.Generic;
using FruitFlyParenting.Ending;
using UnityEngine;
using UnityEngine.UI;

namespace FruitFlyParenting.UI
{
    // Shared narrative interface. Icons: Lucide, see StreamingAssets/Lucide-Attribution.txt.
    public static class InterfaceSkin
    {
        public static readonly Color Background = new Color32(20, 21, 24, 247);
        public static readonly Color Surface = new Color32(43, 45, 50, 255);
        public static readonly Color Foreground = new Color32(238, 238, 240, 255);
        public static readonly Color Secondary = new Color32(167, 170, 178, 255);
        public static readonly Color Accent = Foreground;
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        public static void KeepInFront(Transform root)
        {
            var material=Comfort.ComfortController.Current?.OverlayMaterial;
            if(material==null)return;
            foreach(var graphic in root.GetComponentsInChildren<Graphic>(true))graphic.material=material;
        }

        public static Image Panel(Transform parent, string name, Vector2 size, Vector2 at, bool inset = false)
            => JournalUI.Panel(parent, name, size, at, inset ? Surface : Background, 3);

        public static Text Label(Transform parent, string name, Font font, string value, Vector2 size, Vector2 at,
            int fontSize = 26, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
            => JournalUI.Text(parent, name, font, value, size, at, fontSize, color ?? Foreground, align);

        public static Image Icon(Transform parent, string asset, Vector2 at, float size = 30, Color? color = null)
        {
            if (!icons.TryGetValue(asset, out var sprite)) icons[asset] = sprite = Resources.Load<Sprite>("Interface/" + asset);
            var image = JournalUI.Rect(parent, "Lucide " + asset, Vector2.one * size, at).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = color ?? Accent; image.preserveAspect = true; image.raycastTarget = false;
            return image;
        }

        public static void Rule(Transform parent, Vector2 size, Vector2 at)
            => JournalUI.Panel(parent, "Divider", size, at, new Color32(80, 82, 88, 130), 0);

        public static GazeAction Button(Transform parent, string name, Font font, string label, string icon,
            Vector2 size, Vector2 at, Action action, float dwell = 2, bool paused = false, bool primary = false, int fontSize = 25)
        {
            var bg = JournalUI.Panel(parent, name, size, at, primary ? new Color32(68,71,78,255) : Surface, 3);
            Label(bg.transform, "Label", font, label, size - new Vector2(20, 8),
                Vector2.zero, fontSize, Foreground, TextAnchor.MiddleCenter);
            var button = bg.gameObject.AddComponent<GazeAction>(); button.Configure(action, bg, dwell, paused);
            return button;
        }
        public static GazeAction TextButton(Transform parent,string name,Font font,string label,Vector2 size,Vector2 at,Action action,bool dwell=true)
        {
            var rect=JournalUI.Rect(parent,name,size,at);
            Label(rect,"Label",font,label,size,Vector2.zero,21,Secondary,TextAnchor.MiddleRight);
            var button=rect.gameObject.AddComponent<GazeAction>();button.Configure(action,null,2,false,dwell);
            return button;
        }
    }
}
