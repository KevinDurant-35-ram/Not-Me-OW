using UnityEngine;
using UnityEngine.InputSystem;

namespace SixtyFun
{
    /// <summary>One frame of Painter intent. Local input, bots, replays or a netcode transport can all produce it.</summary>
    public struct PainterCommands
    {
        public Vector2 move;
        public Vector2 look;
        public bool sprint, jumpPressed;
        public bool primaryHeld, primaryPressed;
        public bool secondaryHeld, secondaryPressed;
        public bool interactHeld, interactPressed;
        public bool vacuumHeld;
        public int toolSlot;          // 0 = none, 1 = renovation, 2 = spray
        public bool pausePressed, rematchPressed, continuePressed;
        public int draftPick;         // 0 none, 1..3
        public int leftSlot;          // 0 none, 2..6 = spray, mallet, air horn, net launcher, laser
        public float scroll;          // mouse wheel (cycles the left-hand gadget)
        public bool kickPressed;      // v7: F / middle mouse = Heavy Work Boot kick
        public bool gadgetSwapPressed;// v7: Q = next unlocked gadget
    }

    public interface IPainterCommandSource
    {
        PainterCommands Read();
    }

    public enum PestIntentType { Idle, MoveTo, Sabotage, Bait, ChewSupply, PeckWindow, Taunt, Flee, Perch }

    public struct PestIntent
    {
        public PestIntentType type;
        public Vector3 destination;
        public RenovationZone zone;
        public Object target;
    }

    /// <summary>Pest brains (AI coordinator today, remote friends tomorrow) only ever emit intents.</summary>
    public interface IPestCommandSource
    {
        PestIntent GetIntent(PestBaseAI pest);
    }

}
