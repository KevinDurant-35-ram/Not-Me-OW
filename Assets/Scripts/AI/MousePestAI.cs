using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Grey Mouse with neon-pink ears: hugs baseboards, pops out of vent grates in dust puffs, chews the Hallway supply stack
    /// (-50% renovation speed), gnaws floor zones, and gets clamped in traps or glued in doorways.
    /// Decoy clones (MOUSE CLONE SWARM) just sprint around tripping traps.
    /// </summary>
    public class MousePestAI : PestBaseAI
    {
        public Transform[] ventPoints;
        RenovationZone lastZone;
        Vector3 attackPoint, roamPoint;
        float squeakTimer;

        public bool CanBeTrapped => isActiveAndEnabled && (State == PestState.Active || State == PestState.Skidding);

        protected override void Awake() { kind = PestKind.Mouse; centerHeight = 0.07f; holdScale = 1.6f; base.Awake(); }

        protected override void TickActive(float dt)
        {
            squeakTimer -= dt;
            if (squeakTimer <= 0f) { squeakTimer = Random.Range(2f, 4.5f); AudioManager.Play(Sfx.MouseSqueak, transform.position, isDecoy ? 0.35f : 0.5f); }

            if (isDecoy) { Roam(dt, 1.1f, true); return; }

            var intent = Intent;
            switch (intent.type)
            {
                case PestIntentType.MoveTo:
                    MoveTo(GroundPoint(intent.destination), 0.95f);
                    Anim?.SetMode(CurrentSpeed > 0.1f ? PestAnimMode.Run : PestAnimMode.Taunt, CurrentSpeed / Speed);
                    break;
                case PestIntentType.ChewSupply:
                    var s = SupplyStack.Instance;
                    if (s == null || s.Chewed) goto default;
                    Vector3 cp = GroundPoint(s.chewPoint != null ? s.chewPoint.position : s.transform.position);
                    if ((transform.position - cp).sqrMagnitude < 0.12f)
                    {
                        StopMoving();
                        FaceTowards(s.transform.position, dt);
                        if (!Harmless) s.Chew(dt);
                        Anim?.SetMode(PestAnimMode.Attack, 0f);
                    }
                    else { MoveTo(cp, 1f); Anim?.SetMode(PestAnimMode.Run, CurrentSpeed / Speed); }
                    break;

                case PestIntentType.Sabotage:
                    var z = intent.zone;
                    if (z == null) goto default;
                    if (z != lastZone) { lastZone = z; attackPoint = GroundPoint(z.GetAttackPoint(transform.position)); }
                    if (InReachOfZone(z, 0.6f) || (transform.position - attackPoint).sqrMagnitude < 0.06f)
                    {
                        StopMoving();
                        SabotageZone(z, dt);
                        Anim?.SetMode(PestAnimMode.Attack, 0f);
                    }
                    else { MoveTo(attackPoint, 1f); Anim?.SetMode(PestAnimMode.Run, CurrentSpeed / Speed); }
                    break;

                default:
                    Roam(dt, 0.8f, false);
                    break;
            }
        }

        void Roam(float dt, float speedMul, bool seekTraps)
        {
            if ((transform.position - roamPoint).sqrMagnitude < 0.2f || roamPoint == Vector3.zero || Random.value < dt * 0.3f)
            {
                if (seekTraps && Mousetrap.All.Count > 0 && Random.value < 0.6f)
                {
                    var t = Mousetrap.All[Random.Range(0, Mousetrap.All.Count)];
                    roamPoint = GroundPoint(t.transform.position);
                }
                else
                {
                    var rooms = ApartmentRoom.All;
                    var r = rooms.Count > 0 ? rooms[Random.Range(0, rooms.Count)] : null;
                    Vector3 c = r != null ? r.transform.position : transform.position;
                    Vector3 sz = r != null ? r.size * 0.4f : Vector3.one;
                    roamPoint = GroundPoint(c + new Vector3(Random.Range(-sz.x, sz.x), 0, Random.Range(-sz.z, sz.z)));
                }
            }
            MoveTo(roamPoint, speedMul);
            Anim?.SetMode(PestAnimMode.Run, CurrentSpeed / Mathf.Max(0.1f, Speed));
        }

        public override void ResetForRound(bool full)
        {
            lastZone = null;
            roamPoint = Vector3.zero;
            if (isDecoy)
            {
                bool want = MS != null && MS.Modifiers.Has(ModifierId.MouseCloneSwarm) && MS.Phase != MatchPhase.MainMenu;
                gameObject.SetActive(want);
            }
            base.ResetForRound(full);
        }

        protected override Vector3 RespawnPosition(out Quaternion rot)
        {
            if (ventPoints != null && ventPoints.Length > 0)
            {
                var v = ventPoints[Random.Range(0, ventPoints.Length)];
                if (v != null)
                {
                    rot = v.rotation;
                    JuiceVfxPool.Play(Vfx.DustPuff, v.position + Vector3.up * 0.1f, Quaternion.identity, null, 0.8f);
                    AudioManager.Play(Sfx.MouseSqueak, v.position, 0.8f, 1.2f);
                    return v.position;
                }
            }
            return base.RespawnPosition(out rot);
        }
    }
}
