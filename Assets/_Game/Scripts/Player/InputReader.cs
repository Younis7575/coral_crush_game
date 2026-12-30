using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace EndlessRunner
{
    /// <summary>Turns touch swipes and keys into <see cref="PlayerCommand"/> events.</summary>
    public sealed class InputReader : MonoBehaviour
    {
        [SerializeField] private GameplayConfig config;
        private Vector2 start; private bool tracking, consumed; private float lastTap = -1f;

        public event Action<PlayerCommand> Command;
        public event Action JumpReleased;
        /// <summary>Android back button or Escape.</summary>
        public event Action Back;

        /// <summary>Classifies a drag. Returns None below the threshold. Public for tests.</summary>
        public static PlayerCommand Classify(Vector2 delta, float threshold)
        {
            if (delta.sqrMagnitude < threshold * threshold) return PlayerCommand.None;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y)) return delta.x < 0f ? PlayerCommand.Left : PlayerCommand.Right;
            return delta.y > 0f ? PlayerCommand.Jump : PlayerCommand.Slide;
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.escapeKey.wasPressedThisFrame) Back?.Invoke();
                if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) Send(PlayerCommand.Left);
                if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) Send(PlayerCommand.Right);
                if (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Send(PlayerCommand.Jump);
                if (k.wKey.wasReleasedThisFrame || k.upArrowKey.wasReleasedThisFrame || k.spaceKey.wasReleasedThisFrame) JumpReleased?.Invoke();
                if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) Send(PlayerCommand.Slide);
                if (k.hKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) Send(PlayerCommand.Hoverboard);
            }
            if (Touchscreen.current != null) Track(Touchscreen.current.primaryTouch.press, Touchscreen.current.primaryTouch.position.ReadValue());
            else if (Mouse.current != null) Track(Mouse.current.leftButton, Mouse.current.position.ReadValue());
        }

        private void Track(ButtonControl press, Vector2 pos)
        {
            if (press.wasPressedThisFrame) { start = pos; tracking = EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(); consumed = false; }
            if (!tracking) return;
            if (press.isPressed && !consumed)
            {
                // Fire as soon as the threshold is crossed, not on release, so controls feel immediate.
                var c = Classify(pos - start, config.swipeThreshold * Mathf.Min(Screen.width, Screen.height));
                if (c != PlayerCommand.None) { consumed = true; Send(c); }
            }
            if (press.wasReleasedThisFrame)
            {
                tracking = false; if (consumed) return;
                if (Time.unscaledTime - lastTap < config.doubleTapTime) { lastTap = -1f; Send(PlayerCommand.Hoverboard); }
                else lastTap = Time.unscaledTime;
            }
        }

        /// <summary>Injects a command, as the keyboard and touch paths do.</summary>
        public void Send(PlayerCommand c) => Command?.Invoke(c);
    }
}
