using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Low orbit camera of one player. Never inside a wall: pulls in at once, drifts back out; watches the appliance while its cat is locked up.</summary>
    [DefaultExecutionOrder(300)]
    public class CatCamera : MonoBehaviour
    {
        public static readonly List<CatCamera> All = new List<CatCamera>();
        public PlayerCat cat;
        public Camera cam;
        /// <summary>Join screen: circle the own cat's face.</summary>
        public bool Showcase { get; set; }
        public float distance = 2.75f, height = 0.5f, fov = 62f;
        float Fov => SettingsManager.Instance != null ? SettingsManager.Instance.catFov : fov;
        float Reach => distance * (SettingsManager.Instance != null ? SettingsManager.Instance.catDistance : 1f);
        static bool Shaky => SettingsManager.Instance == null || SettingsManager.Instance.screenShake;

        /// <summary>"Up" on the stick. While the camera swings round to the clawed wall the old direction stays valid, so a held stick keeps its meaning.</summary>
        public Vector3 Forward => Quaternion.Euler(0f, steer ?? yaw, 0f) * Vector3.forward;
        /// <summary>Off = the camera as it was before the polish pass (comparison in the lab).</summary>
        public static bool WallAssist = true;
        float? steer; Vector2 steerStick; float wallSide, wallAngle, wallThink;
        static readonly float[] StandAngles = { 34f, -34f, 10f, -10f, 55f, -55f, 75f, -75f }, RunAngles = { 60f, -60f, 40f, -40f, 20f, -20f, 75f, -75f };
        float yaw, pitch = 17f, dist = 2.75f, trauma, fovNow, sinceLook = 9f;
        Vector3 focus;
        Renderer[] rends, big;
        bool hideCat, hideMan;

        void OnEnable() { All.Add(this); cam = GetComponent<Camera>(); fovNow = Fov; UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += Before; }
        void OnDisable() { All.Remove(this); UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= Before; }

        public void Shake(float s) { if (SettingsManager.Instance == null || SettingsManager.Instance.screenShake) trauma = Mathf.Clamp01(trauma + s * 0.7f); }

        Vector3 punch, punchV; float zoomPunch, zoomV, rush;
        /// <summary>One push in a direction, then back on a spring: says where the force went, which noise cannot. Degrees and degrees of field of view.</summary>
        public void Punch(float p, float y, float roll, float zoom) { if (SettingsManager.Instance != null && !SettingsManager.Instance.screenShake) return; punchV += new Vector3(p, y, roll) * (26f * Calm); zoomV += zoom * (22f * Calm); }
        /// <summary>Share of the pushes and shakes that is left: every action of a cat has one, and all of them at full strength tired the eyes. And how long the player's own look keeps the camera from turning to a wall, seconds.</summary>
        const float Calm = 0.45f, OwnLook = 1.5f;

        public void Snap()
        {
            if (cat == null) return;
            yaw = cat.transform.eulerAngles.y; pitch = 17f; dist = Reach; turnV = roll = danger = claw = 0f; lead = Vector3.zero; punch = punchV = Vector3.zero; zoomPunch = zoomV = rush = 0f;
            focus = cat.transform.position + Vector3.up * height;
        }

        void LateUpdate()
        {
            if (cat == null) return; bool frozen = Time.timeScale == 0f;                      // on pause it stays alive: the settings are chosen by eye
            if (Showcase)
            {
                float a = cat.transform.eulerAngles.y + 180f + Mathf.Sin(Time.time * 0.5f) * 24f;
                Vector3 look = cat.transform.position + Vector3.up * 0.34f;
                transform.position = look - Quaternion.Euler(9f, a, 0f) * Vector3.forward * 1.35f;
                transform.LookAt(look); cam.fieldOfView = 48f;
                return;
            }
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            if (Time.captureDeltaTime > 0f) dt = Time.captureDeltaTime;
            var cmd = frozen ? default : cat.Cmd;
            if (!frozen && StoryRevenge.Of(cat)) { StoryRevenge.Drive(this, dt); fovNow = Fov; focus = Vector3.zero; hideCat = false; hideMan = false; return; }
            var scene = CatchScene.Of(cat);
            if (scene != null && !frozen) { trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.1f); scene.Drive(this, Wobble(), dt); fovNow = Fov; focus = Vector3.zero; hideCat = true; hideMan = false; return; }
            else if (scene != null) return;
            bool jailed = cat.Jailed && cat.CurrentAppliance != null, held = cat.Held;
            sinceLook = cmd.look.sqrMagnitude > 0.0004f ? 0f : sinceLook + dt;
            yaw += cmd.look.x; pitch = Mathf.Clamp(pitch - cmd.look.y, -12f, 62f);

            // turns after the run by itself: always for the arrow layout, gently for sticks and mouse
            bool auto = cat.Input == null || !cat.Input.HasLook;
            Vector3 v = cat.Velocity;
            bool atWall = WallAssist && !jailed && !held && cat.Paw.Scratching && cat.Paw.WallNormal.sqrMagnitude > 0.1f;
            WatchWall(atWall, cmd, v, dt);
            if (v.magnitude > 1.5f && !jailed && !held && wallSide == 0f && steer == null && (auto || sinceLook > 1.4f))
            {
                float diff = Mathf.DeltaAngle(yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg);
                // eases into the turn and out of it; a camera that starts at full speed feels like somebody grabbed it
                turnV = Mathf.Lerp(turnV, Mathf.Abs(diff) < 150f ? diff * (auto ? 3f : 1.3f) : 0f, 1f - Mathf.Exp(-7f * dt));
                if (auto) pitch = Mathf.Lerp(pitch, 18f, dt * 2f);
                turnV += Feel(dt);
            }
            else turnV = Mathf.Lerp(turnV, 0f, 1f - Mathf.Exp(-(sinceLook == 0f ? 40f : 9f) * dt));
            yaw += turnV * dt;
            // hunted: he must fit into the picture behind the cat. Clawing: the view creeps closer to the paper
            var hunter = CatsRound.Instance != null ? CatsRound.Instance.painter : null; bool chased = hunter != null && hunter.Target == cat && cat.Free && hunter.Alert == 2;
            danger = Mathf.MoveTowards(danger, chased ? Mathf.Clamp01(1.35f - Vector3.Distance(hunter.transform.position, cat.transform.position) / 6f) : 0f, dt * (chased ? 2.2f : 0.9f));
            claw = Mathf.MoveTowards(claw, atWall && v.magnitude < 1.8f ? 1f : 0f, dt * (atWall ? 0.55f : 2.5f)); float creep = claw * claw * (3f - 2f * claw);
            Vector3 t = cat.transform.position + Vector3.up * ((held ? 0.35f : height) + (cat.Motion != null ? Mathf.Max(0f, cat.Motion.Height) * 0.6f : 0f));
            // a little ahead of the run, so there is more floor in front of the nose than behind the tail
            Vector3 go = new Vector3(v.x, 0f, v.z); lead = Vector3.Lerp(lead, jailed || held || atWall ? Vector3.zero : Vector3.ClampMagnitude(go * 0.085f, 0.45f) * (1f - 0.5f * danger), 1f - Mathf.Exp(-3.2f * dt));
            if (!jailed && !held && !Physics.Raycast(t, lead.normalized, lead.magnitude + 0.2f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) t += lead;
            if (jailed)
            {
                var a = cat.CurrentAppliance;
                t = a.DunkPoint + Vector3.up * 0.15f;
                float want = Quaternion.LookRotation(a is Doorstep ? a.transform.forward : -a.transform.forward).eulerAngles.y + Mathf.Sin(Time.time * 0.6f) * 16f;
                yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-5f * dt)); pitch = Mathf.Lerp(pitch, 16f, dt * 4f);
            }
            var man = CatsRound.Instance != null ? CatsRound.Instance.painter : null;
            if (held && man != null)
            {
                // in his hands: step in front of both faces, this is the funny part
                Vector3 chest = man.transform.position + Vector3.up * 1.15f, ahead = man.transform.forward; t = chest + ahead * 0.55f;
                // caught at a wall: the point in front of him is inside it, and the camera would film from outside the house
                if (Physics.Raycast(chest, ahead, out var close, 0.95f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) t = chest + ahead * Mathf.Max(0f, close.distance - 0.4f);
                yaw = Mathf.LerpAngle(yaw, man.transform.eulerAngles.y + OpenSide(t, man.transform.eulerAngles.y), 1f - Mathf.Exp(-7f * dt)); pitch = Mathf.Lerp(pitch, 6f, dt * 6f);
            }
            focus = (focus - t).sqrMagnitude > 9f ? t
                : new Vector3(SfUtil.Damp(focus.x, t.x, 22f, dt), SfUtil.Damp(focus.y, t.y, cat.Free && !cat.Grounded && Mathf.Abs(t.y - focus.y) < 0.8f ? 5f : 11f, dt), SfUtil.Damp(focus.z, t.z, 22f, dt));

            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
            float max = jailed ? 2.3f : held ? 2.5f : Reach * (1f - 0.12f * creep) + 0.45f * danger;
            Vector3 pivot = Clear(focus, mask);
            // back against a wall: look over the cat from above instead of crawling into its neck
            float want2 = 0f, best = Room(pivot, pitch, max, mask);
            for (float b = 14f; b <= 56f && best < 1.35f && pitch + b < 78f; b += 14f) { float r = Room(pivot, pitch + b, max, mask); if (r > best + 0.1f) { best = r; want2 = b; } }
            Corner(best, pivot, max, mask, cmd, dt, !jailed && !held && wallSide == 0f);
            lift = Mathf.Lerp(lift, jailed || wallSide != 0f ? 0f : want2, 1f - Mathf.Exp(-(want2 > lift ? 12f : 3f) * dt));
            Quaternion rot = Quaternion.Euler(pitch + lift, yaw, 0f);
            Vector3 back = rot * Vector3.back;
            float free = Room(pivot, pitch + lift, max, mask);
            // in at once, out only when the way has been clear for a moment: door posts and chair legs no longer pump the picture
            if (free < dist - 0.02f) blocked = 0.22f; else blocked -= dt;
            dist = Mathf.Min(blocked > 0f && free > dist ? dist : Mathf.Lerp(dist, free, 1f - Mathf.Exp(-(free < dist ? 40f : 4f) * dt)), free + 0.04f);

            trauma = Mathf.MoveTowards(trauma, 0f, dt * 1.9f);
            Quaternion shake = Wobble();
            // leans into turns like the cat does, and the hand holding it starts to tremble when he is close
            roll = Mathf.Lerp(roll, Shaky && cat.Free ? Mathf.Clamp(-Vector3.Dot(v, rot * Vector3.right) * 0.42f, -2.4f, 2.4f) : 0f, 1f - Mathf.Exp(-5f * dt)); float hand = Shaky && !frozen ? danger * danger : 0f, w = Time.unscaledTime * 3.1f;
            shake *= Quaternion.Euler((Mathf.PerlinNoise(w, 7f) - 0.5f) * 2.4f * hand, (Mathf.PerlinNoise(9f, w) - 0.5f) * 2.4f * hand, roll);
            float h = Mathf.Min(dt, 0.033f); punchV += (-punch * 330f - punchV * 22f) * h; punch += punchV * h; zoomV += (-zoomPunch * 260f - zoomV * 20f) * h; zoomPunch += zoomV * h;
            transform.SetPositionAndRotation(pivot + back * dist, rot * shake * Quaternion.Euler(Vector3.ClampMagnitude(punch, 5f)));
            rush = Mathf.Lerp(rush, Mathf.Clamp01((v.magnitude - 3f) / 3f), 1f - Mathf.Exp(-5f * dt));                  // speed opens the view a little
            fovNow = frozen ? Fov : SfUtil.Damp(fovNow, Fov + (cat.Zooming ? 8f : 0f) + 4f * rush + 5f * danger - 5f * creep, 6f, dt);
            cam.fieldOfView = fovNow + Mathf.Clamp(zoomPunch, -5f, 5f);

            // squeezed into a corner or standing inside the painter's belly: this camera alone skips that mesh
            hideCat = dist < 0.42f && !jailed && !held;
            hideMan = false;
            if (man != null)
            {
                Vector3 m = transform.position - man.transform.position; float y = m.y; m.y = 0f;
                hideMan = !held && y < 2f && m.magnitude < (jailed ? 1.25f : 0.62f);
            }
        }

        float turnV, roll, danger, claw, blocked; Vector3 lead;
        Quaternion Wobble()
        {
            float s = trauma * trauma, n = Time.unscaledTime * 26f;
            return Quaternion.Euler((Mathf.PerlinNoise(n, 1f) - 0.5f) * 7f * s, (Mathf.PerlinNoise(2f, n) - 0.5f) * 7f * s, (Mathf.PerlinNoise(n, n) - 0.5f) * 9f * s);
        }

        /// <summary>Whiskers: one ray on either side of the lens. If a wall comes up on one of them, drift to the other before anything has to jump.</summary>
        float Feel(float dt)
        {
            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); float Side(float a) => Physics.Raycast(focus, Quaternion.Euler(pitch, yaw + a, 0f) * Vector3.back, out var h, Reach, mask, QueryTriggerInteraction.Ignore) ? h.distance / Reach : 1f;
            float left = Side(24f), right = Side(-24f); return Mathf.Clamp((left - right) * 260f, -160f, 160f) * dt;
        }

        float Inward => cat.Paw.WallNormal.sqrMagnitude > 0.1f ? Quaternion.LookRotation(-cat.Paw.WallNormal).eulerAngles.y : yaw;

        /// <summary>
        /// Clawing: the wall and its damage are the picture. If the player looks away from it, the camera comes round to a three-quarter view, on the roomier side.
        /// The player's own look always wins, and turns this off until the next wall.
        /// </summary>
        void WatchWall(bool on, CatCommands cmd, Vector3 v, float dt)
        {
            if (steer != null && (cmd.move.magnitude < 0.2f || Vector2.Angle(cmd.move, steerStick) > 50f || sinceLook == 0f)) steer = null;
            if (!on) { wallSide = 0f; return; }
            if (sinceLook < OwnLook) { wallSide = 0f; return; }
            float inward = Inward, diff = Mathf.DeltaAngle(inward, yaw); bool run = v.magnitude > 1.8f;
            // a view along the wall already shows the damage: leave it alone. Step in only when the wall is behind the lens
            if (wallSide == 0f && Mathf.Abs(diff) <= 105f) return;
            wallThink -= dt;
            if (wallSide == 0f || wallThink <= 0f)
            {
                // the nearest angle with room behind the cat; furniture stands along the walls
                wallThink = 0.35f; Vector3 n = cat.Paw.WallNormal, r = Vector3.Cross(Vector3.up, n), claw = cat.transform.position + Vector3.up * 0.4f - n * 0.2f; int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); Vector3 from = cat.transform.position + Vector3.up * height + cat.Paw.WallNormal * 0.42f; float best = float.MinValue, pick = 0f;
                foreach (float a in run ? RunAngles : StandAngles)
                {
                    float room = Physics.SphereCast(from, 0.17f, Quaternion.Euler(16f, inward + a, 0f) * Vector3.back, out var h, Reach, mask, QueryTriggerInteraction.Ignore) ? h.distance : Reach;
                    Vector3 eye = from + Quaternion.Euler(16f, inward + a, 0f) * Vector3.back * room; int seen = 0;
                    for (int k = -2; k <= 2; k++) if (!Physics.Linecast(eye, claw + r * (k * 0.3f) + Vector3.up * (k == 0 ? 0.5f : 0f), mask, QueryTriggerInteraction.Ignore)) seen++;
                    float score = seen * 60f + Mathf.Min(room, 2.3f) * 60f - Mathf.Abs(Mathf.DeltaAngle(inward + a, yaw)) * 0.5f + (wallSide != 0f && Mathf.Abs(a - wallAngle) < 1f ? 25f : 0f);
                    if (score > best) { best = score; pick = a; }
                }
                wallAngle = pick; wallSide = 1f;
            }
            if (steer == null && cmd.move.magnitude >= 0.2f) { steer = yaw; steerStick = cmd.move; }
            float want = inward + wallAngle;
            yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, want) * (1f - Mathf.Exp(-7f * dt)), -430f * dt, 430f * dt);
            pitch = Mathf.Lerp(pitch, 15f, 1f - Mathf.Exp(-5f * dt));
        }

        float lift;
        Vector3 nudge;
        static readonly Vector3[] Around = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        /// <summary>The cat hugs walls all day; the point the camera orbits must not.</summary>
        Vector3 Clear(Vector3 at, int mask)
        {
            const float keep = 0.42f; Vector3 push = Vector3.zero;
            foreach (var d in Around) if (Physics.Raycast(at, d, out var h, keep, mask, QueryTriggerInteraction.Ignore)) push -= d * (keep - h.distance);
            nudge = Vector3.Lerp(nudge, push, 1f - Mathf.Exp(-12f * Time.deltaTime));
            return at + nudge;
        }

        float tight, cornerThink, cornerYaw;
        /// <summary>
        /// Wedged between a wall and an armchair there is no room behind the cat at any height, and the player saw nothing but wallpaper. If they are not looking around themselves,
        /// the camera walks round to the nearest side with room; a held stick keeps its meaning (steer).
        /// </summary>
        void Corner(float room, Vector3 pivot, float max, int mask, CatCommands cmd, float dt, bool may)
        {
            tight = may && room < 0.75f && sinceLook > OwnLook ? tight + dt : 0f; if (tight < 0.15f) { cornerThink = 0f; return; }
            cornerThink -= dt;
            if (cornerThink <= 0f)
            {
                cornerThink = 0.6f; float top = float.MinValue; cornerYaw = yaw;
                foreach (float a in new[] { 30f, -30f, 60f, -60f, 95f, -95f, 135f, -135f, 180f }) foreach (float b in new[] { 0f, 24f })
                {
                    float free = Physics.SphereCast(pivot, 0.17f, Quaternion.Euler(pitch + b, yaw + a, 0f) * Vector3.back, out var h, max, mask, QueryTriggerInteraction.Ignore) ? h.distance : max, score = Mathf.Min(free, 1.9f) * 100f - Mathf.Abs(a) * 0.28f - b * 0.5f;
                    if (score > top) { top = score; cornerYaw = yaw + a; }
                }
            }
            if (steer == null && cmd.move.magnitude >= 0.2f) { steer = yaw; steerStick = cmd.move; }
            yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, cornerYaw) * (1f - Mathf.Exp(-6f * dt)), -260f * dt, 260f * dt);
        }

        float Room(Vector3 from, float p, float max, int mask) =>
            Physics.SphereCast(from, 0.17f, Quaternion.Euler(p, yaw, 0f) * Vector3.back, out var h, max, mask, QueryTriggerInteraction.Ignore) ? Mathf.Max(0.25f, h.distance) : max;

        float side = 202f, sideT;
        /// <summary>The angle around the painter with the most room for a camera, his face first. Re-chosen rarely so the view does not jitter.</summary>
        float OpenSide(Vector3 at, float manYaw)
        {
            sideT -= Time.deltaTime;
            if (sideT > 0f) return side;
            sideT = 0.5f;
            int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest); float best = -1f;
            foreach (float a in new[] { 202f, 140f, 235f, 100f, 260f, 20f })
            {
                Vector3 d = Quaternion.Euler(6f, manYaw + a, 0f) * Vector3.back;
                float room = Physics.SphereCast(at, 0.17f, d, out var h, 2.5f, mask, QueryTriggerInteraction.Ignore) ? h.distance : 2.5f;
                if (room > 2f) return side = a;
                if (room > best) { best = room; side = a; }
            }
            return side;
        }

        void Before(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera c)
        {
            if (cat == null || !(c == cam || hideCat || hideMan)) return;
            rends ??= cat.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in rends) r.forceRenderingOff = c == cam && hideCat;
            var man = CatsRound.Instance != null ? CatsRound.Instance.painter : null;
            if (man == null) return;
            big ??= man.GetComponentsInChildren<Renderer>(true);              // tools included: no roller floating in the air
            foreach (var r in big) if (r != null) r.forceRenderingOff = c == cam && hideMan;
        }
    }
}
