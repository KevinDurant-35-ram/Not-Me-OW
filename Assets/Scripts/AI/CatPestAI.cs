using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Vibrant ginger Cat: fast NavMesh raider. Scratches wallpaper (3D torn flaps), knocks paint/glue buckets on the way,
    /// darts across the Painter's FOV to bait chases, leaves wet paw prints after stepping in paint, skids on varnish,
    /// and with PARKOUR CAT leaps across furniture.
    /// </summary>
    public class CatPestAI : PestBaseAI
    {
        public Transform[] perchPoints;
        float knockCheck, pawTimer, pawUntil, parkourTimer = 5f, varnishTimer, baitFlip;
        Color pawColor;
        bool leaping;
        float leapT, leapDur;
        Vector3 leapFrom, leapTo;
        float perchUntil;
        Vector3 baitPoint;
        RenovationZone lastZone;
        Vector3 attackPoint;
        GlueBucket[] glueBuckets;

        protected override void Awake() { kind = PestKind.Cat; centerHeight = 0.25f; holdScale = 0.62f; base.Awake(); }

        protected override void TickActive(float dt)
        {
            if (leaping) { TickLeap(dt); return; }
            if (Time.time < perchUntil) { Anim?.SetMode(PestAnimMode.Taunt, 0f); return; }

            var intent = Intent;
            switch (intent.type)
            {
                case PestIntentType.Sabotage:
                    var z = intent.zone;
                    if (z == null) goto default;
                    if (z != lastZone) { lastZone = z; attackPoint = GroundPoint(z.GetAttackPoint(transform.position)); }
                    if (InReachOfZone(z, 0.85f) || (transform.position - attackPoint).sqrMagnitude < 0.09f)
                    {
                        StopMoving();
                        FaceTowards(z.WorldBounds.center, dt);
                        SabotageZone(z, dt);
                        Anim?.SetMode(PestAnimMode.Attack, 0f);
                    }
                    else { MoveTo(attackPoint, 1f); Anim?.SetMode(PestAnimMode.Run, CurrentSpeed / Speed); }
                    break;

                case PestIntentType.Bait:
                    var ms = MS;
                    if (ms != null && ms.painter != null)
                    {
                        baitFlip -= dt;
                        if (baitFlip <= 0f || (transform.position - baitPoint).sqrMagnitude < 0.25f)
                        {
                            baitFlip = 1.6f;
                            var pt = ms.painter.transform;
                            float side = Random.value < 0.5f ? -1f : 1f;
                            baitPoint = GroundPoint(pt.position + pt.forward * Random.Range(2.5f, 4f) + pt.right * side * Random.Range(1.5f, 3f));
                            if (Random.value < 0.4f) AudioManager.Play(Sfx.CatYowl, transform.position, 0.6f, 1.2f);
                        }
                        MoveTo(baitPoint, 1.15f);
                        Anim?.SetMode(PestAnimMode.Run, CurrentSpeed / Speed);
                    }
                    break;

                default:
                    if (intent.destination != Vector3.zero) MoveTo(intent.destination, 0.8f);
                    Anim?.SetMode(CurrentSpeed > 0.2f ? PestAnimMode.Run : PestAnimMode.Idle, CurrentSpeed / Mathf.Max(0.1f, Speed));
                    break;
            }

            KnockStuff(dt);
            PawPrints(dt);
            VarnishSkid(dt);
            Parkour(dt);
        }

        protected override void TickPanic(float dt)
        {
            base.TickPanic(dt);
            KnockStuff(dt);
        }

        void KnockStuff(float dt)
        {
            knockCheck -= dt;
            if (knockCheck > 0f || Harmless || (Playing && Intent.type != PestIntentType.Sabotage)) return;
            knockCheck = 0.4f;
            foreach (var b in KnockablePaintBucket.All)
            {
                if (b == null || b.Spilled) continue;
                Vector3 d = b.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < 0.65f && Random.value < 0.45f) { b.Knock((d.normalized + transform.forward) * 2.5f); return; }
            }
            if (glueBuckets == null) glueBuckets = FindObjectsByType<GlueBucket>(FindObjectsSortMode.None);
            foreach (var g in glueBuckets)
            {
                if (g == null) continue;
                Vector3 d = g.transform.position - transform.position; d.y = 0f;
                if (d.magnitude < 0.6f && g.Ready && Random.value < 0.25f) { g.Bump(transform.forward); return; }
            }
        }

        void PawPrints(float dt)
        {
            if (Coat != null && Coat.Coated) return;
            if (EmergentMessSystem.Instance != null && EmergentMessSystem.Instance.IsInPaintPuddle(transform.position, out var c)) { pawUntil = Time.time + 4f; pawColor = c; }
            if (Time.time > pawUntil || CurrentSpeed < 0.5f) return;
            pawTimer -= dt;
            if (pawTimer > 0f) return;
            pawTimer = 0.2f;
            EmergentMessSystem.Instance?.PawPrint(transform.position + transform.right * (Random.value < 0.5f ? -0.06f : 0.06f), transform.eulerAngles.y, pawColor);
        }

        void VarnishSkid(float dt)
        {
            var ms = MS;
            if (ms == null || !ms.Modifiers.Has(ModifierId.SuperSlickVarnish) || CurrentSpeed < 2f) return;
            varnishTimer -= dt;
            if (varnishTimer > 0f) return;
            varnishTimer = 0.5f;
            foreach (var z in RenovationZone.All)
            {
                if (z == null || !z.IsFloor || !z.IsFinished || !InReachOfZone(z, 0f)) continue;
                if (Random.value < 0.4f) Skid(agent != null ? agent.velocity : transform.forward, Speed * 1.35f);
                return;
            }
        }

        void Parkour(float dt)
        {
            var ms = MS;
            if (ms == null || !ms.Modifiers.Has(ModifierId.ParkourCat) || perchPoints == null || perchPoints.Length == 0) return;
            parkourTimer -= dt;
            if (parkourTimer > 0f) return;
            parkourTimer = Random.Range(5f, 8f);
            Transform best = null; float bd = 4.5f;
            foreach (var p in perchPoints)
            {
                if (p == null) continue;
                float d = Vector3.Distance(p.position, transform.position);
                if (d < bd && d > 0.8f) { bd = d; best = p; }
            }
            if (best == null) return;
            StartLeap(best.position, 0.55f);
            perchUntil = Time.time + 0.55f + 1.2f;
        }

        void StartLeap(Vector3 to, float dur)
        {
            leaping = true; leapT = 0f; leapDur = dur;
            Anim?.Kick(1.35f);
            leapFrom = transform.position; leapTo = to;
            SetAgentActive(false);
            AudioManager.Play(Sfx.Whoosh, transform.position, 0.6f, 1.4f);
        }

        void TickLeap(float dt)
        {
            leapT += dt;
            float k = Mathf.Clamp01(leapT / leapDur);
            Vector3 p = Vector3.Lerp(leapFrom, leapTo, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.9f;
            FaceTowards(leapTo, dt);
            transform.position = p;
            Anim?.SetMode(PestAnimMode.Leap, 0f);
            if (k >= 1f)
            {
                leaping = false;
                JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.5f);
                if (leapTo.y < 0.1f) SetAgentActive(true);
                else
                {
                    // hop back down after the taunt
                    Vector3 down = GroundPoint(leapTo + transform.forward * 1.2f);
                    perchUntil = Time.time + 1.2f;
                    Invoke(nameof(LeapDown), 1.2f);
                    pendingDown = down;
                }
            }
        }

        Vector3 pendingDown;
        void LeapDown() { if (State == PestState.Active && !leaping) StartLeap(pendingDown, 0.5f); }

        public override void ResetForRound(bool full)
        {
            CancelInvoke();
            leaping = false; perchUntil = 0f; lastZone = null; pawUntil = 0f;
            base.ResetForRound(full);
        }

        protected override void Recover() { leaping = false; base.Recover(); }

        protected override Vector3 RespawnPosition(out Quaternion rot)
        {
            var door = SwingingFrontDoor.Instance;
            if (door != null && door.insidePoint != null)
            {
                door.OpenFor(1.2f);
                rot = door.insidePoint.rotation;
                AudioManager.Play(Sfx.CatYowl, door.insidePoint.position, 0.8f);
                return door.insidePoint.position;
            }
            return base.RespawnPosition(out rot);
        }
    }
}
