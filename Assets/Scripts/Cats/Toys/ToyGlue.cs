using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Wallpaper paste: spills away from the paw. The painter walks in and stays.</summary>
    public class ToyGlue : CatToy
    {
        GlueBucket bucket;
        void Awake() { bucket = GetComponent<GlueBucket>(); bucket.refillSeconds = 12f; }
        public override string Verb => "Разлить клей";
        public override string Clip => "Swipe";
        public override bool CanUse(PlayerCat cat) => bucket.Ready;
        public override void Use(PlayerCat cat)
        {
            Vector3 d = transform.position - cat.transform.position;
            // against the wall the paste goes sideways into the room, not through it
            d.y = 0f;
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, d.normalized, 0.9f, SfLayers.WorldMask & ~(1 << SfLayers.Pest) & ~(1 << gameObject.layer) | 1, QueryTriggerInteraction.Ignore)) d = Quaternion.Euler(0f, 90f, 0f) * d;
            bucket.Bump(d);
            CatsBus.Say(Point + Vector3.up * 0.4f, "ШЛЁП!", cat.color);
            CatsBus.Hear(transform.position, CatsConfig.I.hearKnock * 0.6f, Noise.Knock, cat);
        }
    }
}
