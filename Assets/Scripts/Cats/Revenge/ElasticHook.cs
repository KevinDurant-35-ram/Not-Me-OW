using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>A place on a railing where a stolen roller can be tied with one press. He finds it, pulls, and the elastic takes it back.</summary>
    public class ElasticHook : CatToy
    {
        public static ElasticHook Used { get; private set; } static float restUntil;
        LineRenderer band; Material skin; float wob;
        void Awake()
        {
            reach = 0.95f; up = 1.1f; down = 0.5f; band = gameObject.AddComponent<LineRenderer>(); skin = new Material(Shader.Find("Universal Render Pipeline/Unlit")); skin.SetColor("_BaseColor", new Color(0.92f, 0.45f, 0.42f)); band.sharedMaterial = skin; band.positionCount = 9; band.useWorldSpace = true; band.numCapVertices = 2; band.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; band.enabled = false;
        }
        void OnDestroy() { if (skin != null) Destroy(skin); if (Used == this) Used = null; }
        public override string Verb => "Привязать на резинку";
        public override string Clip => "Swat";
        public override Vector3 Point => transform.position;
        public override bool CanUse(PlayerCat cat) => Revenge.On && Used == null && Time.time > restUntil && cat.Paw.Loot is RollerLoot && !CatsHouse.Hunts(Thing.Roller);
        /// <summary>Where the tied roller lies: on the floor on this side of the railing.</summary>
        public Vector3 Lies { get { var b = CatsRound.Instance.painter.body; Vector3 p = transform.position + transform.forward * 0.62f; return Physics.Raycast(p, Vector3.down, out var h, 1.6f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore) && b.Sample(h.point, 0.5f, out var on) ? on : p + Vector3.down * 0.55f; } }

        public override void Use(PlayerCat cat)
        {
            if (!(cat.Paw.Loot is RollerLoot r)) return; Used = this; r.Tie(Lies, cat); DemoSound.Play("Hook_Click", transform.position); CatsBus.Say(transform.position + Vector3.up * 0.4f, "Готово… ждём", cat.color);
        }
        /// <summary>The elastic is off the railing: free for the next time after a while.</summary>
        public static void Free(float quiet) { if (Used != null) Used.band.enabled = false; Used = null; restUntil = Time.time + quiet; }
        public override void ResetForRound(bool full) { if (Used == this) Used = null; restUntil = 0f; band.enabled = false; }

        void LateUpdate()
        {
            var r = RollerLoot.Instance; bool on = Used == this && r != null && r.Tied; band.enabled = on; if (!on) return; Vector3 a = transform.position, b = r.BandEnd; float len = (b - a).magnitude, tight = Mathf.Clamp01((len - 0.6f) / 1.1f); wob = Mathf.Sin(Time.time * 60f) * 0.012f * tight;
            band.widthMultiplier = Mathf.Lerp(0.045f, 0.018f, tight); for (int i = 0; i < 9; i++) { float k = i / 8f; band.SetPosition(i, Vector3.Lerp(a, b, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * (-0.12f * (1f - tight) + wob))); }
        }
    }
}
