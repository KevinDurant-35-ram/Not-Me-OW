using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>Left-hand items, RMB to use. v7 kit: Spray (always) + Mallet / Air Horn from the upgrade tree.
    /// NetLauncher and Laser are retired from gameplay and the HUD (kept only for legacy tests / replays).</summary>
    public enum LeftItem { Spray, Mallet, AirHorn, NetLauncher, Laser }

    /// <summary>
    /// Punishment gadgets for the Painter's left hand (v3). Each has its own model, sound and effect:
    ///  2 SPRAY BOTTLE  soaks the Cat (stun), splashes a low Bird down, makes a Mouse flinch
    ///  3 SQUEAKY MALLET  short-range bonk: 3.5s dizzy stun (grabbable). Swats a Bird out of the air.
    ///  4 AIR HORN       HONK! in a radius: cats bolt away, flying birds drop, mice dive back into the vents. Long cooldown.
    ///  5 NET LAUNCHER   lobbed net; whatever it hits is tangled (Stuck, grabbable) for 4.5s
    ///  6 LASER POINTER  hold to aim a red dot: the Cat MUST chase it - into glue, or straight into an open appliance (LASER LURE!)
    /// </summary>
    [DefaultExecutionOrder(-35)]
    public class PainterGadgets : MonoBehaviour, IRoundResettable
    {
        public PainterToolSystem Tools;
        public PainterViewmodelRig Viewmodel;
        public GameObject netPrefab;
        public int netPoolSize = 4;

        public LeftItem Current { get; private set; } = LeftItem.Spray;
        public bool LaserOn { get; private set; }
        public Vector3 LaserDot { get; private set; }
        /// <summary>Laser battery 0..1.</summary>
        public float LaserBattery => B.laserBatterySeconds > 0f ? battery / B.laserBatterySeconds : 1f;
        public PestBaseAI LastBonked { get; private set; }
        public int LastHornHits { get; private set; }

        public static readonly string[] Names = { "SPRAY", "MALLET", "AIR HORN", "NET GUN", "LASER" };
        /// <summary>Legacy switch: lets the retired Net Gun / Laser fire (old self-tests only).</summary>
        public static bool LegacyGadgets;
        public static bool IsKitItem(LeftItem i) => i == LeftItem.Spray || i == LeftItem.Mallet || i == LeftItem.AirHorn;
        public static bool IsUnlocked(LeftItem i)
        {
            switch (i)
            {
                case LeftItem.Spray: return true;
                case LeftItem.Mallet: return UpgradeTreeController.Owned(UpgradeId.RubberMallet);
                case LeftItem.AirHorn: return UpgradeTreeController.Owned(UpgradeId.AirHorn);
                default: return LegacyGadgets;
            }
        }
        /// <summary>The unlocked kit gadgets in slot order (HUD dots, Q / wheel cycling).</summary>
        public int UnlockedCount { get { int n = 0; for (int i = 0; i < 3; i++) if (IsUnlocked((LeftItem)i)) n++; return n; } }
        public int Swaps { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { LegacyGadgets = false; }
        const int Count = 5;
        readonly float[] cd = new float[Count];
        readonly float[] cdMax = new float[Count];
        readonly int[] uses = new int[Count];
        float battery = -1f, laserIdle, laserSparkT, scrollAcc, lureBannerCd;
        float botLaserUntil = -1f;
        bool laserLocked;
        LineRenderer beam;
        Transform dot;
        Light dotLight;
        AudioSource laserLoop;
        readonly List<NetProjectile> nets = new List<NetProjectile>();
        int netCursor;
        readonly RaycastHit[] hits = new RaycastHit[12];

        GameBalanceConfig B => MatchStateController.Balance;
        MatchStateController MS => MatchStateController.Instance;
        Transform Cam => Tools != null ? Tools.CamT : transform;

        void Awake()
        {
            if (Tools == null) Tools = GetComponent<PainterToolSystem>();
            if (Viewmodel == null) Viewmodel = GetComponentInChildren<PainterViewmodelRig>();
        }

        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        public void ResetForRound(bool full) => ResetGadgets();

        public int Uses(LeftItem i) => uses[(int)i];
        public float CooldownRemaining(LeftItem i) => Mathf.Max(0f, cd[(int)i]);
        /// <summary>1 = ready, 0 = just used.</summary>
        public float Ready01(LeftItem i)
        {
            if (i == LeftItem.Laser) return laserLocked ? LaserBattery * 0.5f : LaserBattery;
            float m = cdMax[(int)i];
            return m <= 0f ? 1f : 1f - Mathf.Clamp01(cd[(int)i] / m);
        }

        public float MaxCooldown(LeftItem i)
        {
            var b = B;
            switch (i)
            {
                case LeftItem.Mallet: return b.malletCooldown;
                case LeftItem.AirHorn: return b.hornCooldown;
                case LeftItem.NetLauncher: return b.netCooldown;
                case LeftItem.Laser: return 0f;
                default: return 0.45f;
            }
        }

        public void Select(LeftItem i)
        {
            if (i == Current || !IsUnlocked(i)) return;
            Swaps++;
            SetLaser(false);
            Current = i;
            Viewmodel?.SetLeftItem(i);
        }

        /// <summary>Round reset: everything ready, spray in hand.</summary>
        public void ResetGadgets()
        {
            for (int i = 0; i < Count; i++) { cd[i] = 0f; cdMax[i] = 0f; }
            battery = B.laserBatterySeconds;
            laserLocked = false;
            SetLaser(false);
            foreach (var n in nets) if (n != null) n.Recall();
            Current = LeftItem.Spray;
            Viewmodel?.SetLeftItem(LeftItem.Spray);
        }

        public void Idle() { SetLaser(false); }

        /// <summary>Bots / replays / review shots: hold the laser trigger for a while (the dot follows the camera).</summary>
        public void HoldLaserFor(float seconds) { botLaserUntil = Time.time + seconds; }

        public void Tick(PainterCommands cmd, bool holding)
        {
            float dt = Time.deltaTime;
            if (battery < 0f) battery = B.laserBatterySeconds;
            for (int i = 0; i < Count; i++) cd[i] -= dt;
            lureBannerCd -= dt;

            // selection: keys 2..4, Q or the wheel - only between unlocked gadgets
            if (cmd.leftSlot >= 2 && cmd.leftSlot <= 6) Select((LeftItem)(cmd.leftSlot - 2));
            if (cmd.gadgetSwapPressed) Cycle(1);
            if (Mathf.Abs(cmd.scroll) > 0.01f)
            {
                scrollAcc += Mathf.Sign(cmd.scroll);
                if (Mathf.Abs(scrollAcc) >= 1f)
                {
                    int step = scrollAcc > 0f ? -1 : 1;
                    scrollAcc = 0f;
                    Cycle(step);
                }
            }

            bool wantLaser = !holding && Current == LeftItem.Laser && (cmd.secondaryHeld || Time.time < botLaserUntil) && !laserLocked && battery > 0f;
            if (wantLaser) TickLaser(dt); else SetLaser(false);
            if (!LaserOn)
            {
                laserIdle += dt;
                if (laserIdle > 0.4f) battery = Mathf.Min(B.laserBatterySeconds, battery + B.laserRechargePerSecond * dt);
                if (laserLocked && LaserBattery >= 0.3f) laserLocked = false;
            }
            if (holding || !cmd.secondaryPressed) return;
            Use(Current);
        }

        /// <summary>Next / previous unlocked gadget (wraps).</summary>
        public void Cycle(int step)
        {
            int n = LegacyGadgets ? Count : 3;
            for (int k = 1; k <= n; k++)
            {
                var it = (LeftItem)((((int)Current + step * k) % n + n) % n);
                if (IsUnlocked(it)) { if (it != Current) Select(it); return; }
            }
        }

        /// <summary>Fire the given item now (respects cooldowns). Public for tests / bots.</summary>
        public bool Use(LeftItem item)
        {
            int i = (int)item;
            if (item == LeftItem.Laser) return false; // hold-to-use
            if (!IsUnlocked(item)) return false;
            if (cd[i] > 0f) return false;
            bool ok;
            switch (item)
            {
                // v7: mallet / horn resolve on the choreography contact frame
                case LeftItem.Mallet:
                    AudioManager.Play(Sfx.MalletSwing, null, 0.9f);   // theatrical swoosh on the wind-up
                    if (Viewmodel != null && Viewmodel.CurrentLeftItem == LeftItem.Mallet) Viewmodel.PlayMallet(() => Bonk());
                    else Bonk();
                    ok = true; break;
                case LeftItem.AirHorn:
                    AudioManager.Play(Sfx.HornPress, null, 0.9f);     // thumb press on the can
                    if (Viewmodel != null && Viewmodel.CurrentLeftItem == LeftItem.AirHorn) Viewmodel.PlayHorn(() => Honk());
                    else Honk();
                    ok = true; break;
                case LeftItem.NetLauncher: ok = FireNet(); break;
                default: ok = Tools != null && Tools.TrySpray(); break;
            }
            if (!ok) return false;
            cdMax[i] = MaxCooldown(item);
            cd[i] = cdMax[i];
            uses[i]++;
            if (item == LeftItem.NetLauncher) Viewmodel?.PlayLeftUse();
            return true;
        }

        // ------------------------------------------------------------------ mallet
        PestBaseAI FindMalletTarget(Transform cam, float range)
        {
            PestBaseAI best = null;
            float bestScore = float.MaxValue;
            if (MS == null) return null;
            foreach (var p in MS.Pests)
            {
                if (p == null || !p.IsActiveInWorld) continue;
                Vector3 to = p.CenterPosition - cam.position;
                float d = to.magnitude;
                if (d > range + 0.3f) continue;
                float ang = Vector3.Angle(cam.forward, to);
                float tol = Mathf.Rad2Deg * Mathf.Atan2(0.45f, Mathf.Max(0.3f, d)) + 6f;
                if (ang > tol) continue;
                if (Physics.Linecast(cam.position, p.CenterPosition, out var block, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)
                    && block.collider.GetComponentInParent<PestBaseAI>() == null) continue;
                float score = ang + d * 4f;
                if (score < bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        bool Bonk()
        {
            var cam = Cam;
            var b = B;
            var p = FindMalletTarget(cam, b.malletRange);
            LastBonked = p;
            if (p == null)
            {
                AudioManager.Play(Sfx.Whoosh, null, 0.6f, 1.4f);
                if (Physics.Raycast(cam.position, cam.forward, out var hit, b.malletRange, SfLayers.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    AudioManager.Play(Sfx.Bonk, hit.point, 0.45f, 1.5f);
                    JuiceVfxPool.Play(Vfx.DustPuff, hit.point, Quaternion.identity, null, 0.4f);
                }
                return true;
            }
            Vector3 c = p.CenterPosition;
            AudioManager.Play(Sfx.Bonk, c, 1f);
            AudioManager.Play(Sfx.MalletSqueak, c, 0.55f, Random.Range(0.95f, 1.1f));
            JuiceVfxPool.Play(Vfx.Pow, c + Vector3.up * 0.15f, Quaternion.LookRotation(-cam.forward), new Color32(0xF3, 0xB7, 0x0A, 0xFF), 0.85f);
            Tools?.Painter?.AddTrauma(0.18f);
            if (p.isDecoy) { p.Poof(); return true; }
            HitstopManager.Hit(0.06f, 0.6f);
            FeelDirector.Punch(new Vector2(-1.8f, 0.6f), -3f);
            p.Anim?.Pancake(b.malletPancakeSeconds);
            if (UpgradeTreeController.MegaSquash) MegaSquash(p, c);
            if (p is BirdPestAI bird && bird.IsFlying) { bird.Swat(b.malletStunSeconds); FeelDirector.Popup(c + Vector3.up * 0.4f, "BONK! OUT OF THE SKY", new Color(1f, 0.55f, 0.55f), 1.2f); return true; }
            p.Bonk(b.malletStunSeconds);
            FeelDirector.Popup(c + Vector3.up * 0.45f, "BONK!", new Color(1f, 0.55f, 0.55f), 1.4f);
            return true;
        }

        /// <summary>Mega-Squash (1B): the bonk sends a ground shockwave that pancakes everything nearby too.</summary>
        void MegaSquash(PestBaseAI centre, Vector3 at)
        {
            var b = B;
            JuiceVfxPool.Play(Vfx.Shockwave, new Vector3(at.x, 0.05f, at.z), Quaternion.identity, new Color32(0xE2, 0x4E, 0x2B, 0xFF), b.megaSquashRadius * 0.7f);
            AudioManager.Play(Sfx.Thud, at, 0.8f, 0.8f);
            if (MS == null) return;
            foreach (var q in MS.Pests)
            {
                if (q == null || q == centre || !q.IsActiveInWorld || q.isDecoy) continue;
                if (Vector3.Distance(q.transform.position, at) > b.megaSquashRadius) continue;
                q.Bonk(b.malletStunSeconds * 0.7f);
                q.Anim?.Pancake(b.malletPancakeSeconds);
                FeelDirector.Popup(q.CenterPosition + Vector3.up * 0.4f, "SQUASH!", new Color32(0xE2, 0x4E, 0x2B, 0xFF), 1.1f);
            }
        }

        // ------------------------------------------------------------------ air horn
        bool Honk()
        {
            var cam = Cam;
            var b = B;
            Vector3 origin = cam.position;
            var bell = Viewmodel != null ? Viewmodel.LeftMuzzle : null;
            AudioManager.Play(Sfx.HornBlast, null, 1f);
            // expanding comic sonic rings
            for (int r = 0; r < 3; r++)
                JuiceVfxPool.Play(Vfx.SoundWave, origin + cam.forward * (1.8f + r * 1.1f) - cam.up * 0.15f, Quaternion.LookRotation(cam.up, -cam.forward), new Color32(0xFA, 0xF3, 0xE0, 0xB0), 0.3f + r * 0.22f);
            JuiceVfxPool.Play(Vfx.SoundWave, new Vector3(origin.x, 0.05f, origin.z), Quaternion.identity, null, 1.2f);
            Tools?.Painter?.AddTrauma(0.22f);
            HitstopManager.Hit(0.045f, 0.8f);
            bool ringer = UpgradeTreeController.EarRinger;
            float radius = b.hornRadius * (ringer ? 1.35f : 1f);
            float dizzy = b.hornScareSeconds * (ringer ? b.earRingerDizzyMultiplier : 1f);
            int n = 0;
            if (MS != null)
            {
                foreach (var p in MS.Pests)
                {
                    if (p == null || !p.IsActiveInWorld) continue;
                    if (Vector3.Distance(p.CenterPosition, origin) > radius) continue;
                    if (p.State == PestState.Thrown) continue;
                    n++;
                    if (p.isDecoy) { p.Poof(); continue; }
                    // v7: synchronized panic-leap (+0.8m, splayed, 0.15s apex hang) then drop dizzy; flying birds get grounded
                    if (p is BirdPestAI bird && bird.IsFlying) bird.Swat(dizzy);
                    else p.PanicLeap(b.hornPanicLeap, 0.15f, dizzy);
                    AudioManager.Play(Sfx.PanicBoing, p.CenterPosition, 1f, p.kind == PestKind.Mouse ? 1.35f : p.kind == PestKind.Bird ? 1.15f : 1f, true);
                    AudioManager.Play(p.kind == PestKind.Cat ? Sfx.CatYowl : p.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, p.transform.position, 0.9f, 1.2f, true);
                    JuiceVfxPool.Play(p.kind == PestKind.Bird ? Vfx.Feathers : Vfx.Fur, p.CenterPosition, Quaternion.identity, SfUtil.PestColor(p.kind), 0.6f);
                    JuiceVfxPool.Play(Vfx.Stars, p.CenterPosition + Vector3.up * 0.2f, Quaternion.identity, null, 0.5f);
                }
            }
            LastHornHits = n;
            FeelDirector.Popup(origin + cam.forward * 1.6f + Vector3.up * 0.2f, n > 1 ? "BWAAAP! x" + n : "BWAAAP!", new Color32(0xF3, 0xB7, 0x0A, 0xFF), 1.3f);
            return true;
        }

        // ------------------------------------------------------------------ net launcher
        bool FireNet()
        {
            var cam = Cam;
            var b = B;
            var net = NextNet();
            if (net == null) return false;
            var muzzle = Viewmodel != null ? Viewmodel.LeftMuzzle : null;
            Vector3 from = cam.position + cam.forward * 0.6f - cam.up * 0.12f;
            if (muzzle != null) from = Vector3.Lerp(from, muzzle.position, 0.5f);
            net.Launch(from, cam.forward * b.netSpeed + Vector3.up * 1.2f, b.netStickSeconds);
            AudioManager.Play(Sfx.NetLaunch, null, 1f);
            JuiceVfxPool.Play(Vfx.DustPuff, from, Quaternion.LookRotation(cam.forward), new Color(1f, 1f, 1f, 0.6f), 0.4f);
            Tools?.Painter?.AddTrauma(0.08f);
            FeelDirector.Punch(new Vector2(2.2f, 0f), 2f);
            return true;
        }

        NetProjectile NextNet()
        {
            if (nets.Count < netPoolSize)
            {
                GameObject go;
                if (netPrefab != null) go = Instantiate(netPrefab);
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    go.transform.localScale = Vector3.one * 0.55f;
                }
                go.name = "NetProjectile_" + nets.Count;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
                var np = go.AddComponent<NetProjectile>();
                go.SetActive(false);
                nets.Add(np);
                return np;
            }
            var n = nets[netCursor];
            netCursor = (netCursor + 1) % nets.Count;
            n.Recall();
            return n;
        }

        // ------------------------------------------------------------------ laser pointer
        void EnsureLaserVisuals()
        {
            if (beam != null) return;
            var mat = new Material(Shader.Find("Sprites/Default")) { name = "LaserBeam" };
            var go = new GameObject("LaserBeam");
            beam = go.AddComponent<LineRenderer>();
            beam.sharedMaterial = mat;
            beam.positionCount = 2;
            beam.widthCurve = new AnimationCurve(new Keyframe(0f, 0.012f), new Keyframe(1f, 0.006f));
            beam.startColor = new Color(1f, 0.2f, 0.15f, 0.55f);
            beam.endColor = new Color(1f, 0.15f, 0.1f, 0.25f);
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.numCapVertices = 2;
            go.SetActive(false);

            var d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            d.name = "LaserDot";
            Destroy(d.GetComponent<Collider>());
            d.transform.localScale = Vector3.one * 0.055f;
            var r = d.GetComponent<Renderer>();
            r.sharedMaterial = new Material(mat) { name = "LaserDot", color = new Color(1f, 0.25f, 0.2f) };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            dotLight = d.AddComponent<Light>();
            dotLight.type = LightType.Point;
            dotLight.color = new Color(1f, 0.15f, 0.1f);
            dotLight.range = 0.9f;
            dotLight.intensity = 2.2f;
            dotLight.shadows = LightShadows.None;
            dot = d.transform;
            d.SetActive(false);
        }

        void SetLaser(bool on)
        {
            if (LaserOn == on) return;
            LaserOn = on;
            Viewmodel?.SetLaser(on);
            if (beam != null) beam.gameObject.SetActive(on);
            if (dot != null) dot.gameObject.SetActive(on);
            if (on) { laserIdle = 0f; uses[(int)LeftItem.Laser]++; if (laserLoop == null) laserLoop = AudioManager.PlayLoop(Sfx.LaserHum, transform.position, 0.22f); AudioManager.Play(Sfx.Zap, null, 0.4f, 1.4f); }
            else if (laserLoop != null) { AudioManager.StopLoop(laserLoop); laserLoop = null; }
        }

        void TickLaser(float dt)
        {
            EnsureLaserVisuals();
            SetLaser(true);

            var cam = Cam;
            Vector3 p = cam.position + cam.forward * 20f;
            Vector3 n = -cam.forward;
            if (Physics.Raycast(cam.position, cam.forward, out var hit, 25f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) { p = hit.point; n = hit.normal; }
            ApplyLaserAt(p, n, dt);
        }

        /// <summary>Laser dot lands at p: visuals, cat lure, appliance dunk. Public for tests / bots.</summary>
        public void ApplyLaserAt(Vector3 p, Vector3 n, float dt)
        {
            if (laserLocked) return;
            laserIdle = 0f;
            battery -= dt;
            if (battery <= 0f) { battery = 0f; laserLocked = true; SetLaser(false); AudioManager.Play(Sfx.FuseDown, null, 0.4f, 2f); return; }
            EnsureLaserVisuals();
            SetLaser(true);
            var cam = Cam;
            LaserDot = p;
            dot.position = p + n * 0.012f;
            var lens = Viewmodel != null ? Viewmodel.LeftMuzzle : null;
            Vector3 from = lens != null ? lens.position : cam.position - cam.up * 0.1f;
            beam.SetPosition(0, from);
            beam.SetPosition(1, p);
            if (laserLoop != null) laserLoop.transform.position = transform.position;
            laserSparkT -= dt;
            if (laserSparkT <= 0f) { laserSparkT = 0.12f; JuiceVfxPool.Play(Vfx.LaserSpark, p + n * 0.02f, Quaternion.LookRotation(n), null, 0.6f); }
            dotLight.intensity = 1.8f + Mathf.Sin(Time.time * 40f) * 0.4f;

            if (MS == null) return;
            foreach (var pest in MS.Pests)
            {
                if (pest == null || pest.kind != PestKind.Cat || !pest.IsActiveInWorld) continue;
                if (Vector3.Distance(pest.transform.position, p) > 11f) continue;
                if (!pest.LureTo(p, 0.35f)) continue;
                if (lureBannerCd <= 0f) { lureBannerCd = 4f; FeelDirector.Popup(pest.CenterPosition + Vector3.up * 0.5f, "!!", new Color(1f, 0.45f, 0.4f), 1.3f); }
                TryLaserDunk(pest, p);
            }
        }

        /// <summary>Lead the Cat right into an empty appliance with the dot: instant disposal.</summary>
        void TryLaserDunk(PestBaseAI cat, Vector3 dotPos)
        {
            foreach (var a in SandboxAppliance.All)
            {
                if (a == null || !a.CanAccept(cat) || a.kind == ApplianceKind.Chandelier) continue;
                Vector3 ap = a.transform.position;
                Vector3 dd = dotPos - ap; dd.y = 0f;
                if (dd.magnitude > 0.9f) continue;
                Vector3 cd2 = cat.transform.position - ap; cd2.y = 0f;
                if (cd2.magnitude > 0.95f) continue;
                a.Accept(cat, true);
                GameEventBus.Banner("LASER LURE!", new Color(1f, 0.35f, 0.3f), 1.1f);
                AudioManager.Play(Sfx.SlideWhistle, ap, 0.9f, 1.2f);
                SetLaser(false);
                return;
            }
        }

        void OnDisable() { SetLaser(false); }
    }
}
