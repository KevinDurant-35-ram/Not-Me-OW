using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Fridge / washer door flung open in front of a running painter.</summary>
    public class ToyDoor : CatToy
    {
        public Transform leaf;
        public float openAngle = 105f;
        public string verb = "Распахнуть";
        SandboxAppliance appliance;
        float openUntil, angle, readyAt;
        PlayerCat by;
        bool hit;

        public override string Verb => verb;
        public override string Clip => "Shove";
        public override CatTouch Touch => CatTouch.BothPaws;
        public override Vector3 Point => leaf != null ? transform.position + transform.forward * 0.35f + Vector3.up * 0.5f : base.Point;
        void Awake() { appliance = GetComponent<SandboxAppliance>(); reach = 1.15f; up = 1f; }
        public override bool CanUse(PlayerCat cat) => Time.time >= readyAt && appliance != null && appliance.Occupant == null;

        public override void Use(PlayerCat cat)
        {
            by = cat; openUntil = Time.time + 1.5f; readyAt = Time.time + 5f; hit = false;
            AudioManager.Play(appliance is RetroFridge ? Sfx.FridgePop : Sfx.WasherDoor, Point);
            AudioManager.Play(Sfx.Whoosh, Point, 0.7f);
            CatsBus.Hear(transform.position, CatsConfig.I.hearKnock, Noise.Knock, cat);
        }

        // the appliance animates its own door in Update; while the trap is sprung this one has the last word
        void LateUpdate()
        {
            bool open = Time.time < openUntil;
            angle = Mathf.MoveTowards(angle, open ? openAngle : 0f, Time.deltaTime * (open ? 1300f : 320f));
            if (leaf != null && (open || Mathf.Abs(angle) > 1f)) leaf.localRotation = Quaternion.Euler(0f, angle, 0f);
            var p = Painter;
            if (!open || hit || p == null || !p.CanBeGagged) return;
            Vector3 d = p.transform.position - (transform.position + transform.forward * 0.85f); d.y = 0f;
            if (d.magnitude > 0.95f || p.Speed < 1.2f) return;
            hit = true; openUntil = Time.time + 0.7f;
            p.BecomeVictim(Gag.Bonk, by);
            AudioManager.Play(Sfx.Bonk, p.HeadPoint); AudioManager.Play(Sfx.BootThwack, p.HeadPoint, 0.7f);
            JuiceVfxPool.Play(Vfx.Pow, p.HeadPoint + p.transform.forward * 0.3f, Quaternion.identity, new Color(1f, 0.85f, 0.3f), 1.2f);
            CatsFeel.Hit(p.HeadPoint, 0.6f, 0.08f);
        }

        public override void ResetForRound(bool full) { openUntil = readyAt = 0f; angle = 0f; hit = false; }
    }
}
