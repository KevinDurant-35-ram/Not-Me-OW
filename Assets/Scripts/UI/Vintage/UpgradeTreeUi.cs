using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// v7 between-shift upgrade tree: a full-screen cream blueprint with paper grain and ink lines.
    /// Root (SPRAY + MOP STICK) at the bottom, three branches (MALLET | AIR HORN | MOP STICK) of two nodes each.
    /// Nodes show Locked / Available / Unlocked with big icons and 1-4 word tags; picking one stamps it (sound + bounce);
    /// a single NEXT SHIFT -> button (or Space) confirms. The pests' chaos card sits small in the corner.
    /// </summary>
    public class UpgradeTreeUi : MonoBehaviour
    {
        class NodeView
        {
            public UpgradeNodeSO node;
            public RectTransform rt;
            public Image card, select, icon, state;
            public Text title, tag, keyText;
            public RectTransform key;
            public float pop;
        }

        public bool Visible => group != null && group.alpha > 0.5f && group.blocksRaycasts;
        public int NodeCount => views.Count;
        public int Stamps { get; private set; }
        public RectTransform[] LayoutGroups { get; private set; }

        CanvasGroup group;
        Text header, timer, pestTitle, nextLabel;
        Image nextBtn, pestStamp;
        RectTransform pestCard, nextRt, treeRt, headerRt;
        readonly List<NodeView> views = new List<NodeView>();
        CardDraftController draft;
        UpgradeNodeSO lastPicked;
        float t, stampT = -1f;

        static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        static Color Ink => VintageUiStyleSheet.Ink;
        static Color Cream => VintageUiStyleSheet.Cream;

        static Vector2 NodePos(UpgradeNodeSO n)
        {
            if (n.branch == UpgradeBranch.Root) return new Vector2(0, -330);
            float x = n.branch == UpgradeBranch.Slapstick ? -500f : n.branch == UpgradeBranch.Sonic ? 0f : 500f;
            return new Vector2(x, n.tier == 1 ? -90f : 150f);
        }

        public void Build(Canvas canvas)
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            group = gameObject.AddComponent<CanvasGroup>();
            var S = (System.Func<string, Sprite>)VintageUiSpriteForge.Get;

            var paper = VintageUiStyleSheet.Img(rt, "Paper", S("grain"), Color.white, C, Vector2.zero, Vector2.zero, false, true);
            paper.rectTransform.anchorMin = Vector2.zero; paper.rectTransform.anchorMax = Vector2.one; paper.rectTransform.offsetMin = paper.rectTransform.offsetMax = Vector2.zero;
            paper.type = Image.Type.Tiled; paper.preserveAspect = false;
            // blueprint grid (ink, very light)
            for (int i = -9; i <= 9; i++)
            {
                VintageUiStyleSheet.Img(rt, "GridV", null, new Color(Ink.r, Ink.g, Ink.b, 0.05f), C, new Vector2(i * 110, 0), new Vector2(2, 1400));
                if (i >= -5 && i <= 5) VintageUiStyleSheet.Img(rt, "GridH", null, new Color(Ink.r, Ink.g, Ink.b, 0.05f), C, new Vector2(0, i * 110), new Vector2(2400, 2));
            }

            headerRt = VintageUiStyleSheet.Rect(rt, "Header", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1000, 110), new Vector2(0.5f, 1f));
            header = VintageUiStyleSheet.Txt(headerRt, "Title", "SHIFT 2 · TUESDAY", VintageUiStyleSheet.Display, Ink, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -28), new Vector2(1000, 56));
            VintageUiStyleSheet.Txt(headerRt, "Sub", "PICK ONE UPGRADE", VintageUiStyleSheet.Label, VintageUiStyleSheet.Vermilion, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0, -80), new Vector2(600, 30));

            treeRt = VintageUiStyleSheet.Rect(rt, "Tree", C, new Vector2(0, -20), new Vector2(1500, 760));
            var nodes = MatchStateController.Instance != null && MatchStateController.Instance.Upgrades != null ? MatchStateController.Instance.Upgrades.nodes : UpgradeNodeSO.CreateRuntimeDefaults();
            // ink lines first (behind the cards)
            foreach (var n in nodes)
            {
                if (n == null || n.id == UpgradeId.Root) continue;
                UpgradeNodeSO parent = null;
                foreach (var m in nodes) if (m != null && m.id == n.requires) parent = m;
                if (parent == null) continue;
                Line(treeRt, NodePos(parent) + new Vector2(0, 70), NodePos(n) - new Vector2(0, 70));
            }
            foreach (var n in nodes) if (n != null) views.Add(MakeNode(n));

            // pests' chaos card, small, top-right
            var pc = VintageUiStyleSheet.Img(rt, "PestCard", S("panel"), Color.white, new Vector2(1f, 1f), new Vector2(-32, -32), new Vector2(420, 118), true);
            pc.rectTransform.pivot = new Vector2(1f, 1f);
            VintageUiStyleSheet.HardShadow(pc);
            pestCard = pc.rectTransform;
                        VintageUiStyleSheet.Txt(pestCard, "Label", "PESTS PLAY", VintageUiStyleSheet.Small, Ink, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(108, -24), new Vector2(290, 24));
            pestTitle = VintageUiStyleSheet.Txt(pestCard, "Title", "CHAOS", VintageUiStyleSheet.Label, VintageUiStyleSheet.Vermilion, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(108, -62), new Vector2(290, 30));
            pestStamp = VintageUiStyleSheet.Img(pestCard, "Icon", S("cat"), Color.white, new Vector2(0f, 0.5f), new Vector2(18, -4), new Vector2(76, 76));

            // NEXT SHIFT ->
            nextBtn = VintageUiStyleSheet.Img(rt, "NextShift", S("pill"), Color.white, new Vector2(1f, 0f), new Vector2(-32, 32), new Vector2(360, 76), true, true);
            nextRt = nextBtn.rectTransform; nextRt.pivot = new Vector2(1f, 0f);
            VintageUiStyleSheet.HardShadow(nextBtn);
            nextLabel = VintageUiStyleSheet.Txt(nextRt, "Label", "NEXT SHIFT ->", 27, Ink, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(122, 2), new Vector2(220, 50));
            VintageUiStyleSheet.Keycap(nextRt, "SPACE", new Vector2(0f, 0.5f), new Vector2(26, 0), 34f);
            var btn = nextBtn.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { AudioManager.Play(Sfx.UiConfirm, null, 1f); MatchStateController.Instance?.ConfirmDraft(); });
            nextBtn.gameObject.AddComponent<UiHoverPunch>();
            timer = VintageUiStyleSheet.Txt(rt, "Timer", "12", VintageUiStyleSheet.Title, Ink, TextAnchor.MiddleRight, new Vector2(1f, 0f), new Vector2(-410, 50), new Vector2(80, 40));

            LayoutGroups = new[] { headerRt, pestCard, nextRt };
            Hide();
        }

        static void Line(RectTransform parent, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            var img = VintageUiStyleSheet.Img(parent, "InkLine", null, Ink, C, (a + b) * 0.5f, new Vector2(6f, d.magnitude));
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
        }

        NodeView MakeNode(UpgradeNodeSO n)
        {
            var v = new NodeView { node = n };
            v.rt = VintageUiStyleSheet.Rect(treeRt, "Node_" + n.id, C, NodePos(n), new Vector2(330, 140));
            v.select = VintageUiStyleSheet.Img(v.rt, "Select", VintageUiSpriteForge.Get("panel"), VintageUiStyleSheet.Mustard, C, Vector2.zero, new Vector2(352, 162), true);
            v.card = VintageUiStyleSheet.Img(v.rt, "Card", VintageUiSpriteForge.Get("panel"), Color.white, C, Vector2.zero, new Vector2(330, 140), true, true);
            VintageUiStyleSheet.HardShadow(v.card);
                        v.icon = VintageUiStyleSheet.Img(v.rt, "Icon", VintageUiSpriteForge.Get(IconFor(n)), Color.white, new Vector2(0f, 0.5f), new Vector2(18, 0), new Vector2(96, 96));
            v.title = VintageUiStyleSheet.Txt(v.rt, "Title", n.title, VintageUiStyleSheet.Label, Ink, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(124, 18), new Vector2(194, 30));
            v.tag = VintageUiStyleSheet.Txt(v.rt, "Tag", n.tag, 15, Color.Lerp(n.accent, Ink, 0.3f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(124, -18), new Vector2(194, 24));
            v.state = VintageUiStyleSheet.Img(v.rt, "State", VintageUiSpriteForge.Get("lock"), Color.white, new Vector2(1f, 1f), new Vector2(16, 16), new Vector2(44, 44));
            v.key = VintageUiStyleSheet.Keycap(v.rt, "1", new Vector2(0f, 1f), new Vector2(-12, 12), 32f);
            v.keyText = v.key.GetComponentInChildren<Text>();
            if (n.id != UpgradeId.Root)
            {
                var b = v.card.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                var node = n;
                b.onClick.AddListener(() => Pick(node));
            }
            return v;
        }

        static string IconFor(UpgradeNodeSO n)
        {
            switch (n.id)
            {
                case UpgradeId.Root: return "mopstick";
                case UpgradeId.RubberMallet: return "mallet";
                case UpgradeId.MegaSquash: return "squash";
                case UpgradeId.AirHorn: return "horn";
                case UpgradeId.EarRinger: return "ring";
                case UpgradeId.SpringLoadedSole: return "spring";
                default: return "pinball";
            }
        }

        void Pick(UpgradeNodeSO n)
        {
            if (draft == null || !draft.upgradeOffers.Contains(n)) { AudioManager.Play(Sfx.UiBack, null, 0.6f); return; }
            MatchStateController.Instance?.PickUpgrade(n);
        }

        public void Show(CardDraftController d, int nextRound)
        {
            draft = d;
            t = 0f; stampT = -1f; lastPicked = null;
            header.text = "SHIFT " + nextRound + " · " + MatchStateController.DayName(nextRound);
            bool hasPest = d.pestCard != null;
            pestCard.gameObject.SetActive(hasPest);
            if (hasPest)
            {
                pestTitle.text = d.pestCard.title;
                var id = d.pestCard.id;
                pestStamp.sprite = VintageUiSpriteForge.Get(id == ModifierId.ParkourCat ? "cat" : id == ModifierId.ExplosivePigeon ? "bird" : id == ModifierId.MouseCloneSwarm ? "mouse" : "star");
            }
            foreach (var v in views) v.pop = 0f;
            UiKit.Show(group, true);
            AudioManager.Play(Sfx.CardFlip, null, 1f);
        }

        public void Hide() { UiKit.Show(group, false); draft = null; }

        void Update()
        {
            if (draft == null || group == null || group.alpha < 0.5f) return;
            float dt = Time.unscaledDeltaTime;
            t += dt;
            var tree = MatchStateController.Instance != null ? MatchStateController.Instance.Upgrades : null;
            if (draft.pickedUpgrade != lastPicked)
            {
                lastPicked = draft.pickedUpgrade;
                if (lastPicked != null) { stampT = 0f; Stamps++; AudioManager.Play(Sfx.Stamp, null, 1f, 1f, true); AudioManager.Play(Sfx.UnlockLatch, null, 0.8f, 1f, true); }
            }
            for (int i = 0; i < views.Count; i++)
            {
                var v = views[i];
                var st = tree != null ? tree.StateOf(v.node) : (v.node.id == UpgradeId.Root ? UpgradeTreeController.NodeState.Unlocked : UpgradeTreeController.NodeState.Locked);
                int offer = draft.upgradeOffers.IndexOf(v.node);
                bool picked = draft.pickedUpgrade == v.node;
                bool available = offer >= 0;
                v.card.color = st == UpgradeTreeController.NodeState.Locked ? VintageUiStyleSheet.CreamDim : Color.white;
                v.icon.color = st == UpgradeTreeController.NodeState.Locked ? new Color(1, 1, 1, 0.45f) : Color.white;
                v.title.color = st == UpgradeTreeController.NodeState.Locked ? VintageUiStyleSheet.InkSoft : Ink;
                v.state.gameObject.SetActive(st != UpgradeTreeController.NodeState.Available || picked);
                v.state.sprite = VintageUiSpriteForge.Get(st == UpgradeTreeController.NodeState.Unlocked || picked ? "check" : "lock");
                v.key.gameObject.SetActive(available);
                if (available) v.keyText.text = (offer + 1).ToString();
                v.select.gameObject.SetActive(picked || available);
                v.select.color = picked ? VintageUiStyleSheet.Mustard : new Color(VintageUiStyleSheet.Mustard.r, VintageUiStyleSheet.Mustard.g, VintageUiStyleSheet.Mustard.b, 0.25f + 0.25f * Mathf.Sin(t * 5f + i));
                // entry pop, staggered by tier
                float entry = Ease.OutBack(Mathf.Clamp01((t - v.node.tier * 0.08f) / 0.3f), 1.8f);
                float bob = available && !picked ? 1f + 0.025f * Mathf.Sin(t * 4f + i) : 1f;
                float stamp = picked && stampT >= 0f ? 1f + 0.25f * Ease.Wobble(Mathf.Clamp01(stampT / 0.45f), 1.5f, 3.5f) : 1f;
                v.rt.localScale = Vector3.one * entry * bob * stamp * (picked ? 1.06f : 1f);
                v.rt.localRotation = Quaternion.Euler(0, 0, picked && stampT >= 0f ? -3f * Ease.Wobble(Mathf.Clamp01(stampT / 0.45f), 1f, 3f) : 0f);
            }
            if (stampT >= 0f) stampT += dt;
            bool canGo = draft.HasPick;
            nextBtn.color = canGo ? Color.white : VintageUiStyleSheet.CreamDim;
            nextLabel.color = canGo ? Ink : VintageUiStyleSheet.InkSoft;
            nextRt.localScale = Vector3.one * (canGo ? 1f + 0.03f * Mathf.Sin(t * 6f) : 1f);
            timer.text = Mathf.CeilToInt(Mathf.Max(0f, draft.timeLeft)).ToString();
            timer.color = draft.timeLeft < 4f ? VintageUiStyleSheet.Vermilion : Ink;
        }
    }
}
