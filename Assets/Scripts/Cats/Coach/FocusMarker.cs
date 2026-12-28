using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace SixtyFun.Cats.Coach
{
    /// <summary>
    /// The one thing a player should look at now, in that player's half: a big arrow, a glow and a running trail in the world
    /// (GuideBeacon), an arrow at the screen edge while the target is out of view, and one card "icon + few words + key". Never more than one per player.
    /// </summary>
    public class FocusMarker
    {
        const float TrailFrom = 2.2f;
        readonly CatsPlayerHud half;
        readonly PlayerCat cat;
        readonly RectTransform pin, holder;
        readonly Image pinIcon, arrow, glow;
        readonly GuideBeacon beacon;
        readonly HintChip card;
        readonly NavMeshPath path = new NavMeshPath();
        readonly Vector3[] corners = new Vector3[48];
        int count;
        float repath, born, praiseUntil;
        string praise;

        public bool Praising => Time.time < praiseUntil;

        public FocusMarker(CatsPlayerHud h, PlayerCat c, float cardScale)
        {
            half = h; cat = c;
            beacon = new GuideBeacon(c);
            pin = CatsUi.Rect(h.root, "Focus", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
            CatsUi.Scrap(pin);
            pinIcon = CatsUi.Img(CatsUi.Rect(pin, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 42f)), null, CatsUi.Cream);
            arrow = CatsUi.Img(CatsUi.Rect(pin, "Arrow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112f, 112f)), "ui_arrow", CatsUi.Amber);
            holder = CatsUi.Rect(h.root, "Card", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(0f, 0f));
            holder.localScale = Vector3.one * cardScale;
            glow = CatsUi.Img(CatsUi.Rect(holder, "Glow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -19f), new Vector2(100f, 88f)), "ui_glow", Color.clear, true);
            card = new HintChip(holder, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, c.color);
            Hide();
        }

        public void Hide()
        {
            card.Hide(); CatsUi.Show(pin, false); CatsUi.Show(glow, false); count = 0; beacon.Hide();
        }

        /// <summary>A new thing to look at: the arrow drops in, one soft sound.</summary>
        public void Fresh() { born = Time.time; repath = 0f; count = 0; AudioManager.Play(Sfx.CardFlip, null, 0.55f, 1.1f); }

        /// <summary>The player did it: check mark, stars at the cat, a bright sound.</summary>
        public void Praise(string text, bool loud)
        {
            praise = text; praiseUntil = Time.time + 1f;
            AudioManager.Play(loud ? Sfx.StageDone : Sfx.UiConfirm, null, loud ? 0.8f : 0.6f);
            if (cat != null) JuiceVfxPool.Play(Vfx.Stars, cat.Mid + Vector3.up * 0.4f, Quaternion.identity, CatsUi.Amber, 0.7f);
        }

        public void TickPraise() { Hide(); card.Set("check", praise, null, CatsUi.Sage); }

        /// <param name="target">null = the card alone.</param>
        /// <param name="wall">The target is a wall with this normal: show the claw stroke on it.</param>
        public void Set(Vector3? target, string icon, string text, string key, Color c, float progress = 0f, bool trail = true, Vector3? wall = null)
        {
            bool say = !string.IsNullOrEmpty(text); CatsUi.Show(glow, say);
            if (!say) card.Hide();
            else
            {
                card.Set(icon, text, key, c, progress); card.Press(Time.time);
                glow.rectTransform.sizeDelta = new Vector2(card.Width + 44f, 88f); glow.color = new Color(c.r, c.g, c.b, 0.7f + 0.3f * Mathf.Sin(Time.time * 5.5f));
            }
            if (!target.HasValue || cat.Paw.Scratching) { CatsUi.Show(pin, false); beacon.Hide(); return; }                   // already at it: nothing may cover the claws
            Pin(target.Value, icon, c);
            float far = Vector3.Distance(cat.transform.position, target.Value);
            Way(target.Value, trail && far > TrailFrom);
            beacon.Show(target.Value, wall, c, Time.time - born, corners, count);
        }

        void Pin(Vector3 world, string icon, Color c)
        {
            float age = Time.time - born, bob = Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) * 13f;
            bool front = half.Project(world + Vector3.up * 0.3f, out var p);
            Vector2 size = half.root.rect.size, mid = size * 0.5f, dir;
            const float mx = 118f, top = 230f, bottom = 390f;
            bool inside = front && p.x > 40f && p.x < size.x - 40f && p.y > 170f && p.y < size.y - 150f;
            CatsUi.Show(pin, !inside); if (inside) return;                          // the arrow in the world does it from here
            {
                Vector2 d = p - mid; if (d.sqrMagnitude < 1f) d = Vector2.right;
                if (!front && Mathf.Abs(d.x) < 60f) d.x = d.x < 0f ? -60f : 60f;                 // behind: say which way to turn, not "down"
                float k = Mathf.Min((mid.x - mx) / Mathf.Max(1f, Mathf.Abs(d.x)), (mid.y - (d.y > 0f ? top : bottom)) / Mathf.Max(1f, Mathf.Abs(d.y)));
                dir = d.normalized; pin.anchoredPosition = mid + d * (front ? Mathf.Min(1f, k) : k) + dir * (bob - 13f);
            }
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            arrow.rectTransform.anchoredPosition = dir * 78f;
            arrow.color = c; pinIcon.sprite = CatsUi.Icon(icon); pinIcon.color = CatsUi.Ink(c);
            pin.localScale = Vector3.one * (age < 0.25f ? Mathf.Lerp(2.4f, 1.15f, age / 0.25f) : 1.15f + 0.08f * Mathf.Sin(Time.time * 5.5f));
        }

        // ------------------------------------------------------------------ the way there
        static NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = NavMeshBootstrap.PestAgentTypeId, areaMask = NavMesh.AllAreas };

        void Way(Vector3 to, bool on)
        {
            if (!on) { count = 0; repath = 0f; return; }
            repath -= Time.deltaTime; if (repath > 0f) return;
            repath = 0.35f; count = 0;
            if (NavMesh.SamplePosition(cat.transform.position, out var a, 1.5f, Filter) && NavMesh.SamplePosition(to, out var b, 2f, Filter)
                && NavMesh.CalculatePath(a.position, b.position, Filter, path)) count = path.GetCornersNonAlloc(corners);
        }
    }
}
