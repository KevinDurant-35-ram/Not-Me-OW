using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The doorbell with its button at the height of a cat. He runs to open; the second time he looks through the peephole; the third time he does not come.</summary>
    public class ToyBell : CatToy
    {
        Transform button, hammer, cupL, cupR; Vector3 buttonAt, cupLAt, cupRAt; float readyAt, rung = -9f, pressed = -9f; bool tired, due; PlayerCat by;
        void Awake()
        {
            reach = 0.75f; up = 1f; down = 0.75f; button = Find("Button"); hammer = Find("Hammer"); cupL = Find("Cup_L"); cupR = Find("Cup_R");
            if (button != null) buttonAt = button.localPosition; if (cupL != null) cupLAt = cupL.localPosition; if (cupR != null) cupRAt = cupR.localPosition;
        }
        Transform Find(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith("_" + n)) return t; return null; }
        public override string Verb => "Позвонить в дверь";
        public override string Clip => "PressBell";
        public override int Frame => 14;
        public override float Pace => 1.7f;
        public override float Lock => 0.46f;
        public override Vector3 Point => button != null ? button.position : transform.position + Vector3.up * 0.47f;
        /// <summary>One visitor at a time: while he is at the door, or it still swings, the button rests.</summary>
        public override bool CanUse(PlayerCat cat) => Mischief.On && Time.time >= readyAt && Painter != null && Painter.State != PainterState.Answer;
        public override void Use(PlayerCat cat)
        {
            readyAt = Time.time + 2.5f; by = cat; pressed = Time.time; due = true; tired = Mischief.Instance.Hold(Trick.Bell) <= 0f; DemoSound.Play("Bell_Press", Point);
        }
        void Update()
        {
            float now = Time.time;
            if (due && now > pressed + 0.03f)
            {
                due = false; rung = now; Vector3 at = transform.position + Vector3.up * 1.2f; DemoSound.Play(tired ? "Bell_Tired" : "Bell_Ring", at); MischiefFx.PlayAt("bell_ring", at + transform.forward * 0.12f);
                if (Painter != null) Painter.HearBell(by);
            }
            float k = Mathf.Clamp01(1f - (now - rung) / (tired ? 0.45f : 0.85f)), b = Mathf.Clamp01(1f - Mathf.Abs(now - pressed - 0.05f) / 0.12f);
            if (button != null) button.localPosition = buttonAt - Vector3.forward * 0.012f * b;
            if (hammer != null) hammer.localRotation = Quaternion.Euler(0f, 0f, 14f * k * Mathf.Sin(now * 95f));
            Vector3 j = new Vector3(Mathf.Sin(now * 143f), Mathf.Sin(now * 171f), 0f) * 0.006f * k; if (cupL != null) cupL.localPosition = cupLAt + j; if (cupR != null) cupR.localPosition = cupRAt - j;
        }
        public override void ResetForRound(bool full) { readyAt = 0f; rung = pressed = -9f; due = false; }
    }
}
