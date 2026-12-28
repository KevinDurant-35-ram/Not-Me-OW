using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SixtyFun
{
    /// <summary>Local keyboard/mouse Painter input via the Input System devices (project uses Input System only).</summary>
    public class LocalPainterInput : MonoBehaviour, IPainterCommandSource
    {
        public bool enabledForGameplay = true;

        public PainterCommands Read()
        {
            var c = new PainterCommands();
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k != null)
            {
                float x = (k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0);
                float y = (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0);
                c.move = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
                c.sprint = k.leftShiftKey.isPressed;
                c.jumpPressed = k.spaceKey.wasPressedThisFrame;
                c.interactHeld = k.eKey.isPressed;
                c.interactPressed = k.eKey.wasPressedThisFrame;
                c.vacuumHeld = k.vKey.isPressed;
                c.kickPressed = k.fKey.wasPressedThisFrame;
                c.gadgetSwapPressed = k.qKey.wasPressedThisFrame;
                c.pausePressed = k.escapeKey.wasPressedThisFrame;
                c.rematchPressed = k.rKey.wasPressedThisFrame;
                c.continuePressed = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
                if (k.digit1Key.wasPressedThisFrame) { c.toolSlot = 1; c.draftPick = 1; }
                if (k.digit2Key.wasPressedThisFrame) { c.toolSlot = 2; c.draftPick = 2; c.leftSlot = 2; }
                if (k.digit3Key.wasPressedThisFrame) { c.draftPick = 3; c.leftSlot = 3; }
                if (k.digit4Key.wasPressedThisFrame) c.leftSlot = 4;
                if (k.digit5Key.wasPressedThisFrame) c.leftSlot = 5;
                if (k.digit6Key.wasPressedThisFrame) c.leftSlot = 6;
            }
            if (m != null)
            {
                c.look = m.delta.ReadValue();
                c.primaryHeld = m.leftButton.isPressed;
                c.primaryPressed = m.leftButton.wasPressedThisFrame;
                c.secondaryHeld = m.rightButton.isPressed;
                c.secondaryPressed = m.rightButton.wasPressedThisFrame;
                c.scroll = m.scroll.ReadValue().y;
                c.kickPressed |= m.middleButton.wasPressedThisFrame;
            }
            if (!enabledForGameplay) { c.move = Vector2.zero; c.look = Vector2.zero; }
            return c;
        }
    }
}
