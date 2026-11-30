using UnityEngine;
using UnityEngine.InputSystem;

namespace DarkCity.Core
{
    /// <summary>
    /// Polls keyboard, mouse and gamepad directly through the Input System package.
    /// No input asset required. Keyboard: WASD/arrows, Space handbrake, Shift nitro, F enter/exit,
    /// J/K light/heavy attack, L grab, Q dodge, Shift sprint, Space jump, R focus (slow-mo), 1-4 abilities. Gamepad: standard layout.
    /// </summary>
    public static class InputReader
    {
        /// <summary>Set by UI while a text field or menu has focus; gameplay input then reads as idle.</summary>
        public static bool Blocked;

        static Keyboard K => Blocked ? null : Keyboard.current;
        static Gamepad G => Blocked ? null : Gamepad.current;
        static Mouse M => Blocked ? null : Mouse.current;

        public static float Throttle
        {
            get
            {
                float v = 0f;
                if (K != null && (K.wKey.isPressed || K.upArrowKey.isPressed)) v = 1f;
                if (G != null) v = Mathf.Max(v, G.rightTrigger.ReadValue());
                return v;
            }
        }

        public static float Brake
        {
            get
            {
                float v = 0f;
                if (K != null && (K.sKey.isPressed || K.downArrowKey.isPressed)) v = 1f;
                if (G != null) v = Mathf.Max(v, G.leftTrigger.ReadValue());
                return v;
            }
        }

        public static float Steer
        {
            get
            {
                float v = 0f;
                if (K != null)
                {
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v -= 1f;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v += 1f;
                }
                if (G != null && Mathf.Abs(G.leftStick.x.ReadValue()) > Mathf.Abs(v)) v = G.leftStick.x.ReadValue();
                return Mathf.Clamp(v, -1f, 1f);
            }
        }

        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (K != null)
                {
                    if (K.wKey.isPressed) v.y += 1;
                    if (K.sKey.isPressed) v.y -= 1;
                    if (K.aKey.isPressed) v.x -= 1;
                    if (K.dKey.isPressed) v.x += 1;
                }
                if (G != null && G.leftStick.ReadValue().sqrMagnitude > v.sqrMagnitude) v = G.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                if (M != null) v += M.delta.ReadValue() * 0.1f;
                if (G != null) v += G.rightStick.ReadValue() * 3f;
                return v;
            }
        }

        public static bool Handbrake => (K != null && K.spaceKey.isPressed) || (G != null && G.buttonEast.isPressed);
        public static bool Nitro => (K != null && K.leftShiftKey.isPressed) || (G != null && G.buttonSouth.isPressed);
        public static bool Sprint => (K != null && K.leftShiftKey.isPressed) || (G != null && G.leftStickButton.isPressed);
        public static bool InteractPressed => (K != null && K.fKey.wasPressedThisFrame) || (G != null && G.buttonNorth.wasPressedThisFrame);
        public static bool LightAttackPressed => (K != null && K.jKey.wasPressedThisFrame) || (M != null && M.leftButton.wasPressedThisFrame) || (G != null && G.buttonWest.wasPressedThisFrame);
        public static bool HeavyAttackPressed => (K != null && K.kKey.wasPressedThisFrame) || (M != null && M.rightButton.wasPressedThisFrame) || (G != null && G.rightTrigger.wasPressedThisFrame);
        public static bool GrabPressed => (K != null && K.lKey.wasPressedThisFrame) || (G != null && G.rightShoulder.wasPressedThisFrame);
        public static bool DodgePressed => (K != null && K.qKey.wasPressedThisFrame) || (G != null && G.buttonEast.wasPressedThisFrame);
        public static bool JumpPressed => (K != null && K.spaceKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool CameraResetPressed => (K != null && K.cKey.wasPressedThisFrame) || (G != null && G.rightStickButton.wasPressedThisFrame);
        public static bool DrawWeaponPressed => (K != null && K.gKey.wasPressedThisFrame) || (G != null && G.dpad.down.wasPressedThisFrame);
        public static bool FireHeld => (M != null && M.leftButton.isPressed) || (G != null && G.rightTrigger.isPressed);
        public static bool AimHeld => (M != null && M.rightButton.isPressed) || (G != null && G.leftTrigger.isPressed);
        public static bool ReloadPressed => (K != null && K.tKey.wasPressedThisFrame) || (G != null && G.dpad.left.wasPressedThisFrame);

        public static bool FocusPressed => (K != null && K.rKey.wasPressedThisFrame) || (G != null && G.leftShoulder.wasPressedThisFrame);
        public static bool BlockHeld => (K != null && K.leftCtrlKey.isPressed) || (G != null && G.leftTrigger.isPressed);
        public static int AbilityPressed
        {
            get
            {
                if (K == null) return -1;
                if (K.digit1Key.wasPressedThisFrame) return 0;
                if (K.digit2Key.wasPressedThisFrame) return 1;
                if (K.digit3Key.wasPressedThisFrame) return 2;
                if (K.digit4Key.wasPressedThisFrame) return 3;
                return -1;
            }
        }
    }
}
