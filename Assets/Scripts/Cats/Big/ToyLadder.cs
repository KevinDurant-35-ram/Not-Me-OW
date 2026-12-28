using System.Collections.Generic;
using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>His tall ladder, on casters. While he is up there, a cat (or two, twice as fast) leans on it and he goes for a ride through the hall. It never tips over: he only holds on.</summary>
    public class ToyLadder : CatToy
    {
        Vector3 a, b, dir; float at, speed, squeakAt, bumped = -9f; int fx, rideFx; bool braked, bumpDone; readonly List<Transform> wheels = new List<Transform>(); readonly int[] pushed = { -9, -9, -9, -9 }; Transform look;
        /// <summary>Metres rolled of the whole way, 0..1.</summary>
        public float Share => at / (b - a).magnitude; public bool Moving => speed > 0.05f; public float Speed => speed; public bool Done => bumpDone; public PlayerCat By { get; private set; }
        public Vector3 Step => transform.position + Vector3.up * CatsConfig.I.ladderStep; public Vector3 Foot => transform.position + Vector3.forward * 0.62f; public Vector3 Way => dir;
        public void Make(BigKit kit)
        {
            reach = 1.15f; up = 0.9f; down = 0.6f; a = CatsConfig.I.ladderFrom; b = CatsConfig.I.ladderTo; dir = (b - a).normalized; look = new GameObject("Look").transform; look.SetParent(transform, false); var l = Mischief.Spawn(kit.ladder, look, "Ladder"); l.transform.localPosition = Vector3.up * 0.10f; var box = SfUtil.RendererBounds(l);
            foreach (float x in new[] { -1f, 1f }) foreach (float z in new[] { -1f, 1f }) { var w = Mischief.Spawn(kit.caster, look, "Caster"); w.transform.localPosition = new Vector3(x * (box.extents.x - 0.05f), 0f, z * (box.extents.z - 0.05f)); w.transform.localRotation = Quaternion.LookRotation(dir); wheels.Add(BigPranks.Part(w.transform, "Wheel")); }
            transform.position = a;
        }
        public override string Verb => "Держи: катить маляра";
        public override string Clip => "Nudge";
        public override Vector3 Point => transform.position - dir * 0.55f + Vector3.up * 0.25f;
        public override bool CanUse(PlayerCat cat) => BigPranks.On && !bumpDone && Painter != null && Painter.UpThere;
        public override void Use(PlayerCat cat) { }                                // held, like the vase: CatPaw calls Push

        /// <summary>One frame of a cat leaning on it. The cat goes along behind.</summary>
        public void Push(PlayerCat cat, float dt)
        {
            if (!CanUse(cat)) return; if (!braked) { braked = true; By = cat; DemoSound.Play("Ladder_Brake", transform.position); Painter.Ride(cat); }
            pushed[cat.slot] = Time.frameCount; float side = cat.slot == 0 ? -0.16f : 0.16f; Vector3 p = transform.position - dir * 0.78f + Vector3.Cross(Vector3.up, dir) * side; p.y = cat.transform.position.y; cat.Teleport(Vector3.MoveTowards(cat.transform.position, p, dt * 5f), Quaternion.RotateTowards(cat.transform.rotation, Quaternion.LookRotation(dir), dt * 720f)); CatsFeel.Rumble(cat, 0.12f, 0.15f, 0.05f);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; int n = 0; foreach (int f in pushed) if (Time.frameCount - f <= 1) n++; float want = n == 0 || bumpDone ? 0f : CatsConfig.I.ladderSpeed * n; speed = Mathf.MoveTowards(speed, want, dt * (want > speed ? 1.6f : 0.9f)); if (bumpDone) speed = 0f;
            bool go = speed > 0.05f; if (go && fx == 0) { fx = MischiefFx.Play("ladder_roll", transform, Vector3.up * 0.1f); rideFx = MischiefFx.Play("ladder_cling", transform, Vector3.up * 1.7f); } else if (!go && fx != 0) Still();
            if (go)
            {
                at += speed * dt; DemoSound.Loop("Wheels_Roll", transform.position, 0.7f, 0.8f + 0.25f * speed); if (Time.time > squeakAt) { squeakAt = Time.time + 0.8f; DemoSound.Play("Ladder_Squeak", transform.position); } foreach (var w in wheels) w.Rotate(speed * dt / 0.04f * Mathf.Rad2Deg, 0f, 0f, Space.Self);
                float len = (b - a).magnitude; if (at >= len) { at = len; bumpDone = true; bumped = Time.time; DemoSound.Play("Ladder_Bump", transform.position); MischiefFx.PlayAt("ladder_stop", transform.position + dir * 0.5f + Vector3.up * 0.2f); CatsFeel.Hit(transform.position, 0.3f); }
            }
            transform.position = a + dir * at; float sway = go ? 1.6f * Mathf.Sin(Time.time * 7f) * Mathf.Min(1f, speed) : 0f; sway += 4f * Mathf.Exp(-(Time.time - bumped) * 4f) * Mathf.Cos((Time.time - bumped) * 16f); look.localRotation = Quaternion.AngleAxis(sway, Vector3.Cross(Vector3.up, dir));
        }
        void Still() { MischiefFx.Stop(fx); MischiefFx.Stop(rideFx); fx = rideFx = 0; }
        public override void ResetForRound(bool full) { Still(); at = speed = 0f; braked = bumpDone = false; bumped = -9f; By = null; for (int i = 0; i < pushed.Length; i++) pushed[i] = -9; transform.position = a; }
    }
}
