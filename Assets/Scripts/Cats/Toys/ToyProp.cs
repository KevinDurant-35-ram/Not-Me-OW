using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>One press of a paw and everything it knocked over: who started it, how far it went, and the one noise the painter hears.</summary>
    public class PropChain
    {
        public readonly PlayerCat By;
        public int Links { get; private set; }
        public bool Over => live == 0;
        public Vector3 LastCrash { get; private set; }
        int live; bool crashed;

        public PropChain(PlayerCat by) { By = by; }

        public void Join() { Links++; live++; }

        /// <summary>A link has come to its end. The last crash is the loud one: the painter walks to where the chain ended, not to where it began.</summary>
        public void Leave(Vector3 at, bool crash)
        {
            live--;
            if (crash) { crashed = true; LastCrash = at; }
            if (live > 0 || !crashed) return;
            CatsBus.Say(LastCrash + Vector3.up * 0.55f, Links > 1 ? Loc.F("ДЗЫНЬ! ×{0}", Links) : "ДЗЫНЬ!", By.color);
            CatsFeel.Hit(LastCrash, 0.3f);
            CatsBus.Hear(LastCrash, CatsConfig.I.hearKnock, Noise.Knock, By);
        }
    }

    /// <summary>
    /// A small thing on a shelf: wobble, fall, crash, and whatever it bumps into on the way does the same.
    /// Real physics with a guided push: contacts decide whether the next one goes, the push decides how. Asleep unless CatsConfig.chains is on.
    /// Lives on the IgnoreRaycast layer: it never hides a cat, stops a camera or a paw, or leaves a hole in a NavMesh.
    /// </summary>
    public class ToyProp : CatToy
    {
        public enum Phase { Still, Wobble, Fall, Done }

        [Tooltip("Goes to pieces when it lands. Without shards it just clatters.")]
        public GameObject shards;
        [Tooltip("Tall things tip over their edge, flat ones hop off along the push.")]
        public bool tips = true;
        public float shardScale = 1f;
        [Tooltip("How many times the shards are dealt out: a stack of plates is more than one plate.")]
        public int shardSets = 1;
        public Sfx crash = Sfx.ChandelierJingle;

        const int Layer = 2;                                                   // IgnoreRaycast
        const float WobbleFirst = 0.34f, WobbleNext = 0.2f, Tilt = 13f, Aim = 65f, AimRange = 0.95f, BucketRange = 1.75f, Patience = 1.7f;

        public Phase State { get; private set; }
        public PropChain Chain { get; private set; }
        PropChain lastChain;                                                   // one chain takes a thing once: no ping-pong back to the culprit
        public Vector3 HomePos => homePos;

        static readonly List<ToyProp> props = new List<ToyProp>();
        static int Solid => SfLayers.WorldMask & ~(1 << SfLayers.Pest);

        Rigidbody rb; BoxCollider box; ToyBucket mark; Renderer[] skin;
        Transform pieces; Vector3[] pieceHome;
        Vector3 homePos, basePos, dir, axis, pivot, centre, half;                // home: where the round puts it; base: where it stands now
        Quaternion homeRot, baseRot;
        float t, wobble, shardT = 9f;

        public override string Verb => "Столкнуть";
        public override string Clip => "Nudge";
        public override Vector3 Point => transform.position + Vector3.up * Mathf.Min(0.2f, half.y * 1.4f);

        void Awake() { homePos = basePos = transform.position; homeRot = baseRot = transform.rotation; reach = 0.75f; up = 0.6f; down = 0.35f; }
        protected override void OnEnable() { base.OnEnable(); props.Add(this); }
        protected override void OnDisable() { base.OnDisable(); props.Remove(this); }
        protected override void Start() { base.Start(); Arm(); }

        /// <summary>Colliders and bodies exist only while the feature is on: switched off, the flat is exactly the old one.</summary>
        void Arm()
        {
            bool on = CatsConfig.I.chains;
            if (!on) { if (box != null) box.enabled = false; return; }
            if (box == null)
            {
                gameObject.layer = Layer;
                skin = GetComponentsInChildren<Renderer>();
                var b = new Bounds(); bool first = true;
                foreach (var f in GetComponentsInChildren<MeshFilter>())
                {
                    var m = f.sharedMesh; if (m == null) continue;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 c = m.bounds.center + Vector3.Scale(m.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                        c = transform.InverseTransformPoint(f.transform.TransformPoint(c));
                        if (first) { b = new Bounds(c, Vector3.zero); first = false; } else b.Encapsulate(c);
                    }
                }
                box = gameObject.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size;
                centre = b.center; half = b.extents;
                rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true; rb.mass = 0.6f; rb.angularDamping = 0.4f; rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.excludeLayers = 1 << SfLayers.Pest;                         // cats and the painter walk through, as they always did
                if (shards != null)
                {
                    pieces = new GameObject(name + "_Shards").transform; pieces.SetParent(transform.parent, false);
                    for (int i = 0; i < Mathf.Max(1, shardSets); i++)
                    {
                        var set = Instantiate(shards).transform; set.localRotation = Quaternion.Euler(0f, i * 73f, 0f);
                        set.localPosition = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 131f, 0f) * Vector3.forward * 0.16f + Vector3.up * (0.004f * i);
                        while (set.childCount > 0) set.GetChild(0).SetParent(pieces, true);      // some sets keep a piece on the root itself
                        if (set.GetComponent<Renderer>() != null) set.SetParent(pieces, true); else Destroy(set.gameObject);
                    }
                    foreach (var c in pieces.GetComponentsInChildren<Collider>()) Destroy(c);
                    pieceHome = new Vector3[pieces.childCount];
                    for (int i = 0; i < pieceHome.Length; i++) pieceHome[i] = pieces.GetChild(i).localPosition;
                    pieces.localScale = Vector3.one * shardScale;
                    pieces.gameObject.SetActive(false);
                }
            }
            box.enabled = true;
        }

        public override bool CanUse(PlayerCat cat) => State == Phase.Still && box != null && box.enabled && CatsConfig.I.chains;

        // ------------------------------------------------------------------ the first push
        public override void Use(PlayerCat cat)
        {
            if (!CanUse(cat)) return;
            Vector3 d = transform.position - cat.transform.position; d.y = 0f;
            d = d.sqrMagnitude > 0.026f ? d.normalized : cat.cam != null ? cat.cam.Forward : cat.transform.forward;      // standing in it: away from the player's eyes
            CatsBus.Say(cat.Mid + Vector3.up * 0.4f, "Упс…", cat.color);
            CatsBus.Commit(transform.position, cat);                           // seen at the first push: guilty. Later links accuse nobody
            Go(new PropChain(cat), d, WobbleFirst);
        }

        void Go(PropChain chain, Vector3 d, float seconds)
        {
            Chain = lastChain = chain; chain.Join();
            dir = Guide(d); axis = Vector3.Cross(Vector3.up, dir);
            Vector3 l = Quaternion.Inverse(baseRot) * dir;                      // the edge it tips over
            pivot = basePos + dir * (Mathf.Abs(l.x) * half.x + Mathf.Abs(l.z) * half.z);
            State = Phase.Wobble; t = 0f; wobble = seconds;
            AudioManager.Play(Sfx.PotRattle, transform.position, 0.5f, 1.35f);
        }

        /// <summary>Paws aim a little: towards the next thing if it is roughly that way, and never into the wall behind.</summary>
        Vector3 Guide(Vector3 d)
        {
            mark = null;
            var next = Neighbour(d, Aim);
            if (next != null) return Towards(next);
            if (!tips)                                                         // light enough to fly: a bucket below is worth a hop
                foreach (var t in All)
                {
                    if (!(t is ToyBucket b) || b.galleryDrop || !b.CanUse(null)) continue;
                    Vector3 to = b.transform.position - basePos; float drop = -to.y; to.y = 0f;
                    if (drop < 0.3f || drop > 1.4f || to.magnitude > BucketRange || Vector3.Dot(to.normalized, d) < Mathf.Cos(Aim * Mathf.Deg2Rad)) continue;
                    mark = b; return to.normalized;
                }
            Vector3 c = basePos + Vector3.up * half.y;
            if (Physics.Raycast(c, d, out var wall, 0.3f, Solid, QueryTriggerInteraction.Ignore))
            {
                next = Neighbour(d, 100f);                                     // pressed against the wall it slides along it, into whatever stands there
                if (next != null) return Towards(next);
                Vector3 along = Vector3.ProjectOnPlane(d, wall.normal); along.y = 0f;
                d = along.magnitude > 0.35f ? along.normalized : Vector3.Scale(wall.normal, new Vector3(1f, 0f, 1f)).normalized;    // bounces back off the wall
            }
            return d;
        }

        ToyProp Neighbour(Vector3 d, float cone)
        {
            ToyProp next = null; float best = Mathf.Cos(cone * Mathf.Deg2Rad);
            foreach (var p in props)
            {
                if (p == this || p.State != Phase.Still || Mathf.Abs(p.basePos.y - basePos.y) > 0.3f) continue;
                Vector3 to = p.basePos - basePos; to.y = 0f;
                if (to.magnitude > AimRange) continue;
                float dot = Vector3.Dot(to.normalized, d);
                if (dot > best) { best = dot; next = p; }
            }
            return next;
        }

        Vector3 Towards(ToyProp p) { Vector3 to = p.basePos - basePos; to.y = 0f; return to.normalized; }

        // ------------------------------------------------------------------ wobble, fall, crash
        void Update()
        {
            Scatter();
            if (State == Phase.Wobble)
            {
                t += Time.deltaTime; float k = Mathf.Clamp01(t / wobble);
                Lean(Mathf.Sin(k * Mathf.PI * 2.5f) * Tilt * Mathf.Lerp(0.55f, 1f, k));      // there, back, and over
                if (k >= 1f) Fall();
            }
            else if (State == Phase.Fall)
            {
                t += Time.deltaTime;
                if (t > Patience || t > 0.35f && rb.linearVelocity.sqrMagnitude < 0.01f && rb.angularVelocity.sqrMagnitude < 0.05f) StayPut();
            }
        }

        void Lean(float angle)
        {
            Vector3 p = angle >= 0f ? pivot : 2f * basePos - pivot;
            var q = Quaternion.AngleAxis(angle, axis);
            transform.SetPositionAndRotation(p + q * (basePos - p), q * baseRot);
        }

        void Fall()
        {
            State = Phase.Fall; t = 0f;
            rb.position = transform.position; rb.rotation = transform.rotation;
            rb.isKinematic = false;
            if (tips)
            {
                float w = Mathf.Sqrt(2f * -Physics.gravity.y / Mathf.Max(0.15f, half.y * 2f)) * 0.55f;
                rb.angularVelocity = axis * w;
                rb.linearVelocity = Vector3.Cross(axis * w, transform.TransformPoint(centre) - pivot) + dir * 0.35f;
            }
            else
            {
                rb.angularVelocity = axis * 2.2f;
                rb.linearVelocity = dir * 1.9f + Vector3.up * 1.5f;
                if (mark != null)
                {
                    const float up = 2.1f; float g = -Physics.gravity.y;
                    Vector3 to = mark.transform.position + Vector3.up * 0.3f - transform.position; float air = (up + Mathf.Sqrt(up * up + 2f * g * Mathf.Max(0.05f, -to.y))) / g; to.y = 0f;
                    rb.linearVelocity = to / air + Vector3.up * up;
                }
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (State != Phase.Fall) return;
            var other = c.rigidbody != null ? c.rigidbody.GetComponent<ToyProp>() : null;
            if (other != null && other.State == Phase.Still && other.lastChain != Chain) other.Go(Chain, dir, WobbleNext);     // before this one ends: the chain must not close
            var bucket = c.rigidbody != null ? c.rigidbody.GetComponent<ToyBucket>() : null;
            if (bucket != null) bucket.Topple(Chain, dir);
            bool dropped = basePos.y - transform.position.y > 0.3f, over = Vector3.Angle(transform.up, Vector3.up) > 48f;
            if (t > 0.05f && (dropped || over && other == null && c.GetContact(0).normal.y > 0.5f)) End(true, c.GetContact(0).point);
        }

        /// <summary>It slid and stopped: not a crash, no noise. If it still stands, it can be pushed again.</summary>
        void StayPut()
        {
            bool lies = Vector3.Angle(transform.up, Vector3.up) > 20f;
            End(lies, transform.position);
            if (lies) return;
            rb.isKinematic = true; basePos = transform.position; baseRot = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            State = Phase.Still;
        }

        void End(bool crashed, Vector3 at)
        {
            State = Phase.Done;
            var chain = Chain; Chain = null;
            if (crashed)
            {
                JuiceVfxPool.Play(Vfx.DustPuff, at, Quaternion.identity, null, 0.6f);
                AudioManager.Play(crash, at, 0.9f, 1.15f);
                if (pieces != null) Shatter(at);
            }
            chain?.Leave(at, crashed);
        }

        void Shatter(Vector3 at)
        {
            Show(false); rb.isKinematic = true; box.enabled = false;
            float drop = float.MaxValue; Vector3 from = at + Vector3.up * 0.15f;
            foreach (var h in Physics.RaycastAll(from, Vector3.down, 2f, Solid, QueryTriggerInteraction.Ignore))
                if (h.rigidbody == null && h.distance < drop) { drop = h.distance; at = h.point; }                  // not on a bucket that is about to go over
            pieces.SetPositionAndRotation(at + Vector3.up * 0.012f, Quaternion.Euler(0f, homePos.x * 97f, 0f));
            pieces.gameObject.SetActive(true); shardT = 0f; Scatter();
        }

        /// <summary>The pieces hop apart and lie flat: a picture, nothing to trip over.</summary>
        void Scatter()
        {
            if (shardT > 1f) return;
            shardT += Time.deltaTime / 0.32f; float k = Mathf.Clamp01(shardT);
            for (int i = 0; i < pieceHome.Length; i++)
            {
                var c = pieces.GetChild(i);
                c.localPosition = pieceHome[i] * (0.2f + 1.3f * k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (0.14f + 0.05f * (i % 3)));
            }
        }

        void Show(bool on) { foreach (var r in skin) r.enabled = on; }

        public override void ResetForRound(bool full)
        {
            State = Phase.Still; Chain = lastChain = null; t = 0f; shardT = 9f; basePos = homePos; baseRot = homeRot;
            if (box != null)
            {
                if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                rb.isKinematic = true;
                transform.SetPositionAndRotation(homePos, homeRot);
                rb.position = homePos; rb.rotation = homeRot;
                Show(true); if (pieces != null) pieces.gameObject.SetActive(false);
            }
            Arm();
        }
    }
}
