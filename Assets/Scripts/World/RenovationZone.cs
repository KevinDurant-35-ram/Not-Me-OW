using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum ZoneSurface { Paint, Wallpaper, WoodFloor, TileFloor }
    public enum WorkTool { None, Roller, PasteBrush, Hammer, PuttyKnife, Mop }

    /// <summary>
    /// A whole wall or floor section renovated in two sequential stages (v3):
    ///   Wallpaper wall : A = roll the base coat over the whole wall      -> B = hang wallpaper strip by strip
    ///   Paint wall     : A = fill every crack with the putty knife (spots) -> B = paint
    ///   Wood floor     : A = hammer every loose nail (spots)               -> B = varnish
    ///   Tile floor     :                                                     B = mop
    /// Clean (0..1) = average of both stages and is weighted by area into global progress. Max values remember how far each
    /// stage got, so sabotaged area is "damage" that is spot-fixed 2.2x faster (x1/1.5 under Black Tar). Pests tear the top
    /// stage first, then pry nails / re-crack putty.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class RenovationZone : MonoBehaviour, IRoundResettable
    {
        public string zoneId = "Zone";
        public RoomId room = RoomId.Living;
        public ZoneSurface surface = ZoneSurface.Paint;
        public bool startsClean;
        public Color cleanTint = Color.white;
        public Color midTint = new Color(0.97f, 0.94f, 0.87f);
        public Vector2 texScale = Vector2.one;
        [Tooltip("Contribution to global progress (area in m²).")]
        public float weight = 1f;
        public int strips = 6;

        [Header("Runtime")]
        [Range(0, 1)] public float stageA;
        [Range(0, 1)] public float stageB;
        [Range(0, 1)] public float maxA;
        [Range(0, 1)] public float maxB;
        public bool tar;
        /// <summary>Cats mode: Wreckage draws the tears and the hanging paper, the three fixed flaps stay away.</summary>
        [System.NonSerialized] public bool LocalDamage;
        /// <summary>Cats mode: Wreckage gave this surface its own material and drives it.</summary>
        [System.NonSerialized] public bool OwnSkin;

        public readonly List<WorkSpot> spots = new List<WorkSpot>();
        public static readonly List<RenovationZone> All = new List<RenovationZone>();

        /// <summary>v6 simple work: one hold-LMB stage per surface (no base coat, no nails / cracks).</summary>
        public static bool Simple => MatchStateController.Balance != null && MatchStateController.Balance.simpleWork;
        public bool HasStageA => !Simple && surface != ZoneSurface.TileFloor;
        public bool SpotStage => !Simple && spots.Count > 0;
        public bool StageADone => !HasStageA || stageA >= 0.999f;
        public int ActiveStage => StageADone ? 1 : 0;
        public float Clean => HasStageA ? (stageA + stageB) * 0.5f : stageB;
        public float Damage => HasStageA ? ((maxA - stageA) + (maxB - stageB)) * 0.5f : maxB - stageB;
        /// <summary>
        /// What this surface is worth to the shared bar, 0..1. Cats mode: a wall with a hole in it does not count as nearly done, so the first rips weigh about three times
        /// their area and the last ones less. Fresh work and a bare wall are worth the same as before.
        /// </summary>
        public float BarValue => LocalDamage && !IsFloor && maxB > 0.001f ? Clean * Mathf.Pow(Mathf.Clamp01(Clean / maxB), 2f) : Clean;
        public bool IsFinished => Clean >= 0.999f;
        public bool IsFloor => surface == ZoneSurface.WoodFloor || surface == ZoneSurface.TileFloor;
        public bool UnderAttack => Time.time - lastSabotageTime < 0.4f;
        public PestKind LastAttacker { get; private set; }
        public float LastSabotageTime => lastSabotageTime;
        public Vector3 Normal => IsFloor ? Vector3.up : transform.forward;
        public Bounds WorldBounds => col != null ? col.bounds : rend.bounds;
        public float Highlight { get; set; }
        /// <summary>Where the Painter last worked on this zone (popups spawn there).</summary>
        public Vector3 LastWorkPoint { get; set; }
        public float LastWorkTime { get; set; } = -10f;
        float pendingGain, lastPopupTime = -10f;
        bool lastStageADone;
        public int SpotsRemaining { get { int n = 0; foreach (var s in spots) if (!s.Done) n++; return n; } }

        public WorkTool RequiredTool
        {
            get
            {
                if (!StageADone)
                    return surface == ZoneSurface.Wallpaper ? WorkTool.Roller : surface == ZoneSurface.Paint ? WorkTool.PuttyKnife : WorkTool.Hammer;
                return surface == ZoneSurface.Wallpaper ? WorkTool.PasteBrush : surface == ZoneSurface.TileFloor ? WorkTool.Mop : WorkTool.Roller;
            }
        }

        public string StageLabel
        {
            get
            {
                if (IsFinished) return "DONE";
                if (!StageADone)
                    return surface == ZoneSurface.Wallpaper ? "ROLL THE BASE COAT" : surface == ZoneSurface.Paint ? "FILL THE CRACKS (" + SpotsRemaining + " LEFT)" : "HAMMER THE NAILS (" + SpotsRemaining + " LEFT)";
                return surface == ZoneSurface.Wallpaper ? "HANG THE WALLPAPER" : surface == ZoneSurface.Paint ? "PAINT THE WALL" : surface == ZoneSurface.WoodFloor ? "VARNISH THE FLOOR" : "MOP THE FLOOR";
            }
        }

        Renderer rend;
        Collider col;
        MaterialPropertyBlock mpb;
        float lastSabotageTime = -10f, lastSabotageEventTime = -10f, spotDebt;
        bool dirty = true;
        float lastAttackShown, lastHiShown;
        readonly List<GameObject> flaps = new List<GameObject>();

        static readonly int CleanId = Shader.PropertyToID("_CleanProgress");
        static readonly int ProgAId = Shader.PropertyToID("_ProgressA");
        static readonly int SabId = Shader.PropertyToID("_SabotageAmount");
        static readonly int AttackId = Shader.PropertyToID("_UnderAttack");
        static readonly int TarId = Shader.PropertyToID("_TarMode");
        static readonly int HiId = Shader.PropertyToID("_Highlight");
        static readonly int TintId = Shader.PropertyToID("_CleanTint");
        static readonly int MidTintId = Shader.PropertyToID("_MidTint");
        static readonly int ScaleId = Shader.PropertyToID("_TexScale");
        static readonly int UseMidId = Shader.PropertyToID("_UseMid");
        static readonly int WipeBId = Shader.PropertyToID("_WipeModeB");
        static readonly int StripsId = Shader.PropertyToID("_Strips");

        GameBalanceConfig B => MatchStateController.Balance;

        void Awake()
        {
            rend = GetComponent<Renderer>();
            col = GetComponent<Collider>();
            mpb = new MaterialPropertyBlock();
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void Start() { ResetState(); MatchStateController.Instance?.RegisterZone(this); }
        void OnDestroy() { MatchStateController.Instance?.UnregisterZone(this); }

        public void RegisterSpot(WorkSpot s) { if (!spots.Contains(s)) spots.Add(s); }
        public void UnregisterSpot(WorkSpot s) { spots.Remove(s); }

        void ResetState()
        {
            foreach (var s in spots) if (s != null) s.SetDone(startsClean);
            float v = startsClean ? 1f : 0f;
            stageA = maxA = HasStageA ? v : 1f;
            stageB = maxB = v;
            tar = false;
            spotDebt = 0f;
            LastWorkTime = -10f;
            lastSabotageTime = -10f;
            lastStageADone = StageADone;
            foreach (var f in flaps) if (f != null) f.SetActive(false);
            dirty = true;
        }

        public void ResetForRound(bool full) => ResetState();

        public float StageSeconds(int stage)
        {
            var b = B;
            if (Simple) return IsFloor ? b.simpleFloorSeconds : b.simpleWallSeconds;
            switch (surface)
            {
                case ZoneSurface.Wallpaper: return stage == 0 ? b.wallpaperBaseSeconds : b.wallpaperHangSeconds;
                case ZoneSurface.Paint: return b.wallPaintSeconds;
                case ZoneSurface.WoodFloor: return b.floorVarnishSeconds;
                default: return b.tileMopSeconds;
            }
        }

        float StageScale => HasStageA ? 2f : 1f;   // overall fraction -> stage fraction

        /// <summary>Continuous tool work on the current stage. Returns the overall Clean delta.
        /// Does nothing while the zone is waiting on discrete spots (nails / cracks).</summary>
        public float ApplyWork(float dt, float speedMul)
        {
            var b = B;
            float before = Clean;
            if (!StageADone)
            {
                if (SpotStage) return 0f;
                stageA = Advance(stageA, ref maxA, dt, speedMul, StageSeconds(0));
            }
            else stageB = Advance(stageB, ref maxB, dt, speedMul, StageSeconds(1));
            AfterChange(before);
            return Clean - before;
        }

        float Advance(float v, ref float max, float dt, float mul, float seconds)
        {
            var b = B;
            float rate = mul / Mathf.Max(0.1f, seconds);
            if (v < max - 0.0001f)
            {
                float fix = rate * b.spotFixMultiplier / (tar ? b.tarFixTimeMultiplier : 1f);
                v = Mathf.Min(max, v + fix * dt);
            }
            else
            {
                v = Mathf.Min(1f, v + rate * dt);
                max = Mathf.Max(max, v);
            }
            return v;
        }

        /// <summary>Instant progress (bazooka blast, paint-coated pest assist). Overall fraction; continuous stages only.</summary>
        public bool AddInstantProgress(float amount)
        {
            float before = Clean;
            float s = amount * StageScale;
            if (!StageADone)
            {
                if (SpotStage) return false;
                stageA = Mathf.Clamp01(stageA + s); maxA = Mathf.Max(maxA, stageA);
            }
            else { stageB = Mathf.Clamp01(stageB + s); maxB = Mathf.Max(maxB, stageB); }
            if (Damage <= 0.0001f) tar = false;
            AfterChange(before);
            return true;
        }

        /// <summary>Vacuum / cleanup: restores damaged area directly (overall fraction).</summary>
        public void RepairSabotage(float amount, bool fromRaid = false)
        {
            if (Damage <= 0f) return;
            float before = Clean;
            float s = amount * StageScale;
            if (HasStageA && stageA < maxA && (!SpotStage || fromRaid))
            {
                float repair = Mathf.Min(maxA - stageA, s);
                if (SpotStage)
                {
                    int count = Mathf.FloorToInt(repair * spots.Count + 0.0001f);
                    foreach (var spot in spots)
                    {
                        if (count <= 0) break;
                        if (spot.Done) continue;
                        spot.SetDone(true);
                        count--;
                    }
                    float previous = stageA;
                    int done = 0;
                    foreach (var spot in spots) if (spot.Done) done++;
                    stageA = done / (float)spots.Count;
                    repair = stageA - previous;
                }
                else stageA += repair;
                s -= repair;
            }
            stageB = Mathf.Min(maxB, stageB + Mathf.Max(0f, s));
            AfterChange(before, fromRaid);
        }

        public void ApplySabotage(float amount, PestKind by)
        {
            if (Clean <= 0f) return;
            float beforeDamage = Damage;
            float s = amount * StageScale;
            if (stageB > 0f) { float take = Mathf.Min(stageB, s); stageB -= take; s -= take; }
            if (s > 0f && HasStageA)
            {
                if (SpotStage)
                {
                    spotDebt += s;
                    float per = 1f / Mathf.Max(1, spots.Count);
                    while (spotDebt >= per)
                    {
                        spotDebt -= per;
                        WorkSpot victim = null;
                        int seen = 0;
                        foreach (var sp in spots) if (sp.Done && Random.Range(0, ++seen) == 0) victim = sp;
                        if (victim == null) { spotDebt = 0f; break; }
                        victim.Undo(by);
                    }
                }
                else stageA = Mathf.Max(0f, stageA - s);
            }
            var ms = MatchStateController.Instance;
            if (ms != null && ms.Modifiers.TarMode) tar = true;
            PestCoordinator.Instance?.RecordRaidDamage(this, by, Damage - beforeDamage);
            LastAttacker = by;
            lastSabotageTime = Time.time;
            dirty = true;
            if (surface == ZoneSurface.Wallpaper && by == PestKind.Cat) UpdateFlaps();
            if (Time.time - lastSabotageEventTime > 1.5f)
            {
                lastSabotageEventTime = Time.time;
                GameEventBus.Publish(new ZoneSabotagedEvent { zone = this, by = by });
            }
        }

        /// <summary>Called by WorkSpot when a nail / crack changes state.</summary>
        public void OnSpotChanged()
        {
            if (!SpotStage) return;
            float before = Clean;
            int done = 0;
            foreach (var s in spots) if (s.Done) done++;
            stageA = done / (float)spots.Count;
            maxA = Mathf.Max(maxA, stageA);
            if (stageA < 0.999f && stageB > 0f) { stageB = 0f; }   // can't keep paint/varnish over a popped nail
            AfterChange(before);
        }

        Vector3 PopupPoint => Time.time - LastWorkTime < 0.6f ? LastWorkPoint + Normal * 0.15f : WorldBounds.center + Normal * 0.3f + (IsFloor ? Vector3.up * 0.3f : Vector3.zero);

        void StageCompleted()
        {
            AudioManager.Play(Sfx.StageDone, transform.position, 0.8f);
            string what = surface == ZoneSurface.Wallpaper ? "BASE COAT DONE!" : surface == ZoneSurface.Paint ? "CRACKS FILLED!" : "NAILS IN!";
            FeelDirector.Popup(PopupPoint + Vector3.up * 0.25f, what, new Color(0.62f, 1f, 0.84f), 1.25f);
            FeelDirector.HitStop(0.05f);
            FeelDirector.Punch(new Vector2(0.8f, 0f), 2f);
            JuiceVfxPool.Play(Vfx.Stars, WorldBounds.center + Normal * 0.25f, Quaternion.identity, new Color(1f, 0.9f, 0.5f), 1.4f);
        }

        void AfterChange(float before, bool fromRaid = false)
        {
            dirty = true;
            float delta = Clean - before;
            if (!fromRaid && delta > 0f)
                PestCoordinator.Instance?.ReduceRepairClaims(this, Damage / (Damage + delta));
            var msc = MatchStateController.Instance;
            if (delta > 0f && msc != null && msc.IsLive)
            {
                pendingGain += delta * Mathf.Max(0.01f, weight) / Mathf.Max(0.01f, msc.TotalWeight);
                if (pendingGain >= 0.01f && Time.time - lastPopupTime > 0.28f && Clean < 0.999f)
                {
                    lastPopupTime = Time.time;
                    int pct = Mathf.Max(1, Mathf.RoundToInt(pendingGain * 100f));
                    pendingGain = 0f;
                    FeelDirector.Popup(PopupPoint, "+" + pct + "%", new Color(1f, 0.93f, 0.6f), 0.8f);
                    AudioManager.Play(Sfx.ProgressTick, PopupPoint, 0.45f, 0.9f + msc.GlobalProgress * 0.5f);
                }
            }
            // stage A just finished (any stage type): one clear beat
            if (HasStageA && !lastStageADone && StageADone && Clean < 0.999f) StageCompleted();
            lastStageADone = StageADone;
            if (surface == ZoneSurface.Wallpaper) UpdateFlaps();
            if (Clean >= 0.999f && before < 0.999f)
            {
                stageA = maxA = HasStageA ? 1f : stageA;
                stageB = maxB = 1f;
                tar = false;
                MatchStateController.Instance?.RecordZoneFinished(this);
                GameEventBus.Publish(new ZoneCompletedEvent { zone = this });
                AudioManager.Play(Sfx.ChimeComplete, transform.position, 0.8f);
                pendingGain = 0f;
                FeelDirector.Popup(PopupPoint + Vector3.up * 0.35f, (IsFloor ? "FLOOR DONE!" : "WALL DONE!") + "  +" + Mathf.Max(1, Mathf.RoundToInt(100f * Mathf.Max(0.01f, weight) / Mathf.Max(0.01f, msc != null ? msc.TotalWeight : 1f))) + "%", new Color(0.55f, 1f, 0.8f), 1.6f);
                FeelDirector.HitStop(0.07f);
                FeelDirector.Punch(new Vector2(1.2f, 0f), 3.5f, 0.12f);
                JuiceVfxPool.Play(Vfx.Confetti, WorldBounds.center + Normal * 0.2f, Quaternion.LookRotation(Normal), null, 1.3f);
            }
        }

        // wallpaper strips hang one at a time: report boundary crossings so the tool can slap + puff
        public int StripsHung => surface == ZoneSurface.Wallpaper && StageADone ? Mathf.FloorToInt(stageB * strips + 0.0001f) : 0;
        public Vector3 StripPosition(int i)
        {
            Vector3 right = transform.right; float w = transform.lossyScale.x;
            return transform.position + right * ((i + 0.5f) / Mathf.Max(1, strips) - 0.5f) * w + transform.forward * (transform.lossyScale.z * 0.5f + 0.05f);
        }

        public void DebugCompleteStage()
        {
            if (!StageADone)
            {
                if (SpotStage) { foreach (var s in spots) s.SetDone(true); OnSpotChanged(); }
                else { float before = Clean; stageA = maxA = 1f; AfterChange(before); }
            }
            else { float before = Clean; stageB = maxB = 1f; AfterChange(before); }
        }

        public void DebugCompleteAll() { DebugCompleteStage(); DebugCompleteStage(); }

        /// <summary>3D torn-wallpaper flaps dangle from scratched panels (offset 0.05m from the surface: zero Z-fighting).</summary>
        void UpdateFlaps()
        {
            if (LocalDamage) return;
            float dmg = StageADone ? maxB - stageB : 0f;
            int want = dmg > 0.55f ? 3 : dmg > 0.3f ? 2 : dmg > 0.08f ? 1 : 0;
            while (flaps.Count < 3)
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
                f.name = "TornFlap";
                Destroy(f.GetComponent<Collider>());
                f.transform.SetParent(transform.parent, false);
                var r = f.GetComponent<Renderer>();
                r.sharedMaterial = FlapMaterial();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                int i = flaps.Count;
                Vector3 ls = transform.lossyScale;
                Vector3 surfaceCenter = transform.position + transform.forward * (ls.z * 0.5f + 0.05f);
                f.transform.position = surfaceCenter + transform.right * ((i - 1) * ls.x * 0.28f) + Vector3.up * (ls.y * (0.12f - i * 0.14f));
                f.transform.rotation = Quaternion.LookRotation(-transform.forward, Vector3.up) * Quaternion.Euler(-18f - i * 9f, 0, (i - 1) * 14f);
                f.transform.localScale = new Vector3(0.3f, 0.48f, 1f);
                f.SetActive(false);
                flaps.Add(f);
            }
            for (int i = 0; i < flaps.Count; i++) if (flaps[i] != null && flaps[i].activeSelf != (i < want)) flaps[i].SetActive(i < want);
        }

        static Material flapMat;
        static Material FlapMaterial()
        {
            if (flapMat != null) return flapMat;
            flapMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "TornWallpaperFlap" };
            flapMat.SetColor("_BaseColor", new Color(0.95f, 0.88f, 0.7f));
            flapMat.SetFloat("_Cull", 0f);
            return flapMat;
        }

        void LateUpdate()
        {
            if (OwnSkin) return;
            float attack = UnderAttack ? 1f : 0f;
            if (!dirty && attack <= 0f && Highlight <= 0f && lastAttackShown <= 0f && lastHiShown <= 0f) return;
            rend.GetPropertyBlock(mpb);
            mpb.SetFloat(ProgAId, HasStageA && !SpotStage ? maxA : (Simple && surface == ZoneSurface.Wallpaper ? maxB : 0f));
            mpb.SetFloat(CleanId, maxB);
            float sab = maxB > 0.001f && stageB < maxB ? (maxB - stageB) / maxB : (!SpotStage && maxA > 0.001f && stageA < maxA ? (maxA - stageA) / maxA : 0f);
            mpb.SetFloat(SabId, sab);
            mpb.SetFloat(AttackId, attack);
            mpb.SetFloat(TarId, tar ? 1f : 0f);
            mpb.SetFloat(HiId, Highlight);
            mpb.SetColor(TintId, cleanTint);
            mpb.SetColor(MidTintId, midTint);
            mpb.SetFloat(UseMidId, surface == ZoneSurface.Wallpaper ? 1f : 0f);
            mpb.SetFloat(WipeBId, surface == ZoneSurface.Wallpaper ? 1f : 0f);
            mpb.SetFloat(StripsId, strips);
            mpb.SetVector(ScaleId, new Vector4(texScale.x, texScale.y, 0, 0));
            rend.SetPropertyBlock(mpb);
            lastAttackShown = attack;
            lastHiShown = Highlight;
            Highlight = 0f;
            dirty = false;
        }

        /// <summary>Where a pest should stand to wreck this zone.</summary>
        public Vector3 GetAttackPoint(Vector3 from)
        {
            var bnd = WorldBounds;
            if (IsFloor)
                return new Vector3(Random.Range(bnd.min.x + 0.3f, bnd.max.x - 0.3f), bnd.max.y, Random.Range(bnd.min.z + 0.3f, bnd.max.z - 0.3f));
            Vector3 c = bnd.center;
            Vector3 right = transform.right;
            float half = Mathf.Max(0f, transform.lossyScale.x * 0.5f - 0.3f);
            float along = Mathf.Clamp(Vector3.Dot(from - c, right), -half, half);
            Vector3 p2 = c + right * along + transform.forward * (transform.lossyScale.z * 0.5f + 0.38f);
            p2.y = 0f;
            return p2;
        }

        public float DistanceTo(Vector3 p)
        {
            if (col == null) return Vector3.Distance(p, transform.position);
            return Vector3.Distance(p, col.ClosestPoint(p));
        }
    }
}
