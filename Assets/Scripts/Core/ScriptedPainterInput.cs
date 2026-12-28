using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Scripted Painter intent (trailers, replays, bots): whoever drives it writes <see cref="Next"/> every frame; the
    /// Painter reads it once per frame. One-shot presses are cleared after they are read.
    /// </summary>
    public class ScriptedPainterInput : MonoBehaviour, IPainterCommandSource
    {
        public PainterCommands Next;

        public PainterCommands Read()
        {
            var c = Next;
            Next.primaryPressed = false; Next.secondaryPressed = false; Next.interactPressed = false; Next.jumpPressed = false;
            Next.pausePressed = false; Next.rematchPressed = false; Next.continuePressed = false;
            Next.leftSlot = 0; Next.toolSlot = 0; Next.draftPick = 0; Next.scroll = 0f; Next.kickPressed = false; Next.gadgetSwapPressed = false;
            return c;
        }
    }
}
