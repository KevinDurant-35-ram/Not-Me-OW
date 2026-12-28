using System.Collections.Generic;
using SixtyFun.Cats;
using UnityEngine;
using UnityEngine.AI;

namespace SixtyFun.EditorTools
{
    public enum BotStyle { Idle, Tear, TearAndRun, Cunning, Chains, ChainsThenTear, ClawsAndEyes }

    /// <summary>A cat played through the same input interface as a human. Good enough to compare strategies, not to judge fun.</summary>
    public class CatBot : ICatInput
    {
        readonly PlayerCat cat;
        readonly BotStyle style;
        readonly NavMeshPath path = new NavMeshPath();
        readonly Vector3[] corners = new Vector3[48];
        readonly System.Random rnd;
        int count, corner;
        float repath, think, stuck, hold, meowAt, jumpAt, dir = 1f, innocentT;
        Vector3 goal, last, fleeTo;
        RenovationZone zone; CatToy toy;
        bool wasPaw;

        public CatBot(PlayerCat c, BotStyle s, int seed) { cat = c; style = s; rnd = new System.Random(seed); last = c.transform.position; }
        public string DeviceName => "Бот"; public bool Connected => true; public bool HasLook => false; public string Key(CatAction a) => "?";
        float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        static NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = NavMeshBootstrap.PestAgentTypeId, areaMask = NavMesh.AllAreas };
        static bool Sample(Vector3 p, float r, out Vector3 on) { p.y += 0.05f; bool ok = NavMesh.SamplePosition(p, out var h, r, Filter) && Mathf.Abs(h.position.y - p.y) < 0.6f; on = ok ? h.position : p; return ok; }

        Vector3 Steer(Vector3 to, float dt)
        {
            repath -= dt;
            if (repath <= 0f || count < 2 || (to - goal).sqrMagnitude > 0.5f)
            {
                repath = 0.4f; goal = to; count = 0;
                if (Sample(cat.transform.position, 1.2f, out var a) && Sample(to, 1.5f, out var b) && NavMesh.CalculatePath(a, b, Filter, path)) { count = path.GetCornersNonAlloc(corners); corner = 1; }
            }
            Vector3 p = cat.transform.position;
            while (corner < count - 1 && Flat(corners[corner] - p).magnitude < 0.25f) corner++;
            Vector3 d = Flat((count > 1 ? corners[Mathf.Min(corner, count - 1)] : to) - p);
            return d.magnitude < 0.08f ? Vector3.zero : d.normalized;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        RenovationZone Choose()
        {
            var painter = CatsRound.Instance.painter; RenovationZone best = null; float bs = 0f;
            foreach (var z in RenovationZone.All)
            {
                if (z.IsFloor || z.Clean < 0.1f) continue;
                Vector3 c = z.WorldBounds.center;
                float s = z.Clean * z.weight / (2.5f + Flat(c - cat.transform.position).magnitude);
                if (style != BotStyle.Tear) s *= Mathf.Clamp(Flat(c - painter.transform.position).magnitude / 6f, 0.25f, 1.3f);
                var f = CatsRound.Instance.FriendOf(cat);
                if (f != null && Flat(c - f.transform.position).magnitude < 3f) s *= 0.5f;
                if (s > bs) { bs = s; best = z; }
            }
            return best;
        }

        public CatCommands Read()
        {
            var cmd = new CatCommands(); float dt = Time.deltaTime; var R0 = CatsRound.Instance; var painter = R0.painter; var friend = R0.FriendOf(cat);
            if (style == BotStyle.Cunning && cat.Riding) { float a = Mathf.PerlinNoise(Time.time * 0.6f, cat.slot * 7f) * 12f; cmd.move = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); cmd.jump = painter.ShakeSoon && rnd.NextDouble() < dt * 1.5f; return cmd; }
            if (style == BotStyle.Idle || !cat.Free) return cmd;
            Vector3 me = cat.transform.position, wish = Vector3.zero; bool paw = false;
            float pd = Flat(painter.transform.position - me).magnitude;
            bool hunted = painter.Target == cat;
            if ((me - last).magnitude < 0.5f * dt) stuck += dt; else stuck = Mathf.Max(0f, stuck - dt); last = me;

            bool cunning = style == BotStyle.Cunning, eyes = cunning || style == BotStyle.ClawsAndEyes;
            if (cunning && MicroPranks.On && Reflex(ref cmd, painter, dt)) return cmd;
            bool drops = style == BotStyle.Chains || style == BotStyle.ChainsThenTear;
            if (drops && Climb(ref wish, ref paw, ref cmd, dt)) { }
            else if (cunning && CatsHouse.On && Haul(ref wish, ref paw, painter, friend, hunted, dt)) { }
            else if (style == BotStyle.Chains) { }
            else if (cunning && MicroPranks.On && !hunted && cat.Paw.Loot == null && Teases(ref wish, ref paw, painter, dt)) { }
            else if (cunning && Mischief.On && !hunted && cat.Paw.Loot == null && Tricks(ref wish, ref paw, ref cmd, painter, friend, dt)) { }
            else if (hunted && style != BotStyle.Tear)
            {
                if (cat.Paw.Loot != null && friend != null && friend.Free && pd < 3f && Vector3.Distance(friend.transform.position, me) < 8f) { paw = !wasPaw; }
                think -= dt;
                if (think <= 0f)
                {
                    think = 0.8f; float bs = -99f;
                    foreach (var r in ApartmentRoom.All)
                    {
                        float s = Flat(r.transform.position - painter.transform.position).magnitude - Flat(r.transform.position - me).magnitude * 0.55f + R(0f, 1.5f);
                        if (r.id != RoomId.Bathroom && s > bs) { bs = s; fleeTo = r.transform.position; }
                    }
                }
                wish = Steer(fleeTo, dt);
                if (cunning && cat.Paw.Current == CatPaw.Offer.Toy && !wasPaw && (cat.Paw.Toy is ToyVent || cat.Paw.Toy is ToyGlue || pd < 2.5f)) paw = true;
                zone = null; toy = null;
            }
            else if (cunning && friend != null && friend.Jailed && friend.CurrentAppliance != null && painter.Target == null && friend.CurrentAppliance.Remaining > 1.6f)
            {
                var a = friend.CurrentAppliance; Vector3 at = a is Doorstep ? a.DunkPoint + a.transform.forward * 1.1f : a.transform.position + a.transform.forward * 0.9f;
                wish = cat.Paw.Rooted ? Vector3.zero : Steer(at, dt);
                paw = cat.Paw.Current == CatPaw.Offer.Rescue;
                if (paw) wish = Vector3.zero;
            }
            else if (eyes && painter.Alert == 1 && pd < 4.5f && Time.time > cat.GuiltUntil && cat.Paw.Loot == null) { cmd.innocent = true; return cmd; }
            else if (cunning && cat.slot == 0 && !Mischief.Raging && (!painter.Acting || cat.Paw.Loot is RollerLoot) && RunToys(ref wish, ref paw, ref cmd, painter, pd, dt)) { }
            else
            {
                think -= dt;
                if (zone == null || zone.Clean < 0.12f || think <= 0f) { var z = Choose(); if (z != zone) { zone = z; hold = 0f; } think = 2.5f; }
                if (zone != null)
                {
                    float d = zone.DistanceTo(me + Vector3.up * 0.28f);
                    if (d > 0.55f) wish = Steer(zone.GetAttackPoint(me), dt);
                    else
                    {
                        paw = true; hold += dt;
                        Vector3 right = Vector3.Cross(Vector3.up, zone.Normal); float half = zone.transform.lossyScale.x * 0.5f - 0.35f, along = Vector3.Dot(me - zone.WorldBounds.center, right);
                        if (along > half) dir = -1f; else if (along < -half) dir = 1f; else if (stuck > 0.25f) { dir = -dir; stuck = 0f; if (rnd.NextDouble() < 0.5) cmd.jump = true; }
                        wish = right * dir - zone.Normal * 0.1f;
                    }
                }
            }
            if (stuck > 0.7f) { cmd.jump = true; stuck = 0.2f; wish = Quaternion.Euler(0f, R(-90f, 90f), 0f) * wish; }
            Vector3 f = cat.cam.Forward, r2 = Vector3.Cross(Vector3.up, f);
            cmd.move = new Vector2(Vector3.Dot(wish, r2), Vector3.Dot(wish, f));
            bool thing = style != BotStyle.ClawsAndEyes && cat.Paw.Current != CatPaw.Offer.None && cat.Paw.Current != CatPaw.Offer.Scratch;        // two buttons: claws and things
            cmd.pawHeld = paw && !thing; cmd.useHeld = paw && thing; cmd.pawPressed = cmd.pawHeld && !wasPaw; cmd.usePressed = cmd.useHeld && !wasPaw; wasPaw = paw;
            return cmd;
        }

        /// <summary>Stage 2: the thing of the shift goes to the attic, best while he is busy; when he works far away, even so.</summary>
        bool Haul(ref Vector3 wish, ref bool paw, PainterBrain p, PlayerCat friend, bool hunted, float dt)
        {
            var h = CatsHouse.Instance; if (!h.HasThing || h.Home) return false; Vector3 me = cat.transform.position; var loot = h.Loot;
            if (cat.Paw.Loot == loot && loot != null) { Vector3 to = h.House.transform.position; wish = Flat(to - me).magnitude < 1.8f && Mathf.Abs(to.y - me.y) < 0.6f ? Flat(to - me).normalized : Steer(h.HomeAt, dt); return true; }
            if (loot == null || loot.State != CatLoot.Where.Floor || hunted || friend != null && friend.Free && Flat(friend.transform.position - loot.transform.position).magnitude < Flat(me - loot.transform.position).magnitude) return false;
            if (!CatsHouse.Calls && !(p.State == PainterState.Work && Flat(p.transform.position - loot.transform.position).magnitude > 7f)) return false;
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy is LootToy) { paw = !wasPaw; return true; }
            wish = Steer(loot.transform.position, dt); return true;
        }

        /// <summary>Stage 4: he stands on the ladder: to its end and push, both cats if they are near.</summary>
        bool OnWheels(ref Vector3 wish, ref bool paw, PainterBrain p, float dt)
        {
            if (!BigPranks.On) return false; var l = BigPranks.Instance.Ladder; if (l == null || !p.UpThere || l.Done) return false; Vector3 to = l.Point; if (cat.slot != 0 && Flat(to - cat.transform.position).magnitude > 7f) return false;
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy == l) { paw = true; return true; } wish = Steer(new Vector3(to.x, 0f, to.z), dt); return true;
        }

        StareDrop vase; Vector3 vaseFoot; bool vaseUp; float vaseFor, vaseRest = 12f;
        /// <summary>Stage 3: something on a shelf, pushed to the edge while he is near enough to see it.</summary>
        bool Stare(ref Vector3 wish, ref bool paw, ref CatCommands cmd, PainterBrain p, float dt)
        {
            if (!Revenge.On || cat.slot != 0 || Mischief.Raging) return false; Vector3 me = cat.transform.position; vaseRest -= dt;
            if (vase == null)
            {
                if (vaseRest > 0f || p.State != PainterState.Work) return false; vaseRest = 5f; float bs = 6f;
                foreach (var t in CatToy.All) if (t is StareDrop s && s.prop != null && s.CanUse(cat) && Flat(s.transform.position - p.transform.position).magnitude < 5f) { float d = Flat(s.transform.position - me).magnitude; if (d < bs && Foot(s.prop, me, out var f)) { bs = d; vase = s; vaseFoot = f; } }
                vaseUp = false; vaseFor = 0f; if (vase == null) return false;
            }
            if ((vaseFor += dt) > 9f || !vase.CanUse(cat)) { vase = null; vaseRest = 20f; return false; }
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy == vase && cat.Grounded) { paw = true; return true; }
            Vector3 to = Flat(vase.Point - me); if (!vaseUp && Flat(vaseFoot - me).magnitude < 0.3f && Mathf.Abs(vaseFoot.y - me.y) < 0.4f) vaseUp = true; if (vaseUp && to.magnitude > 1.8f) vaseUp = false;
            if (!vaseUp) { wish = Steer(vaseFoot, dt); return true; } wish = to.magnitude > 0.3f ? to.normalized : Vector3.zero; if (cat.Grounded && vase.Point.y - me.y > 0.4f) cmd.jump = true; return true;
        }

        /// <summary>Stage 3: a stolen roller goes on the elastic if a hook is near, on this floor.</summary>
        bool Tie(ref Vector3 wish, ref bool paw, float dt)
        {
            if (!(cat.Paw.Loot is RollerLoot)) return false; Vector3 me = cat.transform.position; ElasticHook hook = null; float bs = 9f;
            foreach (var t in CatToy.All) if (t is ElasticHook h && h.CanUse(cat) && Mathf.Abs(h.Lies.y - me.y) < 1f) { float d = Flat(h.Lies - me).magnitude; if (d < bs) { bs = d; hook = h; } }
            if (hook == null) return false; if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy == hook) { paw = !wasPaw; return true; } wish = Steer(hook.Lies, dt); return true;
        }

        float reflexAt; int tease = -1; float teaseFor, teaseRest = 9f;
        /// <summary>Stage 8: what a player does in passing: answers back, bats the slipper, pulls the laces at its nose. About every second chance.</summary>
        bool Reflex(ref CatCommands cmd, PainterBrain p, float dt)
        {
            if (Time.time < reflexAt) return false; var N = MicroPranks.Instance; if (Slipper.Coming(cat) && rnd.NextDouble() < dt * 5f) { cmd.usePressed = cmd.useHeld = true; reflexAt = Time.time + 0.6f; return true; } if (N.Dancing(cat)) return true;
            if (p.Arguing && p.YourTurn(cat) || N.Hint(cat, out var k, out _) != null && k == CatAction.Meow && p.Target != cat && rnd.NextDouble() < dt * 1.5f) { cmd.meow = true; reflexAt = Time.time + 1.15f; return true; }
            if (cat.Paw.Current == CatPaw.Offer.Toy && (cat.Paw.Toy is ToyLaces || cat.Paw.Toy is ToyLegs || cat.Paw.Toy is ToyNose) && rnd.NextDouble() < dt * 4f) { cmd.usePressed = cmd.useHeld = true; reflexAt = Time.time + 0.8f; return true; } return false;
        }
        /// <summary>The second cat (or a lonely one now and then) goes to his tea, his radio and the bubble wrap.</summary>
        bool Teases(ref Vector3 wish, ref bool paw, PainterBrain p, float dt)
        {
            if (Mischief.Raging || p.Alert > 0 || cat.slot == 0 && CatsRound.Instance.cats.Length > 1) return false; var N = MicroPranks.Instance; teaseRest -= dt; if (tease < 0) { if (teaseRest > 0f || p.State != PainterState.Work) return false; tease = rnd.Next(3); teaseFor = 0f; }
            var m = tease == 0 ? Micro.Tea : tease == 1 ? Micro.Radio : Micro.Wrap; CatToy t = tease == 0 ? N.Tea : (CatToy)N.Radio; if ((teaseFor += dt) > 9f || !MicroPranks.Open(m) || !N.Fresh(m) || tease < 2 && !t.CanUse(cat) || tease == 2 && (N.Wrap.Spent || p.State == PainterState.Teased)) { tease = -1; teaseRest = R(6f, 12f); return false; }
            if (tease == 2) { Vector3 to = N.Wrap.Middle + new Vector3(Mathf.Sin(teaseFor * 5f) * 0.6f, 0f, Mathf.Cos(teaseFor * 3.7f) * 0.4f); wish = Flat(to - cat.transform.position).magnitude < 1.4f ? Flat(to - cat.transform.position).normalized : Steer(to, dt); return true; }
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy == t) { paw = !wasPaw; return true; } wish = Steer(t.transform.position + Flat(cat.transform.position - t.transform.position).normalized * 0.5f, dt); return true;
        }

        Trick plan = Trick.Bell; float planFor = 99f;
        /// <summary>Stage 1: lies down on his paper, rings, slips him the pink. The first cat does it, a lonely one too; while the claws are strong everybody tears.</summary>
        bool Tricks(ref Vector3 wish, ref bool paw, ref CatCommands cmd, PainterBrain p, PlayerCat friend, float dt)
        {
            var m = Mischief.Instance; Vector3 me = cat.transform.position;
            if (p.State == PainterState.Charmed && p.Partner == cat) { cmd.innocent = friend != null || p.ActStep < 2 || p.StateTime < 3.2f; return cmd.innocent; }      // alone: a little petting, then away
            if (OnWheels(ref wish, ref paw, p, dt) || Stare(ref wish, ref paw, ref cmd, p, dt)) return true;
            if (cat.slot != 0 || Mischief.Raging || p.Acting || p.State == PainterState.Gagged || p.Alert > 0) return false;
            planFor += dt; if (planFor > 9f || m.Hold(plan) <= 0f || m.Last == (int)plan) { planFor = 0f; var can = new List<Trick>(); foreach (var t in BigPranks.On ? new[] { Trick.Bell, Trick.Loaf, Trick.Pink, Trick.Phone, Trick.Fan } : new[] { Trick.Bell, Trick.Loaf, Trick.Pink }) if (m.Hold(t) > 0f && m.Last != (int)t) can.Add(t); if (can.Count == 0) return false; plan = can[rnd.Next(can.Count)]; }
            if (plan == Trick.Loaf)
            {
                if (!m.SheetOut || m.CleanFor(cat) < 3f && Flat(m.SheetAt - me).magnitude < 1f) { if (!m.SheetOut) planFor = 99f; return m.SheetOut; }
                if (m.AtWork(me) && cat.Grounded) { cmd.innocent = true; return true; } wish = Steer(m.SheetAt, dt); return true;
            }
            CatToy t0 = plan == Trick.Bell ? (CatToy)m.Bell : plan == Trick.Phone ? BigPranks.Instance.Phone : plan == Trick.Fan ? (CatToy)BigPranks.Instance.Fan : m.Can; if (!t0.isActiveAndEnabled || !t0.CanUse(cat)) { planFor = 99f; return false; }
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy == t0) { paw = !wasPaw; return true; }
            wish = Steer(plan == Trick.Phone || plan == Trick.Fan ? new Vector3(t0.transform.position.x, 0f, t0.transform.position.z) + t0.transform.forward * 0.5f : plan == Trick.Bell ? new Vector3(t0.Point.x, 0f, t0.Point.z + 0.34f) : t0.Point + Flat(t0.Point - m.TrayAt).normalized * 0.3f, dt); return true;
        }

        ToyProp shelf; Vector3 foot; bool up; float shelfFor; readonly System.Collections.Generic.HashSet<ToyProp> gaveUp = new System.Collections.Generic.HashSet<ToyProp>();
        public int Started;
        public string Plan => shelf == null ? "no shelf" : shelf.name + (up ? " up" : " to foot " + foot.ToString("F1")) + " for " + shelfFor.ToString("0.0") + " path " + corner + "/" + count;

        /// <summary>The breaker: to the nearest shelf with something on it, up, and a push. False when nothing is left to drop.</summary>
        bool Climb(ref Vector3 wish, ref bool paw, ref CatCommands cmd, float dt)
        {
            Vector3 me = cat.transform.position;
            if (shelf == null || !shelf.CanUse(cat) || (shelfFor += dt) > 9f)
            {
                if (shelf != null && shelf.CanUse(cat)) gaveUp.Add(shelf);
                shelf = null; up = false; shelfFor = 0f; float bs = float.MaxValue;
                foreach (var t in CatToy.All)
                {
                    if (!(t is ToyProp p) || gaveUp.Contains(p) || !p.CanUse(cat)) continue;
                    float s = Flat(p.Point - me).magnitude + Mathf.Abs(p.Point.y - me.y) * 3f;
                    if (s < bs && Foot(p, me, out var f)) { bs = s; shelf = p; foot = f; }
                }
                if (shelf == null) return false;
            }
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy is ToyProp && cat.Grounded) { paw = !wasPaw; if (paw) Started++; return true; }
            Vector3 to = Flat(shelf.Point - me);
            if (!up && Flat(foot - me).magnitude < 0.3f && Mathf.Abs(foot.y - me.y) < 0.4f) up = true;
            if (up && to.magnitude > 1.8f) up = false;
            if (!up) { wish = Steer(foot, dt); return true; }
            wish = to.magnitude > 0.12f ? to.normalized : Vector3.zero;
            if (cat.Grounded && shelf.Point.y - me.y > 0.4f) cmd.jump = true;
            return true;
        }

        /// <summary>A free spot on the floor in front of the furniture, close enough to jump from.</summary>
        static bool Foot(ToyProp p, Vector3 me, out Vector3 at)
        {
            int solid = SfLayers.WorldMask & ~(1 << SfLayers.Pest); at = p.Point; float best = float.MaxValue;
            for (int i = 0; i < 16; i++)
            {
                Vector3 q = p.Point + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * 1.0f;
                if (Physics.Linecast(p.Point + Vector3.up * 0.15f, q + Vector3.up * 0.15f, solid, QueryTriggerInteraction.Ignore)) continue;
                if (!Physics.Raycast(q, Vector3.down, out var h, 1.6f, solid, QueryTriggerInteraction.Ignore) || p.Point.y - h.point.y < 0.5f || !Sample(h.point, 0.3f, out var on)) continue;
                float s = Flat(on - me).magnitude; if (s < best) { best = s; at = on; }
            }
            return best < float.MaxValue;
        }

        /// <summary>The prankster: steals the roller when he can, sets off toys near the painter, otherwise meows him away from his work.</summary>
        bool RunToys(ref Vector3 wish, ref bool paw, ref CatCommands cmd, PainterBrain p, float pd, float dt)
        {
            if (Tie(ref wish, ref paw, dt)) return true;
            if (cat.Paw.Loot != null) { wish = Steer(p.transform.position + (cat.transform.position - p.transform.position).normalized * 6f, dt); return true; }
            if (cat.Paw.Current == CatPaw.Offer.Steal && !wasPaw) { paw = true; return true; }
            if (cat.Paw.Current == CatPaw.Offer.Toy && !wasPaw && !(cat.Paw.Toy is ToyVent) && pd < 5f && rnd.NextDouble() < dt * 2f) { paw = true; return true; }
            if (p.RollerExposed && p.StateTime > 0.5f) { wish = Steer(p.transform.position - p.transform.forward * 0.9f, dt); return true; }
            hold -= dt;
            if (toy == null || hold <= 0f)
            {
                hold = 4f; toy = null; float bs = 99f;
                foreach (var t in CatToy.All) { if (t is ToyVent || t is ToyProp || !t.CanUse(cat) || t.Point.y > 1f && !(t is ToyFuse)) continue; float s = Flat(t.Point - cat.transform.position).magnitude + R(0f, 3f); if (s < bs) { bs = s; toy = t; } }
            }
            if (toy == null) return false;
            if (cat.Paw.Current == CatPaw.Offer.Toy && cat.Paw.Toy == toy && !wasPaw) { paw = true; toy = null; return true; }
            wish = Steer(toy.Point + Flat(cat.transform.position - toy.Point).normalized * 0.5f, dt);
            if (Time.time > meowAt && pd < 8f && pd > 4f && p.State == PainterState.Work) { meowAt = Time.time + 7f; cmd.meow = true; }
            return true;
        }
    }
}
