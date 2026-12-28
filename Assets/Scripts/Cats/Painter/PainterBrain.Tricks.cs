using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Two more ways to lose to a cat: a roller tied to a railing, and a vase at the very edge.</summary>
    public partial class PainterBrain
    {
        // ------------------------------------------------------------------ the roller on elastic
        /// <summary>He has found his roller, and it is tied. True = busy with that.</summary>
        bool TiedUp(RollerLoot loot)
        {
            if (!loot.Tied) return false; float h = Mischief.On ? M.Hold(Trick.Elastic) : 0f;
            if (h <= 0f) { if (Mischief.On) M.Refuse(Trick.Elastic, "Знаю я этот фокус!"); ElasticHook.Free(20f); return false; }
            pull = h; partner = loot.TiedBy; body.Halt(); Go(PainterState.Tug); tugFrom = transform.position; body.Hold(Tool.Roller); loot.Grip(body.Grip); DemoSound.Play("Elastic_Stretch", body.GripPoint); tugFx = false; CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Вот ты где!", Soft); return true;
        }
        float pull; Vector3 tugFrom; bool tugFx;

        void TickTug(float dt)
        {
            var hook = ElasticHook.Used; var loot = RollerLoot.Instance; senses.HasNoise = false; if (hook == null || !loot.Tied) { HasRoller = true; loot.ReturnToHand(); Calm(); return; }
            Vector3 to = hook.transform.position - transform.position; to.y = 0f; Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : transform.forward; Turn(dir, 700f); float k = Mathf.Clamp01(t / 1.2f);
            body.Clips.Scrub("Windup", Mathf.Lerp(0.15f, 0.85f, k) + 0.03f * Mathf.Sin(Time.time * 45f) * k, 0.1f); if ((transform.position - tugFrom).magnitude < 1.0f) body.Slide(-dir * (1.3f * (1f - k) + 0.15f) * dt); if (!tugFx) { tugFx = true; MischiefFx.PlayAt("band_stretch", Vector3.Lerp(hook.transform.position, body.GripPoint, 0.5f)); }
            if (k < 1f) return;
            Vector3 from = body.GripPoint; body.Hold(Tool.None); HasRoller = false; ElasticHook.Free(20f); loot.Snap(from, dir * (8.5f * (0.5f + 0.5f * pull)) + Vector3.up * 4.2f); DemoSound.Play("Elastic_Snap", from); MischiefFx.PlayAt("band_snap", from); CatsFeel.Hit(from, 0.35f, 0.05f);
            Reward(Trick.Elastic, Feat.Snapped); partner = null; suspectSeen = false; Target = null; Go(PainterState.NoRoller); body.Clips.Play("NoRoller", 0.05f, 1.1f, true); CatsBus.Say(HeadPoint + Vector3.up * 0.75f, "КУДА?!", Loud); body.Face.Shout(0.7f); CatsFoley.Voice("Painter_Shout", 0.9f);
        }

        // ------------------------------------------------------------------ no, no, NO
        StareDrop dear; float begAt; int noes;
        public bool Begging(StareDrop s) => State == PainterState.Plea && dear == s;

        /// <summary>A paw is on something of value. False = he does not see it, or has other worries.</summary>
        public bool Beg(StareDrop s, PlayerCat c)
        {
            bool open = State == PainterState.Work || State == PainterState.Admire || State == PainterState.Suspicious || State == PainterState.Investigate || State == PainterState.LookAround || State == PainterState.Doubt || State == PainterState.DustOff;
            if (!open || !c.Free) return false; Vector3 d = c.transform.position - transform.position; if (Mathf.Abs(d.y) > 1.6f || d.magnitude > CatsConfig.I.stareMetres || !senses.CanSee(c, true)) return false;
            dear = s; Target = c; begAt = 0f; noes = 0; body.Halt(); body.Hold(Tool.None); Go(PainterState.Plea); return true;
        }

        void TickPlea(float dt)
        {
            senses.HasNoise = false; if (Target == null || dear == null || !Target.Free || t > 6f) { dear = null; Calm(); return; }
            body.FaceTo(Target.transform.position, 700f); body.Clips.Play("ShooCat", 0.1f, 1.5f); if (body.Clips.Finished) body.Clips.Play("ShooCat", 0.08f, 1.5f, true);
            if (t < begAt) return; begAt = t + 0.95f; noes++; CatsBus.Say(HeadPoint + Vector3.up * 0.7f, noes == 1 ? "Не-не…" : noes == 2 ? "Не-не-не!" : "НЕТ!!!", noes < 3 ? Soft : Loud); CatsFoley.Voice("Painter_NoNo", 0.9f); MischiefFx.PlayAt("stare_sweat", HeadPoint + transform.right * 0.2f);
        }
        /// <summary>The paw has gone. For now.</summary>
        public void Relief() { dear = null; MischiefFx.PlayAt("stare_release", HeadPoint + transform.forward * 0.25f); CatsFoley.Voice("Painter_Phew", 1f); CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Фу-ух…", Soft); Target = null; Go(PainterState.LookAround); body.Clips.Play("Idle", 0.15f); }
        /// <summary>It is in pieces, and he saw who did it. Always a chase, never a window.</summary>
        public bool Outraged(StareDrop s, PlayerCat c)
        {
            if (!Begging(s)) return false; dear = null; Anger = Mathf.Min(2f, Anger + 0.4f); if (!c.Free) { Calm(); return true; } AudioManager.Play(Sfx.Sting, transform.position); StartChase(c); return true;
        }
    }
}
