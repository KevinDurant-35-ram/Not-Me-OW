using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Breaker panel: lights out. Cats see fine, the painter fumbles across the flat to fix it.</summary>
    public class ToyFuse : CatToy
    {
        float readyAt;
        public override string Verb => "Вырубить свет";
        public override string Clip => "Poke";
        public override Vector3 Point => transform.position;
        /// <summary>Where the painter stands to fix it.</summary>
        public Vector3 Stand => transform.position + transform.forward * 0.75f - Vector3.up * transform.position.y;
        public override bool CanUse(PlayerCat cat) => Time.time >= readyAt && ApartmentLightingController.Instance != null && !ApartmentLightingController.Instance.Blackout;
        public override void Use(PlayerCat cat)
        {
            readyAt = Time.time + 32f;
            ApartmentLightingController.Instance.StartBlackout(CatsConfig.I.blackoutSeconds);
            JuiceVfxPool.Play(Vfx.Sparks, Point, transform.rotation, null, 1.2f);
            AudioManager.Play(Sfx.Zap, Point);
            CatsBus.Say(Point + Vector3.up * 0.3f, "ТЕМНОТА!", cat.color);
            CatsBus.Do(Feat.Blackout, cat);
            CatsBus.Hear(transform.position, 4f, Noise.Knock, cat);
        }
        public override void ResetForRound(bool full) => readyAt = 0f;
    }
}
