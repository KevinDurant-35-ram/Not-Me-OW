using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>His revenge, and the trail of paws (CatsConfig.revenge): carries the cat to the bathroom and tapes the doorway, or pulls four socks on it; wipes twelve prints one after another.</summary>
    public partial class PainterBrain
    {
        static Revenge V => Revenge.Instance; Vow vow; int done; float doneAt; PlayerCat victim;

        /// <summary>True = the ordinary walk to a basket is off.</summary>
        bool CarryOut()
        {
            if (vow == Vow.None) return false;
            if (vow == Vow.Socks) { body.Halt(); done = 0; Go(PainterState.Socking); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Мамины носочки!", Loud); return true; }
            bool there = body.MoveTo(V.Front, C.carrySpeed * 1.15f, 0.22f); body.Pace("Carry", "Hold", 0.16f); if (t < Time.deltaTime * 1.5f) CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Подумай о своём поведении.", Loud); StoryRevenge.Carried(this, Carrying);
            if (!there && (t > 4f || body.Stuck)) { body.ClearStuck(); vow = Vow.Socks; return true; }
            if (!there) return true;
            body.Halt(); victim = Carrying; Carrying = null; victim.Fly(V.Inside + Vector3.up * 0.25f, -Vector3.forward * 1.2f + Vector3.up * 1.2f); victim.cam?.Snap(); done = 0; vow = Vow.None; Go(PainterState.Taping); return true;
        }

        void TickTaping(float dt)
        {
            Settle(V.Front, 1.5f); Turn(-Vector3.forward, 700f); senses.HasNoise = false; int due = Mathf.FloorToInt(t / 0.4f) + 1;
            if (done < 3) { body.Clips.Play("Wallpaper", 0.1f, 2f); if (due > done) { done++; V.Strip(done, victim); } return; }
            if (done == 3 && t > 1.25f) { done = 4; V.Sign(); if (Story.On) CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Скотч! Гениально!", Soft); body.Clips.Play("DustOff", 0.1f, 1.2f, true); }
            if (done == 4 && t > 1.6f) { done = 5; DemoSound.Play("Hands_Dust", body.GripPoint); CatsFoley.Voice("Painter_Laugh", 0.8f); }
            if (t < 2.3f) return; calmUntil = Time.time + 1.5f; Calm();
        }

        void TickSocking(float dt)
        {
            if (Carrying == null || !Carrying.Held) { Carrying = null; vow = Vow.None; Calm(); return; }
            body.Pace("Carry", "Hold", 0.1f); int due = Mathf.FloorToInt((t - 0.15f) / 0.3f); if (due >= done && done < 4 && t > 0.15f) { V.Sock(Carrying, done); done++; }
            if (done < 4 || t < 1.55f) return; var c = Carrying; Carrying = null; vow = Vow.None; c.Fly(body.CarrySocket.position, transform.forward * 3f + Vector3.up * 2.5f);
            CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Царапай теперь!", Loud); Go(PainterState.DustOff); dustFor = 0.7f; body.Clips.Play("DustOff", 0.08f, 1.25f, true); DemoSound.Play("Hands_Dust", body.GripPoint);
        }

        // ------------------------------------------------------------------ paw after paw
        /// <summary>Twelve prints on his floor: he cannot walk past them.</summary>
        bool Tracks()
        {
            if (!Revenge.On || !V.TrailReady) return false; float h = M.Hold(Trick.Paws); if (h <= 0f) { V.TrailDone(20f); M.Refuse(Trick.Paws, "Знаю я этот фокус!"); return false; }
            if (body.PathLength(V.Trail[0].at) > 16f) return false;
            Go(PainterState.Trail); partner = V.TrailBy; done = 0; doneAt = 0f; steps = Mathf.CeilToInt(V.Trail.Count * h); V.TrailDone(12f); body.Halt(); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Это ЧТО на полу?!", Loud); CatsFoley.Voice("Painter_Hm", 1f); Reward(Trick.Paws, Feat.Tracked); return true;
        }
        int steps;

        void TickTrail(float dt)
        {
            senses.HasNoise = false; body.Hold(Tool.Mop); if (done >= steps || done >= V.Trail.Count || t > 13f) { partner = null; Calm(); return; }
            var p = V.Trail[done]; Vector3 to = p.at; to.y = transform.position.y;
            if (doneAt <= 0f) { if (!body.MoveTo(to, 3.4f, 0.6f) && !body.Stuck) { body.Locomotion("Walk"); return; } body.ClearStuck(); body.Stop(); doneAt = 0.001f; DemoSound.Play("Rag_Floor", to); MischiefFx.PlayAt("paw_wipe", to + Vector3.up * 0.03f, turn: p.yaw); }
            doneAt += dt; body.FaceTo(to, 500f); body.Clips.Play("Mop", 0.1f, 2.2f); if (doneAt < 0.42f) return; EmergentMessSystem.Instance?.WipePaws(p.at, 0.2f); doneAt = 0f; done++;
        }
    }
}
