using System;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7 pinball flight for a booted pest (and the Air Horn panic-leap). The pest rides a "LaunchPivot" that is aimed
    /// along the velocity and scaled volume-preservingly (stretched silhouette / smear), while the pest itself tumbles
    /// end-over-end inside it. Ballistic integration with our own sphere sweeps:
    ///  - wall / furniture hit: SPLAT flat on the contact normal for 0.08s (dust + THUD + tiny hit-stop), then ricochet
    ///    with reduced speed (Pinball Chaos = more ricochets, knocks props around);
    ///  - floor: bounces while fast, then lands -> heavy stun (dizzy, still grabbable);
    ///  - an open appliance on the path: auto-dunk trick shot ("GOAL!" / "BULLSEYE!").
    /// </summary>
    [DefaultExecutionOrder(80)]
    public class PestLaunchPhysics : MonoBehaviour
    {
        public const float SplatSeconds = 0.08f;
        public const float Radius = 0.16f;

        public bool Active { get; private set; }
        public bool Leaping { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float LaunchSpeed { get; private set; }
        public float FlightTime { get; private set; }
        public int WallHits { get; private set; }
        public int FloorBounces { get; private set; }
        public int PropsKnocked { get; private set; }
        public bool AutoDunked { get; private set; }
        public bool Splatting => splatT >= 0f;
        /// <summary>Last splat squash applied (pivot scale along the normal), for tests.</summary>
        public float LastSplatSquash { get; private set; } = 1f;
        public float PeakStretch { get; private set; } = 1f;

        /// <summary>v7.5: the boot sent it straight out of the flat (front door = HOME RUN!, open window = OUTTA HERE!).</summary>
        public bool ExitShot { get; private set; }
        public DisposalMethod ExitMethod { get; private set; }

        public static event Action<PestBaseAI, Vector3, Vector3> WallSplat;
        public static event Action<PestBaseAI, SandboxAppliance> TrickShot;
        public static event Action<PestBaseAI, DisposalMethod> ExitTrickShot;

        PestBaseAI pest;
        Transform pivot;
        int ricochetsLeft;
        bool pinball, autoDunk;
        float stunSeconds, splatT = -1f, tumble, tumbleSpeed, dustT, hangT, leapDizzy, stretch = 1f, stretchV;
        Vector3 splatNormal;
        AudioSource screech;
        static readonly RaycastHit[] hits = new RaycastHit[12];
        static readonly Collider[] near = new Collider[16];

        void Awake() { pest = GetComponent<PestBaseAI>(); }

        Transform Pivot
        {
            get
            {
                if (pivot == null)
                {
                    pivot = new GameObject("LaunchPivot_" + name).transform;
                    pivot.gameObject.hideFlags = HideFlags.DontSave;
                }
                return pivot;
            }
        }

        void OnDestroy() { if (pivot != null) Destroy(pivot.gameObject); }

        Vector3 Center => Active ? Pivot.position : pest.CenterPosition;

        /// <summary>Boot launch: velocity (m/s), how many wall ricochets, heavy-stun seconds on landing.</summary>
        public void Begin(Vector3 velocity, int ricochets, bool pinballChaos, float stun)
        {
            Velocity = velocity;
            LaunchSpeed = velocity.magnitude;
            ricochetsLeft = Mathf.Max(0, ricochets);
            pinball = pinballChaos;
            autoDunk = true;
            stunSeconds = stun;
            FlightTime = 0f; WallHits = 0; FloorBounces = 0; PropsKnocked = 0; AutoDunked = false; ExitShot = false;
            PeakStretch = 1f; LastSplatSquash = 1f;
            splatT = -1f; Leaping = false;
            tumble = 0f; tumbleSpeed = UnityEngine.Random.Range(820f, 1080f);
            stretch = 1.35f; stretchV = 0f;
            AttachToPivot();
            Active = true;
            var cry = pest.kind == PestKind.Cat ? Sfx.CatYowl : pest.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak;
            screech = AudioManager.Play(cry, Pivot.position, 1f, 1.15f);
        }

        /// <summary>Air Horn panic-leap: straight up (height m), hang at the apex, then drop dizzy.</summary>
        public void BeginLeap(float height, float hang, float dizzySeconds)
        {
            float g = -Physics.gravity.y;
            Velocity = Vector3.up * Mathf.Sqrt(2f * g * Mathf.Max(0.05f, height));
            LaunchSpeed = Velocity.magnitude;
            ricochetsLeft = 0; pinball = false; autoDunk = false;
            stunSeconds = dizzySeconds; leapDizzy = dizzySeconds;
            FlightTime = 0f; WallHits = 0; FloorBounces = 0; AutoDunked = false; ExitShot = false;
            splatT = -1f; hangT = hang; Leaping = true;
            tumble = 0f; tumbleSpeed = 0f;
            stretch = 1.3f; stretchV = 0f;
            AttachToPivot();
            Active = true;
        }

        void AttachToPivot()
        {
            var p = Pivot;
            Vector3 c = pest.CenterPosition;
            p.SetParent(null, false);
            p.position = c;
            p.rotation = Quaternion.LookRotation(FlatOr(Velocity, pest.transform.forward));
            p.localScale = Vector3.one;
            Quaternion keep = pest.transform.rotation;
            pest.transform.SetParent(p, true);
            pest.transform.rotation = keep;
            pest.transform.localPosition = Quaternion.Inverse(p.rotation) * (pest.transform.position - c);
        }

        static Vector3 FlatOr(Vector3 v, Vector3 fallback)
        {
            if (v.sqrMagnitude > 0.01f) return v.normalized;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 0.01f ? fallback.normalized : Vector3.forward;
        }

        public void Cancel()
        {
            if (!Active) return;
            Active = false;
            Leaping = false;
            if (pest.transform.parent == pivot) pest.transform.SetParent(null, true);
        }

        /// <summary>Advances the flight (called by PestBaseAI while Thrown). Returns false once it handed the pest off.</summary>
        public bool Tick(float dt)
        {
            if (!Active) return false;
            FlightTime += dt;
            var p = Pivot;

            // ---- splat hold: flat against the wall for a beat, then ricochet
            if (splatT >= 0f)
            {
                splatT += dt;
                float k = Mathf.Clamp01(splatT / SplatSeconds);
                float flat = Mathf.Lerp(0.42f, 0.7f, Ease.OutCubic(k));
                p.rotation = Quaternion.LookRotation(-splatNormal);
                p.localScale = SpringSolver.VolumeZ(flat);
                LastSplatSquash = Mathf.Min(LastSplatSquash, flat);
                if (splatT >= SplatSeconds) { splatT = -1f; stretch = 0.75f; stretchV = 6f; }
                return true;
            }

            // ---- horn leap: apex hang with splayed limbs
            if (Leaping && Velocity.y <= 0f && hangT > 0f)
            {
                hangT -= dt;
                pest.Anim?.SetMode(PestAnimMode.Leap, 0f);
                p.localScale = SpringSolver.VolumeY(1.12f + Mathf.Sin(FlightTime * 40f) * 0.04f);
                return true;
            }

            Velocity += Physics.gravity * dt;
            Vector3 step = Velocity * dt;
            float dist = step.magnitude;
            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            bool moved = false;
            if (dist > 1e-5f)
            {
                int n = Physics.SphereCastNonAlloc(p.position, Radius, step / dist, hits, dist + 0.02f, mask, QueryTriggerInteraction.Ignore);
                int bi = -1; float best = float.MaxValue;
                for (int i = 0; i < n; i++)
                {
                    var c = hits[i].collider;
                    if (c.transform.IsChildOf(pest.transform)) continue;
                    if (hits[i].distance <= 0f) continue;
                    if (hits[i].distance < best) { best = hits[i].distance; bi = i; }
                }
                if (bi >= 0)
                {
                    var h = hits[bi];
                    p.position += step.normalized * Mathf.Max(0f, h.distance - 0.01f);
                    moved = true;
                    if (HandleContact(h)) return false;
                }
            }
            if (!moved) p.position += step;

            // ---- trick shot: an open appliance on the flight path, or straight out of the front door / an open window
            if (autoDunk && FlightTime > 0.07f && TryAutoDunk()) return false;
            if (autoDunk && FlightTime > 0.07f && TryExitMouth()) return false;

            // ---- visuals: aim along velocity, volume-preserving stretch, end-over-end tumble, dust trail
            float speed = Velocity.magnitude;
            float target = Leaping ? (Velocity.y > 0f ? 1.28f : 0.9f) : Mathf.Lerp(1f, 1.42f, Mathf.InverseLerp(3f, 16f, speed));
            SpringSolver.Step(ref stretch, ref stretchV, target, 5.5f, 0.35f, dt);
            PeakStretch = Mathf.Max(PeakStretch, stretch);
            if (!Leaping)
            {
                p.rotation = Quaternion.LookRotation(FlatOr(Velocity, p.forward), Vector3.up);
                tumble += tumbleSpeed * dt * Mathf.Clamp01(speed / 6f);
                pest.transform.localRotation = Quaternion.Euler(tumble, 0f, 0f);
                pest.transform.localPosition = pest.transform.localRotation * (-Vector3.up * pest.centerHeight * pest.BaseScale.y);
                pest.Anim?.SetMode(PestAnimMode.Spin, 0f);
            }
            else pest.Anim?.SetMode(PestAnimMode.Leap, 0f);
            p.localScale = Leaping ? SpringSolver.VolumeY(stretch) : SpringSolver.VolumeZ(stretch);
            dustT -= dt;
            if (!Leaping && dustT <= 0f && speed > 4f)
            {
                dustT = 0.055f;
                JuiceVfxPool.Play(Vfx.DustPuff, p.position - Velocity.normalized * 0.2f, Quaternion.identity, new Color(1f, 0.97f, 0.9f, 0.8f), 0.35f);
            }
            UpdateScreech();

            if (p.position.y < -1.5f || FlightTime > 4f) { Land(); return false; }
            return true;
        }

        /// <summary>True when the flight ended at this contact.</summary>
        bool HandleContact(RaycastHit h)
        {
            // v7.5 skill shot: booted into the front door (it bursts open) or through an open window = full finisher
            if (autoDunk && TryExitThrough(h.collider)) return true;
            var bucket = h.collider.GetComponentInParent<KnockablePaintBucket>();
            if (bucket != null) { bucket.Knock(Velocity * 0.5f); PropsKnocked++; }
            var rb = h.collider.attachedRigidbody;
            if (rb != null && !rb.isKinematic) { rb.AddForceAtPosition(Velocity * 0.6f, h.point, ForceMode.Impulse); PropsKnocked++; }
            if (pinball) KnockNearbyProps(h.point);

            if (h.normal.y > 0.6f)
            {
                // floor: bounce while it is still flying fast, otherwise land
                if (Leaping || -Velocity.y < 3.2f || FloorBounces >= 2) { Land(); return true; }
                FloorBounces++;
                Velocity = new Vector3(Velocity.x * 0.7f, -Velocity.y * 0.42f, Velocity.z * 0.7f);
                AudioManager.Play(Sfx.Thud, h.point, 0.6f, 1.3f);
                JuiceVfxPool.Play(Vfx.DustPuff, h.point, Quaternion.identity, null, 0.6f);
                stretch = 0.7f; stretchV = 5f;
                return false;
            }

            // wall / furniture: SPLAT, then ricochet
            WallHits++;
            splatNormal = h.normal.sqrMagnitude > 0.1f ? h.normal : -Velocity.normalized;
            splatT = 0f;
            Pivot.rotation = Quaternion.LookRotation(-splatNormal);
            Pivot.localScale = SpringSolver.VolumeZ(0.42f);   // flat on the contact normal from the impact frame
            LastSplatSquash = 0.42f;
            var b = MatchStateController.Balance;
            float rest = ricochetsLeft > 0 ? b.bootRestitution : 0.18f;
            Vector3 r = Vector3.Reflect(Velocity, splatNormal) * rest;
            if (ricochetsLeft > 0) r.y = Mathf.Max(r.y, 1.6f);
            Velocity = r;
            ricochetsLeft--;
            AudioManager.Play(Sfx.Splat, h.point, 1f, 1f, true);          // rubbery SPLAT on the wall
            AudioManager.Play(Sfx.Thud, h.point, 0.8f, 0.85f, true);
            JuiceVfxPool.Play(Vfx.DustPuff, h.point + splatNormal * 0.05f, Quaternion.LookRotation(splatNormal), null, 1f);
            JuiceVfxPool.Play(Vfx.Stars, h.point + splatNormal * 0.15f, Quaternion.identity, null, 0.6f);
            FeelDirector.Popup(h.point + splatNormal * 0.3f + Vector3.up * 0.3f, WallHits > 1 ? "RICOCHET!" : "SPLAT!", new Color32(0xF3, 0xB7, 0x0A, 0xFF), 1.1f);
            HitstopManager.Hit(0.05f, 0.35f, 0.08f);
            WallSplat?.Invoke(pest, h.point, splatNormal);
            return false;
        }

        void KnockNearbyProps(Vector3 at)
        {
            int n = Physics.OverlapSphereNonAlloc(at, 0.9f, near, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = near[i].attachedRigidbody;
                if (rb != null && !rb.isKinematic) { rb.AddExplosionForce(6f, at, 1.2f, 0.6f, ForceMode.Impulse); PropsKnocked++; }
                var bucket = near[i].GetComponentInParent<KnockablePaintBucket>();
                if (bucket != null && !bucket.Spilled) { bucket.Knock((near[i].transform.position - at).normalized * 4f); PropsKnocked++; }
            }
        }

        bool TryAutoDunk()
        {
            Vector3 c = Pivot.position;
            float magnet = pinball ? 1.9f : 1.25f;
            foreach (var a in SandboxAppliance.All)
            {
                if (a == null || !a.CanAccept(pest) || a.kind == ApplianceKind.Chandelier) continue;
                if (Vector3.Distance(c, a.DunkPoint) > a.dunkRadius * magnet) continue;
                Cancel();
                AutoDunked = true;
                pest.ClearLaunchFlags();
                a.Accept(pest, true);
                bool far = FlightTime > 0.5f || WallHits > 0;
                GameEventBus.Banner(WallHits > 0 ? "BANK SHOT!" : far ? "BULLSEYE!" : "GOAL!", new Color32(0xF3, 0xB7, 0x0A, 0xFF), 1.2f);
                AudioManager.Play(Sfx.Sting, null, 1f, 1f, true);
                TrickShot?.Invoke(pest, a);
                return true;
            }
            return false;
        }

        /// <summary>Flying through the front-door / open-window "goal mouth" (no collider needed).</summary>
        bool TryExitMouth()
        {
            Vector3 c = Pivot.position;
            var door = SwingingFrontDoor.Instance;
            if (door != null && Mouth(c, door.transform, door.transform.position + Vector3.up * 1.1f, 0.75f)) { ExitDoor(door); return true; }
            foreach (var w in WindowLatch.All)
                if (w != null && w.IsOpen && Mouth(c, w.transform, w.transform.position + Vector3.up * 0.75f, 0.8f)) { ExitWindow(w); return true; }
            return false;
        }

        /// <summary>Inside the opening's radius and still heading OUT of the flat (transform.forward points inward).</summary>
        bool Mouth(Vector3 c, Transform opening, Vector3 centre, float radius)
        {
            if ((c - centre).sqrMagnitude > radius * radius) return false;
            Vector3 outward = -opening.forward; outward.y = 0f;
            return Vector3.Dot(new Vector3(Velocity.x, 0f, Velocity.z), outward) > 0.5f;
        }

        bool TryExitThrough(Collider hit)
        {
            if (hit == null) return false;
            var door = hit.GetComponentInParent<SwingingFrontDoor>();
            if (door != null) { ExitDoor(door); return true; }
            var w = hit.GetComponentInParent<WindowLatch>();
            if (w != null && w.IsOpen) { ExitWindow(w); return true; }
            return false;
        }

        void ExitDoor(SwingingFrontDoor door)
        {
            Vector3 outside = door.outsidePoint != null ? door.outsidePoint.position : door.transform.position - door.transform.forward * 2f + Vector3.up;
            door.Kick();
            Exit(outside, DisposalMethod.FrontDoorPunt, "HOME RUN!");
        }

        void ExitWindow(WindowLatch w)
        {
            Vector3 outside = w.outsidePoint != null ? w.outsidePoint.position + Vector3.up * 1.5f : w.transform.position - w.transform.forward * 6f + Vector3.up * 2f;
            JuiceVfxPool.Play(pest.kind == PestKind.Bird ? Vfx.Feathers : Vfx.Fur, w.transform.position + Vector3.up * 0.8f, Quaternion.identity, SfUtil.PestColor(pest.kind));
            Exit(outside, DisposalMethod.WindowYeet, "OUTTA HERE!");
        }

        /// <summary>Full finisher straight off the boot: out of play (Offstage) => the raid ends with 100% of its damage undone.</summary>
        void Exit(Vector3 outside, DisposalMethod method, string label)
        {
            Vector3 from = Pivot.position;
            float speed = Mathf.Max(12f, Velocity.magnitude);
            Vector3 dir = outside - from; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : FlatOr(Velocity, pest.transform.forward);
            Cancel();
            ExitShot = true;
            ExitMethod = method;
            pest.ClearLaunchFlags();
            var b = MatchStateController.Balance;
            pest.LaunchOffstage(from, dir * speed + Vector3.up * 2.5f, b.puntKoSeconds, outside);
            AudioManager.Play(Sfx.SlideWhistle, from, 0.9f, 1f, true);
            AudioManager.Play(Sfx.Sting, null, 1f, 1.05f, true);
            JuiceVfxPool.Play(Vfx.Pow, from, Quaternion.identity, new Color32(0xF3, 0xB7, 0x0A, 0xFF), 0.9f);
            HitstopManager.Hit(0.06f, 0.6f, 0.15f);
            MatchStateController.Instance?.RecordDisposal(pest, method, label, b.puntKoSeconds, true);
            ExitTrickShot?.Invoke(pest, method);
        }

        void UpdateScreech()
        {
            if (screech == null || !screech.isPlaying) return;
            screech.transform.position = Pivot.position;
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 toCam = (cam.transform.position - Pivot.position).normalized;
            float approach = Vector3.Dot(Velocity, toCam);           // + = coming at you
            screech.pitch = Mathf.Clamp(1.15f * (1f + approach / 60f), 0.7f, 1.5f);
        }

        void Land()
        {
            Cancel();
            if (Leaping) { pest.LandFromLaunch(leapDizzy, false); return; }
            pest.LandFromLaunch(stunSeconds, true);
        }
    }
}
