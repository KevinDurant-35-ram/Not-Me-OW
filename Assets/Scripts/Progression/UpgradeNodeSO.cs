using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum UpgradeBranch { Root, Slapstick, Sonic, Boot }

    public enum UpgradeId
    {
        Root,              // spray bottle + heavy work boot (always owned)
        RubberMallet,      // 1A
        MegaSquash,        // 1B
        AirHorn,           // 2A
        EarRinger,         // 2B
        SpringLoadedSole,  // 3A
        PinballChaos       // 3B
    }

    /// <summary>
    /// One node of the between-shift upgrade tree (v7). Data only: the tree controller owns unlock state and the gameplay
    /// systems ask it (PainterGadgets for gadgets, BootKickController for boot perks, etc.).
    /// </summary>
    [CreateAssetMenu(menuName = "60s of Fun/Upgrade Node", fileName = "Upgrade")]
    public class UpgradeNodeSO : ScriptableObject
    {
        public UpgradeId id;
        public UpgradeBranch branch;
        [Range(0, 2)] public int tier;
        public UpgradeId requires = UpgradeId.Root;
        public string title;
        [Tooltip("1-4 word tag shown on the node (no sentences).")]
        public string tag;
        public string iconName;
        public Color accent = Color.white;

        public struct Def
        {
            public UpgradeId id; public UpgradeBranch branch; public int tier; public UpgradeId requires;
            public string title, tag, icon; public Color accent;
            public Def(UpgradeId i, UpgradeBranch b, int t, UpgradeId r, string ti, string tg, string ic, Color c)
            { id = i; branch = b; tier = t; requires = r; title = ti; tag = tg; icon = ic; accent = c; }
        }

        static readonly Color Vermilion = new Color32(0xE2, 0x4E, 0x2B, 0xFF);
        static readonly Color Mint = new Color32(0x34, 0xB8, 0x89, 0xFF);
        static readonly Color Mustard = new Color32(0xF3, 0xB7, 0x0A, 0xFF);

        public static readonly Def[] Definitions =
        {
            new Def(UpgradeId.Root, UpgradeBranch.Root, 0, UpgradeId.Root, "SPRAY + STICK", "STARTER KIT", "v_spray", Mint),
            new Def(UpgradeId.RubberMallet, UpgradeBranch.Slapstick, 1, UpgradeId.Root, "RUBBER MALLET", "BONK + FLAT STUN", "v_mallet", Vermilion),
            new Def(UpgradeId.MegaSquash, UpgradeBranch.Slapstick, 2, UpgradeId.RubberMallet, "MEGA-SQUASH", "WIDER SHOCKWAVE", "v_squash", Vermilion),
            new Def(UpgradeId.AirHorn, UpgradeBranch.Sonic, 1, UpgradeId.Root, "AIR HORN", "SONIC PANIC WAVE", "v_horn", Mustard),
            new Def(UpgradeId.EarRinger, UpgradeBranch.Sonic, 2, UpgradeId.AirHorn, "EAR-RINGER", "LONGER DIZZY", "v_ring", Mustard),
            new Def(UpgradeId.SpringLoadedSole, UpgradeBranch.Boot, 1, UpgradeId.Root, "CARBON SHAFT", "-30% SLAP COOLDOWN", "v_spring", Mint),
            new Def(UpgradeId.PinballChaos, UpgradeBranch.Boot, 2, UpgradeId.SpringLoadedSole, "PINBALL CHAOS", "RICOCHET + AUTO-DUNK", "v_pinball", Mint),
        };

        public void Apply(Def d)
        {
            id = d.id; branch = d.branch; tier = d.tier; requires = d.requires;
            title = d.title; tag = d.tag; iconName = d.icon; accent = d.accent; name = "Upgrade_" + d.id;
        }

        public static List<UpgradeNodeSO> CreateRuntimeDefaults()
        {
            var list = new List<UpgradeNodeSO>();
            foreach (var d in Definitions)
            {
                var n = CreateInstance<UpgradeNodeSO>();
                n.Apply(d);
                list.Add(n);
            }
            return list;
        }
    }
}
