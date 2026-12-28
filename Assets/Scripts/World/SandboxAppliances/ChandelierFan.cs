using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Living-room chandelier fan. Aim up with a pest: it dangles spinning overhead for 10s ("HANG IN THERE!").
    /// With OVERCLOCKED CEILING FAN drafted, turbo blades swat the Bird out of the sky.
    /// </summary>
    public class ChandelierFan : SandboxAppliance
    {
        public Transform blades;
        public float idleSpeed = 110f, turboSpeed = 1100f, swatRadius = 1.7f;
        float speed, sway, swayVel, sfxTimer;
        Quaternion restRot;

        public override string Verb => "HANG ON CHANDELIER!";
        public override DisposalMethod Method => DisposalMethod.Chandelier;
        public override float KoSeconds => MatchStateController.Balance.chandelierKoSeconds;
        public override float ScaleFor(PestKind k) => k == PestKind.Cat ? 0.8f : 1f;
        public override string Label(PestBaseAI p) => "HANG IN THERE!";
        public bool Turbo => MatchStateController.Instance != null && MatchStateController.Instance.Modifiers.Has(ModifierId.OverclockedCeilingFan);
        public float BladeSpeed => speed;

        protected override void Awake()
        {
            kind = ApplianceKind.Chandelier;
            dunkRadius = 0.75f;
            if (blades == null) blades = SfUtil.FindDeep(transform, "Blades_Pivot");
            if (holdPoint == null && blades != null)
            {
                holdPoint = new GameObject("DangleHold").transform;
                holdPoint.SetParent(blades, false);
                holdPoint.localPosition = new Vector3(0.38f, -0.35f, 0f);
            }
            restRot = transform.localRotation;
        }

        protected override void OnAccepted(PestBaseAI p)
        {
            swayVel += 90f;
            AudioManager.Play(Sfx.ChandelierJingle, DunkPoint, 1f);
        }

        protected override void OnOccupiedTick(float dt)
        {
            sfxTimer -= dt;
            if (sfxTimer <= 0f) { sfxTimer = 1.4f; AudioManager.Play(Sfx.ChandelierJingle, DunkPoint, 0.5f); if (Random.value < 0.5f) AudioManager.Play(p_Sound(), DunkPoint, 0.6f); }
        }

        Sfx p_Sound() => Occupant == null ? Sfx.Whoosh : Occupant.kind == PestKind.Cat ? Sfx.CatYowl : Occupant.kind == PestKind.Bird ? Sfx.PigeonSquawk : Sfx.MouseSqueak;

        protected override void OnReleased(PestBaseAI p)
        {
            swayVel -= 60f;
            AudioManager.Play(Sfx.ChandelierJingle, DunkPoint, 1f, 1.2f);
            p.ExitAppliance(DunkPoint + Vector3.down * 0.1f, Vector3.down * 1f);
        }

        protected override void OnIdleTick(float dt)
        {
            if (!Turbo) return;
            var ms = MatchStateController.Instance;
            if (ms == null || !ms.IsPlaying) return;
            for (int i = 0; i < ms.Pests.Count; i++)
            {
                var b = ms.Pests[i] as BirdPestAI;
                if (b == null || !b.IsFlying) continue;
                Vector3 d = b.transform.position - transform.position;
                float h = new Vector2(d.x, d.z).magnitude;
                if (h < swatRadius && b.transform.position.y > 1.5f)
                {
                    b.Swat(MatchStateController.Balance.swatStunSeconds);
                    AudioManager.Play(Sfx.BootThwack, b.transform.position, 1f, 1.3f);
                    JuiceVfxPool.Play(Vfx.Feathers, b.transform.position);
                    GameEventBus.Banner("FAN SWAT!", SfUtil.PestColor(PestKind.Bird), 1f);
                    swayVel += 40f;
                }
            }
        }

        protected override void Update()
        {
            base.Update();
            float target = Turbo ? turboSpeed : idleSpeed;
            if (Occupant != null) target = Mathf.Max(target, 380f);
            speed = Mathf.MoveTowards(speed, target, Time.deltaTime * 900f);
            if (blades) blades.Rotate(Vector3.up, speed * Time.deltaTime, Space.Self);
            swayVel += (-sway * 18f - swayVel * 1.6f) * Time.deltaTime;
            sway += swayVel * Time.deltaTime;
            transform.localRotation = restRot * Quaternion.Euler(Mathf.Clamp(sway, -20f, 20f) * 0.3f, 0, Mathf.Clamp(sway, -20f, 20f) * 0.2f);
        }

        protected override void ResetVisuals() { sway = swayVel = 0f; transform.localRotation = restRot; }
    }
}
