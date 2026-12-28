using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// "Drop it while looking him in the eyes": while the button is held, a thing on a shelf creeps to the edge. If he can see it he freezes and begs. Over the edge: a crash, and he comes for that cat, always, with no window of strong claws.
    /// Let go in time, and both breathe out. Sits on the things that already have shards (ToyProp), which sleep while chains are off.
    /// </summary>
    public class StareDrop : CatToy
    {
        public ToyProp prop; Vector3 home, edge, land; Quaternion turn; bool planned, ok, gone, begged; float k, creepAt, fall = -1f; int step; GameObject bits; Renderer[] skin; int eyes; PlayerCat by; Transform middle;
        const float Wide = 0.14f;
        void Awake() { prop = GetComponent<ToyProp>(); home = transform.position; turn = transform.rotation; reach = 0.75f; up = 0.6f; down = 0.35f; skin = GetComponentsInChildren<Renderer>(); }
        void OnDestroy() { if (bits != null) Destroy(bits); if (middle != null) Destroy(middle.gameObject); }
        public override string Verb => "Держи: столкнуть, глядя в глаза";
        public override string Clip => "Nudge";
        public override Vector3 Point => transform.position + Vector3.up * 0.14f;
        public float Share => k;
        public override bool CanUse(PlayerCat cat) => Revenge.On && !CatsConfig.I.chains && !gone && fall < 0f && Plan();
        public override void Use(PlayerCat cat) { }                                 // it is held, not pressed: CatPaw calls Hold

        /// <summary>The nearest edge of whatever it stands on, and the floor under it.</summary>
        bool Plan()
        {
            if (planned) return ok; planned = true; int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); float best = 9f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 d = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward; if (Physics.Raycast(home + Vector3.up * 0.12f, d, 0.35f, mask, QueryTriggerInteraction.Ignore)) continue;
                for (float r = 0.1f; r < 1.1f && r < best; r += 0.05f)
                {
                    if (!Physics.Raycast(home + Vector3.up * 0.12f + d * (r + Wide), Vector3.down, out var h, 3f, mask, QueryTriggerInteraction.Ignore) || h.point.y > home.y - 0.35f) continue;
                    if (Physics.Raycast(home + Vector3.up * 0.12f, d, r + Wide + 0.15f, mask, QueryTriggerInteraction.Ignore)) break; best = r; edge = home + d * r; land = h.point; ok = true; break;
                }
            }
            return ok;
        }

        /// <summary>One frame of a paw behind it.</summary>
        public void Hold(PlayerCat cat, float dt)
        {
            if (!CanUse(cat)) return; by = cat; var p = Painter; bool seen = p != null && (p.Begging(this) || !begged && p.Beg(this, cat)); if (seen) begged = true;
            k = Mathf.Min(1f, k + dt / (seen ? CatsConfig.I.stareSeconds : 1.1f)); float s = Mathf.Floor(k * 8f) / 8f + Mathf.SmoothStep(0f, 1f, Mathf.Repeat(k * 8f, 1f) * 2f) / 8f; transform.position = Vector3.Lerp(home, edge, Mathf.Clamp01(s)) + Vector3.up * 0.004f * Mathf.Abs(Mathf.Sin(k * 50f));
            if (Time.time > creepAt) { creepAt = Time.time + 0.3f; DemoSound.Play("Edge_Creep", transform.position); CatsFeel.Rumble(cat, 0.08f + 0.2f * k, 0.1f, 0.06f); }
            if (seen && eyes == 0) { if (middle == null) middle = new GameObject("StareMiddle").transform; eyes = MischiefFx.Play("stare", middle); } if (middle != null) middle.position = Vector3.Lerp(cat.Mid + Vector3.up * 0.3f, p.HeadPoint, 0.5f);
            if (k < 1f) return; Calm(); gone = true; fall = 0f; CatsBus.Commit(transform.position, cat); cat.GuiltUntil = Time.time + CatsConfig.I.guiltSeconds;
        }
        /// <summary>The paw is taken away.</summary>
        public void LetGo() { if (eyes == 0) return; Calm(); if (!gone && Painter != null && Painter.Begging(this)) Painter.Relief(); }
        void Calm() { MischiefFx.Stop(eyes); eyes = 0; }

        void Update()
        {
            if (fall < 0f || fall > 5f) return; const float T = 0.42f; fall += Time.deltaTime; float q = Mathf.Clamp01(fall / T); Vector3 side = land - edge; side.y = 0f; transform.SetPositionAndRotation(edge + side * q + Vector3.down * (edge.y - land.y) * q * q, Quaternion.AngleAxis(150f * q, Vector3.Cross(Vector3.up, side.sqrMagnitude > 0.001f ? side.normalized : Vector3.forward)) * turn);
            if (q < 1f) return; fall = 9f; foreach (var r in skin) r.enabled = false; Bits(); DemoSound.Play("Drop_Break", land); MischiefFx.PlayAt("drop_crash", land + Vector3.up * 0.15f); CatsFeel.Hit(land, 0.35f, 0.05f, by); CatsBus.Say(land + Vector3.up * 0.55f, "ДЗЫНЬ!", by.color); CatsBus.Do(Feat.Smashed, by);
            if (Painter == null || !Painter.Outraged(this, by)) CatsBus.Hear(land, CatsConfig.I.hearKnock, Noise.Knock, by);
        }
        void Bits()
        {
            if (prop == null || prop.shards == null) return; if (bits == null) { bits = Instantiate(prop.shards); foreach (var c in bits.GetComponentsInChildren<Collider>()) Destroy(c); bits.transform.localScale = Vector3.one * prop.shardScale; } bits.transform.SetPositionAndRotation(land + Vector3.up * 0.012f, Quaternion.Euler(0f, home.x * 97f, 0f)); bits.SetActive(true);
        }
        public override void ResetForRound(bool full) { Calm(); gone = begged = false; k = 0f; fall = -1f; transform.SetPositionAndRotation(home, turn); foreach (var r in skin) if (r != null) r.enabled = true; if (bits != null) bits.SetActive(false); }
    }
}
