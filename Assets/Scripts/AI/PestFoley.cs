using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v8 per-species locomotion Foley so pests are readable by ear from across the flat:
    ///  Cat   - soft padded paws in a trot rhythm (faster when running), the odd indignant mutter.
    ///  Bird  - wing clatter while flying, idle cooing on the ground.
    ///  Mouse - tiny tip-toe scurry ticks, quick and light.
    /// Speed is measured from movement, cadence follows it, everything is 3D and quiet (Pest bus, rate-limited).
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class PestFoley : MonoBehaviour
    {
        PestBaseAI pest;
        Vector3 last;
        float stepT, idleT, speed;
        public int Emitted { get; private set; }

        void Awake() { pest = GetComponent<PestBaseAI>(); last = transform.position; idleT = Random.Range(3f, 7f); }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || pest == null) return;
            Vector3 p = transform.position;
            float v = (p - last).magnitude / dt;
            last = p;
            if (v > 20f) v = 0f; // teleports
            speed = Mathf.Lerp(speed, v, 1f - Mathf.Exp(-10f * dt));
            var ms = MatchStateController.Instance;
            bool live = ms != null && (ms.Phase == MatchPhase.Playing || ms.Phase == MatchPhase.Tutorial);
            if (!live || pest.State != PestState.Active || pest.isDecoy && pest.kind != PestKind.Mouse) return;

            switch (pest.kind)
            {
                case PestKind.Cat:
                    if (speed > 0.6f)
                    {
                        stepT -= dt * Mathf.Lerp(3.2f, 7.5f, Mathf.InverseLerp(0.6f, 5.5f, speed));
                        if (stepT <= 0f) { stepT = 1f; Emit(Sfx.CatPaws, Mathf.Lerp(0.5f, 1f, speed / 5.5f)); }
                    }
                    break;
                case PestKind.Mouse:
                    if (speed > 0.5f)
                    {
                        stepT -= dt * Mathf.Lerp(6f, 11f, Mathf.InverseLerp(0.5f, 4.5f, speed));
                        if (stepT <= 0f) { stepT = 1f; Emit(Sfx.MouseScurry, pest.isDecoy ? 0.4f : 0.8f); }
                    }
                    break;
                case PestKind.Bird:
                    bool flying = pest is BirdPestAI b && b.IsFlying;
                    if (flying)
                    {
                        stepT -= dt * 1.6f;
                        if (stepT <= 0f) { stepT = Random.Range(0.8f, 1.3f); Emit(Sfx.WingFlap, 0.8f); }
                    }
                    else
                    {
                        idleT -= dt;
                        if (idleT <= 0f) { idleT = Random.Range(3.5f, 7f); Emit(Sfx.PigeonCoo, 0.7f); }
                    }
                    break;
            }
        }

        void Emit(Sfx s, float vol)
        {
            if (AudioManager.Play(s, transform.position + Vector3.up * 0.1f, vol) != null) Emitted++;
        }
    }
}
