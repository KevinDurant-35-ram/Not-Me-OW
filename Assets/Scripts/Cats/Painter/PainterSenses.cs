using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>What the painter saw and heard. He knows nothing else.</summary>
    public class PainterSenses : MonoBehaviour
    {
        public PainterBody body;
        public readonly float[] seen01 = new float[4];            // 0..1 how clearly each cat has been noticed
        public readonly Vector3[] lastSeen = new Vector3[4];
        public readonly float[] lastSeenAt = { -99f, -99f, -99f, -99f };
        public bool Blind { get; set; }
        /// <summary>A quick look over the shoulder: for this moment there is no "behind his back".</summary>
        public bool Around { get; set; }

        /// <summary>Unhandled noise (the brain clears it).</summary>
        public bool HasNoise; public Vector3 NoiseAt; public Noise NoiseKind; public PlayerCat NoiseBy; public float NoiseTime;
        Vector3 lastMeowAt; float lastMeowTime = -99f;

        CatsConfig C => CatsConfig.I;
        bool Dark => ApartmentLightingController.Instance != null && ApartmentLightingController.Instance.Blackout;

        void OnEnable() { CatsBus.Heard += OnHeard; CatsBus.Crime += OnCrime; }
        void OnDisable() { CatsBus.Heard -= OnHeard; CatsBus.Crime -= OnCrime; }

        public void Reset() { HasNoise = false; Blind = false; lastMeowTime = -99f; for (int i = 0; i < 4; i++) { seen01[i] = 0f; lastSeenAt[i] = -99f; } }

        bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore);

        /// <summary>Line of sight to a cat right now (angle, range, walls, darkness).</summary>
        public bool CanSee(PlayerCat c, bool ignoreAngle = false) => c != null && !c.Boxed && LooksAt(c, ignoreAngle);
        /// <summary>The same for the place where the cat is, box or no box.</summary>
        public bool LooksAt(PlayerCat c, bool ignoreAngle = false)
        {
            if (Blind || c == null || !c.Free) return false;
            Vector3 eye = body.HeadPoint, to = c.Mid - eye; float d = to.magnitude;
            float range = CatsHouse.Sight(Dark ? C.darkSightRange : C.sightRange);
            if (d > range) return false;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            if (!ignoreAngle && !Around && flat.magnitude > 1f && Vector3.Angle(body.transform.forward, flat) > C.sightAngle * 0.5f) return false;
            return Clear(eye, c.Mid) || Clear(eye, c.Mid + Vector3.up * 0.2f);
        }

        public void Tick(float dt)
        {
            var cats = CatsRound.Instance.cats;
            for (int i = 0; i < cats.Length; i++)
            {
                bool see = CanSee(cats[i]);
                float d = Vector3.Distance(body.transform.position, cats[i].transform.position);
                seen01[i] = Mathf.MoveTowards(seen01[i], see ? 1f : 0f, dt / (see ? C.detectSeconds * Mathf.Lerp(0.6f, 1.6f, d / C.sightRange) : 1.5f));
                if (see) { lastSeen[i] = cats[i].transform.position; lastSeenAt[i] = Time.time; }
            }
        }

        void OnHeard(Vector3 p, float radius, Noise kind, PlayerCat by)
        {
            if (Blind || kind != Noise.Meow && Revenge.Socked(by)) return;                   // nobody hears a cat in socks
            float d = Vector3.Distance(body.transform.position, p);
            if (kind != Noise.Door && !Clear(body.HeadPoint, p + Vector3.up * 0.4f)) radius *= C.wallMuffle;
            if (kind == Noise.Meow)
            {
                if (Time.time - lastMeowTime < 6f && Vector3.Distance(lastMeowAt, p) < 2.5f) radius *= 0.5f;     // the same trick twice in a row
                lastMeowAt = p; lastMeowTime = Time.time;
            }
            if (d > radius) return;
            if (HasNoise && Time.time - NoiseTime < 0.5f && (int)kind < (int)NoiseKind) return;
            HasNoise = true; NoiseAt = p; NoiseKind = kind; NoiseBy = by; NoiseTime = Time.time;
        }

        /// <summary>Saw it happen: that cat is guilty, no matter how honest its eyes are.</summary>
        void OnCrime(Vector3 p, PlayerCat by)
        {
            if (by != null && CanSee(by) && seen01[by.slot] > 0.6f) by.GuiltUntil = Time.time + C.guiltSeconds;
        }
    }
}
