using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SixtyFun.Cats
{
    public enum Tool { None, Roller, Mop, Spray }

    /// <summary>Legs, hands and tools of the painter. Executes orders, decides nothing.</summary>
    public class PainterBody : MonoBehaviour
    {
        public GameObject rollerPrefab, mopPrefab, sprayPrefab;
        public CharacterAnimator Clips { get; private set; }
        public CharacterFace Face { get; private set; }
        public Transform Head { get; private set; }
        public Transform Hat { get; private set; }
        public Transform CarrySocket { get; private set; }
        public Vector3 HeadPoint => Head.position + Vector3.up * 0.24f;
        public float Speed => velocity.magnitude;
        public Vector3 Velocity => velocity;
        public bool Moving { get; private set; }
        public Tool InHand { get; private set; }
        public PainterLife Life { get; private set; }
        /// <summary>The tool in his fist turns about this.</summary>
        public Transform Grip { get; private set; }
        public Vector3 GripPoint => Grip.position;
        /// <summary>A tool made for a first-person camera is small in a big man's fist; from the floor it has to be read across the room.</summary>
        public float ToolScale(Tool t) => t == Tool.Roller ? 1.3f : t == Tool.Mop ? 1.5f : 1.5f;

        static int agentType = -1;
        static NavMeshDataInstance navInstance;
        NavMeshQueryFilter filter;
        NavMeshPath path;
        readonly Vector3[] corners = new Vector3[64];
        int cornerCount, corner;
        Vector3 goal, velocity, last;
        float repath, stuck, wantSpeed, stepLeft, skidUntil;
        readonly Dictionary<Tool, GameObject> tools = new Dictionary<Tool, GameObject>();

        void Awake()
        {
            Clips = GetComponent<CharacterAnimator>();
            Face = SfUtil.GetOrAdd<CharacterFace>(gameObject);
            Head = SfUtil.FindDeep(transform, "Head");
            Hat = SfUtil.FindDeep(transform, "Hat");
            CarrySocket = SfUtil.FindDeep(transform, "CarrySocket");
            var bow = SfUtil.FindDeep(transform, "Painter_Bowler"); if (bow != null) bow.gameObject.SetActive(false);
            // the socket bone has its own axes: hand tools hang on a child that is aligned with the body at rest
            var hand = SfUtil.FindDeep(transform, "ToolSocket");
            var grip = Grip = new GameObject("Grip").transform;
            grip.SetPositionAndRotation(hand.position, transform.rotation); grip.SetParent(hand, true);
            Add(Tool.Roller, rollerPrefab, grip, new Vector3(0f, 0f, 0.06f), Quaternion.identity, ToolScale(Tool.Roller));
            Add(Tool.Mop, mopPrefab, grip, new Vector3(0f, 0f, 0f), Quaternion.identity, ToolScale(Tool.Mop));
            Add(Tool.Spray, sprayPrefab, grip, new Vector3(0f, 0f, 0.05f), Quaternion.identity, ToolScale(Tool.Spray));
            Life = SfUtil.GetOrAdd<PainterLife>(gameObject); Life.Bind(this); Clips.PawDown += OnFoot;
            path = new NavMeshPath();
            BuildNav();
        }

        void Add(Tool t, GameObject prefab, Transform grip, Vector3 pos, Quaternion rot, float scale)
        {
            if (prefab == null) return;
            var go = Instantiate(prefab, grip);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = Vector3.one * scale;
            SfUtil.SetLayerRecursive(go, gameObject.layer);
            go.SetActive(false);
            tools[t] = go;
        }

        public void Hold(Tool t)
        {
            InHand = t;
            foreach (var kv in tools) kv.Value.SetActive(kv.Key == t);
        }

        public Transform ToolRoot(Tool t) => tools.TryGetValue(t, out var g) ? g.transform : transform;

        // ------------------------------------------------------------------ navigation
        /// <summary>A painter-sized NavMesh (the pests' one runs under tables). Baked once per scene load.</summary>
        void BuildNav()
        {
            if (navInstance.valid) navInstance.Remove();
            if (agentType < 0) agentType = NavMesh.CreateSettings().agentTypeID;
            var s = NavMesh.GetSettingsByID(agentType);
            s.agentRadius = 0.3f; s.agentHeight = 1.7f; s.agentClimb = 0.2f; s.agentSlope = 30f; s.overrideVoxelSize = true; s.voxelSize = 0.07f;
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(Vector3.zero, new Vector3(40f, 12f, 40f));
            int mask = ~((1 << SfLayers.Pest) | (1 << SfLayers.Viewmodel) | (1 << 2));
            NavMeshBuilder.CollectSources(bounds, mask, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            // loose buckets and the swinging door leaf never block the way
            sources.RemoveAll(x => x.component != null && (x.component.GetComponentInParent<KnockablePaintBucket>() != null || x.component.GetComponentInParent<SwingingFrontDoor>() != null));
            navInstance = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(s, sources, bounds, Vector3.zero, Quaternion.identity));
            filter = new NavMeshQueryFilter { agentTypeID = agentType, areaMask = NavMesh.AllAreas };
        }

        void OnDestroy() { if (navInstance.valid) navInstance.Remove(); }

        public bool Sample(Vector3 p, float radius, out Vector3 on)
        {
            on = p;
            // Limit the snap so overlapping rooms cannot select each other's floor.
            if (!NavMesh.SamplePosition(p + Vector3.up * 0.05f, out var hit, radius, filter)
                || Mathf.Abs(hit.position.y - p.y) > 1.22f) return false;
            on = hit.position;
            return true;
        }

        public float PathLength(Vector3 to)
        {
            if (!Sample(transform.position, 1.5f, out var a) || !Sample(to, 1.6f, out var b)) return 99f;
            if (!NavMesh.CalculatePath(a, b, filter, path) || path.status != NavMeshPathStatus.PathComplete) return 99f;
            int n = path.GetCornersNonAlloc(corners); float len = 0f;
            for (int i = 1; i < n; i++) len += Vector3.Distance(corners[i - 1], corners[i]);
            repath = 0f; cornerCount = 0;                                  // the shared buffer was overwritten
            return len;
        }

        public bool Near(Vector3 p, float r)
        {
            Vector3 d = p - transform.position;
            if (Mathf.Abs(d.y) > 0.4f) return false;
            d.y = 0f;
            return d.sqrMagnitude < r * r;
        }

        /// <summary>Walk there. True when within tolerance.</summary>
        public bool MoveTo(Vector3 to, float speed, float tolerance = 0.25f)
        {
            if (Near(to, tolerance)) { Stop(); return true; }
            if ((to - goal).sqrMagnitude > 0.16f) repath = Mathf.Min(repath, 0.05f);
            goal = to; wantSpeed = speed; Moving = true;
            return false;
        }

        public void Stop() { Moving = false; stuck = 0f; }
        public void Halt() { Moving = false; velocity = Vector3.zero; }
        public bool Stuck => stuck > 1.4f;
        public void ClearStuck() => stuck = 0f;
        public bool Skidding => Time.time < skidUntil;

        public void FaceTo(Vector3 p, float rate = 420f)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), rate * Time.deltaTime);
        }

        /// <summary>Thrown, not walking: along the floor as long as there is floor.</summary>
        public bool Slide(Vector3 step) { if (!Sample(transform.position + step, 0.3f, out var on) || Mathf.Abs(on.y - transform.position.y) > 0.3f || (on - transform.position - step).magnitude > 0.12f) return false; transform.position = on; last = on; return true; }

        public void Teleport(Vector3 p, Quaternion r) { transform.SetPositionAndRotation(p, r); velocity = Vector3.zero; last = p; cornerCount = 0; Stop(); }

        public void Tick(float dt)
        {
            Vector3 wish = Vector3.zero;
            if (Moving)
            {
                repath -= dt;
                if (repath <= 0f || cornerCount < 2)
                {
                    repath = 0.22f;
                    if (Sample(transform.position, 1.5f, out var a) && Sample(goal, 1.8f, out var b)
                        && NavMesh.CalculatePath(a, b, filter, path) && path.status == NavMeshPathStatus.PathComplete)
                    { cornerCount = path.GetCornersNonAlloc(corners); corner = 1; }
                    else cornerCount = 0;
                }
                while (corner < cornerCount - 1 && Near(corners[corner], 0.22f)) corner++;
                Vector3 next = cornerCount > 1 ? corners[Mathf.Min(corner, cornerCount - 1)] : transform.position;
                wish = next - transform.position; wish.y = 0f;
                float left = wish.magnitude;
                wish = left > 0.03f ? wish / left * wantSpeed : Vector3.zero;
                if (corner >= cornerCount - 1 && left < 0.5f) wish *= Mathf.Clamp(left / 0.5f, 0.35f, 1f);
            }
            bool run = wantSpeed > 4.3f;
            if (run && velocity.magnitude > 3.8f && wish.sqrMagnitude > 1f && Vector3.Angle(velocity, wish) > 70f && Time.time > skidUntil + 0.5f)
            {
                skidUntil = Time.time + 0.28f;                             // a heavy man in a tight corner
                AudioManager.Play(Sfx.StickSwish, transform.position, 0.6f, 0.8f);
                JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.9f);
            }
            velocity = Vector3.MoveTowards(velocity, wish, (Skidding ? 11f : run ? 19f : 26f) * dt);
            Vector3 p = transform.position + velocity * dt;
            if (Sample(p, 0.6f, out var on) && Mathf.Abs(on.y - transform.position.y) < 0.42f)
                transform.position = on;
            if (velocity.sqrMagnitude > 0.2f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(velocity), (run ? 520f : 400f) * dt);
            float real = (transform.position - last).magnitude / dt; last = transform.position;
            stuck = Moving && real < 0.35f ? stuck + dt : Mathf.Max(0f, stuck - dt * 2f);
            stepLeft -= velocity.magnitude * dt;
            if (Clips.Stride > 0f) stepLeft = 0.8f;                        // the drawn feet make the sound, see OnFoot
            else if (stepLeft <= 0f && velocity.magnitude > 0.8f) { stepLeft = 0.8f; AudioManager.Play(Sfx.Step, transform.position, 0.7f, 0.85f); }
        }

        /// <summary>A sole of the drawn gait hits the floor: 0 left, 1 right.</summary>
        void OnFoot(int foot)
        {
            float v = Speed; if (v < 0.5f) return; bool heavy = Clips.Current == "Stomp" || Clips.Current == "Run";
            Vector3 at = transform.position + transform.right * (foot == 0 ? -0.18f : 0.18f);
            AudioManager.Play(Sfx.Step, at, heavy ? 1f : Mathf.Lerp(0.55f, 0.85f, v / 4.5f), (heavy ? 0.75f : 0.86f) + (foot == 0 ? 0f : 0.03f));
            if (heavy && Clips.Current == "Stomp") JuiceVfxPool.Play(Vfx.DustPuff, at, Quaternion.identity, null, 0.35f);
        }

        int pace;                                                          // 0 stands, 1 walks, 2 trots
        /// <summary>
        /// Legs follow the real speed: generated gaits, no sliding feet. style is how he goes when he goes fast: "Hurry" about his work, "Stomp" when it boils, "Run" after a cat.
        /// With a tool in the hand the right arm carries it.
        /// </summary>
        public void Locomotion(string style = "Hurry", string idle = "Idle")
        {
            float v = Speed; if (style == "Walk") style = "Hurry";
            if (Skidding) { Clips.Play("Skid", 0.05f, 1.2f); return; }
            pace = v < 0.25f ? 0 : v > (pace == 2 ? 2.2f : 2.7f) ? 2 : 1;
            bool tool = InHand != Tool.None;
            if (pace == 2) Clips.Gait(style == "Hurry" && tool ? "HurryTool" : style, v, 0.14f);
            else if (pace == 1) Clips.Gait(tool ? "WalkTool" : "Walk", v, 0.16f);
            else if (Mathf.Abs(turning) > 70f && idle == "Idle") Clips.Gait("Shuffle", Mathf.Abs(turning) * 0.0035f, 0.12f);
            else Clips.Play(idle, 0.18f, 0.8f);
        }

        /// <summary>One gait at the real speed, standing still when he stands.</summary>
        public void Pace(string gait, string still, float fade = 0.12f) { if (Speed > 0.25f) Clips.Gait(gait, Speed, fade); else Clips.Play(still, 0.16f); }

        float turning, yawWas;
        void Update() { if (Time.deltaTime <= 0f) return; float y = transform.eulerAngles.y; turning = Mathf.Lerp(turning, Mathf.DeltaAngle(yawWas, y) / Time.deltaTime, 1f - Mathf.Exp(-12f * Time.deltaTime)); yawWas = y; }
    }
}
