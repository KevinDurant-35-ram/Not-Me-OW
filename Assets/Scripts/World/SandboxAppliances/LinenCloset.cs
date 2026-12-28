using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v9 tone pass (replaces the toilet): a tall linen closet = a cartoon TIME-OUT. The doors slam shut, rattle and bulge
    /// with offended thumps, then burst open and the pest tumbles out with a sock on its head (Docs/Tone_Principle.md).
    /// </summary>
    public class LinenCloset : SandboxAppliance
    {
        public Transform doorL, doorR;
        float open, openTarget, thumpT, bulge, bulgeV;

        public override string Verb => "TIME-OUT!";
        public override DisposalMethod Method => DisposalMethod.Closet;
        public override float ScaleFor(PestKind k) => k == PestKind.Cat ? 0.7f : k == PestKind.Bird ? 0.8f : 1f;
        public override string Label(PestBaseAI p) => "TIME-OUT!";
        public float DoorOpen => open;

        protected override void Awake()
        {
            kind = ApplianceKind.Closet;
            dunkRadius = 0.65f;
            if (doorL == null) doorL = SfUtil.FindDeep(transform, "Door_L_Pivot");
            if (doorR == null) doorR = SfUtil.FindDeep(transform, "Door_R_Pivot");
            if (holdPoint == null)
            {
                holdPoint = new GameObject("ClosetHold").transform;
                holdPoint.SetParent(transform, false);
                holdPoint.localPosition = new Vector3(0f, 0.42f, 0.02f);   // bottom shelf, behind the doors
            }
            openTarget = 0.12f;   // idle: doors a crack ajar (a hint that something fits in there)
            open = openTarget;
        }

        protected override void OnAccepted(PestBaseAI p)
        {
            open = 1f;
            openTarget = 0f;   // swing wide for the shove, then slam
            AudioManager.Play(Sfx.ClosetSlam, DunkPoint, 1f);
            JuiceVfxPool.Play(Vfx.DustPuff, DunkPoint + transform.forward * 0.35f, Quaternion.identity, null, 0.9f);
        }

        protected override void OnOccupiedTick(float dt)
        {
            thumpT -= dt;
            if (thumpT <= 0f)
            {
                thumpT = Random.Range(0.7f, 1.4f);
                bulgeV += 14f;   // an offended thump from inside
                AudioManager.Play(Sfx.ClosetThump, DunkPoint, 0.8f, Random.Range(0.9f, 1.1f));
                if (Occupant != null && Random.value < 0.4f)
                    AudioManager.Play(Occupant.kind == PestKind.Cat ? Sfx.CatYowl : Occupant.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, DunkPoint, 0.3f, 0.85f);
            }
        }

        protected override void OnReleased(PestBaseAI p)
        {
            open = 0.2f;
            openTarget = 1f;   // BURST open
            bulgeV += 20f;
            AudioManager.Play(Sfx.ClosetSlam, DunkPoint, 1f, 1.2f);
            AudioManager.Play(Sfx.Boing, DunkPoint, 0.6f, 1.05f);
            JuiceVfxPool.Play(Vfx.DustPuff, DunkPoint + transform.forward * 0.4f, Quaternion.identity, null, 1.1f);
            p.ExitAppliance(DunkPoint + transform.forward * 0.45f + Vector3.up * 0.2f, transform.forward * 3.2f + Vector3.up * 3.6f);
        }

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            if (Occupant == null && open > 0.95f && openTarget >= 1f) openTarget = 0.12f;   // drift back to ajar
            open = Mathf.MoveTowards(open, openTarget, dt * (openTarget > open ? 6f : 2.2f));
            SpringSolver.Step(ref bulge, ref bulgeV, 0f, 7f, 0.25f, dt);
            float a = 100f * Ease.OutCubic(Mathf.Clamp01(open)) + bulge;
            if (doorL) doorL.localRotation = Quaternion.Euler(0f, -a, 0f);
            if (doorR) doorR.localRotation = Quaternion.Euler(0f, a, 0f);
        }

        protected override void ResetVisuals() { open = openTarget = 0.12f; bulge = bulgeV = 0f; }
    }
}
