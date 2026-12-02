using System.Linq;
using FruitFlyParenting.Ending;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FruitFlyParenting.UI
{
    // The same visible controls support mouse, keyboard and gaze; no hidden alternate menu.
    public sealed class InterfaceNavigation : MonoBehaviour
    {
        GazeAction focused;
        public GazeAction Focused => focused;
        void OnDisable() { Focus(null); }
        public void Focus(GazeAction next)
        { if (focused != null) focused.SetNavigationFocus(false); focused = next; if (focused != null) focused.SetNavigationFocus(true); }
        void Update()
        {
            if (!(Application.isFocused || Application.isBatchMode)) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            var buttons = GetComponentsInChildren<GazeAction>().Where(b => b.Interactable).ToArray();
            if (buttons.Length == 0) return;
            bool back = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                int index = System.Array.IndexOf(buttons, focused);
                Focus(buttons[index<0 ? (back ? buttons.Length-1:0):(index + (back ? buttons.Length - 1 : 1)) % buttons.Length]);
            }
            Vector2 direction = keyboard.upArrowKey.wasPressedThisFrame ? Vector2.up : keyboard.downArrowKey.wasPressedThisFrame ? Vector2.down :
                keyboard.leftArrowKey.wasPressedThisFrame ? Vector2.left : keyboard.rightArrowKey.wasPressedThisFrame ? Vector2.right : Vector2.zero;
            if (direction != Vector2.zero)
            {
                if (focused == null || !focused.isActiveAndEnabled) Focus(buttons[0]);
                else
                {
                    var origin = transform.InverseTransformPoint(focused.transform.position);
                    var next = buttons.Where(b => b != focused).Select(b => new { Button = b, Delta = (Vector2)(transform.InverseTransformPoint(b.transform.position) - origin) })
                        .Where(p => Vector2.Dot(p.Delta, direction) > 1)
                        .OrderBy(p => p.Delta.magnitude + Mathf.Abs(p.Delta.x * direction.y - p.Delta.y * direction.x) * 3).FirstOrDefault();
                    if (next != null) Focus(next.Button);
                }
            }
            if (focused != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)) focused.Press();
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4) Focus(null);
        }
    }
}
