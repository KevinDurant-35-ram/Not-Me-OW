using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SixtyFun
{
    /// <summary>
    /// Diegetic-first clarity layer: floating sticker bubbles projected onto the world that tell the player what they can do
    /// RIGHT NOW - "[E] GRAB" over soaked/stuck pests, appliance + door + window targets while carrying a pest,
    /// "HOLD [E]" on chewed supplies, the fuse box in a blackout, snapped traps to reset - plus the tutorial's big bouncing
    /// objective arrow. Important markers clamp to the screen edge with a pointer when off-screen.
    /// </summary>
    public class WorldHintHud : MonoBehaviour
    {
        class Marker
        {
            public RectTransform rt, pointer;
            public Image bg, icon, arrow;
            public Text label;
            public CanvasGroup cg;
        }

        struct Hint { public Vector3 pos; public string icon, label; public Color tint; public bool important; public float priority; }

        public static WorldHintHud Instance { get; private set; }
        public bool contextualHints = true;
        public const int MaxVisible = 5;
        public int ActiveCount { get; private set; }
        public string PrimaryLabel => primaryTarget != null ? primaryLabel : null;
        /// <summary>v7.5: the tutorial objective, mirrored on screen by MinimalVintageHud (this legacy layer is muted).</summary>
        public Transform PrimaryTarget => primaryTarget != null && primaryTarget.gameObject.activeInHierarchy ? primaryTarget : null;
        public Vector3 PrimaryWorldPoint => primaryTarget != null ? primaryTarget.position + primaryOffset : Vector3.zero;

        Camera cam;
        RectTransform rt;
        readonly List<Marker> pool = new List<Marker>();
        readonly List<Hint> hints = new List<Hint>(16);
        Marker primary;
        Transform primaryTarget;
        Vector3 primaryOffset;
        string primaryLabel;
        Image primaryArrow;
        RectTransform primaryRt;
        Text primaryText;

        public void Build(Camera worldCam)
        {
            Instance = this;
            cam = worldCam;
            rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            for (int i = 0; i < 10; i++) pool.Add(MakeMarker("Hint" + i));
            primaryRt = UiKit.Rect("PrimaryObjective", transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160, 200));
            primaryArrow = UiKit.Img(primaryRt, "arrow_marker", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(110, 110), "Arrow");
            primaryText = UiKit.Txt(primaryRt, "", 28, UiSpritePainter.Mustard, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 100), new Vector2(520, 44), true, "Label");
            primaryRt.gameObject.SetActive(false);
        }

        Marker MakeMarker(string n)
        {
            var m = new Marker();
            m.rt = UiKit.Rect(n, transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
            m.cg = m.rt.gameObject.AddComponent<CanvasGroup>();
            m.cg.blocksRaycasts = false;
            m.bg = UiKit.Img(m.rt, "badge", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84, 84), "Bg");
            m.icon = UiKit.Img(m.rt, "hand", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(58, 58), "Icon");
            m.label = UiKit.Txt(m.rt, "", 22, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -58), new Vector2(260, 32), true, "Label");
            m.pointer = UiKit.Img(m.rt, "ping_arrow", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(26, 26), "Pointer").rectTransform;
            m.pointer.localRotation = Quaternion.Euler(0, 0, 180f);
            m.rt.gameObject.SetActive(false);
            return m;
        }

        public void SetPrimary(Transform target, string label, Vector3 offset)
        {
            primaryTarget = target;
            primaryLabel = label;
            primaryOffset = offset;
            if (primaryText != null) primaryText.text = label ?? "";
        }

        public void ClearPrimary() { primaryTarget = null; if (primaryRt) primaryRt.gameObject.SetActive(false); }

        void Gather(MatchStateController ms)
        {
            hints.Clear();
            if (!contextualHints || ms.painter == null) return;
            Vector3 eye = ms.painter.Cam != null ? ms.painter.Cam.transform.position : ms.painter.transform.position;
            var grab = ms.painter.GetComponent<PestGrabSystem>();
            bool holding = grab != null && grab.Holding;

            if (!holding)
            {
                foreach (var p in ms.Pests)
                {
                    if (p == null || !p.isActiveAndEnabled || !p.IsVulnerable || p.isDecoy) continue;
                    float d = Vector3.Distance(eye, p.CenterPosition);
                    if (d > 14f || d < 2.4f) continue; // close up, the centre prompt already says it
                    hints.Add(new Hint { pos = p.CenterPosition + Vector3.up * (p.kind == PestKind.Mouse ? 0.25f : 0.45f), icon = "hand", label = "[E] GRAB!", tint = SfUtil.PestColor(p.kind), priority = 10f - d * 0.1f });
                }
            }
            else
            {
                foreach (var a in SandboxAppliance.All)
                {
                    if (a == null || a.Occupant != null) continue;
                    float d = Vector3.Distance(eye, a.DunkPoint);
                    if (d > 16f) continue;
                    string icon = a is WashingMachine ? "washer" : a is LaundryBasket ? "basket" : a is RetroFridge ? "fridge" : a is LinenCloset ? "closet" : "fan";
                    hints.Add(new Hint { pos = a.DunkPoint + Vector3.up * 0.55f, icon = icon, label = "[E] " + a.Verb, tint = UiSpritePainter.Mint, priority = 8f - d * 0.1f });
                }
                var door = SwingingFrontDoor.Instance;
                if (door != null) hints.Add(new Hint { pos = door.transform.position + Vector3.up * 2.4f, icon = "boot", label = "[LMB] PUNT!", tint = UiSpritePainter.Coral, priority = 6f });
                foreach (var w in WindowLatch.All)
                    if (w != null && w.IsOpen) hints.Add(new Hint { pos = w.transform.position + Vector3.up * 1.75f, icon = "window", label = "[LMB] YEET!", tint = UiSpritePainter.Sky, priority = 5f });
            }

            // the current raider: always marked (clamped to the screen edge when off-screen)
            var co = PestCoordinator.Instance;
            if (co != null)
                foreach (var r in co.ActiveRaids)
                {
                    var rp = r.pest;
                    if (rp == null || !rp.isActiveAndEnabled || rp.IsVulnerable || rp.State == PestState.Grabbed) continue;
                    if (r.state == RaidState.Warning && r.variant == RaidVariant.Sneak) continue;   // sneak attacks are not pinned
                    string ic = rp.kind == PestKind.Cat ? "cat" : rp.kind == PestKind.Bird ? "bird" : "mouse";
                    hints.Add(new Hint { pos = rp.CenterPosition + Vector3.up * 0.6f, icon = ic, label = r.state == RaidState.Warning ? "INCOMING!" : r.variant == RaidVariant.Turbo ? "TURBO! STOP IT" : "RAIDER! STOP IT", tint = UiSpritePainter.Coral, important = true, priority = 11f });
                }

            var supply = SupplyStack.Instance;
            if (supply != null && supply.Chewed)
                hints.Add(new Hint { pos = supply.transform.position + Vector3.up * 0.9f, icon = "supply", label = "HOLD [E] TAPE", tint = UiSpritePainter.Pink, important = true, priority = 9f });
            var light = ApartmentLightingController.Instance;
            if (light != null && light.Blackout && light.fuseSparkPoint != null)
                hints.Add(new Hint { pos = light.fuseSparkPoint.position + Vector3.up * 0.4f, icon = "fuse", label = "[E] FLIP FUSE!", tint = UiSpritePainter.Mustard, important = true, priority = 12f });
            foreach (var t in Mousetrap.All)
            {
                if (t == null || t.Armed) continue;
                if (Vector3.Distance(eye, t.transform.position) > 6f) continue;
                hints.Add(new Hint { pos = t.transform.position + Vector3.up * 0.35f, icon = "trap", label = "[E] RESET", tint = UiSpritePainter.Mustard, priority = 2f });
            }
            foreach (var w in WindowLatch.All)
                if (w != null && w.BeingPecked)
                    hints.Add(new Hint { pos = w.transform.position + Vector3.up * 1.7f, icon = "bird", label = "PECK PECK!", tint = UiSpritePainter.Blue, priority = 4f });
            hints.Sort((a, b) => b.priority.CompareTo(a.priority));
        }

        void LateUpdate()
        {
            if (cam == null) cam = Camera.main;
            var ms = MatchStateController.Instance;
            bool live = ms != null && ms.IsLive && cam != null && !TrailerCaptureTools.HudHidden;
            int used = 0;
            Vector2 half = rt.rect.size * 0.5f;
            float t = Time.unscaledTime;
            if (live)
            {
                Gather(ms);
                for (int i = 0; i < hints.Count && used < Mathf.Min(MaxVisible, pool.Count); i++)
                {
                    var h = hints[i];
                    if (!Project(h.pos, half, h.important, out Vector2 sp, out bool clamped, out float dist)) continue;
                    var m = pool[used++];
                    if (!m.rt.gameObject.activeSelf) m.rt.gameObject.SetActive(true);
                    float s = Mathf.Clamp(4.5f / Mathf.Max(1f, dist), 0.5f, 0.92f) * (1f + Mathf.Sin(t * 6f + i) * 0.05f);
                    m.rt.anchoredPosition = sp + new Vector2(0, Mathf.Sin(t * 4f + i) * 5f);
                    m.rt.localScale = Vector3.one * s;
                    m.icon.sprite = UiKit.S(h.icon);
                    m.bg.color = Color.Lerp(Color.white, h.tint, 0.35f);
                    m.label.text = h.label;
                    m.label.color = Color.Lerp(Color.white, h.tint, 0.5f);
                    m.pointer.gameObject.SetActive(!clamped);
                    m.cg.alpha = clamped ? 0.85f : 1f;
                }
            }
            for (int i = used; i < pool.Count; i++) if (pool[i].rt.gameObject.activeSelf) pool[i].rt.gameObject.SetActive(false);
            ActiveCount = used;

            // tutorial objective arrow
            bool showPrimary = live && primaryTarget != null && primaryTarget.gameObject.activeInHierarchy;
            if (primaryRt.gameObject.activeSelf != showPrimary) primaryRt.gameObject.SetActive(showPrimary);
            if (showPrimary && Project(primaryTarget.position + primaryOffset, half, true, out Vector2 pp, out bool pc, out _))
            {
                primaryRt.anchoredPosition = pp + new Vector2(0, pc ? 0f : 60f + Mathf.Abs(Mathf.Sin(t * 5f)) * 22f);
                if (pc)
                {
                    Vector2 dir = pp.normalized;
                    primaryArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f);
                }
                else primaryArrow.rectTransform.localRotation = Quaternion.identity;
                primaryRt.localScale = Vector3.one * (1f + Mathf.Sin(t * 5f) * 0.06f);
            }
        }

        bool Project(Vector3 world, Vector2 half, bool clampIfOff, out Vector2 screen, out bool clamped, out float dist)
        {
            clamped = false;
            dist = Vector3.Distance(cam.transform.position, world);
            Vector3 vp = cam.WorldToViewportPoint(world);
            bool on = vp.z > 0.1f && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.06f && vp.y < 0.94f;
            if (on)
            {
                screen = new Vector2((vp.x - 0.5f) * half.x * 2f, (vp.y - 0.5f) * half.y * 2f);
                return true;
            }
            if (!clampIfOff) { screen = Vector2.zero; return false; }
            Vector3 local = cam.transform.InverseTransformPoint(world);
            Vector2 d = new Vector2(local.x, local.y);
            if (local.z < 0f) d.y = Mathf.Min(d.y, -0.2f);
            if (d.sqrMagnitude < 1e-4f) d = Vector2.down;
            d.Normalize();
            float sx = (half.x - 110f) / Mathf.Max(0.001f, Mathf.Abs(d.x));
            float sy = (half.y - 130f) / Mathf.Max(0.001f, Mathf.Abs(d.y));
            screen = d * Mathf.Min(sx, sy);
            clamped = true;
            return true;
        }
    }
}
