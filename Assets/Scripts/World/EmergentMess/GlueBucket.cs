using UnityEngine;

namespace SixtyFun
{
    /// <summary>Wallpaper paste bucket: [E] spills a sticky puddle where you aim (doorway traps!), pests bumping it tip it over.</summary>
    public class GlueBucket : MonoBehaviour, IInteractable, IRoundResettable
    {
        public float refillSeconds = 6f;
        float cooldown, wobble;
        Quaternion rest;

        void Awake() { rest = transform.localRotation; }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }
        public void ResetForRound(bool full) { cooldown = 0f; wobble = 0f; transform.localRotation = rest; }

        public bool Ready => cooldown <= 0f;
        public string GetPrompt(PainterToolSystem p) => Ready ? "[E] SPILL WALLPAPER GLUE" : "GLUE REFILLING...";
        public bool CanInteract(PainterToolSystem p) => Ready && (p == null || p.Grab == null || !p.Grab.Holding);
        public float HoldSeconds => 0f;

        public void Interact(PainterToolSystem p)
        {
            Vector3 target = transform.position + (p != null ? (p.transform.position - transform.position).normalized : transform.forward) * 0.9f;
            if (p != null && p.Painter != null && p.Painter.Cam != null)
            {
                var cam = p.Painter.Cam.transform;
                if (Physics.Raycast(cam.position, cam.forward, out var hit, 5f, SfLayers.WorldMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.7f && hit.point.y < 0.3f)
                    target = hit.point;
                else
                {
                    Vector3 f = cam.forward; f.y = 0f;
                    target = p.transform.position + f.normalized * 1.8f;
                }
            }
            Spill(target);
        }

        public void Bump(Vector3 dir)
        {
            if (!Ready) return;
            dir.y = 0f;
            Spill(transform.position + dir.normalized * 0.8f);
        }

        public void Spill(Vector3 at)
        {
            var ms = MatchStateController.Instance;
            float r = ms != null ? ms.Modifiers.GlueRadius : MatchStateController.Balance.glueRadius;
            EmergentMessSystem.Instance?.SpawnGlue(at, r, MatchStateController.Balance.gluePuddleLifetime);
            AudioManager.Play(Sfx.GlueSquelch, at, 1f);
            JuiceVfxPool.Play(Vfx.GlueSplash, at + Vector3.up * 0.1f);
            cooldown = refillSeconds;
            wobble = 1f;
        }

        void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            if (wobble > 0f)
            {
                wobble = Mathf.Max(0f, wobble - Time.deltaTime * 1.5f);
                transform.localRotation = rest * Quaternion.Euler(Mathf.Sin(Time.time * 30f) * 14f * wobble, 0, Mathf.Cos(Time.time * 26f) * 10f * wobble);
            }
        }
    }
}
