using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// Pooled weighted net fired by the Net Launcher: spins open in flight (slight gravity), sweeps a fat sphere for pests
    /// (aim-forgiving), drapes over whatever it catches until the pest breaks free, or slaps onto walls / floors and fades.
    /// </summary>
    public class NetProjectile : MonoBehaviour
    {
        public bool Flying { get; private set; }
        public PestBaseAI Caught { get; private set; }

        Vector3 vel;
        float age, stick, restTimer;
        Transform weights;
        Vector3 fullScale;
        bool resting;
        readonly RaycastHit[] hits = new RaycastHit[8];

        const float Radius = 0.42f, MaxFlight = 1.4f;

        void Awake()
        {
            fullScale = transform.localScale;
            weights = SfUtil.FindDeep(transform, "Net_Weights");
        }

        public void Launch(Vector3 from, Vector3 velocity, float stickSeconds)
        {
            gameObject.SetActive(true);
            transform.SetParent(null, true);
            transform.position = from;
            transform.rotation = Quaternion.LookRotation(Vector3.up, velocity);
            transform.localScale = fullScale * 0.25f;
            vel = velocity;
            stick = stickSeconds;
            age = 0f;
            Flying = true;
            resting = false;
            Caught = null;
        }

        public void Recall()
        {
            Flying = false;
            resting = false;
            Caught = null;
            if (this != null && gameObject != null) { transform.SetParent(null, true); gameObject.SetActive(false); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Flying) TickFlight(dt);
            else if (Caught != null) TickDraped(dt);
            else if (resting)
            {
                restTimer -= dt;
                transform.localScale = fullScale * Mathf.Clamp01(restTimer / 0.4f);
                if (restTimer <= 0f) Recall();
            }
        }

        void TickFlight(float dt)
        {
            age += dt;
            vel += Physics.gravity * 0.32f * dt;
            Vector3 step = vel * dt;
            float open = Mathf.SmoothStep(0.25f, 1f, Mathf.Clamp01(age / 0.18f));
            transform.localScale = fullScale * open;
            transform.Rotate(Vector3.up, 540f * dt, Space.Self);
            if (weights != null) weights.localRotation = Quaternion.Euler(Mathf.Sin(age * 30f) * 6f, 0f, Mathf.Cos(age * 26f) * 6f);

            // pests first (fat sweep, triggers included)
            int n = Physics.SphereCastNonAlloc(transform.position, Radius * open, step.normalized, hits, step.magnitude, 1 << SfLayers.Pest, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var p = hits[i].collider.GetComponentInParent<PestBaseAI>();
                if (p == null || !p.IsActiveInWorld) continue;
                Catch(p);
                return;
            }
            // pests whose colliders are off / tiny: proximity check
            var ms = MatchStateController.Instance;
            if (ms != null)
                foreach (var p in ms.Pests)
                    if (p != null && p.IsActiveInWorld && Vector3.Distance(p.CenterPosition, transform.position) < Radius * open + 0.12f) { Catch(p); return; }

            if (Physics.Raycast(transform.position, step.normalized, out var hit, step.magnitude + 0.05f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore))
            {
                Flying = false;
                resting = true;
                restTimer = 1.4f;
                transform.position = hit.point + hit.normal * 0.03f;
                transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                transform.localScale = fullScale;
                AudioManager.Play(Sfx.NetSnag, hit.point, 0.5f, 1.3f);
                JuiceVfxPool.Play(Vfx.DustPuff, hit.point, Quaternion.identity, null, 0.4f);
                return;
            }
            transform.position += step;
            if (age > MaxFlight) { resting = true; restTimer = 0.4f; Flying = false; }
        }

        void Catch(PestBaseAI p)
        {
            Flying = false;
            Vector3 c = p.CenterPosition;
            AudioManager.Play(Sfx.NetSnag, c, 1f);
            JuiceVfxPool.Play(Vfx.NetBurst, c, Quaternion.identity, null, 0.9f);
            if (p.isDecoy) { p.Poof(); resting = true; restTimer = 0.5f; return; }
            p.Net(stick);
            Caught = p;
            FeelDirector.HitStop(0.05f);
            FeelDirector.Popup(c + Vector3.up * 0.5f, "NETTED!", new Color(1f, 0.9f, 0.55f), 1.3f);
            TickDraped(0f);
        }

        void TickDraped(float dt)
        {
            if (Caught == null || !Caught.Netted || !Caught.isActiveAndEnabled)
            {
                Vector3 at = transform.position;
                Caught = null;
                resting = true;
                restTimer = 0.4f;
                JuiceVfxPool.Play(Vfx.NetBurst, at, Quaternion.identity, null, 0.5f);
                return;
            }
            float size = Caught.kind == PestKind.Cat ? 1.25f : Caught.kind == PestKind.Bird ? 0.9f : 0.7f;
            transform.position = Caught.CenterPosition + Vector3.up * 0.06f;
            transform.rotation = Quaternion.Euler(0f, Time.time * 20f, 0f) * Quaternion.Euler(Mathf.Sin(Time.time * 9f) * 8f, 0f, Mathf.Cos(Time.time * 7f) * 8f);
            transform.localScale = Vector3.Lerp(transform.localScale, fullScale * size, 1f - Mathf.Exp(-12f * Mathf.Max(dt, 0.02f)));
        }
    }
}
