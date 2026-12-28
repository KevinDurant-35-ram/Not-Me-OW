using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v9 tone pass (replaces the soup pot): a wicker laundry basket. The pest sinks into the washing pile so only its ears
    /// poke out; the pile heaves and rustles while it sulks, then it springs out wearing the striped sock (humiliation,
    /// never harm - see Docs/Tone_Principle.md).
    /// </summary>
    public class LaundryBasket : SandboxAppliance
    {
        public Transform pile;
        Vector3 pileRest, rootRest;
        Quaternion rootRot;
        float sfxTimer, fxTimer;

        public override string Verb => "STUFF IN BASKET!";
        public override DisposalMethod Method => DisposalMethod.LaundryBasket;
        public override float ScaleFor(PestKind k) => k == PestKind.Cat ? 0.55f : k == PestKind.Bird ? 0.62f : 1f;
        public override string Label(PestBaseAI p) => p.kind == PestKind.Cat ? "BASKET CASE!" : p.kind == PestKind.Bird ? "LAUNDRY DAY!" : "SOCK PUPPET!";

        protected override void Awake()
        {
            kind = ApplianceKind.LaundryBasket;
            dunkRadius = 0.6f;
            if (pile == null) pile = SfUtil.FindDeep(transform, "Laundry_Pivot");
            if (holdPoint == null)
            {
                holdPoint = new GameObject("BasketHold").transform;
                holdPoint.SetParent(transform, false);
                holdPoint.localPosition = new Vector3(0f, 0.43f, 0f);   // sunk into the pile: only the ears poke out
            }
            if (pile) pileRest = pile.localPosition;
            rootRest = transform.localPosition;
            rootRot = transform.localRotation;
        }

        protected override void OnAccepted(PestBaseAI p)
        {
            AudioManager.Play(Sfx.ClothRustle, DunkPoint, 1f);
            AudioManager.Play(Sfx.Boing, DunkPoint, 0.45f, 1.3f);
            JuiceVfxPool.Play(Vfx.DustPuff, DunkPoint + Vector3.up * 0.15f, Quaternion.identity, new Color(1f, 0.98f, 0.92f), 0.8f);
        }

        protected override void OnOccupiedTick(float dt)
        {
            float t = occupiedTime;
            // the pile heaves, the basket rocks a little: something grumpy is in there
            if (pile) pile.localPosition = pileRest + new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.035f, 0f);
            transform.localRotation = rootRot * Quaternion.Euler(Mathf.Sin(t * 7f) * 2.2f, 0f, Mathf.Sin(t * 5.3f + 1f) * 2.8f);
            sfxTimer -= dt;
            if (sfxTimer <= 0f)
            {
                sfxTimer = Random.Range(0.9f, 1.5f);
                AudioManager.Play(Sfx.ClothRustle, DunkPoint, 0.5f, Random.Range(0.95f, 1.1f));
                if (Occupant != null && Random.value < 0.5f)
                    AudioManager.Play(Occupant.kind == PestKind.Cat ? Sfx.CatYowl : Occupant.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak, DunkPoint, 0.35f, 0.9f);
            }
            fxTimer -= dt;
            if (fxTimer <= 0f) { fxTimer = 1.6f; JuiceVfxPool.Play(Vfx.DustPuff, DunkPoint + Vector3.up * 0.2f, Quaternion.identity, new Color(1f, 0.98f, 0.92f), 0.35f); }
        }

        protected override void OnReleased(PestBaseAI p)
        {
            ResetVisuals();
            AudioManager.Play(Sfx.ClothRustle, DunkPoint, 1f, 1.15f);
            AudioManager.Play(Sfx.Boing, DunkPoint, 0.6f, 1.1f);
            p.ExitAppliance(DunkPoint + Vector3.up * 0.3f, transform.forward * 2.2f + Vector3.up * 4.2f);
        }

        protected override void ResetVisuals()
        {
            if (pile) pile.localPosition = pileRest;
            transform.localRotation = rootRot;
        }
    }
}
