using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>A can of the wrong pink beside his tray. Pushed while he looks at the wall, it goes into the tray.</summary>
    public class ToyPinkCan : CatToy
    {
        Vector3 home, dir; float slid = -1f; bool tip;
        void Awake() { reach = 0.7f; up = 0.7f; down = 0.5f; }
        public override string Verb => "Подсунуть розовую";
        public override string Clip => "PushCan";
        public override int Frame => 7;
        public override float Pace => 1.2f;
        public override float Lock => 0.42f;
        public override CatTouch Touch => CatTouch.BothPaws;
        public override Vector3 Point => transform.position + Vector3.up * 0.13f;
        /// <summary>At this place, ready to go towards the tray.</summary>
        public void Set(Vector3 at, Vector3 toTray) { home = at; dir = toTray; dir.y = 0f; slid = -1f; transform.SetPositionAndRotation(at, Quaternion.LookRotation(Quaternion.Euler(0f, 60f, 0f) * -dir)); }
        public override bool CanUse(PlayerCat cat) => Mischief.On && slid < 0f && Mischief.Instance.CanReady;

        static bool Watched(PlayerCat c) { var p = Painter; if (p == null) return false; Vector3 d = c.transform.position - p.transform.position; d.y = 0f; return p.senses.CanSee(c, true) && (p.senses.Around || Vector3.Angle(p.transform.forward, d) < 50f); }

        public override void Use(PlayerCat cat)
        {
            DemoSound.Play("Can_Push", Point); MischiefFx.PlayAt("can_slip", Point);
            if (Watched(cat)) { cat.GuiltUntil = Time.time + CatsConfig.I.guiltSeconds; Mischief.Instance.PourDone(4f); return; }
            slid = 0f; tip = false; Mischief.Instance.Pour(cat);
        }
        void Update()
        {
            if (slid < 0f) { if (slid < -0.5f && Mischief.Instance != null && Mischief.Instance.CanReady && (transform.position - home).sqrMagnitude > 0.0001f) transform.SetPositionAndRotation(home, transform.rotation); return; }
            slid += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, slid / 0.12f), lean = Mathf.SmoothStep(0f, 1f, (slid - 0.15f) / 0.18f) * (1f - Mathf.SmoothStep(0f, 1f, (slid - 0.95f) / 0.25f));
            Quaternion rest = Quaternion.LookRotation(Quaternion.Euler(0f, 60f, 0f) * -dir); transform.SetPositionAndRotation(home + dir * (0.10f * k + 0.05f * lean) + Vector3.up * 0.05f * lean, Quaternion.AngleAxis(78f * lean, Vector3.Cross(Vector3.up, dir)) * rest);
            if (!tip && slid > 0.22f) { tip = true; DemoSound.Play("Paint_Pour", Point); }
            if (slid > 1.3f) slid = -1f;
        }
        public override void ResetForRound(bool full) => slid = -1f;
    }
}
