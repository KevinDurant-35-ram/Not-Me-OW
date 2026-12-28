using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Electric-blue Pigeon: smooth 3D waypoint flight that ignores floor clutter. Enters through windows (pecks latched ones
    /// loudly for 5s), dive-bombs floors with splats (EXPLOSIVE PIGEON = huge radius + shockwave), pecks walls, lands to
    /// bob/taunt (grab window!), and drops stunned when sprayed low or fan-swatted.
    /// </summary>
    public class BirdPestAI : PestBaseAI
    {
        enum Flight { Outside, Entering, Cruising, Landed }

        public float cruiseHeight = 2.2f;
        Flight flight = Flight.Cruising;
        WindowLatch entryWindow;
        readonly List<Vector3> route = new List<Vector3>(6);
        int routeIdx;
        RenovationZone routeZone;
        Vector3 hover, vel;
        float bombTimer, tauntTimer = 9f, landedTimer, fallVel, flapSfx, peckLean;

        protected override bool UsesAgent => false;
        public bool IsFlying => State == PestState.Active && flight != Flight.Landed;
        public bool IsLanded => State == PestState.Active && flight == Flight.Landed;
        public bool IsOutside => State == PestState.Active && (flight == Flight.Outside || flight == Flight.Entering);
        public override bool IsVulnerable => base.IsVulnerable || IsLanded;

        protected override void Awake() { kind = PestKind.Bird; centerHeight = 0.16f; holdScale = 1.1f; base.Awake(); }

        public override void ResetForRound(bool full)
        {
            base.ResetForRound(full);
            flight = Flight.Cruising;
            route.Clear(); routeZone = null;
            tauntTimer = Random.Range(8f, 12f);
            bombTimer = 1f;
            hover = transform.position;
        }

        /// <summary>Hover outside before approaching (gives the tutorial player time to react).</summary>
        public float outsideWait;

        /// <summary>Scripted entry: appear outside a specific window and try to come in through it.</summary>
        public void EnterFromWindow(WindowLatch w, float waitOutside)
        {
            if (w == null) return;
            entryWindow = w;
            Vector3 p = (w.outsidePoint != null ? w.outsidePoint.position : w.transform.position - w.transform.forward * 2f) + Vector3.up * 1.2f - w.transform.forward * 1.5f;
            ReturnNow(p);
            flight = Flight.Outside;
            entryWindow = w;
            outsideWait = waitOutside;
        }

        public void Swat(float seconds)
        {
            if (State != PestState.Active && State != PestState.Skidding) return;
            fallVel = 0f;
            SetState(PestState.Swatted, seconds);
            AudioManager.Play(Sfx.PigeonSquawk, transform.position, 1f, 1.3f);
            JuiceVfxPool.Play(Vfx.Feathers, CenterPosition);
        }

        protected override void TickDisabled(float dt)
        {
            if (transform.position.y > 0.01f && State != PestState.Clamped)
            {
                fallVel += Physics.gravity.y * dt;
                var p = transform.position;
                p.y = Mathf.Max(0f, p.y + fallVel * dt);
                transform.position = p;
                if (p.y <= 0f) { fallVel = 0f; AudioManager.Play(Sfx.Thud, p, 0.6f, 1.5f); JuiceVfxPool.Play(Vfx.Feathers, p + Vector3.up * 0.1f); }
            }
            base.TickDisabled(dt);
        }

        protected override void Recover()
        {
            base.Recover();
            flight = Flight.Cruising;
            route.Clear(); routeZone = null;
        }

        protected override Vector3 RespawnPosition(out Quaternion rot)
        {
            var wins = WindowLatch.All;
            if (wins.Count > 0)
            {
                entryWindow = wins[Random.Range(0, wins.Count)];
                flight = Flight.Outside;
                Vector3 p = (entryWindow.outsidePoint != null ? entryWindow.outsidePoint.position : entryWindow.transform.position - entryWindow.transform.forward * 2f) + Vector3.up * 1.2f;
                rot = Quaternion.LookRotation(entryWindow.transform.forward);
                return p;
            }
            return base.RespawnPosition(out rot);
        }

        protected override void TickPanic(float dt)
        {
            // paint-blinded: erratic loops at cruise height
            if ((hover - transform.position).sqrMagnitude < 0.3f || Random.value < dt * 2f)
            {
                var room = ApartmentRoom.Get(CurrentRoom);
                Vector3 c = room != null ? room.transform.position : transform.position;
                Vector3 s = room != null ? room.size * 0.35f : Vector3.one;
                hover = c + new Vector3(Random.Range(-s.x, s.x), Random.Range(1.2f, 2.4f), Random.Range(-s.z, s.z));
            }
            FlyTowards(hover, dt, 1.2f);
            Anim?.SetMode(PestAnimMode.Fly, 1.3f);
        }

        protected override void TickActive(float dt)
        {
            flapSfx -= dt;
            if (flapSfx <= 0f && flight != Flight.Landed) { flapSfx = Random.Range(3.5f, 6f); AudioManager.Play(Sfx.PigeonCoo, transform.position, 0.5f); }

            bool approaching = Intent.type == PestIntentType.MoveTo && Intent.zone != null;
            switch (flight)
            {
                case Flight.Outside: TickOutside(dt); return;
                case Flight.Entering:
                    {
                        Vector3 inside = entryWindow != null && entryWindow.insidePoint != null ? entryWindow.insidePoint.position + Vector3.up * 1.4f : transform.position;
                        FlyTowards(inside, dt, 1f);
                        Anim?.SetMode(PestAnimMode.Fly, 1f);
                        if ((transform.position - inside).sqrMagnitude < 0.09f) flight = Flight.Cruising;
                        return;
                    }
                case Flight.Landed:
                    landedTimer -= dt;
                    Anim?.SetMode(PestAnimMode.Taunt, 0f);
                    if (landedTimer <= 0f || approaching || Intent.type == PestIntentType.Sabotage) { flight = Flight.Cruising; route.Clear(); routeZone = null; }
                    return;
            }

            tauntTimer -= dt;
            if (tauntTimer <= 0f && !Diorama && !approaching && Intent.type != PestIntentType.Sabotage)
            {
                tauntTimer = Random.Range(10f, 15f);
                flight = Flight.Landed;
                landedTimer = 2.2f;
                var gp = GroundPoint(transform.position + transform.forward * 0.5f);
                transform.position = gp;
                AudioManager.Play(Sfx.PigeonSquawk, gp, 0.8f, 0.9f);
                return;
            }

            var z = Intent.zone;
            if ((!approaching && Intent.type != PestIntentType.Sabotage) || z == null)
            {
                if (routeZone != null) { routeZone = null; hover = Vector3.zero; }
                // diorama / idle cruising
                if ((hover - transform.position).sqrMagnitude < 0.2f || hover == Vector3.zero)
                {
                    var rooms = ApartmentRoom.All;
                    var r = rooms.Count > 0 ? rooms[Random.Range(0, rooms.Count)] : null;
                    hover = r != null && r.flyPoint != null ? r.flyPoint.position + Random.insideUnitSphere * 0.6f : transform.position;
                    BuildRoute(r != null ? r.id : CurrentRoom, hover);
                }
                FollowRoute(dt);
                Anim?.SetMode(PestAnimMode.Fly, 1f);
                return;
            }

            if (z != routeZone)
            {
                routeZone = z;
                Vector3 final = z.IsFloor ? new Vector3(z.WorldBounds.center.x + Random.Range(-0.6f, 0.6f), 1.9f, z.WorldBounds.center.z + Random.Range(-0.6f, 0.6f))
                                          : z.WorldBounds.center + z.Normal * 0.65f + Vector3.up * (1.5f - z.WorldBounds.center.y);
                BuildRoute(z.room, final);
            }
            bool arrived = FollowRoute(dt);
            if (!arrived || approaching) { Anim?.SetMode(PestAnimMode.Fly, 1f); return; }

            if (z.IsFloor)
            {
                Vector3 h = route[route.Count - 1] + Vector3.up * Mathf.Sin(Time.time * 4f) * 0.08f;
                FlyTowards(h, dt, 0.5f);
                Anim?.SetMode(PestAnimMode.Fly, 1f);
                bombTimer -= dt;
                if (bombTimer <= 0f) { bombTimer = 1.4f; DropBomb(z); }
            }
            else
            {
                FaceTowards(z.WorldBounds.center, dt);
                peckLean = Mathf.Sin(Time.time * 18f);
                SabotageZone(z, dt);
                Anim?.SetMode(PestAnimMode.Attack, 0f);
            }
        }

        void TickOutside(float dt)
        {
            if (entryWindow == null) { flight = Flight.Cruising; return; }
            if (outsideWait > 0f)
            {
                outsideWait -= dt;
                Vector3 hoverOut = entryWindow.transform.position + Vector3.up * (1.1f + Mathf.Sin(Time.time * 3f) * 0.08f) - entryWindow.transform.forward * 2.2f;
                FlyTowards(hoverOut, dt, 0.6f);
                FaceTowards(entryWindow.transform.position, dt);
                Anim?.SetMode(PestAnimMode.Fly, 1f);
                return;
            }
            Vector3 sill = entryWindow.transform.position + Vector3.up * 0.75f - entryWindow.transform.forward * 0.35f;
            FlyTowards(sill, dt, 0.9f);
            Anim?.SetMode(PestAnimMode.Fly, 1f);
            if ((transform.position - sill).sqrMagnitude < 0.16f)
            {
                if (entryWindow.RequestPass(dt)) flight = Flight.Entering;
                else { Anim?.SetMode(PestAnimMode.Attack, 0f); FaceTowards(entryWindow.transform.position + Vector3.up * 0.75f, dt); }
            }
        }

        void BuildRoute(RoomId target, Vector3 final)
        {
            route.Clear();
            routeIdx = 0;
            RoomId here = CurrentRoom;
            if (here != target && here != RoomId.Outside)
            {
                // climb doorways up to the hallway, then down to the target (rooms can open into other rooms)
                var up = Chain(here); var down = Chain(target);
                while (up.Count > 0 && down.Count > 0 && up[up.Count - 1] == down[down.Count - 1]) { up.RemoveAt(up.Count - 1); down.RemoveAt(down.Count - 1); }
                foreach (var r in up) { var a = ApartmentRoom.Get(r); if (a != null && a.archPoint != null) route.Add(a.archPoint.position); }
                for (int i = down.Count - 1; i >= 0; i--) { var t = ApartmentRoom.Get(down[i]); if (t != null && t.archPoint != null) route.Add(t.archPoint.position); }
            }
            route.Add(final);
        }

        static List<RoomId> Chain(RoomId r)
        {
            var list = new List<RoomId>();
            for (int guard = 0; guard < 6 && r != RoomId.Hallway && r != RoomId.Outside; guard++)
            {
                list.Add(r);
                var a = ApartmentRoom.Get(r);
                if (a == null) break;
                r = a.via;
            }
            return list;
        }

        bool FollowRoute(float dt)
        {
            if (route.Count == 0) return true;
            Vector3 wp = route[Mathf.Min(routeIdx, route.Count - 1)];
            FlyTowards(wp, dt, 1f);
            if ((transform.position - wp).sqrMagnitude < 0.12f)
            {
                if (routeIdx < route.Count - 1) routeIdx++;
                else return true;
            }
            return false;
        }

        void FlyTowards(Vector3 target, float dt, float speedMul)
        {
            Vector3 to = target - transform.position;
            Vector3 desired = to.magnitude > 0.01f ? to.normalized * Mathf.Min(Speed * speedMul, to.magnitude * 4f) : Vector3.zero;
            vel = Vector3.MoveTowards(vel, desired, dt * 14f);
            transform.position += vel * dt;
            Vector3 flat = new Vector3(vel.x, 0, vel.z);
            if (flat.sqrMagnitude > 0.05f) transform.rotation = SfUtil.Damp(transform.rotation, Quaternion.LookRotation(flat) * Quaternion.Euler(Mathf.Clamp(-vel.y * 8f, -25f, 25f), 0, 0), 8f, dt);
        }

        public void DropBomb(RenovationZone z)
        {
            if (Harmless) return;
            Vector3 ground = new Vector3(transform.position.x, 0f, transform.position.z);
            var ms = MS;
            bool explosive = ms != null && ms.Modifiers.Has(ModifierId.ExplosivePigeon);
            float burst = 0.12f * (ms != null ? ms.DifficultyScales.x : 1f);
            z.ApplySabotage(burst, PestKind.Bird);
            Color goo = new Color(0.92f, 0.92f, 0.86f);
            EmergentMessSystem.Instance?.Splat(ground, Vector3.up, goo, explosive ? 1.2f : 0.45f);
            JuiceVfxPool.Play(Vfx.PaintSplat, ground + Vector3.up * 0.05f, Quaternion.identity, goo, explosive ? 1.6f : 0.6f);
            AudioManager.Play(Sfx.PaintSplat, ground, 0.8f, 1.3f);
            if (!explosive) return;
            float r = ms.Modifiers.PigeonBombRadius;
            foreach (var other in RenovationZone.All)
                if (other != null && other != z && other.DistanceTo(ground) < r) other.ApplySabotage(burst * 0.8f, PestKind.Bird);
            foreach (var b in KnockablePaintBucket.All)
                if (b != null && Vector3.Distance(b.transform.position, ground) < r) b.Knock((b.transform.position - ground).normalized * 3f);
            JuiceVfxPool.Play(Vfx.Shockwave, ground + Vector3.up * 0.1f, Quaternion.identity, null, r * 0.6f);
            AudioManager.Play(Sfx.BazookaThump, ground, 0.8f, 1.4f);
            if (ms.painter != null && Vector3.Distance(ms.painter.transform.position, ground) < r + 1.5f) ms.painter.AddTrauma(0.3f);
        }
    }
}
