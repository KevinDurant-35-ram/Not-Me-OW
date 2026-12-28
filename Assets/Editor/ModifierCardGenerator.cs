using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Idempotently writes the 11 ModifierCardSO assets (6 Painter upgrades + 5 Pest chaos cards) and the balance config.</summary>
    public static class ModifierCardGenerator
    {
        public const string CardDir = "Assets/Data/Cards";
        public const string BalancePath = "Assets/Data/GameBalanceConfig.asset";

        [MenuItem("Tools/60s of Fun/Generate Modifier Cards", priority = 31)]
        public static void GenerateMenu()
        {
            var lib = AssetDatabase.LoadAssetAtPath<UiSpriteLibrary>(UiForge.LibraryPath);
            var cards = Generate(lib);
            Debug.Log("[60s] Generated " + cards.Count + " modifier cards in " + CardDir);
        }

        public static List<ModifierCardSO> Generate(UiSpriteLibrary lib)
        {
            Directory.CreateDirectory(CardDir);
            var list = new List<ModifierCardSO>();
            foreach (var d in ModifierCardSO.Definitions)
            {
                string p = CardDir + "/Card_" + d.id + ".asset";
                var c = AssetDatabase.LoadAssetAtPath<ModifierCardSO>(p);
                if (c == null)
                {
                    c = ScriptableObject.CreateInstance<ModifierCardSO>();
                    c.Apply(d);
                    AssetDatabase.CreateAsset(c, p);
                }
                c.Apply(d);
                c.icon = lib != null ? lib.Get(d.icon) : null;
                EditorUtility.SetDirty(c);
                list.Add(c);
            }
            AssetDatabase.SaveAssets();
            return list;
        }

        public const string UpgradeDir = "Assets/Data/Upgrades";

        /// <summary>v7: idempotently writes the 7 UpgradeNodeSO assets of the between-shift upgrade tree.</summary>
        public static List<UpgradeNodeSO> EnsureUpgradeNodes()
        {
            Directory.CreateDirectory(UpgradeDir);
            var list = new List<UpgradeNodeSO>();
            foreach (var d in UpgradeNodeSO.Definitions)
            {
                string p = UpgradeDir + "/Upgrade_" + d.id + ".asset";
                var n = AssetDatabase.LoadAssetAtPath<UpgradeNodeSO>(p);
                if (n == null)
                {
                    n = ScriptableObject.CreateInstance<UpgradeNodeSO>();
                    n.Apply(d);
                    AssetDatabase.CreateAsset(n, p);
                }
                n.Apply(d);
                EditorUtility.SetDirty(n);
                list.Add(n);
            }
            AssetDatabase.SaveAssets();
            return list;
        }

        /// <summary>Creates the balance asset from the spec defaults if missing (existing designer tuning is preserved).</summary>
        public static GameBalanceConfig EnsureBalance()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BalancePath));
            var b = AssetDatabase.LoadAssetAtPath<GameBalanceConfig>(BalancePath);
            if (b == null)
            {
                b = ScriptableObject.CreateInstance<GameBalanceConfig>();
                b.configVersion = 8;
                AssetDatabase.CreateAsset(b, BalancePath);
                AssetDatabase.SaveAssets();
            }
            if (b.configVersion < 3)
            {
                // v3 migration: whole-wall multi-stage zones changed the meaning of the bazooka blast value
                b.bazookaShotProgress = 0.3f;
                b.configVersion = 3;
                EditorUtility.SetDirty(b);
                AssetDatabase.SaveAssets();
            }
            if (b.configVersion < 5)
            {
                // v5: faster renovation (stage times ~35% shorter) + raid cadence fields (defaults come from the class)
                b.wallpaperBaseSeconds = 1.4f; b.wallpaperHangSeconds = 1.7f; b.wallPaintSeconds = 1.7f;
                b.floorVarnishSeconds = 1.4f; b.tileMopSeconds = 1.9f; b.puttySeconds = 0.3f;
                b.raidIntervalSeconds = 20f; b.firstRaidDelay = 7f; b.raidWarningSeconds = 3f; b.raidDurationSeconds = 12f;
                b.configVersion = 5;
            }
            if (b.configVersion < 6)
            {
                b.bazookaShotProgress = 0.36f; // keeps the blast >= 2x a roller pass now that rolling is faster
                b.configVersion = 6;
                EditorUtility.SetDirty(b);
                AssetDatabase.SaveAssets();
            }
            if (b.configVersion < 7)
            {
                // v6 "chaos + simple": one-stage work, escalating chaos director, snappier telegraphs (new fields come from the class)
                b.firstRaidDelay = 4f; b.raidWarningSeconds = 2.2f; b.raidDurationSeconds = 9f;
                b.simpleWork = true; b.simpleWallSeconds = 2.6f; b.simpleFloorSeconds = 2.3f;
                b.chaosIntervalStart = 11f; b.chaosIntervalEnd = 6f; b.chaosRushAfterSeconds = 22f; b.finalRushAtRemaining = 18f;
                b.chaosBreatherSeconds = 2.5f; b.chaosVariants = true; b.chaosRubberBand = true;
                b.configVersion = 7;
                EditorUtility.SetDirty(b);
                AssetDatabase.SaveAssets();
            }
            if (b.configVersion < 8)
            {
                // v7 polish: boot kick, shake / nausea, dunk boost, upgrade tree (new fields come from the class defaults)
                b.configVersion = 8;
                EditorUtility.SetDirty(b);
                AssetDatabase.SaveAssets();
            }
            return b;
        }
    }
}
