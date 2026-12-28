using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// FPP gloved forearms + tools on the Viewmodel layer (URP overlay camera, zero wall clipping), fully procedural (v3):
    ///  - spring sway that lags mouse look with overshoot, figure-8 walk bob, lowered sprint pose, breathing idle
    ///  - two-segment finger curls per finger (knuckle + tip, staggered per finger), thumb + thumb tip
    ///  - right hand context tools: roller strokes with nap spin, wallpaper paste-brush sweeps, HAMMER wind-up + strike,
    ///    putty-knife scrapes, mop figure-8 swishes, bazooka recoil, vacuum rumble
    ///  - left hand items: spray bottle (squeeze), squeaky mallet (overhead bonk), air horn (raise + blast shake),
    ///    net launcher (recoil kick), laser pointer (steady aim) - each swap dips the left hand out and back in
    ///  - actions: tool-swap dip, grab lunge, stuff shove, throw swing, scruff shake, boot punt with anticipation.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class PainterViewmodelRig : MonoBehaviour
    {
        public enum VmTool { Roller, Brush, Bazooka, Vacuum, Hammer, Putty, Mop }

        public PainterController painter;
        public GameObject handsPrefab, rollerPrefab, brushPrefab, sprayPrefab, bazookaPrefab, vacuumPrefab, bootPrefab;
        public GameObject hammerPrefab, puttyPrefab, mopPrefab, malletPrefab, hornPrefab, netLauncherPrefab, laserPrefab;
        public float toolScale = 0.95f;

        public Transform HoldAnchor { get; private set; }
        public Transform SprayNozzle { get; private set; }
        /// <summary>Front tip of the current left-hand item (net muzzle, laser lens, horn bell, mallet head).</summary>
        public Transform LeftMuzzle => leftMuzzles != null ? leftMuzzles[(int)leftItem] : null;
        public bool Built { get; private set; }
        public VmTool MainTool => mainTool;
        public LeftItem CurrentLeftItem => leftItem;

        struct Spring3
        {
            public Vector3 x, v;
            public Vector3 Step(Vector3 target, float freq, float damp, float dt)
            {
                float w = 2f * Mathf.PI * freq;
                v += (w * w * (target - x) - 2f * damp * w * v) * dt;
                x += v * dt;
                return x;
            }
        }

        Transform swayRoot, hands, handL, handR, fingersL, fingersR, thumbL, thumbR, thumbTipL, thumbTipR;
        Transform roller, rollerCyl, brush, spray, sprayTrigger, bazooka, vacuum, hammer, putty, mop, boot, bootPivot, toolRoot, leftRoot;
        Transform[] leftItems, leftMuzzles;
        readonly Transform[] fingerL = new Transform[4], fingerR = new Transform[4], tipL = new Transform[4], tipR = new Transform[4];
        readonly Quaternion[] fingerLRest = new Quaternion[4], fingerRRest = new Quaternion[4], tipLRest = new Quaternion[4], tipRRest = new Quaternion[4];
        Vector3 handRRest, handLRest;
        Quaternion fingersLRest, fingersRRest, thumbLRest, thumbRRest, thumbTipLRest, thumbTipRRest;
        VmTool mainTool = VmTool.Roller, pendingTool;
        LeftItem leftItem = LeftItem.Spray, pendingLeft;
        bool painting, vacuuming, holding, laserOn;
        float sprayT, recoilT, puntT = -1f, shakeT = -1f, stuffT = -1f, throwT = -1f, swapT = -1f, leftSwapT = -1f, grabT = -1f;
        float strikeT = -1f, leftUseT = -1f, bobPhase, strokePhase, gripL, gripR;
        Spring3 swayPos, swayRot, recoilSpring, handRSpring, handLSpring;

        // ================================================================== v7 choreography layers
        public readonly BootKickChoreography BootChoreo = new BootKickChoreography();
        public readonly CatShakeChoreography ShakeChoreo = new CatShakeChoreography();
        public readonly SprayBottleAnimator SprayAnim = new SprayBottleAnimator();
        public readonly MalletAnimator MalletAnim = new MalletAnimator();
        public readonly AirHornAnimator HornAnim = new AirHornAnimator();
        public readonly RenovationToolAnimator WorkAnim = new RenovationToolAnimator();
        public bool BootVisible => boot != null && boot.gameObject.activeSelf;
        public Transform BootTransform => boot;
        PestBaseAI shakePest;
        TrailRenderer bootTrail;
        Vector3 bootBaseScale = Vector3.one;
        Quaternion[] leftSeatRot; Vector3[] leftSeatScale;
        static readonly Vector3 HoldRestPos = new Vector3(0.05f, -0.3f, 0.72f);
        static readonly Quaternion HoldRestRot = Quaternion.Euler(0, 200f, 0);

        public static VmTool FromWorkTool(WorkTool t)
        {
            switch (t)
            {
                case WorkTool.PasteBrush: return VmTool.Brush;
                case WorkTool.Hammer: return VmTool.Hammer;
                case WorkTool.PuttyKnife: return VmTool.Putty;
                case WorkTool.Mop: return VmTool.Mop;
                default: return VmTool.Roller;
            }
        }

        // ================================================================== grips (v6)
        /// <summary>
        /// How a tool sits in a fist. The glove model's curled fingers leave a channel along the hand's local X axis
        /// (thumb on -X for the right hand, +X for the left). Each tool declares where its handle is gripped, which way the
        /// handle points (toward the head / top) and which way its business end faces; the rig then seats the handle
        /// exactly in that channel, so no handle ever passes through the fingers. The hand itself is rolled around the
        /// forearm (and pitched / yawed) per tool so the tool reads well on screen.
        /// </summary>
        [System.Serializable]
        public class GripSpec
        {
            public string name;
            public Vector3 grip;          // handle grip centre (tool local, model units)
            public Vector3 up = Vector3.up;   // handle axis toward the head / top (tool local)
            public Vector3 fwd = Vector3.forward; // business end / face (tool local)
            public float roll;            // extra spin around the handle (deg)
            public float scale = 0.95f;
            public float curl = 0.86f;    // finger curl 0..1.15
            public Vector3 thumb = Vector3.up;      // where the thumb (= the handle's top) points, rig space
            public Vector3 len = Vector3.forward;   // where the back of the hand (wrist -> knuckles) points, rig space
            public Vector3 handOffset;    // extra hand position (rig local)
            public Vector3 seat;          // nudge of the handle inside the fist channel (hand local)
            public GripSpec() { }
            public GripSpec(string n, Vector3 g, Vector3 u, Vector3 f, float r, float s, float c, Vector3 th, Vector3 ln, Vector3 ho) { name = n; grip = g; up = u; fwd = f; roll = r; scale = s; curl = c; thumb = th; len = ln; handOffset = ho; }
        }

        [System.Serializable] class GripTable { public GripSpec[] right; public GripSpec[] left; }

        /// <summary>Centre of the fist channel in Hand pivot space (between the palm and the curled fingertips).</summary>
        public static Vector3 FistSocket = new Vector3(0f, 0.032f, 0.034f);   // v6 CC0 low-poly arms (longer fingers than the old glove)

        // right hand: VmTool order Roller, Brush, Bazooka, Vacuum, Hammer, Putty, Mop
        public static GripSpec[] RightGrips =
        {
            new GripSpec("Roller", new Vector3(0, -0.045f, 0), Vector3.up, Vector3.forward, 0f, 0.95f, 0.88f, new Vector3(-0.25f, 0.92f, -0.2f), new Vector3(0.05f, 0.2f, 1f), Vector3.zero),
            new GripSpec("Brush", new Vector3(0, -0.035f, 0), Vector3.up, Vector3.forward, 0f, 0.95f, 0.88f, new Vector3(-0.25f, 0.92f, -0.2f), new Vector3(0.05f, 0.2f, 1f), Vector3.zero),
            new GripSpec("Bazooka", new Vector3(0, -0.03f, 0), Vector3.up, Vector3.forward, 0f, 0.8f, 0.7f, new Vector3(0f, 1f, 0.05f), Vector3.forward, new Vector3(-0.03f, 0.03f, 0f)),
            new GripSpec("Vacuum", new Vector3(0, -0.03f, -0.02f), Vector3.up, Vector3.forward, 0f, 0.8f, 0.78f, new Vector3(0f, 1f, 0.05f), Vector3.forward, Vector3.zero),
            new GripSpec("Hammer", new Vector3(0, -0.075f, 0), Vector3.up, Vector3.forward, 0f, 0.95f, 0.9f, new Vector3(-0.3f, 0.9f, -0.15f), new Vector3(0f, 0.15f, 1f), Vector3.zero),
            new GripSpec("Putty", new Vector3(0, -0.04f, 0), Vector3.up, Vector3.forward, 0f, 0.95f, 0.9f, new Vector3(-0.3f, 0.9f, -0.1f), new Vector3(0f, 0.1f, 1f), Vector3.zero),
            new GripSpec("Mop", new Vector3(0, -0.012f, -0.02f), new Vector3(0, 0.299f, -0.954f), new Vector3(0, 0.954f, 0.299f), 0f, 0.92f, 0.86f, new Vector3(0.2f, 0.55f, -0.8f), new Vector3(0f, 0.8f, 0.55f), Vector3.zero),
        };

        // left hand: LeftItem order Spray, Mallet, AirHorn, NetLauncher, Laser
        public static GripSpec[] LeftGrips =
        {
            new GripSpec("Spray", new Vector3(0, 0.083f, 0), Vector3.up, Vector3.forward, 0f, 0.85f, 0.8f, new Vector3(0.05f, 1f, 0.1f), Vector3.forward, Vector3.zero),
            new GripSpec("Mallet", new Vector3(0, -0.07f, 0), Vector3.up, Vector3.right, 0f, 0.95f, 0.9f, new Vector3(0.3f, 0.9f, -0.15f), new Vector3(0f, 0.15f, 1f), Vector3.zero),
            new GripSpec("AirHorn", new Vector3(0, -0.01f, 0), Vector3.up, Vector3.forward, 0f, 0.95f, 0.55f, new Vector3(0f, 1f, 0.05f), Vector3.forward, Vector3.zero),
            new GripSpec("NetLauncher", new Vector3(0, -0.035f, 0), Vector3.up, Vector3.forward, 0f, 0.88f, 0.72f, new Vector3(0f, 1f, 0.05f), Vector3.forward, Vector3.zero),
            new GripSpec("Laser", new Vector3(0, 0f, -0.02f), Vector3.forward, Vector3.up, 0f, 1.45f, 0.82f, new Vector3(0.1f, 0.1f, 1f), new Vector3(0f, 1f, -0.1f), Vector3.zero),
        };

        /// <summary>Editor iteration: Recordings/grip_tuning.json (same shape as the tables) overrides them at build time.</summary>
        static void LoadTuning()
        {
            if (!Application.isEditor) return;
            string path = System.IO.Path.Combine("Recordings", "grip_tuning.json");
            if (!System.IO.File.Exists(path)) return;
            try
            {
                var t = JsonUtility.FromJson<GripTable>(System.IO.File.ReadAllText(path));
                if (t != null && t.right != null && t.right.Length == RightGrips.Length) RightGrips = t.right;
                if (t != null && t.left != null && t.left.Length == LeftGrips.Length) LeftGrips = t.left;
            }
            catch (System.Exception e) { Debug.LogWarning("[60s] grip_tuning.json: " + e.Message); }
        }

        public static string DumpTuning() => JsonUtility.ToJson(new GripTable { right = RightGrips, left = LeftGrips }, true);

        /// <summary>Seats a tool's handle in the fist channel of a hand (side +1 right, -1 left).</summary>
        static void Seat(Transform tool, GripSpec g, float side)
        {
            if (tool == null || g == null) return;
            Vector3 thumb = new Vector3(-side, 0f, 0f);
            Vector3 len = Quaternion.AngleAxis(g.roll, thumb) * Vector3.up;
            Vector3 fwd = Vector3.ProjectOnPlane(g.fwd, g.up);
            if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.Cross(g.up, Vector3.right);
            Quaternion q = Quaternion.LookRotation(len, thumb) * Quaternion.Inverse(Quaternion.LookRotation(fwd.normalized, g.up.normalized));
            tool.localRotation = q;
            tool.localScale = Vector3.one * g.scale;
            tool.localPosition = FistSocket + g.seat - q * (g.grip * g.scale);
        }

        /// <summary>Hand pivot rest rotation from the spec's thumb / back-of-hand directions (side +1 right, -1 left).</summary>
        static Quaternion HandRest(GripSpec g, float side)
        {
            if (g == null || g.thumb.sqrMagnitude < 1e-6f) return Quaternion.identity;
            Vector3 xt = -side * g.thumb.normalized;
            Vector3 yt = Vector3.ProjectOnPlane(g.len, xt);
            if (yt.sqrMagnitude < 1e-6f) yt = Vector3.ProjectOnPlane(Vector3.forward, xt);
            yt.Normalize();
            return Quaternion.LookRotation(Vector3.Cross(xt, yt), yt);
        }

        GripSpec RightSpec => RightGrips[Mathf.Clamp((int)mainTool, 0, RightGrips.Length - 1)];
        GripSpec LeftSpec => LeftGrips[Mathf.Clamp((int)leftItem, 0, LeftGrips.Length - 1)];
        Quaternion restR = Quaternion.identity, restL = Quaternion.identity;
        Vector3 restOffR, restOffL;
        bool restInit;

        /// <summary>Re-seats every tool from the current tables (editor tuning).</summary>
        public void ReseatAll()
        {
            for (int i = 0; i < RightGrips.Length; i++) Seat(ToolTransform((VmTool)i), RightGrips[i], 1f);
            for (int i = 0; i < LeftGrips.Length && i < leftItems.Length; i++) Seat(leftItems[i], LeftGrips[i], -1f);
            CacheLeftSeats();
            restInit = false;
        }

        /// <summary>Gadget item layers (bottle slosh, mallet bend + smear, horn bell pulse) rotate / scale about the grip.</summary>
        void ApplyLeftItemPose()
        {
            if (leftSeatRot == null) return;
            PoseItem((int)LeftItem.Spray, SprayAnim.ItemEuler, Vector3.one);
            PoseItem((int)LeftItem.Mallet, MalletAnim.ItemEuler, MalletAnim.ItemScale);
            PoseItem((int)LeftItem.AirHorn, Vector3.zero, HornAnim.ItemScale);
        }

        void PoseItem(int i, Vector3 euler, Vector3 scale)
        {
            if (i >= leftItems.Length || leftItems[i] == null || i >= LeftGrips.Length) return;
            var g = LeftGrips[i];
            var t = leftItems[i];
            Quaternion q = leftSeatRot[i] * Quaternion.Euler(euler);
            Vector3 sc = Vector3.Scale(leftSeatScale[i], scale);
            t.localRotation = q;
            t.localScale = sc;
            t.localPosition = FistSocket + g.seat - q * Vector3.Scale(g.grip, sc);
        }

        void CacheLeftSeats()
        {
            leftSeatRot = new Quaternion[leftItems.Length]; leftSeatScale = new Vector3[leftItems.Length];
            for (int i = 0; i < leftItems.Length; i++) if (leftItems[i]) { leftSeatRot[i] = leftItems[i].localRotation; leftSeatScale[i] = leftItems[i].localScale; }
        }

        void Awake() { Build(); }

        public void Build()
        {
            if (Built) return;
            Built = true;
            LoadTuning();
            swayRoot = new GameObject("VM_SwayRoot").transform;
            swayRoot.SetParent(transform, false);

            hands = Spawn(handsPrefab, swayRoot, "VM_Hands", PrimitiveType.Cube, new Vector3(0.5f, 0.1f, 0.1f));
            handL = SfUtil.FindDeep(hands, "Hand_L_Pivot") ?? MakeChild(hands, "Hand_L_Pivot", new Vector3(-0.22f, -0.25f, 0.42f));
            handR = SfUtil.FindDeep(hands, "Hand_R_Pivot") ?? MakeChild(hands, "Hand_R_Pivot", new Vector3(0.22f, -0.25f, 0.42f));
            fingersL = SfUtil.FindDeep(hands, "Fingers_L_Pivot"); fingersR = SfUtil.FindDeep(hands, "Fingers_R_Pivot");
            thumbL = SfUtil.FindDeep(hands, "Thumb_L_Pivot"); thumbR = SfUtil.FindDeep(hands, "Thumb_R_Pivot");
            thumbTipL = SfUtil.FindDeep(hands, "Thumb_L_Tip_Pivot"); thumbTipR = SfUtil.FindDeep(hands, "Thumb_R_Tip_Pivot");
            for (int i = 0; i < 4; i++)
            {
                fingerL[i] = SfUtil.FindDeep(hands, "Finger_L_" + (i + 1) + "_Pivot");
                fingerR[i] = SfUtil.FindDeep(hands, "Finger_R_" + (i + 1) + "_Pivot");
                tipL[i] = SfUtil.FindDeep(hands, "Finger_L_" + (i + 1) + "_Tip_Pivot");
                tipR[i] = SfUtil.FindDeep(hands, "Finger_R_" + (i + 1) + "_Tip_Pivot");
                if (fingerL[i]) fingerLRest[i] = fingerL[i].localRotation;
                if (fingerR[i]) fingerRRest[i] = fingerR[i].localRotation;
                if (tipL[i]) tipLRest[i] = tipL[i].localRotation;
                if (tipR[i]) tipRRest[i] = tipR[i].localRotation;
            }
            if (fingersL) fingersLRest = fingersL.localRotation;
            if (fingersR) fingersRRest = fingersR.localRotation;
            if (thumbL) thumbLRest = thumbL.localRotation;
            if (thumbR) thumbRRest = thumbR.localRotation;
            if (thumbTipL) thumbTipLRest = thumbTipL.localRotation;
            if (thumbTipR) thumbTipRRest = thumbTipR.localRotation;
            handRRest = handR.localPosition; handLRest = handL.localPosition;
            handRSpring.x = handRRest; handLSpring.x = handLRest;

            // ---- right hand tools (bigger in v3)
            toolRoot = new GameObject("VM_ToolGrip").transform;
            toolRoot.SetParent(handR, false);
            roller = Spawn(rollerPrefab, toolRoot, "VM_Roller", PrimitiveType.Cylinder, new Vector3(0.05f, 0.15f, 0.05f));
            rollerCyl = SfUtil.FindDeep(roller, "Roller_Cylinder_Pivot");
            brush = Spawn(brushPrefab, toolRoot, "VM_Brush", PrimitiveType.Cube, new Vector3(0.25f, 0.06f, 0.04f));
            hammer = Spawn(hammerPrefab, toolRoot, "VM_Hammer", PrimitiveType.Cube, new Vector3(0.03f, 0.28f, 0.03f));
            putty = Spawn(puttyPrefab, toolRoot, "VM_PuttyKnife", PrimitiveType.Cube, new Vector3(0.08f, 0.2f, 0.01f));
            mop = Spawn(mopPrefab, toolRoot, "VM_Mop", PrimitiveType.Cylinder, new Vector3(0.03f, 0.3f, 0.03f));
            bazooka = Spawn(bazookaPrefab, toolRoot, "VM_Bazooka", PrimitiveType.Cylinder, new Vector3(0.16f, 0.25f, 0.16f));
            vacuum = Spawn(vacuumPrefab, toolRoot, "VM_Vacuum", PrimitiveType.Cylinder, new Vector3(0.06f, 0.25f, 0.06f));
            float s = toolScale;
            for (int i = 0; i < RightGrips.Length; i++) Seat(ToolTransform((VmTool)i), RightGrips[i], 1f);

            // ---- left hand items
            leftRoot = new GameObject("VM_LeftGrip").transform;
            leftRoot.SetParent(handL, false);
            int nLeft = System.Enum.GetValues(typeof(LeftItem)).Length;
            leftItems = new Transform[nLeft];
            leftMuzzles = new Transform[nLeft];
            spray = Spawn(sprayPrefab, leftRoot, "VM_Spray", PrimitiveType.Cylinder, new Vector3(0.08f, 0.1f, 0.08f));
            sprayTrigger = SfUtil.FindDeep(spray, "Trigger_Pivot");
            SprayNozzle = MakeChild(spray, "Nozzle", new Vector3(0, 0.128f, 0.1f));

            leftItems[(int)LeftItem.Spray] = spray; leftMuzzles[(int)LeftItem.Spray] = SprayNozzle;

            var mallet = Spawn(malletPrefab, leftRoot, "VM_Mallet", PrimitiveType.Cube, new Vector3(0.12f, 0.06f, 0.06f));

            leftItems[(int)LeftItem.Mallet] = mallet; leftMuzzles[(int)LeftItem.Mallet] = MakeChild(mallet, "Head", new Vector3(0f, 0.265f, 0.02f));

            var horn = Spawn(hornPrefab, leftRoot, "VM_AirHorn", PrimitiveType.Cylinder, new Vector3(0.06f, 0.08f, 0.06f));

            leftItems[(int)LeftItem.AirHorn] = horn; leftMuzzles[(int)LeftItem.AirHorn] = MakeChild(horn, "Bell", new Vector3(0f, 0.16f, 0.06f));

            var net = Spawn(netLauncherPrefab, leftRoot, "VM_NetLauncher", PrimitiveType.Cube, new Vector3(0.07f, 0.09f, 0.22f));

            leftItems[(int)LeftItem.NetLauncher] = net; leftMuzzles[(int)LeftItem.NetLauncher] = MakeChild(net, "Muzzle", new Vector3(0f, 0.07f, 0.32f));

            var laser = Spawn(laserPrefab, leftRoot, "VM_Laser", PrimitiveType.Cylinder, new Vector3(0.025f, 0.08f, 0.025f));

            leftItems[(int)LeftItem.Laser] = laser; leftMuzzles[(int)LeftItem.Laser] = MakeChild(laser, "Lens", new Vector3(0f, 0f, 0.13f));

            for (int i = 0; i < LeftGrips.Length && i < leftItems.Length; i++) Seat(leftItems[i], LeftGrips[i], -1f);
            CacheLeftSeats();

            bootPivot = new GameObject("VM_BootPivot").transform;
            bootPivot.SetParent(swayRoot, false);
            bootPivot.localPosition = new Vector3(0.12f, -0.62f, 0.15f);
            boot = Spawn(bootPrefab, bootPivot, "VM_MopStick", PrimitiveType.Cube, new Vector3(0.04f, 1.05f, 0.04f));
            boot.localPosition = Vector3.zero;
            bootBaseScale = boot.localScale;
            // white motion streak off the blade (only emits during the strike)
            var toe = MakeChild(boot, "BladeTip", new Vector3(0f, -1.06f, 0.3f));
            bootTrail = toe.gameObject.AddComponent<TrailRenderer>();
            bootTrail.time = 0.09f;
            bootTrail.minVertexDistance = 0.01f;
            bootTrail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.045f), new Keyframe(1f, 0f));
            bootTrail.startColor = new Color(1f, 1f, 1f, 0.6f);
            bootTrail.endColor = new Color(1f, 1f, 1f, 0f);
            bootTrail.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { name = "BootStreak" };
            bootTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bootTrail.emitting = false;
            boot.gameObject.SetActive(false);

            HoldAnchor = new GameObject("VM_HoldAnchor").transform;
            HoldAnchor.SetParent(swayRoot, false);
            HoldAnchor.localPosition = new Vector3(0.05f, -0.3f, 0.72f);
            HoldAnchor.localRotation = Quaternion.Euler(0, 200f, 0);

            SfUtil.SetLayerRecursive(swayRoot.gameObject, SfLayers.Viewmodel);
            foreach (var r in swayRoot.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ApplyToolVisibility(VmTool.Roller);
            ApplyLeftVisibility(LeftItem.Spray);
            // v7: a little paint splatter at the wall on every stroke reversal
            WorkAnim.OnStroke = () =>
            {
                var tools = painter != null ? painter.GetComponent<PainterToolSystem>() : null;
                if (tools != null && tools.AimedZone != null)
                    JuiceVfxPool.Play(Vfx.PaintSplat, tools.AimPoint, Quaternion.LookRotation(tools.AimedZone.IsFloor ? Vector3.up : tools.AimedZone.Normal), null, 0.22f);
            };
        }

        static void Pose(Transform t, Vector3 lp, Vector3 euler, float scale)
        {
            if (t == null) return;
            t.localPosition = lp;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = Vector3.one * scale;
        }

        Transform Spawn(GameObject prefab, Transform parent, string name, PrimitiveType fallback, Vector3 fallbackScale)
        {
            GameObject go;
            if (prefab != null) go = Instantiate(prefab, parent, false);
            else
            {
                go = new GameObject(name + "_Fallback");
                go.transform.SetParent(parent, false);
                var p = GameObject.CreatePrimitive(fallback);
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(go.transform, false);
                p.transform.localScale = fallbackScale;
            }
            go.name = name;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            return go.transform;
        }

        static Transform MakeChild(Transform parent, string name, Vector3 lp)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = lp;
            return t;
        }

        Transform ToolTransform(VmTool t)
        {
            switch (t)
            {
                case VmTool.Roller: return roller;
                case VmTool.Brush: return brush;
                case VmTool.Bazooka: return bazooka;
                case VmTool.Vacuum: return vacuum;
                case VmTool.Hammer: return hammer;
                case VmTool.Putty: return putty;
                default: return mop;
            }
        }

        void ApplyToolVisibility(VmTool t)
        {
            mainTool = t;
            foreach (VmTool v in System.Enum.GetValues(typeof(VmTool)))
            {
                var tr = ToolTransform(v);
                if (tr) tr.gameObject.SetActive(!holding && !ToolStolen && v == t);
            }
        }

        void ApplyLeftVisibility(LeftItem item)
        {
            leftItem = item;
            for (int i = 0; i < leftItems.Length; i++)
                if (leftItems[i]) leftItems[i].gameObject.SetActive(!holding && i == (int)item);
        }

        public void SetMainTool(VmTool t)
        {
            if (vacuuming) t = VmTool.Vacuum;
            if (t == mainTool || (swapT >= 0f && t == pendingTool)) return;
            pendingTool = t;
            swapT = 0f; // dip down, swap at the bottom, come back up
        }

        public void SetLeftItem(LeftItem item)
        {
            if (item == leftItem && leftSwapT < 0f) return;
            if (leftSwapT >= 0f && item == pendingLeft) return;
            pendingLeft = item;
            leftSwapT = 0f;
            laserOn = false;
            AudioManager.Play(Sfx.CardFlip, null, 0.5f, 0.8f);
        }

        public void SetPainting(bool on) { painting = on; }
        /// <summary>v9 (T4): the cat ran off with the work tool - the right hand is empty until it is taken back.</summary>
        public bool ToolStolen { get; private set; }
        public void SetToolStolen(bool on) { if (ToolStolen == on) return; ToolStolen = on; ApplyToolVisibility(mainTool); }
        public void SetVacuum(bool on) { if (vacuuming != on) { vacuuming = on; SetMainTool(on ? VmTool.Vacuum : VmTool.Roller); } }
        public void SetHolding(bool on)
        {
            if (on && !holding) grabT = 0f;
            holding = on;
            ApplyToolVisibility(mainTool);
            ApplyLeftVisibility(leftItem);
        }
        public void SetLaser(bool on) { laserOn = on; }
        public void PlaySpray() { sprayT = 1f; SprayAnim.Play(); }

        // ---- v7 choreographies
        public void PlayBootKick()
        {
            puntT = -1f;
            BootChoreo.Play();
            if (boot) boot.gameObject.SetActive(true);
            if (bootTrail) bootTrail.Clear();
        }

        /// <summary>v9: the stick swing from the strike frame on (front-door HOME RUN out of your hands).</summary>
        public void PlaySlapThrough()
        {
            PlayBootKick();
            BootChoreo.PlayAt(BootKickChoreography.WindUp - 0.02f);
            AudioManager.Play(Sfx.StickSwish, null, 0.7f, 1.05f);
        }

        public void CancelBootKick()
        {
            BootChoreo.Cancel();
            if (boot && puntT < 0f) boot.gameObject.SetActive(false);
        }

        public void PlayCatShake(PestBaseAI p, float snatch, float shake)
        {
            shakePest = p;
            ShakeChoreo.Play(snatch, shake);
            ShakeChoreo.OnReversal = sign =>
            {
                painter?.Rig.Kick(pitch: sign * 1.5f, posY: -sign * 0.014f);
                AudioManager.Play(Sfx.ShakePump, null, 0.8f, sign > 0 ? 0.92f : 1.08f, true);   // whump-whump, synced to each reversal
                painter?.AddTrauma(0.05f);
                if (shakePest != null && HoldAnchor != null)
                    JuiceVfxPool.Play(shakePest.kind == PestKind.Bird ? Vfx.Feathers : Vfx.Fur, HoldAnchor.position, Quaternion.identity, SfUtil.PestColor(shakePest.kind), 0.35f);
            };
        }

        public void CancelCatShake()
        {
            ShakeChoreo.Cancel();
            shakePest = null;
            if (HoldAnchor) { HoldAnchor.localPosition = HoldRestPos; HoldAnchor.localRotation = HoldRestRot; }
        }

        public void PlayMallet(System.Action contact) { leftUseT = -1f; MalletAnim.Play(contact, painter != null ? painter.Rig : null); }
        public void PlayHorn(System.Action blast) { leftUseT = -1f; HornAnim.Play(blast, painter != null ? painter.Rig : null); }
        public void PlayStrike() { strikeT = 0f; }
        public void PlayLeftUse() { leftUseT = 0f; if (leftItem == LeftItem.Spray) { sprayT = 1f; SprayAnim.Play(); } }
        public void PlayRecoil() { recoilT = 1f; recoilSpring.v += new Vector3(0f, 0.6f, -2.6f); }
        public void PlayPunt() { puntT = 0f; if (boot) boot.gameObject.SetActive(true); AudioManager.Play(Sfx.Whoosh, null, 0.8f); }
        public void PlayShake(float seconds) { shakeT = seconds; }
        public void PlayStuff() { stuffT = 0f; }
        public void PlayThrow() { throwT = 0f; }

        void LateUpdate()
        {
            var ms = MatchStateController.Instance;
            bool visible = ms == null || ms.Phase == MatchPhase.Playing || ms.Phase == MatchPhase.Paused || ms.Phase == MatchPhase.Tutorial;
            if (swayRoot.gameObject.activeSelf != visible) swayRoot.gameObject.SetActive(visible);
            if (!visible || painter == null) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            float t = Time.time;
            var cmd = painter.ControlsEnabled ? painter.Commands : default;
            float spd = painter.Velocity.magnitude;
            bool sprint = painter.Sprinting && spd > 5f;

            // ---- look sway (lags, overshoots)
            Vector2 look = Vector2.ClampMagnitude(cmd.look * 0.06f, 6f);
            swayRot.Step(new Vector3(look.y * 1.2f, -look.x * 1.4f, -look.x * 2.2f), 3.2f, 0.42f, dt);
            swayPos.Step(new Vector3(-look.x * 0.004f, -look.y * 0.003f, 0f), 3.2f, 0.42f, dt);
            recoilSpring.Step(Vector3.zero, 4f, 0.32f, dt);

            // ---- locomotion
            bobPhase += dt * (spd * (sprint ? 1.9f : 1.6f));
            float moveK = Mathf.Clamp01(spd / 5f);
            Vector3 bob = new Vector3(Mathf.Sin(bobPhase) * 0.014f, -Mathf.Abs(Mathf.Cos(bobPhase)) * 0.018f, 0f) * moveK;
            Vector3 breathe = new Vector3(0f, Mathf.Sin(t * 1.6f) * 0.004f, 0f) * (1f - moveK);
            Vector3 sprintPos = sprint ? new Vector3(0.03f, -0.06f, -0.03f) : Vector3.zero;
            Vector3 sprintRot = sprint ? new Vector3(14f, -10f, 6f) : Vector3.zero;

            // ---- tool swap dip (right) / item swap dip (left)
            float swapDip = 0f, leftDip = 0f;
            if (swapT >= 0f)
            {
                swapT += dt;
                float k = Mathf.Clamp01(swapT / 0.26f);
                swapDip = Mathf.Sin(k * Mathf.PI);
                if (k >= 0.5f && mainTool != pendingTool) ApplyToolVisibility(pendingTool);
                if (k >= 1f) swapT = -1f;
            }
            if (leftSwapT >= 0f)
            {
                leftSwapT += dt;
                float k = Mathf.Clamp01(leftSwapT / 0.28f);
                leftDip = Mathf.Sin(k * Mathf.PI);
                if (k >= 0.5f && leftItem != pendingLeft) ApplyLeftVisibility(pendingLeft);
                if (k >= 1f) leftSwapT = -1f;
            }

            // ---- action offsets on the whole rig
            Vector3 actPos = Vector3.zero, actRot = Vector3.zero;
            if (shakeT > 0f)
            {
                shakeT -= dt;
                actPos += new Vector3(Mathf.Sin(t * 55f) * 0.11f, Mathf.Sin(t * 37f) * 0.03f, 0f);
                actRot += new Vector3(0, 0, Mathf.Sin(t * 55f) * 16f);
            }
            if (stuffT >= 0f)
            {
                stuffT += dt;
                float k = Mathf.Clamp01(stuffT / 0.45f);
                float shove = k < 0.35f ? -Mathf.Sin(k / 0.35f * Mathf.PI * 0.5f) * 0.4f : Mathf.Sin((k - 0.35f) / 0.65f * Mathf.PI);
                actPos += new Vector3(0, 0.03f * shove, 0.3f * shove);
                actRot += new Vector3(12f * shove, 0, 0);
                if (k >= 1f) stuffT = -1f;
            }
            if (throwT >= 0f)
            {
                throwT += dt;
                float k = Mathf.Clamp01(throwT / 0.35f);
                float swing = k < 0.3f ? -k / 0.3f : 1f - (k - 0.3f) / 0.7f;
                actPos += new Vector3(0.05f * swing, 0.06f * swing, 0.18f * Mathf.Max(0f, swing));
                actRot += new Vector3(-25f * swing, 0, -10f * swing);
                if (k >= 1f) throwT = -1f;
            }
            if (grabT >= 0f)
            {
                grabT += dt;
                float k = Mathf.Clamp01(grabT / 0.3f);
                actPos += new Vector3(0, 0, 0.16f * Mathf.Sin(k * Mathf.PI));
                if (k >= 1f) grabT = -1f;
            }
            // ---- v7: boot kick + vertical shake choreographies (scaled dt: hit-stop freezes them on the impact frame)
            BootChoreo.Tick(dt);
            ShakeChoreo.Tick(dt);
            if (HoldAnchor != null)
            {
                if (ShakeChoreo.Active)
                {
                    HoldAnchor.localPosition = ShakeChoreo.AnchorPos;
                    HoldAnchor.localRotation = HoldRestRot * Quaternion.Euler(ShakeChoreo.AnchorEuler);
                    if (shakePest != null && shakePest.State == PestState.Grabbed && shakePest.transform.parent == HoldAnchor)
                    {
                        shakePest.transform.localScale = Vector3.Scale(shakePest.BaseScale * shakePest.holdScale, ShakeChoreo.PestScale);
                        if (shakePest.Anim != null) shakePest.Anim.ExternalAccel = swayRoot.TransformDirection(ShakeChoreo.AnchorAccel);
                    }
                }
                else if (shakePest != null) CancelCatShake();
            }
            Vector3 holdDelta = HoldAnchor != null ? HoldAnchor.localPosition - HoldRestPos : Vector3.zero;

            if (vacuuming) { actPos += Random.insideUnitSphere * 0.004f + new Vector3(0, 0, Mathf.Sin(t * 9f) * 0.01f); actRot += new Vector3(4f, 0, 0); }

            swayRoot.localPosition = swayPos.x + bob + breathe + sprintPos + actPos + recoilSpring.x * 0.05f;
            swayRoot.localRotation = Quaternion.Euler(swayRot.x + sprintRot + actRot + new Vector3(-recoilSpring.x.z * 9f, 0, 0));

            // ---- right hand: tool-specific motion
            Vector3 rTarget = handRRest + new Vector3(0, -0.14f * swapDip, 0), rRot = new Vector3(swapDip * 28f, 0, 0);
            float strikeAngle = 0f;
            if (strikeT >= 0f)
            {
                // hammer: quick wind-up (head tips back toward you), then a snappy forward/down strike, settle
                strikeT += dt;
                float k = Mathf.Clamp01(strikeT / 0.22f);
                strikeAngle = k < 0.3f ? -38f * Mathf.Sin(k / 0.3f * Mathf.PI * 0.5f) : k < 0.55f ? Mathf.Lerp(-38f, 52f, (k - 0.3f) / 0.25f) : 52f * (1f - (k - 0.55f) / 0.45f);
                if (k >= 1f) strikeT = -1f;
            }
            if (holding) rTarget = new Vector3(0.11f, -0.26f, 0.54f) + holdDelta;
            else
            {
                rRot.x += strikeAngle;
                rTarget += new Vector3(0f, -strikeAngle * 0.0012f, Mathf.Max(0f, strikeAngle) * 0.0018f);
                // v7 rhythmic swipes (roller / brush) with press-in contact bounce
                bool swipeTool = mainTool == VmTool.Roller || mainTool == VmTool.Brush;
                WorkAnim.Tick(dt, painting && swipeTool, mainTool == VmTool.Brush);
                rTarget += WorkAnim.HandPos;
                rRot += WorkAnim.HandEuler + BootChoreo.HandREuler;
                if (painting)
                {
                    switch (mainTool)
                    {
                        case VmTool.Roller:
                        case VmTool.Brush:
                            strokePhase += dt * 9f;
                            break;
                        case VmTool.Putty:
                            strokePhase += dt * 14f;
                            rTarget += new Vector3(-0.05f + Mathf.Sin(strokePhase) * 0.035f, 0.05f + Mathf.Cos(strokePhase * 0.5f) * 0.02f, 0.12f);
                            rRot += new Vector3(12f + Mathf.Sin(strokePhase) * 10f, 0, Mathf.Sin(strokePhase) * 12f);
                            break;
                        case VmTool.Mop:
                            strokePhase += dt * 6f;
                            rTarget += new Vector3(Mathf.Sin(strokePhase) * 0.09f, -0.02f, 0.06f + Mathf.Sin(strokePhase * 2f) * 0.03f);
                            rRot += new Vector3(6f, Mathf.Sin(strokePhase) * 16f, Mathf.Sin(strokePhase) * 10f);
                            break;
                    }
                }
            }
            if (!restInit) { restR = HandRest(RightSpec, 1f); restL = HandRest(LeftSpec, -1f); restOffR = RightSpec.handOffset; restOffL = LeftSpec.handOffset; restInit = true; }
            float rk = 1f - Mathf.Exp(-12f * dt);
            restR = Quaternion.Slerp(restR, holding ? Quaternion.identity : HandRest(RightSpec, 1f), rk);
            restOffR = Vector3.Lerp(restOffR, holding ? Vector3.zero : RightSpec.handOffset, rk);
            handRSpring.Step(rTarget + restOffR, 4.5f, 0.6f, dt);
            handR.localPosition = handRSpring.x;
            handR.localRotation = Quaternion.Slerp(handR.localRotation, Quaternion.Euler(rRot) * restR, 1f - Mathf.Exp(-34f * dt));
            float sq = 1f + (painting ? Mathf.Sin(strokePhase * 2f) * 0.04f : 0f);
            handR.localScale = new Vector3(1f / Mathf.Sqrt(sq), sq, 1f / Mathf.Sqrt(sq));

            // ---- left hand: item use
            sprayT = Mathf.MoveTowards(sprayT, 0f, dt * 5f);
            Vector3 lTarget = handLRest + new Vector3(0, -0.15f * leftDip, 0), lRot = new Vector3(leftDip * 30f, 0, 0);
            float trigger = sprayT;
            if (leftUseT >= 0f)
            {
                leftUseT += dt;
                switch (leftItem)
                {
                    case LeftItem.Mallet:
                    {
                        float k = Mathf.Clamp01(leftUseT / 0.32f);
                        float a = k < 0.35f ? -55f * Mathf.Sin(k / 0.35f * Mathf.PI * 0.5f) : k < 0.6f ? Mathf.Lerp(-55f, 70f, (k - 0.35f) / 0.25f) : 70f * (1f - (k - 0.6f) / 0.4f);
                        lRot += new Vector3(a, 0f, -a * 0.15f);
                        lTarget += new Vector3(0.05f * Mathf.Max(0f, a) / 70f, 0.06f * Mathf.Max(0f, -a) / 55f, 0.12f * Mathf.Max(0f, a) / 70f);
                        if (k >= 1f) leftUseT = -1f;
                        break;
                    }
                    case LeftItem.AirHorn:
                    {
                        float k = Mathf.Clamp01(leftUseT / 0.8f);
                        float up = Mathf.Sin(Mathf.Min(1f, k * 4f) * Mathf.PI * 0.5f) * (1f - Mathf.Max(0f, (k - 0.75f) / 0.25f));
                        lTarget += new Vector3(0.06f * up, 0.1f * up, 0.06f * up) + Random.insideUnitSphere * 0.006f * up;
                        lRot += new Vector3(-20f * up + Mathf.Sin(t * 70f) * 3f * up, 0f, 0f);
                        trigger = Mathf.Max(trigger, up);
                        if (k >= 1f) leftUseT = -1f;
                        break;
                    }
                    case LeftItem.NetLauncher:
                    {
                        float k = Mathf.Clamp01(leftUseT / 0.35f);
                        float kick = Mathf.Exp(-k * 6f) * Mathf.Sin(Mathf.Min(1f, k * 6f) * Mathf.PI * 0.5f);
                        lTarget += new Vector3(0f, 0.03f * kick, -0.09f * kick);
                        lRot += new Vector3(-28f * kick, 0f, 0f);
                        trigger = Mathf.Max(trigger, kick);
                        if (k >= 1f) leftUseT = -1f;
                        break;
                    }
                    default:
                        if (leftUseT > 0.2f) leftUseT = -1f;
                        break;
                }
            }
            if (laserOn && leftItem == LeftItem.Laser)
            {
                lTarget += new Vector3(0.05f, 0.06f, 0.1f) + new Vector3(Mathf.Sin(t * 17f), Mathf.Cos(t * 13f), 0f) * 0.002f;
                lRot += new Vector3(-6f, -6f, 0f);
                trigger = 1f;
            }
            // ---- v7 left-hand gadget layers
            SprayAnim.Tick(dt, handL.localPosition);
            MalletAnim.Tick(dt);
            HornAnim.Tick(dt);
            if (leftItem == LeftItem.Spray) { lTarget += SprayAnim.HandPos; lRot += SprayAnim.HandEuler; trigger = Mathf.Max(trigger, SprayAnim.Trigger); }
            if (leftItem == LeftItem.Mallet) { lTarget += MalletAnim.HandPos; lRot += MalletAnim.HandEuler; }
            if (leftItem == LeftItem.AirHorn) { lTarget += HornAnim.HandPos; lRot += HornAnim.HandEuler; trigger = Mathf.Max(trigger, Mathf.Max(0f, HornAnim.Thumb)); }
            lRot += BootChoreo.HandLEuler;
            ApplyLeftItemPose();
            if (holding) { lTarget = new Vector3(-0.1f, -0.27f, 0.54f) + holdDelta; lRot = Vector3.zero; }
            else lTarget += new Vector3(0, sprayT * 0.02f, sprayT * 0.1f);
            restL = Quaternion.Slerp(restL, holding ? Quaternion.identity : HandRest(LeftSpec, -1f), rk);
            restOffL = Vector3.Lerp(restOffL, holding ? Vector3.zero : LeftSpec.handOffset, rk);
            handLSpring.Step(lTarget + restOffL, 4.5f, 0.6f, dt);
            handL.localPosition = handLSpring.x;
            handL.localRotation = Quaternion.Slerp(handL.localRotation, Quaternion.Euler(lRot + new Vector3(-sprayT * 14f, 0, 0)) * restL, 1f - Mathf.Exp(-34f * dt));
            if (sprayTrigger) sprayTrigger.localRotation = Quaternion.Euler(-sprayT * 30f, 0, 0);

            // ---- fingers: two-segment grip (0 open .. 1 fist), staggered per finger, squeeze on trigger
            float gR = holding ? 1f : RightSpec.curl;
            float gL = holding ? 1f : LeftSpec.curl;
            gR += strikeT >= 0f ? 0.1f : 0f;
            gL += trigger * 0.18f;
            if (holding) { gR += Mathf.Sin(t * 30f) * 0.08f; gL += Mathf.Cos(t * 27f) * 0.08f; }
            gripR = Mathf.Lerp(gripR, gR, 1f - Mathf.Exp(-14f * dt));
            gripL = Mathf.Lerp(gripL, gL, 1f - Mathf.Exp(-14f * dt));
            CurlHand(fingersR, fingersRRest, fingerR, fingerRRest, tipR, tipRRest, thumbR, thumbRRest, thumbTipR, thumbTipRRest, gripR, 1f, 0f, t);
            // laser: thumb presses the button (index stays a touch straighter)
            CurlHand(fingersL, fingersLRest, fingerL, fingerLRest, tipL, tipLRest, thumbL, thumbLRest, thumbTipL, thumbTipLRest, gripL, -1f, leftItem == LeftItem.Laser ? 0.35f : leftItem == LeftItem.Spray ? -0.15f : 0f, t);

            // ---- tool details
            if (rollerCyl && mainTool == VmTool.Roller) rollerCyl.Rotate(Vector3.right, WorkAnim.SpinDegPerSec * dt, Space.Self);
            recoilT = Mathf.MoveTowards(recoilT, 0f, dt * 4f);
            if (bazooka) { var bg = RightGrips[(int)VmTool.Bazooka]; Seat(bazooka, bg, 1f); bazooka.localPosition += bazooka.localRotation * new Vector3(0f, 0f, -recoilT * 0.06f / Mathf.Max(0.01f, bg.scale)) * bg.scale; }
            if (vacuum && vacuuming) { Seat(vacuum, RightGrips[(int)VmTool.Vacuum], 1f); vacuum.localRotation *= Quaternion.Euler(Mathf.Sin(t * 40f) * 1.5f, 0f, Mathf.Sin(t * 33f)); }

            // ---- v7 boot kick (choreographed) + hand flare
            if (BootChoreo.Active || (boot != null && boot.gameObject.activeSelf && puntT < 0f))
            {
                if (boot.gameObject.activeSelf != BootChoreo.BootVisible) boot.gameObject.SetActive(BootChoreo.BootVisible);
                bootPivot.localPosition = BootChoreo.BootPos;
                bootPivot.localRotation = Quaternion.Euler(BootChoreo.BootEuler);
                boot.localScale = Vector3.Scale(bootBaseScale, BootChoreo.BootScale);
                if (bootTrail) bootTrail.emitting = BootChoreo.Streaking;
                handL.localPosition += BootChoreo.HandLOffset;
                handR.localPosition += BootChoreo.HandROffset;
            }

            // ---- boot punt: wind-up then kick
            if (puntT >= 0f)
            {
                puntT += dt;
                float k = Mathf.Clamp01(puntT / 0.42f);
                float wind = Mathf.SmoothStep(0f, 1f, k / 0.24f) * (1f - Mathf.SmoothStep(0f, 1f, (k - 0.24f) / 0.16f));
                float kick = k >= 0.25f ? Mathf.Sin((k - 0.25f) / 0.75f * Mathf.PI) : 0f;
                bootPivot.localRotation = Quaternion.Euler(25f * wind - 80f * kick, 0, 0);
                bootPivot.localPosition = new Vector3(0.12f, -0.66f - 0.05f * wind + 0.4f * kick, 0.1f - 0.05f * wind + 0.45f * kick);
                if (k >= 1f) { puntT = -1f; boot.gameObject.SetActive(false); }
            }
        }

        /// <summary>Knuckle + tip curl per finger, little finger curls most, index least (natural grip cascade).</summary>
        static void CurlHand(Transform group, Quaternion groupRest, Transform[] knuckles, Quaternion[] knuckleRest, Transform[] tips, Quaternion[] tipRest,
                             Transform thumb, Quaternion thumbRest, Transform thumbTip, Quaternion thumbTipRest, float grip, float side, float indexLift, float t)
        {
            grip = Mathf.Clamp(grip, 0f, 1.15f);
            bool segmented = knuckles[0] != null;
            if (group) group.localRotation = groupRest * Quaternion.Euler(segmented ? grip * 8f : grip * 72f, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                float cascade = 0.88f + i * 0.06f;
                float g = grip * cascade - (i == 0 ? indexLift : 0f);
                float spread = (i - 1.5f) * 2.5f * (1f - grip) * side;
                if (knuckles[i]) knuckles[i].localRotation = knuckleRest[i] * Quaternion.Euler(g * 68f, spread, 0);
                if (tips[i]) tips[i].localRotation = tipRest[i] * Quaternion.Euler(g * 78f, 0, 0);
            }
            if (thumb) thumb.localRotation = thumbRest * Quaternion.Euler(grip * 26f, 0, -grip * 34f * side);
            if (thumbTip) thumbTip.localRotation = thumbTipRest * Quaternion.Euler(grip * 40f, 0, 0);
        }
    }
}
