using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The three big pranks from his side (CatsConfig.big): his mother on the phone, eight sheets in the wind, a ladder that drives.</summary>
    public partial class PainterBrain
    {
        static BigPranks B => BigPranks.Instance; ToyPhone phone; ToyFan fan; float bigFor, mumAt, climbNext, stillFor; int bigStep, caught8, mumFx; float bigT, blind;
        static bool IsBig(PainterState s) => s == PainterState.Phone || s == PainterState.Papers || s == PainterState.Climb || s == PainterState.Riding;
        /// <summary>He is about his work and can be called away.</summary>
        public bool Reachable => State == PainterState.Work || State == PainterState.Admire || State == PainterState.Suspicious || State == PainterState.Investigate || State == PainterState.LookAround || State == PainterState.Doubt || State == PainterState.DustOff;
        public bool UpThere => State == PainterState.Climb && bigStep == 1 || State == PainterState.Riding && bigStep == 0;

        /// <summary>Whatever ended it, everything borrowed goes back.</summary>
        void LeaveBig(PainterState was)
        {
            MischiefFx.Stop(mumFx); mumFx = 0; if (was == PainterState.Phone && phone != null) { phone.PutDown(); phone = null; } if (was == PainterState.Papers && fan != null) { fan.Unplug(); fan = null; }
            if ((was == PainterState.Climb || was == PainterState.Riding) && transform.position.y > B.Ladder.transform.position.y + 0.3f && body.Sample(B.Ladder.Foot, 1.2f, out var on)) body.Teleport(on, transform.rotation);
        }

        // ------------------------------------------------------------------ yes, mum
        public bool MumCalls(ToyPhone p, PlayerCat by)
        {
            if (!Reachable) return false; float h = M.Hold(Trick.Phone); if (h <= 0f) { M.Refuse(Trick.Phone, "Знаю я этот фокус!"); return false; }
            phone = p; partner = by; bigFor = CatsConfig.I.phoneSeconds * h; Target = null; body.Halt(); body.Hold(Tool.None); bigStep = 0; Go(PainterState.Phone); Vector3 stand = p.transform.position + p.transform.forward * 0.62f; stand.y = 0f; bellSpeed = Mathf.Clamp(body.PathLength(stand) / 2.8f, C.bellRun * 0.8f, C.bellRun * 1.4f); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Это мама!", Soft); return true;
        }

        void TickPhone(float dt)
        {
            senses.HasNoise = false; Vector3 at = phone.transform.position, stand = at + phone.transform.forward * 0.62f; stand.y = transform.position.y;
            if (bigStep == 0)
            {
                if (!body.MoveTo(stand, bellSpeed, 0.2f)) { body.Locomotion("Run"); if (t > 6f || body.Stuck) { body.ClearStuck(); Calm(); } return; }
                body.Halt(); if (!Turn(at - transform.position, 700f)) return; bigStep = 1; bigT = 0f; phone.Lift(); mumAt = 0.3f; mumFx = MischiefFx.Play("mom_talk", phone.Receiver, Vector3.up * 0.18f); Reward(Trick.Phone, Feat.Called); return;
            }
            bigT += dt; Touching = 4; body.Clips.Play("AngerHum", 0.2f, 0.9f); PlayerCat worst = null; float bd = 99f; foreach (var c in CatsRound.Instance.cats) if (c.Free && senses.CanSee(c, true)) { float d = (c.transform.position - transform.position).magnitude; if (d < bd) { bd = d; worst = c; } }
            Vector3 face = worst != null ? worst.transform.position - transform.position : at - transform.position; Turn(Vector3.RotateTowards(at - transform.position, face, 1.1f, 0f), 160f); if (worst != null) Target = null;
            if (bigT > mumAt) { mumAt = bigT + 2.3f; DemoSound.Play("Mom_Mumble", phone.Receiver.position); polite++; if (polite % 2 == 0) { CatsBus.Say(HeadPoint + Vector3.up * 0.7f, polite % 6 == 0 ? "Да, мама. Квартира хорошая. На колёсах." : polite % 4 == 0 ? "Кушаю, мам…" : "Да, мама…", Soft); CatsFoley.Voice("Painter_Polite", 0.8f); } }
            if (bigT < bigFor + phone.Longer) return;
            DemoSound.Play("Hang_Up", phone.transform.position); MischiefFx.Play("phone_boil", M.Top); partner = null; Anger = Mathf.Min(2f, Anger + 0.6f); if (worst != null) { worst.GuiltUntil = Time.time + C.guiltSeconds; Yell("Я ВСЁ ВИДЕЛ!", Sfx.Sting); StartChase(worst); } else Calm();
        }
        int polite;

        // ------------------------------------------------------------------ eight sheets
        public bool SheetsGone(ToyFan f, PlayerCat by)
        {
            if (!Reachable && State != PainterState.Chase) return false; float h = M.Hold(Trick.Fan); if (h <= 0f) { M.Refuse(Trick.Fan, "Знаю я этот фокус!"); h = 0.2f; }
            fan = f; partner = by; bigFor = C.fanSeconds * h; Target = null; caught8 = 0; bigStep = 0; bigT = 0f; blind = 0f; body.Halt(); body.Hold(Tool.None); Go(PainterState.Papers); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "МОИ ЛИСТЫ!", Loud); CatsFoley.Voice("Painter_Shout", 0.9f); body.Face.Shout(0.6f); Reward(Trick.Fan, Feat.Blown); return true;
        }

        void TickPapers(float dt)
        {
            senses.HasNoise = false; bigT += dt; if (fan == null || t > 16f) { Calm(); return; }
            if (bigStep == 0)
            {
                ToyFan.Sheet near = null; float bd = 99f; foreach (var s in fan.Sheets) if (!s.taken && s.t.gameObject.activeSelf) { float d = new Vector2(s.t.position.x - transform.position.x, s.t.position.z - transform.position.z).magnitude; if (d < bd) { bd = d; near = s; } }
                if (near == null || bigT > bigFor * 0.72f) { bigStep = 1; bigT = 0f; return; }
                Vector3 to = near.flying ? near.to : near.t.position; to.y = transform.position.y; bool there = body.MoveTo(to, 4.2f, 0.55f); if (!there) { body.Locomotion("Run"); if (body.Stuck) { body.ClearStuck(); near.taken = true; near.t.gameObject.SetActive(false); } return; }
                body.Halt(); if (near.flying) { body.Clips.Play("ReachUp", 0.08f, 1.6f); return; } if (body.Clips.Current != "Grab") { body.Clips.Play("Grab", 0.06f, 1.7f, true); grabT = 0f; } grabT += dt; if (grabT < 0.38f) return; near.taken = true; near.t.gameObject.SetActive(false); caught8++; DemoSound.Play("Paper_Grab", body.GripPoint); body.Clips.Play("Idle", 0.08f); return;
            }
            if (bigStep == 1)
            {   // the last one finds him
                ToyFan.Sheet last = null; foreach (var s in fan.Sheets) if (!s.taken) last = s; if (last == null) last = fan.Sheets[7]; if (bigT <= dt * 1.5f) { body.Halt(); last.taken = true; last.t.gameObject.SetActive(true); DemoSound.Play("Paper_Face", HeadPoint); MischiefFx.PlayAt("face_slap", HeadPoint); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "М-м-мф!", Soft); body.Clips.Play("Fumble", 0.08f, 1.2f, true); stuck = last.t; }
                if (bigT < 1.6f) return; if (stuck != null) stuck.gameObject.SetActive(false); stuck = null; bigStep = 2; bigT = 0f; return;
            }
            Vector3 plug = fan.PlugAt; plug.y = transform.position.y; if (fan.Running) { if (!body.MoveTo(plug, 4.8f, 0.6f) && bigT < 4f) { body.Locomotion("Stomp"); return; } body.Halt(); fan.Unplug(); body.Clips.Play("Grab", 0.06f, 1.3f, true); bigT = 0f; return; }
            if (bigT < 0.8f) return; fan = null; partner = null; Calm();
        }
        float grabT; Transform stuck;

        // ------------------------------------------------------------------ the ladder
        /// <summary>Now and then the border under the ceiling needs him, until a cat has taken him for a ride.</summary>
        bool WantsUp() => BigPranks.On && !B.Ladder.Done && StateTime > 0.4f && MS.Duration - MS.TimeRemaining > climbNext && MS.TimeRemaining > 20f && M.Stage < 3 && !M.BreakDue && HasRoller && !M.Taken;

        bool GoUp()
        {
            if (!WantsUp()) return false; climbNext = MS.Duration - MS.TimeRemaining + CatsConfig.I.ladderEvery; if (body.PathLength(B.Ladder.Foot) > 26f) return false; body.Halt(); bigStep = 0; bigT = 0f; Go(PainterState.Climb); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Теперь бордюр!", Soft); return true;
        }

        void TickClimb(float dt)
        {
            var l = B.Ladder; senses.HasNoise = false; body.Hold(Tool.Roller);
            if (bigStep == 0) { if (body.MoveTo(l.Foot, C.walkSpeed + 0.8f, 0.25f)) { body.Halt(); bigStep = 1; bigT = 0f; upFrom = transform.position; } else { body.Locomotion("Hurry"); if (t > 9f || body.Stuck) { body.ClearStuck(); Calm(); } } return; }
            bigT += dt; Stand(l, Mathf.SmoothStep(0f, 1f, bigT / 0.6f)); Turn(Vector3.back, 500f); body.Clips.Play("RollWall", 0.15f, 1.1f); foreach (var z in RenovationZone.All) if (!z.IsFloor && z.Clean < 0.97f) { z.ApplyWork(dt, 0.8f); break; }
            if (bigT < CatsConfig.I.ladderWait) return; Go(PainterState.Work);
        }
        Vector3 upFrom;
        void Stand(ToyLadder l, float k) { transform.position = Vector3.Lerp(upFrom, l.Step, k) + Vector3.up * 0.25f * Mathf.Sin(k * Mathf.PI); }

        /// <summary>The brake is off.</summary>
        public void Ride(PlayerCat by)
        {
            if (State != PainterState.Climb) return; partner = by; float was = bigT; bigStep = 0; stillFor = 0f; Go(PainterState.Riding); bigT = was; body.Hold(Tool.None); CatsBus.Say(HeadPoint + Vector3.up * 0.6f, "Э-Э-ЭЙ!", Loud); CatsFoley.Voice("Painter_Whoa", 1f, true); body.Face.Shout(0.9f); Reward(Trick.Ladder, Feat.Rolled); whoaAt = 2.6f;
        }
        float whoaAt;

        void TickRiding(float dt)
        {
            var l = B.Ladder; senses.HasNoise = false; bigT += dt;
            if (bigStep == 0)
            {
                Stand(l, 1f); Turn(l.Way, 260f); body.Clips.Play("StuckGlue", 0.1f, 0.8f + 0.5f * l.Speed); if (t > whoaAt) { whoaAt = t + 2.8f; CatsFoley.Voice("Painter_Whoa", 0.9f); CatsBus.Say(HeadPoint + Vector3.up * 0.6f, t < 5f ? "Тормоз! Где тормоз?!" : "Кто это сделал?!", Loud); }
                stillFor = l.Moving ? 0f : stillFor + dt; if (!l.Done && stillFor < 1.4f || l.Done && stillFor < 0.7f) return; bigStep = 1; bigT = 0f; upFrom = body.Sample(l.Foot, 1.2f, out var on) ? on : l.Foot; DemoSound.Play("Ladder_Wobble", l.transform.position); return;
            }
            if (bigStep == 1) { float k = Mathf.Clamp01(bigT / 0.9f); transform.position = Vector3.Lerp(l.Step, upFrom, k); body.Clips.Play("Fumble", 0.12f, 1f); if (k < 1f) return; body.Teleport(upFrom, transform.rotation); bigStep = 2; bigT = 0f; body.Clips.Play("SitDizzy", 0.12f, 1f, true); DemoSound.Play("Ladder_Wobble", transform.position); return; }
            if (bigT < 1.3f) return; partner = null; if (l.Share < 0.1f) climbNext = MS.Duration - MS.TimeRemaining + 8f; Go(PainterState.LookAround); body.Clips.Play("ShakeFist", 0.1f, 1f, true);
        }

        /// <summary>After the pose of this frame is final: the receiver in his hand, the sheet on his face.</summary>
        public void BigHands()
        {
            if (State == PainterState.Phone && phone != null && phone.Lifted) phone.Hold(body.Life.RightPalm + transform.right * 0.02f, transform.rotation);
            if (State == PainterState.Papers && stuck != null && bigStep == 1) stuck.SetPositionAndRotation(body.Head.position + transform.forward * 0.40f + Vector3.up * 0.13f, Quaternion.LookRotation(Vector3.up, transform.forward) * Quaternion.Euler(4f * Mathf.Sin(Time.time * 26f), 12f, 0f));
        }
    }
}
