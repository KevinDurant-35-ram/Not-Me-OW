using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SixtyFun.Cats
{
    /// <summary>One frame of one player's wishes.</summary>
    public struct CatCommands
    {
        public Vector2 move, look;                 // look: degrees this frame
        public bool jump, pawHeld, pawPressed, useHeld, usePressed, meow, innocent, pause, confirm;      // paw = claws only, use = everything a paw takes, shoves or pulls
    }

    public interface ICatInput
    {
        CatCommands Read();
        /// <summary>Key caption for hints ("ЛКМ", "X", "Shift").</summary>
        string Key(CatAction a);
        string DeviceName { get; }
        bool Connected { get; }
        bool HasLook { get; }
    }

    public enum CatAction { Jump, Paw, Meow, Innocent, Pause, Confirm, Use }

    /// <summary>Keyboard + mouse, left hand on WASD.</summary>
    public class KeyboardMouseInput : ICatInput
    {
        public string DeviceName => Loc.T("Клавиатура и мышь");
        public bool Connected => Keyboard.current != null && Mouse.current != null;
        public bool HasLook => true;
        public string Key(CatAction a) => Loc.T(a switch { CatAction.Jump => "Пробел", CatAction.Paw => "ЛКМ", CatAction.Use => "E", CatAction.Meow => "Q", CatAction.Innocent => "C", CatAction.Pause => "Esc", _ => "Пробел" });
        public CatCommands Read()
        {
            var c = new CatCommands(); var k = Keyboard.current; var m = Mouse.current;
            if (k == null || m == null) return c;
            c.move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            c.look = m.delta.ReadValue() * (SettingsManager.Instance != null ? SettingsManager.Instance.mouseSensitivity : 0.12f);
            c.jump = k.spaceKey.wasPressedThisFrame; c.confirm = c.jump;
            c.pawHeld = m.leftButton.isPressed; c.pawPressed = m.leftButton.wasPressedThisFrame;
            c.useHeld = k.eKey.isPressed || m.rightButton.isPressed; c.usePressed = k.eKey.wasPressedThisFrame || m.rightButton.wasPressedThisFrame;
            c.meow = k.qKey.wasPressedThisFrame; c.innocent = k.cKey.isPressed || k.leftCtrlKey.isPressed;
            c.pause = k.escapeKey.wasPressedThisFrame;
            return c;
        }
    }

    /// <summary>Spare layout for a second player without a gamepad: arrows, the camera follows by itself.</summary>
    public class ArrowsInput : ICatInput
    {
        public string DeviceName => Loc.T("Стрелки");
        public bool Connected => Keyboard.current != null;
        public bool HasLook => false;
        public string Key(CatAction a) => Loc.T(a switch { CatAction.Jump => "Пр. Ctrl", CatAction.Paw => "Пр. Shift", CatAction.Use => ",", CatAction.Meow => "/", CatAction.Innocent => ".", CatAction.Pause => "Esc", _ => "Enter" });
        public CatCommands Read()
        {
            var c = new CatCommands(); var k = Keyboard.current;
            if (k == null) return c;
            c.move = new Vector2((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0), (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0));
            c.jump = k.rightCtrlKey.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame;
            c.pawHeld = k.rightShiftKey.isPressed || k.numpad1Key.isPressed; c.pawPressed = k.rightShiftKey.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame;
            c.useHeld = k.commaKey.isPressed || k.numpad5Key.isPressed; c.usePressed = k.commaKey.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame;
            c.meow = k.slashKey.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame; c.innocent = k.periodKey.isPressed || k.numpad3Key.isPressed;
            c.confirm = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;
            return c;
        }
    }

    public class GamepadInput : ICatInput
    {
        public readonly Gamepad pad;
        public GamepadInput(Gamepad p) { pad = p; }
        public string DeviceName => Loc.T("Геймпад");
        public bool Connected => pad != null && pad.added;
        public bool HasLook => true;
        static bool Sony(Gamepad p) => p is UnityEngine.InputSystem.DualShock.DualShockGamepad;
        public string Key(CatAction a)
        {
            bool s = Sony(pad);
            return Loc.T(a switch { CatAction.Jump => s ? "X" : "A", CatAction.Paw => s ? "Квадрат" : "X", CatAction.Use => s ? "Треугольник" : "Y", CatAction.Meow => s ? "Круг" : "B", CatAction.Innocent => s ? "L2" : "LT", CatAction.Pause => s ? "Options" : "Start", _ => s ? "X" : "A" });
        }
        static Vector2 Dead(Vector2 v) { float m = v.magnitude; return m < 0.18f ? Vector2.zero : v / m * Mathf.InverseLerp(0.18f, 0.95f, m); }
        public CatCommands Read()
        {
            var c = new CatCommands();
            if (!Connected) return c;
            c.move = Dead(pad.leftStick.ReadValue());
            if (pad.dpad.ReadValue().sqrMagnitude > 0.1f) c.move = pad.dpad.ReadValue();
            Vector2 l = Dead(pad.rightStick.ReadValue());
            c.look = new Vector2(l.x * Mathf.Abs(l.x) * 0.5f + l.x * 0.5f, (l.y * Mathf.Abs(l.y) * 0.5f + l.y * 0.5f) * 0.6f) * 230f * Time.unscaledDeltaTime;
            c.jump = pad.buttonSouth.wasPressedThisFrame; c.confirm = c.jump || pad.startButton.wasPressedThisFrame;
            c.pawHeld = pad.buttonWest.isPressed || pad.rightTrigger.isPressed; c.pawPressed = pad.buttonWest.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame;
            c.useHeld = pad.buttonNorth.isPressed || pad.rightShoulder.isPressed; c.usePressed = pad.buttonNorth.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame;
            c.meow = pad.buttonEast.wasPressedThisFrame;
            c.innocent = pad.leftTrigger.isPressed || pad.leftShoulder.isPressed;
            c.pause = pad.startButton.wasPressedThisFrame;
            return c;
        }
    }

    /// <summary>Join screen: the first press on a free device claims the next slot.</summary>
    public static class CatDevices
    {
        static readonly KeyboardMouseInput kbm = new KeyboardMouseInput();
        static readonly ArrowsInput arrows = new ArrowsInput();
        /// <summary>The one keyboard-and-mouse player there can be (the menu brings him along).</summary>
        public static ICatInput KeyboardMouse => kbm;

        public static ICatInput PollJoin(IReadOnlyList<ICatInput> taken)
        {
            if (!Has(taken, kbm) && kbm.Connected && (Keyboard.current.spaceKey.wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame)) return kbm;
            if (!Has(taken, arrows) && arrows.Connected && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)) return arrows;
            foreach (var p in Gamepad.all)
            {
                bool used = false;
                foreach (var t in taken) if (t is GamepadInput g && g.pad == p) used = true;
                if (!used && (p.buttonSouth.wasPressedThisFrame || p.startButton.wasPressedThisFrame)) return new GamepadInput(p);
            }
            return null;
        }

        static bool Has(IReadOnlyList<ICatInput> l, ICatInput x) { foreach (var i in l) if (i == x) return true; return false; }
    }
}
