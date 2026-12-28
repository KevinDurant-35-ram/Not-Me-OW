using UnityEngine;

namespace SixtyFun
{
    /// <summary>Front-loader: the pest tumbles visibly in circles behind the porthole glass for 12s, surrounded by soap bubbles.</summary>
    public class WashingMachine : SandboxAppliance
    {
        public Transform door, drum;
        public float spinSpeed = 540f;
        float doorAngle, doorTarget, fxTimer, drumSpeed;
        Vector3 restPos;
        AudioSource loop;

        public override string Verb => "STUFF IN WASHER!";
        public override DisposalMethod Method => DisposalMethod.WashingMachine;
        public override float ScaleFor(PestKind k) => k == PestKind.Cat ? 0.42f : k == PestKind.Bird ? 0.6f : 0.95f;
        public override string Label(PestBaseAI p) => "SPIN CYCLE!";
        public float DrumAngularSpeed => drumSpeed;

        protected override void Awake()
        {
            kind = ApplianceKind.WashingMachine;
            if (door == null) door = SfUtil.FindDeep(transform, "Door_Pivot");
            if (drum == null) drum = SfUtil.FindDeep(transform, "Drum_Pivot");
            if (holdPoint == null && drum != null)
            {
                holdPoint = new GameObject("DrumHold").transform;
                holdPoint.SetParent(drum, false);
                holdPoint.localPosition = new Vector3(0, -0.07f, 0.05f);
            }
            restPos = transform.localPosition;
        }

        protected override void OnAccepted(PestBaseAI p)
        {
            doorAngle = -95f;
            doorTarget = 0f;
            AudioManager.Play(Sfx.WasherDoor, DunkPoint, 1f);
            loop = AudioManager.PlayLoop(Sfx.WasherSpin, transform.position, 0.8f);
        }

        protected override void OnOccupiedTick(float dt)
        {
            drumSpeed = Mathf.MoveTowards(drumSpeed, spinSpeed, dt * 900f);
            transform.localPosition = restPos + new Vector3(Mathf.Sin(occupiedTime * 18f), Mathf.Abs(Mathf.Cos(occupiedTime * 18f)) * 0.65f, Mathf.Sin(occupiedTime * 9f) * 0.4f) * (0.012f * Mathf.Clamp01(drumSpeed / spinSpeed));
            fxTimer -= dt;
            if (fxTimer <= 0f) { fxTimer = 1f; JuiceVfxPool.Play(Vfx.SoapBubbles, DunkPoint + transform.forward * 0.4f, Quaternion.identity, null, 1f, 1.1f); }
        }

        protected override void OnReleased(PestBaseAI p)
        {
            AudioManager.StopLoop(loop);
            loop = null;
            transform.localPosition = restPos;
            doorTarget = -100f;
            AudioManager.Play(Sfx.WasherDing, DunkPoint, 1f, 1f, true);
            AudioManager.Play(Sfx.WasherDoor, DunkPoint, 0.7f, 1.1f);
            JuiceVfxPool.Play(Vfx.SoapBubbles, DunkPoint + transform.forward * 0.4f, Quaternion.identity, null, 1.4f, 0.8f);
            JuiceVfxPool.Play(Vfx.Stars, DunkPoint + transform.forward * 0.5f + Vector3.up * 0.2f);
            p.ExitAppliance(DunkPoint + transform.forward * 0.55f, transform.forward * 3f + Vector3.up * 2f);
        }

        protected override void OnIdleTick(float dt)
        {
            drumSpeed = Mathf.MoveTowards(drumSpeed, 0f, dt * 400f);
            if (doorTarget < -1f && Mathf.Abs(doorAngle - doorTarget) < 1f) doorTarget = 0f;
        }

        protected override void Update()
        {
            base.Update();
            if (drum) drum.Rotate(Vector3.forward, drumSpeed * Time.deltaTime, Space.Self);
            doorAngle = Mathf.MoveTowards(doorAngle, doorTarget, Time.deltaTime * 380f);
            if (door) door.localRotation = Quaternion.Euler(0, doorAngle, 0);
        }

        protected override void ResetVisuals()
        {
            AudioManager.StopLoop(loop);
            loop = null;
            drumSpeed = 0f; doorAngle = doorTarget = 0f;
            transform.localPosition = restPos;
        }
    }
}
