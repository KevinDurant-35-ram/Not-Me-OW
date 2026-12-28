using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The last argument of a man who cannot catch a cat. Flies in an arc, spins, slaps whoever is in the way, lies about for a while.</summary>
    public class Slipper : MonoBehaviour
    {
        const float Hit = 0.36f, Gravity = 7f;
        Vector3 v; float age, down; bool landed, returned; PlayerCat hero; PainterBrain by; static readonly System.Collections.Generic.List<Slipper> air = new System.Collections.Generic.List<Slipper>(); static Material felt, sole;

        public static void Throw(PainterBrain p, Vector3 from, PlayerCat at, float speed)
        {
            var go = new GameObject("Slipper"); go.transform.position = from; go.transform.rotation = p.transform.rotation; go.transform.SetParent(p.transform.parent, true);
            var s = go.AddComponent<Slipper>(); s.by = p; s.Build(p);
            Vector3 aim = at.Mid + at.Velocity * 0.22f, d = aim - from; float time = Mathf.Max(0.12f, d.magnitude / speed);
            s.v = d / time + Vector3.up * (Gravity * time * 0.5f);
        }

        void OnEnable() => air.Add(this);
        void OnDisable() => air.Remove(this);
        /// <summary>One is on its way to this cat: time to bat it back.</summary>
        public static bool Coming(PlayerCat c) { foreach (var s in air) if (!s.landed && !s.returned && s.age < 1.5f && c.Free && Vector3.Dot(s.v, c.Mid - s.transform.position) > 0f && (c.Mid - s.transform.position).magnitude < 4.5f) return true; return false; }
        bool Batted()
        {
            if (returned || age > 1.5f || !MicroPranks.Open(Micro.Slipper)) return false;
            foreach (var c in CatsRound.Instance.cats)
            {
                if (!c.Free || !(c.Cmd.usePressed || c.Paw.Asking) || (c.Mid - transform.position).magnitude > 1.5f) continue;
                returned = true; hero = c; age = 0f; Vector3 d = by.HeadPoint - transform.position; v = d.normalized * 11f + Vector3.up * Gravity * 0.5f * d.magnitude / 11f; Vector3 f = d; f.y = 0f; if (f.sqrMagnitude > 0.01f) c.transform.rotation = Quaternion.LookRotation(f);
                c.Act("Swat", 0, null, 0.3f, 1.6f); c.Motion.Slash(0.22f); c.Motion.Squash(-2.6f); c.Punch(2.4f, 0f, -3f, 3f); c.Untouchable = Mathf.Max(c.Untouchable, Time.time + 0.3f); CatsFeel.Hit(transform.position, 0.35f, 0.07f, c); JuiceVfxPool.Play(Vfx.Pow, transform.position, Quaternion.identity, new Color(1f, 0.93f, 0.72f), 0.8f); AudioManager.Play(Sfx.StickSlap, transform.position, 1f, 1.1f); CatsBus.Say(c.Mid + Vector3.up * 0.5f, "ПОДАЧА!", c.color); return true;
            }
            return false;
        }

        void Build(PainterBrain p)
        {
            if (felt == null)
            {
                var body = p.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
                felt = new Material(body) { name = "SlipperFelt" }; felt.SetTexture("_BaseMap", null); felt.SetColor("_BaseColor", new Color(0.75f, 0.22f, 0.20f)); felt.SetFloat("_VertexAO", 0f);
                sole = new Material(felt) { name = "SlipperSole" }; sole.SetColor("_BaseColor", new Color(0.93f, 0.84f, 0.66f));
            }
            Part(PrimitiveType.Sphere, sole, new Vector3(0f, 0f, 0f), new Vector3(0.17f, 0.045f, 0.38f)); Part(PrimitiveType.Sphere, felt, new Vector3(0f, 0.035f, 0.075f), new Vector3(0.18f, 0.13f, 0.22f)); Part(PrimitiveType.Sphere, sole, new Vector3(0f, 0.105f, 0.10f), Vector3.one * 0.055f);
        }

        void Part(PrimitiveType t, Material m, Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(t); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(transform, false); g.transform.localPosition = at; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
        }

        void Update()
        {
            float dt = Time.deltaTime; age += dt; var r = CatsRound.Instance;
            if (r == null || r.Phase != CatsPhase.Playing || age > 7f) { Destroy(gameObject); return; }
            if (landed) { down += dt; if (down > 3.5f) transform.localScale = Vector3.one * Mathf.Clamp01(1f - (down - 3.5f) * 4f); if (down > 3.75f) Destroy(gameObject); return; }
            Batted(); v += Vector3.down * Gravity * dt; Vector3 step = v * dt;
            if (returned && (by.HeadPoint - transform.position).magnitude < 0.42f + step.magnitude) { by.Slapped(hero, v); returned = false; v = Vector3.Reflect(v, -v.normalized) * 0.2f + Vector3.up * 2.6f; age = 2f; }
            if (!returned) foreach (var c in r.cats)
            {
                if (!c.Free || Time.time < c.Untouchable) continue;
                Vector3 near = transform.position + step * Mathf.Clamp01(Vector3.Dot(c.Mid - transform.position, step) / Mathf.Max(1e-5f, step.sqrMagnitude)); if ((near - c.Mid).magnitude > Hit) continue;
                c.Slap(v); v = Vector3.Reflect(v, (transform.position - c.Mid).normalized) * 0.25f + Vector3.up * 2.4f; age = Mathf.Max(age, 2f); transform.position = near + Vector3.up * 0.2f; return;
            }
            if (Physics.Raycast(transform.position, step.normalized, out var h, step.magnitude + 0.06f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore))
            {
                AudioManager.Play(Sfx.Thud, h.point, 0.55f, 1.5f); JuiceVfxPool.Play(Vfx.DustPuff, h.point, Quaternion.identity, null, 0.5f);
                if (h.normal.y > 0.6f) { landed = true; transform.SetPositionAndRotation(h.point + Vector3.up * 0.02f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f)); return; }
                v = Vector3.Reflect(v, h.normal) * 0.25f; v.y = 0.5f; return;
            }
            transform.position += step; transform.rotation = Quaternion.AngleAxis(900f * dt, transform.right) * transform.rotation;
            if (transform.position.y < -2f) Destroy(gameObject);
        }
    }
}
