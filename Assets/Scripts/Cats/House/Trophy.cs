using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// The thing of this shift: a roll, a hat, a bucket or a lamp (the roller has its own class). It stands at its place, or lies where he lost it; a cat may take it at any time, but it is slow with it,
    /// so it pays to wait until he is busy.
    /// </summary>
    [DefaultExecutionOrder(300)]
    public class Trophy : CatLoot
    {
        Thing kind; GameObject[] looks; float dragT; bool stolen; Vector3 home; Quaternion homeTurn;
        public override float Pace => CatsConfig.I.housePace[(int)kind];
        public override string Icon => CatsHouse.Icons[(int)kind];
        public override string HaveIt => kind == Thing.Hat ? "Шапка у тебя" : kind == Thing.Roll ? "Рулон у тебя" : kind == Thing.Bucket ? "Ведро у тебя" : "Лампа у тебя";
        /// <summary>Some cat has had it in its teeth, and he has not got it back.</summary>
        public bool Stolen => stolen;
        public float LiesFor => State == Where.Floor ? floorSince : 0f;
        bool Drags => kind == Thing.Bucket || kind == Thing.Lamp;

        public void Make(HouseKit kit)
        {
            visual = new GameObject("Look"); visual.transform.SetParent(transform, false); looks = new GameObject[kit.things.Length];
            for (int i = 0; i < looks.Length; i++) { looks[i] = Mischief.Spawn(kit.things[i], visual.transform, "Trophy_" + (Thing)i); CatsHouse.Undress(looks[i], (Thing)i); looks[i].SetActive(false); }
            visual.SetActive(false);
        }

        /// <summary>It stands here, in everybody's sight.</summary>
        public void Set(Thing k, Vector3 at, float yaw)
        {
            Forget(); kind = k; LastHolder = null; stolen = false; for (int i = 0; i < looks.Length; i++) looks[i].SetActive(i == (int)k); looks[(int)k].transform.localScale = Vector3.one;
            home = at; homeTurn = Quaternion.Euler(0f, yaw, 0f); transform.SetPositionAndRotation(at, homeTurn); visual.SetActive(true); State = Where.Floor; floorSince = 9f;
        }
        public void Clear() { Forget(); LastHolder = null; stolen = false; State = Where.InHand; if (visual != null) visual.SetActive(false); }
        /// <summary>He has it again: the hat goes on his head, the rest back to its place.</summary>
        public void Back() { if (kind == Thing.Hat) Clear(); else Set(kind, home, homeTurn.eulerAngles.y); }

        public bool Offered(PlayerCat c) => State == Where.Floor && floorSince > 0.35f && c.Free && c.Paw.Loot == null;
        public void Pick(PlayerCat c)
        {
            if (!Offered(c)) return; bool first = !stolen; stolen = true; Take(c);
            if (!first) return; CatsBus.Do(Feat.Stole, c); CatsBus.Say(c.Mid + Vector3.up * 0.5f, "МОЁ!", c.color); CatsFeel.Hit(c.transform.position, 0.25f, 0.05f); c.Punch(1.2f, 0f, 0f, 2f);
        }

        protected override void Take(PlayerCat c) { base.Take(c); dragT = 0.2f; DemoSound.Play("Loot_Bite", c.Mid); MischiefFx.PlayAt("steal_grab", c.Mid + Vector3.up * 0.15f); }

        protected override void Hang()
        {
            var h = Holder.transform; Quaternion sway = Quaternion.AngleAxis(Holder.Motion.Sway * 1.4f, h.forward);
            if (Drags)
            {   // too big for the teeth: pushed along in front, rocking on its rim
                float v = Holder.Velocity.magnitude, rock = Mathf.Sin(Time.time * 15f) * Mathf.Min(1f, v / 3f); Vector3 at = h.position + h.forward * 0.42f + Vector3.up * (0.015f + 0.02f * Mathf.Abs(rock));
                transform.SetPositionAndRotation(Vector3.Lerp(transform.position, at, 1f - Mathf.Exp(-26f * Time.deltaTime)), h.rotation * Quaternion.Euler(-7f, kind == Thing.Lamp ? 180f : 0f, 5f * rock)); return;
            }
            if (kind == Thing.Roll) transform.SetPositionAndRotation(socket.position - Vector3.up * 0.055f, sway * h.rotation);          // across the mouth like a dog with a stick
            else transform.SetPositionAndRotation(socket.position + h.forward * 0.05f - Vector3.up * 0.1f, sway * h.rotation * Quaternion.Euler(12f, 0f, 0f));
        }

        protected override void Carried(float dt)
        {
            if (!Holder.Grounded || Holder.Velocity.magnitude < 0.8f || kind == Thing.Hat) return;
            dragT -= dt; if (dragT > 0f) return; dragT = 0.45f;
            DemoSound.Play(kind == Thing.Roll ? "Drag_Roll" : kind == Thing.Bucket ? "Drag_Metal" : "Drag_Lamp", Holder.transform.position); CatsBus.Hear(Holder.transform.position, CatsConfig.I.houseHeard, Noise.Knock, Holder);
        }

        protected override void Land(Vector3 p)
        {
            State = Where.Floor; floorSince = 0f; LastHolder = null; transform.SetPositionAndRotation(p, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            DemoSound.Play("Loot_Drop", p); MischiefFx.PlayAt("steal_drop", p + Vector3.up * 0.15f);
        }
    }

    /// <summary>"Take it": the prompt over the thing of the shift while it stands or lies somewhere.</summary>
    public class LootToy : CatToy
    {
        public CatLoot loot;
        void Awake() { reach = 0.85f; up = 0.8f; down = 0.6f; }
        public override string Verb => CatsHouse.Verb;
        public override string Clip => "Steal";
        public override float Pace => 1.2f;
        public override float Lock => 0.3f;
        public override CatTouch Touch => CatTouch.None;
        public override Vector3 Point => loot.transform.position + Vector3.up * 0.16f;
        public override bool CanUse(PlayerCat cat) => CatsHouse.On && CatsHouse.Instance.Loot == loot && loot.State == CatLoot.Where.Floor && cat.Paw.Loot == null && !cat.Innocent && (!(loot is Trophy t) || t.Offered(cat));
        public override void Use(PlayerCat cat) { if (loot is Trophy t) t.Pick(cat); else if (loot is RollerLoot r) r.Pick(cat); }
    }
}
