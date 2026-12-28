using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>A standing fan that looks the wrong way, and a stack of his sheets. One press turns it, the next one switches it on; he runs after eight sheets until the last one sticks to his face, and then he pulls the plug.</summary>
    public class ToyFan : CatToy
    {
        public class Sheet { public Transform t; public Vector3 from, to, bow; public float delay; public bool flying, taken; public Quaternion turn; }
        public readonly Sheet[] Sheets = new Sheet[8]; Transform head, blades, plug, button, stack; Vector3 plugAt, stackAt; Quaternion plugTurn; Vector3 buttonAt; float yaw, wantYaw, spin, blownAt = -1f; int fx; PlayerCat by; bool turned, used;
        public bool Running { get; private set; }
        public Vector3 PlugAt => plugAt;
        public void Make(BigKit kit, Transform root)
        {
            reach = 0.8f; up = 0.7f; down = 0.5f; head = BigPranks.Part(transform, "Head"); blades = BigPranks.Part(transform, "Blades"); plug = BigPranks.Part(transform, "Plug"); button = BigPranks.Part(transform, "Button"); buttonAt = button.localPosition;
            blades.SetParent(head, true); stackAt = CatsConfig.I.stackAt; Vector3 d = stackAt - transform.position; d.y = 0f; transform.rotation = Quaternion.LookRotation(d); plugAt = plug.position; plugTurn = plug.rotation;
            stack = Mischief.Spawn(kit.stack, root, "SheetStack").transform; stack.SetPositionAndRotation(stackAt, Quaternion.Euler(0f, 24f, 0f));
            for (int i = 0; i < 8; i++) { var s = Mischief.Spawn(kit.sheet, root, "BlownSheet" + i).transform; s.localScale = Vector3.one * 0.62f; s.gameObject.SetActive(false); Sheets[i] = new Sheet { t = s }; } ResetForRound(true);
        }
        public void Stack(bool on) { stack.gameObject.SetActive(on); if (!on) foreach (var s in Sheets) s.t.gameObject.SetActive(false); }
        public override string Verb => turned ? "Включить вентилятор" : "Повернуть вентилятор";
        public override string Clip => turned ? "Swat" : "Swipe";
        public override Vector3 Point => turned ? button.position : transform.position + Vector3.up * 0.3f;
        public override bool CanUse(PlayerCat cat) => BigPranks.On && !used && !Running && (!turned || Mathf.Abs(Mathf.DeltaAngle(yaw, 0f)) < 4f && Painter != null && Painter.Reachable);
        public override void Use(PlayerCat cat)
        {
            if (!turned) { turned = true; wantYaw = 0f; DemoSound.Play("Fan_Turn", Point); return; }
            used = Running = true; by = cat; blownAt = Time.time + 0.9f; DemoSound.Play("Fan_Start", Point); CatsBus.Commit(transform.position, cat);
        }
        void Blow()
        {
            blownAt = -1f; DemoSound.Play("Paper_Flutter", stackAt); MischiefFx.PlayAt("sheets_fly", stackAt + Vector3.up * 0.4f); fx = MischiefFx.Play("fan_wind", head, new Vector3(0f, 0.085f, 0.35f)); var b = Painter != null ? Painter.body : null; Vector3 wind = transform.forward;
            for (int i = 0; i < 8; i++)
            {
                var s = Sheets[i]; Vector3 to = stackAt; for (int n = 0; n < 12; n++) { Vector3 q = stackAt + Quaternion.Euler(0f, Random.Range(-75f, 75f), 0f) * wind * Random.Range(1.0f, 3.8f); if (b != null && b.Sample(q, 0.35f, out var on) && Mathf.Abs(on.y - stackAt.y) < 0.3f && !Physics.Linecast(stackAt + Vector3.up * 0.5f, on + Vector3.up * 0.5f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) { to = on; break; } }
                s.from = stackAt + Vector3.up * (0.12f + 0.02f * i); s.to = to + Vector3.up * (0.02f + 0.003f * i); s.bow = Vector3.up * Random.Range(0.9f, 1.7f) + Vector3.Cross(Vector3.up, wind) * Random.Range(-0.7f, 0.7f); s.delay = i * 0.13f; s.turn = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f); s.flying = true; s.taken = false; s.t.gameObject.SetActive(true); s.t.position = s.from;
            }
            stack.gameObject.SetActive(false); noticed = Painter != null && Painter.SheetsGone(this, by); if (!noticed) CatsBus.Hear(transform.position, CatsConfig.I.hearKnock, Noise.Knock, by);
        }
        float flyT; bool noticed;
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; yaw = Mathf.MoveTowardsAngle(yaw, wantYaw, dt * 420f); head.localRotation = Quaternion.Euler(0f, yaw, 0f); spin = Mathf.MoveTowards(spin, Running ? 1500f : 0f, dt * (Running ? 1100f : 800f)); if (spin > 1f) blades.Rotate(0f, 0f, spin * dt, Space.Self);
            button.localPosition = buttonAt - Vector3.up * (Running ? 0.012f : 0f); if (Running && blownAt < 0f) DemoSound.Loop("Fan_Loop", head.position, 0.6f); if (blownAt > 0f && Time.time > blownAt) { flyT = 0f; Blow(); } flyT += dt;
            if (Running && blownAt < 0f && !noticed && Painter != null && Painter.Reachable) noticed = Painter.SheetsGone(this, by);           // he was busy with a cat: now he sees it
            foreach (var s in Sheets)
            {
                if (!s.t.gameObject.activeSelf || s.taken) continue; float k = Mathf.Clamp01((flyT - s.delay) / 1.7f); if (s.flying)
                { Vector3 p = Vector3.Lerp(s.from, s.to, k) + s.bow * (4f * k * (1f - k)); s.t.SetPositionAndRotation(p, s.turn * Quaternion.Euler(55f * Mathf.Sin(k * 9f + s.delay * 7f) * (1f - k), k * 200f, 45f * Mathf.Sin(k * 7f) * (1f - k))); if (k >= 1f) s.flying = false; }
                else if (Running) s.t.position = s.to + Vector3.up * (0.02f + 0.02f * Mathf.Abs(Mathf.Sin(Time.time * 11f + s.delay * 9f)));      // it will not lie still
            }
        }
        public void Unplug() { if (!Running) return; Running = false; MischiefFx.Stop(fx); fx = 0; DemoSound.Play("Fan_Stop", plugAt); plug.SetPositionAndRotation(plugAt + Vector3.up * 0.02f + transform.right * 0.3f, plugTurn * Quaternion.Euler(0f, 130f, 0f)); }
        public override void ResetForRound(bool full)
        {
            if (stack == null) return; Running = turned = used = false; MischiefFx.Stop(fx); fx = 0; blownAt = -1f; spin = 0f; yaw = wantYaw = 110f; plug.SetPositionAndRotation(plugAt, plugTurn); foreach (var s in Sheets) { s.taken = s.flying = false; s.t.gameObject.SetActive(false); } stack.gameObject.SetActive(BigPranks.On);
        }
    }
}
