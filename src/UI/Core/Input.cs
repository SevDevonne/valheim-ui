using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValeriusUI
{
    public static partial class UI
    {
        // Consumers opt in to input guards and dispose their registration on shutdown.
        private sealed class InputRegistration : IDisposable
        {
            internal Func<bool> Open, GuardCamera;
            internal Action Close;
            public void Dispose() => InputWindows.Remove(this);
        }

        private static readonly List<InputRegistration> InputWindows = new List<InputRegistration>();

        public static IDisposable RegisterWindowInput(Func<bool> isOpen, Func<bool> guardCamera, Action close)
        {
            if (isOpen == null)
                throw new ArgumentNullException(nameof(isOpen));
            if (close == null)
                throw new ArgumentNullException(nameof(close));
            var registration = new InputRegistration { Open = isOpen, GuardCamera = guardCamera ?? isOpen, Close = close };
            InputWindows.Add(registration);
            return registration;
        }

        internal static bool WindowOpen => InputWindows.Any(window => window.Open());
        internal static bool WindowCameraGuarded => InputWindows.Any(window => window.GuardCamera());
        internal static void CloseActiveWindow() => InputWindows.LastOrDefault(window => window.Open())?.Close();

        public static bool IsInteracting(GameObject root)
        {
            if (UnityEngine.Input.GetMouseButton(0))
                return true;
            GameObject selected = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            if (root == null || selected == null || !selected.transform.IsChildOf(root.transform))
                return false;
            return selected.GetComponent<UnityEngine.UI.InputField>()?.isFocused == true;
        }

        private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    }
    [HarmonyPatch(typeof(Player), "TakeInput")]
    internal static class WindowInputGuard
    {
        [HarmonyPostfix]
        private static void Postfix(ref bool __result)
        {
            if (UI.WindowOpen)
                __result = false;
        }
    }

    // Allow movement but disable mouse look while a consumer requests a camera guard.
    [HarmonyPatch(typeof(PlayerController), "TakeInput", new Type[] { typeof(bool) })]
    internal static class WindowLookGuard
    {
        [HarmonyPostfix]
        private static void Postfix(bool look, ref bool __result)
        {
            if (look && UI.WindowCameraGuarded)
            {

                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(GameCamera), "UpdateCamera", new Type[] { typeof(float) })]
    internal static class WindowCameraGuard
    {
        [HarmonyPrefix]
        private static bool Prefix(float dt, ref float ___m_shakeIntensity)
        {
            if (!UI.WindowCameraGuarded)
            {

                return true;
            }
            // Keep camera shake timers running to avoid queued shake when closing.

            ___m_shakeIntensity = Mathf.Max(0f, ___m_shakeIntensity - dt);
            return false;
        }
    }

    // Avoid fighting the game’s mouse capture each frame.
    [HarmonyPatch(typeof(GameCamera), "UpdateMouseCapture")]
    internal static class WindowCursorGuard
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (!UI.WindowOpen)
            {

                return true;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return false;
        }
    }

    // Escape closes the menu without opening the pause menu.
    [HarmonyPatch(typeof(Menu), "Update")]
    internal static class WindowEscapeGuard
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (!UI.WindowOpen)
            {

                return true;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {

                UI.CloseActiveWindow();
            }

            return false;
        }
    }
}
