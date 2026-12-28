using System;
using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>The stacked rule-breakers for the current shift. Gameplay systems query it; nobody caches results.</summary>
    [Serializable]
    public class MatchModifierContext
    {
        public List<ModifierCardSO> active = new List<ModifierCardSO>();
        public event Action Changed;

        public bool Has(ModifierId id)
        {
            for (int i = 0; i < active.Count; i++) if (active[i] != null && active[i].id == id) return true;
            return false;
        }

        public void Add(ModifierCardSO card)
        {
            if (card == null || Has(card.id)) return;
            active.Add(card);
            Changed?.Invoke();
        }

        public void Clear()
        {
            active.Clear();
            Changed?.Invoke();
        }

        GameBalanceConfig B => MatchStateController.Balance;

        public float RenovationSpeedMultiplier => Has(ModifierId.TurboWideRoller) ? 1f + B.turboRollerSpeedBonus : 1f;
        public float RollerRadius => Has(ModifierId.TurboWideRoller) ? 0.34f : 0.16f;
        public float GlueStickSeconds => Has(ModifierId.GorillaGlueBucket) ? B.gorillaGlueStickSeconds : B.glueStickSeconds;
        public float GlueRadius => B.glueRadius * (Has(ModifierId.GorillaGlueBucket) ? B.gorillaGlueRadiusMultiplier : 1f);
        public float CatSpeedMultiplier => Has(ModifierId.ParkourCat) ? 1f + B.parkourCatSpeedBonus : 1f;
        public float PigeonBombRadius => 0.9f * (Has(ModifierId.ExplosivePigeon) ? B.explosivePigeonRadiusMultiplier : 1f);
        public bool TarMode => Has(ModifierId.BlackTarSabotage);
    }

    /// <summary>
    /// 12-second between-round draft: Pests reveal 1 chaos card; the Painter picks one node of the v7 upgrade tree
    /// (or, without a tree, 1 of 3 legacy painter cards).
    /// </summary>
    public class CardDraftController
    {
        public readonly List<ModifierCardSO> offers = new List<ModifierCardSO>(3);
        public readonly List<UpgradeNodeSO> upgradeOffers = new List<UpgradeNodeSO>(3);
        public ModifierCardSO pestCard;
        public ModifierCardSO picked;
        public UpgradeNodeSO pickedUpgrade;
        public bool TreeMode { get; private set; }
        public bool HasPick => TreeMode ? pickedUpgrade != null || upgradeOffers.Count == 0 : picked != null;
        public float timeLeft;
        public bool Active;
        readonly System.Random rng;

        public CardDraftController(int seed) { rng = new System.Random(seed); }

        public void Begin(List<ModifierCardSO> pool, MatchModifierContext ctx, float seconds, UpgradeTreeController tree = null)
        {
            offers.Clear(); upgradeOffers.Clear(); pestCard = null; picked = null; pickedUpgrade = null; timeLeft = seconds; Active = true;
            TreeMode = tree != null;
            if (TreeMode) upgradeOffers.AddRange(tree.Available());
            var painter = new List<ModifierCardSO>();
            var pest = new List<ModifierCardSO>();
            foreach (var c in pool)
            {
                if (c == null || ctx.Has(c.id)) continue;
                (c.side == CardSide.Painter ? painter : pest).Add(c);
            }
            Shuffle(painter);
            if (!TreeMode) for (int i = 0; i < Mathf.Min(3, painter.Count); i++) offers.Add(painter[i]);
            if (pest.Count > 0) pestCard = pest[rng.Next(pest.Count)];
        }

        public void Pick(int index)
        {
            if (!Active) return;
            if (TreeMode)
            {
                // the tree lets you change your mind until NEXT SHIFT
                if (index >= 0 && index < upgradeOffers.Count) pickedUpgrade = upgradeOffers[index];
                return;
            }
            if (picked != null || index < 0 || index >= offers.Count) return;
            picked = offers[index];
        }

        public void PickUpgrade(UpgradeNodeSO n) { if (Active && TreeMode && upgradeOffers.Contains(n)) pickedUpgrade = n; }

        public bool Tick(float dt)
        {
            if (!Active) return false;
            timeLeft -= dt;
            if (TreeMode)
            {
                if (timeLeft <= 0f && pickedUpgrade == null && upgradeOffers.Count > 0) pickedUpgrade = upgradeOffers[rng.Next(upgradeOffers.Count)];
                return timeLeft <= 0f;
            }
            if (timeLeft <= 0f && picked == null && offers.Count > 0) picked = offers[rng.Next(offers.Count)];
            return timeLeft <= 0f || (picked != null && timeLeft < 10.2f);
        }

        void Shuffle<T>(List<T> l)
        {
            for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; }
        }
    }
}
