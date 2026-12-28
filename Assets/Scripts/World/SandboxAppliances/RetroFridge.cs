using UnityEngine;

namespace SixtyFun
{
    /// <summary>Mint retro fridge: frosty mist leaks for 12s, then the pest pops out frozen in a sliding ice cube.</summary>
    public class RetroFridge : SandboxAppliance
    {
        public Transform door;
        public Material iceMaterial;
        float doorAngle, doorTarget, doorVelocity, fxTimer, iceTimer;
        GameObject iceCube;
        PestBaseAI iced;

        public override string Verb => "FREEZE IN FRIDGE!";
        public override DisposalMethod Method => DisposalMethod.Fridge;
        public override float ScaleFor(PestKind k) => k == PestKind.Cat ? 0.75f : 1f;
        public override string Label(PestBaseAI p) => "CHILL OUT!";

        protected override void Awake()
        {
            kind = ApplianceKind.Fridge;
            if (door == null) door = SfUtil.FindDeep(transform, "Door_Pivot");
            if (holdPoint == null)
            {
                holdPoint = new GameObject("FridgeHold").transform;
                holdPoint.SetParent(transform, false);
                holdPoint.localPosition = new Vector3(0, 0.62f, 0f);
            }
        }

        protected override void OnAccepted(PestBaseAI p)
        {
            doorAngle = 100f; doorTarget = 0f;
            AudioManager.Play(Sfx.FridgePop, DunkPoint, 1f);
            AudioManager.Play(Sfx.FrostChime, DunkPoint, 0.7f);
        }

        protected override void OnOccupiedTick(float dt)
        {
            fxTimer -= dt;
            if (fxTimer <= 0f) { fxTimer = 1.1f; JuiceVfxPool.Play(Vfx.FrostMist, FrontPoint(0.45f, Random.Range(0.3f, 1.4f)), Quaternion.identity, null, 1f, 1.2f); }
        }

        protected override void OnReleased(PestBaseAI p)
        {
            doorTarget = 105f;
            AudioManager.Play(Sfx.FridgePop, DunkPoint, 1f, 0.8f);
            AudioManager.Play(Sfx.FrostChime, DunkPoint, 1f);
            JuiceVfxPool.Play(Vfx.FrostMist, FrontPoint(0.6f, 0.6f), Quaternion.identity, null, 1.6f, 0.5f);
            p.ExitAppliance(FrontPoint(0.7f, 0.35f), transform.forward * 3.2f + Vector3.up * 0.5f);
            EncaseInIce(p);
        }

        void EncaseInIce(PestBaseAI p)
        {
            if (iceCube == null)
            {
                iceCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                iceCube.name = "IceCube";
                Destroy(iceCube.GetComponent<Collider>());
                var r = iceCube.GetComponent<Renderer>();
                if (iceMaterial == null)
                {
                    iceMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Ice" };
                    iceMaterial.SetColor("_BaseColor", new Color(0.75f, 0.93f, 1f, 0.45f));
                    iceMaterial.SetFloat("_Smoothness", 0.95f);
                    iceMaterial.SetFloat("_Surface", 1f);
                    iceMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    iceMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    iceMaterial.SetFloat("_ZWrite", 0f);
                    iceMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    iceMaterial.renderQueue = 3000;
                }
                r.sharedMaterial = iceMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            iced = p;
            iceTimer = 2f;
            var b = SfUtil.RendererBounds(p.gameObject);
            iceCube.transform.SetParent(p.transform, false);
            iceCube.transform.localPosition = p.transform.InverseTransformPoint(b.center);
            iceCube.transform.localRotation = Quaternion.Euler(0, 15, 0);
            iceCube.transform.localScale = new Vector3(0.5f, 0.45f, 0.65f) * (p.kind == PestKind.Cat ? 1.1f : 0.6f);
            iceCube.SetActive(true);
            p.Freeze(2f);
        }

        protected override void Update()
        {
            base.Update();
            doorAngle = Mathf.SmoothDamp(doorAngle, doorTarget, ref doorVelocity, 0.085f, 680f, Time.deltaTime);
            if (doorTarget > 1f && Occupant == null && Mathf.Abs(doorAngle - doorTarget) < 1f) doorTarget = 0f;
            if (door) door.localRotation = Quaternion.Euler(0, doorAngle, 0);
            if (iceCube != null && iceCube.activeSelf)
            {
                iceTimer -= Time.deltaTime;
                if (iceTimer <= 0f || iced == null)
                {
                    if (iced != null) { JuiceVfxPool.Play(Vfx.FrostMist, iceCube.transform.position, Quaternion.identity, null, 0.8f, 0.3f); AudioManager.Play(Sfx.Pop, iceCube.transform.position, 0.8f, 0.7f); }
                    iceCube.transform.SetParent(transform, false);
                    iceCube.SetActive(false);
                    iced = null;
                }
            }
        }

        protected override void ResetVisuals()
        {
            doorAngle = doorTarget = doorVelocity = 0f;
            if (iceCube) { iceCube.transform.SetParent(transform, false); iceCube.SetActive(false); }
            iced = null;
        }
    }
}
