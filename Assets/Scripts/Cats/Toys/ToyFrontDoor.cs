using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Slam the front door: "who's there?". The whole flat hears it.</summary>
    public class ToyFrontDoor : CatToy
    {
        float readyAt;
        SwingingFrontDoor door;
        void Awake() { door = GetComponent<SwingingFrontDoor>(); reach = 1.2f; }
        public override string Verb => "Хлопнуть дверью";
        public override string Clip => "Slam";
        public override CatTouch Touch => CatTouch.Body;
        public override Vector3 Point => door != null && door.insidePoint != null ? Vector3.Lerp(transform.position, door.insidePoint.position, 0.3f) + Vector3.up * 0.3f : base.Point;
        public override bool CanUse(PlayerCat cat) => Time.time >= readyAt;
        public override void Use(PlayerCat cat)
        {
            readyAt = Time.time + 14f;
            door.Kick(1100f);
            CatsBus.Say(Point + Vector3.up * 0.9f, "БАХ!", cat.color);
            CatsFeel.Hit(Point, 0.3f);
            CatsBus.Do(Feat.DoorTrick, cat);
            CatsBus.Hear(door.insidePoint != null ? door.insidePoint.position : Point, CatsConfig.I.hearDoor, Noise.Door, cat);
        }
        public override void ResetForRound(bool full) => readyAt = 0f;
    }
}
