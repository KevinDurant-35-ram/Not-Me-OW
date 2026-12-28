using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 between-shift progression: a 3-branch tree replaces the painter's card draft.
    ///  Root (owned from the start): Water Spray Bottle + Heavy Work Boot.
    ///  Branch 1 Heavy Slapstick: 1A Rubber Mallet -> 1B Mega-Squash
    ///  Branch 2 Sonic Panic:     2A Air Horn      -> 2B Ear-Ringer
    ///  Branch 3 Boot &amp; Hustle:  3A Spring Sole   -> 3B Pinball Chaos
    /// One node per intermission (3 picks in a 4-shift week, so every run commits to a different build).
    /// Full match resets go back to the root. Gameplay asks <see cref="Has"/> every time (nothing caches it).
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public class UpgradeTreeController : MonoBehaviour, IRoundResettable
    {
        public static UpgradeTreeController Instance { get; private set; }

        public List<UpgradeNodeSO> nodes = new List<UpgradeNodeSO>();

        public event Action<UpgradeNodeSO> Unlocked;
        public int PicksMade { get; private set; }
        public UpgradeNodeSO LastUnlocked { get; private set; }

        readonly HashSet<UpgradeId> owned = new HashSet<UpgradeId> { UpgradeId.Root };

        void Awake()
        {
            Instance = this;
            if (nodes == null || nodes.Count == 0) nodes = UpgradeNodeSO.CreateRuntimeDefaults();
        }

        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        public void ResetForRound(bool full) { if (full) ResetTree(); }

        public void ResetTree()
        {
            owned.Clear();
            owned.Add(UpgradeId.Root);
            PicksMade = 0;
            LastUnlocked = null;
        }

        /// <summary>Static query that is safe without a tree (old scenes): only the root kit is owned.</summary>
        public static bool Owned(UpgradeId id) => Instance != null ? Instance.Has(id) : id == UpgradeId.Root;

        public bool Has(UpgradeId id) => owned.Contains(id);

        public UpgradeNodeSO Node(UpgradeId id)
        {
            foreach (var n in nodes) if (n != null && n.id == id) return n;
            return null;
        }

        public bool IsAvailable(UpgradeNodeSO n) => n != null && n.id != UpgradeId.Root && !Has(n.id) && Has(n.requires);

        /// <summary>The next node of every branch that is still open (at most one per branch).</summary>
        public List<UpgradeNodeSO> Available()
        {
            var list = new List<UpgradeNodeSO>(3);
            foreach (var n in nodes) if (IsAvailable(n)) list.Add(n);
            list.Sort((a, b) => a.branch.CompareTo(b.branch));
            return list;
        }

        public enum NodeState { Locked, Available, Unlocked }

        public NodeState StateOf(UpgradeNodeSO n) => n == null ? NodeState.Locked : Has(n.id) ? NodeState.Unlocked : IsAvailable(n) ? NodeState.Available : NodeState.Locked;

        public bool Unlock(UpgradeId id)
        {
            var n = Node(id);
            if (n == null || !IsAvailable(n)) return false;
            owned.Add(id);
            PicksMade++;
            LastUnlocked = n;
            Unlocked?.Invoke(n);
            var painter = MatchStateController.Instance != null ? MatchStateController.Instance.painter : null;
            var gadgets = painter != null ? painter.GetComponent<PainterGadgets>() : null;
            if (gadgets != null)
            {
                if (id == UpgradeId.RubberMallet) gadgets.Select(LeftItem.Mallet);
                else if (id == UpgradeId.AirHorn) gadgets.Select(LeftItem.AirHorn);
            }
            return true;
        }

        /// <summary>Training / debug: both gadget unlocks (the tutorial teaches the mallet).</summary>
        public void GrantTrainingKit()
        {
            owned.Add(UpgradeId.RubberMallet);
            owned.Add(UpgradeId.AirHorn);
        }

        public void UnlockAll() { foreach (var n in nodes) if (n != null) owned.Add(n.id); }

        // ---- perk helpers (read by gameplay)
        public static float BootCooldown
        {
            get
            {
                var b = MatchStateController.Balance;
                return b.bootCooldown * (Owned(UpgradeId.SpringLoadedSole) ? b.springSoleCooldownMul : 1f);
            }
        }
        public static float BootLaunchMultiplier => Owned(UpgradeId.SpringLoadedSole) ? MatchStateController.Balance.springSoleLaunchMul : 1f;
        public static int BootRicochets => Owned(UpgradeId.PinballChaos) ? MatchStateController.Balance.pinballRicochets : MatchStateController.Balance.bootRicochets;
        public static bool PinballChaos => Owned(UpgradeId.PinballChaos);
        public static bool MegaSquash => Owned(UpgradeId.MegaSquash);
        public static bool EarRinger => Owned(UpgradeId.EarRinger);
    }
}
