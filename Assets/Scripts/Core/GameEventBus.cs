using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>v9 tone pass: the soup pot became a LaundryBasket, the toilet a linen Closet; BootKick is the mop-stick slap shot.</summary>
    public enum DisposalMethod { LaundryBasket, WashingMachine, Fridge, Closet, Chandelier, FrontDoorPunt, WindowYeet, ScruffShake, BootKick, CatShake }

    public struct PhaseChangedEvent { public MatchPhase phase; }
    public struct RoundStartedEvent { public int round, total; }
    public struct RoundEndedEvent { public int round; public float percent; public bool passed; }
    public struct ShiftEndedEvent { public float average; public bool passed; }
    public struct ZoneCompletedEvent { public RenovationZone zone; }
    public struct ZoneSabotagedEvent { public RenovationZone zone; public PestKind by; }
    public struct PestDisposedEvent { public PestBaseAI pest; public DisposalMethod method; public string label; public float ko; public Vector3 position; public bool trickShot; }
    public struct ComboEvent { public int count; public string label; }
    public struct BannerEvent { public string text; public Color color; public float size; }
    public struct BlackoutEvent { public bool active; }
    public struct CardDraftedEvent { public ModifierCardSO painterCard, pestCard; public UpgradeNodeSO upgrade; }
    public struct PromptEvent { public string text; public float holdProgress; }
    public struct PaintAssistEvent { public RenovationZone zone; public PestBaseAI pest; }
    public struct SupplyStateEvent { public bool chewed; }
    public struct DraftStartedEvent { public CardDraftController draft; public int nextRound; }
    /// <summary>Floating world-space callout ("+2%", "BONK!", "NAILED!") drawn by the HUD at a world position.</summary>
    public struct PopupEvent { public Vector3 position; public string text; public Color color; public float size; }
    public enum RaidState { Calm, Warning, Raid }
    /// <summary>Raid lifecycle: warning (who + where), start, end (repelled = raider dunked / punted / KO, or it got away).</summary>
    public struct RaidEvent { public RaidState state; public PestBaseAI raider; public RoomId room; public RenovationZone zone; public bool ended, repelled; }
    /// <summary>v7.5 raid payoff: Full = finisher (100% of the raid's damage undone), Half = vertical shake (50%), Lost = timed out.</summary>
    public enum RaidOutcome { Full, Half, Lost }
    /// <summary>v7.5: how a raid ended and how much apartment progress (0..1 of the whole flat) came back / stayed lost.</summary>
    // D2 cost read-outs: warnToResolved / raidToResolved = seconds from the telegraph / raid start to the end; engaged =
    // seconds from the first time the raider was stopped (stun, trap, glue, hands...) to the end (-1 = never stopped);
    // method = how it ended (DisposalMethod name, "Timeout" or "Scripted").
    public struct RaidResolvedEvent
    {
        public PestBaseAI raider; public RoomId room; public RaidOutcome outcome; public float percent;
        public RaidVariant variant; public string method; public float warnToResolved, raidToResolved, engaged;
    }
    /// <summary>v7.5: every zone of a room that started dirty is now 100% (first time this shift).</summary>
    public struct RoomCompletedEvent { public RoomId room; public Vector3 position; }

    /// <summary>Allocation-free-at-steady-state typed pub/sub. Centralises cross-system reactions (UI, audio, stats, net replication).</summary>
    public static class GameEventBus
    {
        static readonly Dictionary<Type, Delegate> map = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler)
        {
            map.TryGetValue(typeof(T), out var d);
            map[typeof(T)] = Delegate.Combine(d, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (!map.TryGetValue(typeof(T), out var d)) return;
            d = Delegate.Remove(d, handler);
            if (d == null) map.Remove(typeof(T)); else map[typeof(T)] = d;
        }

        public static void Publish<T>(T evt)
        {
            if (map.TryGetValue(typeof(T), out var d))
            {
                var a = d as Action<T>;
                try { a?.Invoke(evt); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        public static void ClearAll() => map.Clear();

        public static void Banner(string text, Color color, float size = 1f) =>
            Publish(new BannerEvent { text = text, color = color, size = size });

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => map.Clear();
    }
}
