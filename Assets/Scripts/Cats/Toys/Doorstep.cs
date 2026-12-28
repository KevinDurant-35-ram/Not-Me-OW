using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>"Out you go": the landing behind the front door works like an appliance, so a friend can let the cat back in.</summary>
    public class Doorstep : SandboxAppliance
    {
        public SwingingFrontDoor door;
        float knockT;
        public override string Verb => "Выставить за дверь";
        public override DisposalMethod Method => DisposalMethod.FrontDoorPunt;
        public override string Label(PestBaseAI p) => "ЗА ДВЕРЬ!";
        public override float ScaleFor(PestKind k) => 1f;
        protected override void Awake() { kind = ApplianceKind.Chandelier; dunkRadius = 0f; }
        protected override void OnAccepted(PestBaseAI p) { door.Kick(700f); knockT = 0.9f; }
        protected override void OnOccupiedTick(float dt)
        {
            knockT -= dt;
            if (knockT > 0f) return;
            knockT = Random.Range(0.7f, 1.1f);
            AudioManager.Play(Sfx.Scratch, transform.position, 0.6f, 0.9f);
            if (Random.value < 0.5f) AudioManager.Play(Sfx.CatYowl, transform.position, 0.45f, 0.85f);
        }
        protected override void OnReleased(PestBaseAI p)
        {
            door.Kick(900f);
            p.ExitAppliance(door.insidePoint.position + Vector3.up * 0.1f, transform.forward * 4f + Vector3.up * 2f);
        }
        protected override void ResetVisuals() { }
    }
}
