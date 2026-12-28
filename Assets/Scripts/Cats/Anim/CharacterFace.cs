using UnityEngine;

namespace SixtyFun.Cats
{
    public enum Mood { Calm, Smug, Alarmed, Offended, Dizzy, Suspicious, Angry, Confused, Triumph, Innocent, Happy, Furious, Grumpy, Boiling, Weepy, Melting, Asleep }

    /// <summary>
    /// Cartoon face on top of any body clip: brows, eyelids, blinking, spiral eyes, an opening mouth, the painter's pupils and
    /// moustache, plus springy ears, tail, bell, belly and hat. Runs after the Animator.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class CharacterFace : MonoBehaviour
    {
        public Mood mood = Mood.Calm;
        /// <summary>World point the head turns to (null = follow the clip).</summary>
        public Vector3? lookAt;
        public float lookWeight = 0.8f;
        /// <summary>How fast the head follows.</summary>
        public float lookRate = 9f;
        /// <summary>0..1: eyelids held down on top of the mood (slow blink, half asleep).</summary>
        public float drowse;
        /// <summary>0..1: the innocent face pushed over the top.</summary>
        public float overact;
        /// <summary>Size of the painter's pupils: small = beside himself.</summary>
        public float pupils = 1f;
        /// <summary>Degrees the chest has already turned after the eyes (PainterLife): the head does the rest.</summary>
        [System.NonSerialized] public float turned;

        struct Bone
        {
            public Transform t; public Vector3 pos, scale; public Quaternion rot; public int upAxis;
        }

        Transform head;
        Bone browL, browR, lidL, lidR, blinkL, blinkR, swirlL, swirlR, mouth, whiskL, whiskR, pupilL, pupilR, stacheL, stacheR;
        Transform[] wobble;
        Quaternion[] wobbleRest; Quaternion headRest;
        Vector3[] wobbleVel, wobbleOff;
        Vector3 lastPos, velocity;
        float blinkT = 2f, blink, mouthOpen, mouthUntil, mouthSize = 1f, headYaw, headPitch, k_brow, k_height, k_lid, k_swirl, k_whisk, unit = 0.02f;
        Vector2 pupil;
        bool painter;

        public float Wobble = 1f;

        Bone Get(string n)
        {
            var b = new Bone { t = SfUtil.FindDeep(transform, n) };
            if (b.t == null) return b;
            b.pos = b.t.localPosition; b.rot = b.t.localRotation; b.scale = Vector3.one;
            Vector3 up = head != null ? head.up : Vector3.up;
            float best = 0f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = i == 0 ? b.t.right : i == 1 ? b.t.up : b.t.forward;
                float d = Mathf.Abs(Vector3.Dot(a, up));
                if (d > best) { best = d; b.upAxis = i; }
            }
            return b;
        }

        void Awake()
        {
            head = SfUtil.FindDeep(transform, "Head");
            browL = Get("Brow.L"); browR = Get("Brow.R"); lidL = Get("Lid.L"); lidR = Get("Lid.R");
            blinkL = Get("Blink.L"); blinkR = Get("Blink.R"); swirlL = Get("Swirl.L"); swirlR = Get("Swirl.R");
            mouth = Get("Mouth"); whiskL = Get("Whisker.L"); whiskR = Get("Whisker.R"); pupilL = Get("Pupil.L"); pupilR = Get("Pupil.R"); stacheL = Get("Stache.L"); stacheR = Get("Stache.R");
            painter = pupilL.t != null;
            unit = painter ? 0.045f : 0.014f;
            var names = painter ? new[] { "Belly", "Hat" } : new[] { "Tail1", "Tail2", "Tail3", "Tail4", "Tail5", "Tail6", "Tail7", "Tail8", "Ear.L", "Ear.R", "Bell" };
            wobble = System.Array.ConvertAll(names, n => SfUtil.FindDeep(transform, n));
            wobbleVel = new Vector3[wobble.Length]; wobbleOff = new Vector3[wobble.Length];
            wobbleRest = System.Array.ConvertAll(wobble, t => t != null ? t.localRotation : Quaternion.identity);
            headRest = head != null ? head.localRotation : Quaternion.identity;
            lastPos = transform.position;
        }

        /// <summary>The additive layers below multiply onto the animated pose, so start from rest: curves the importer dropped as constant never pile up.</summary>
        void Update()
        {
            for (int i = 0; i < wobble.Length; i++) if (wobble[i] != null) wobble[i].localRotation = wobbleRest[i];
            if (head != null) head.localRotation = headRest;
        }

        /// <summary>Open the mouth for a while (meow, yell).</summary>
        public void Shout(float seconds, float size = 1f) { mouthUntil = Time.time + seconds; mouthSize = size; }

        static void Scale(in Bone b, float wide, float tall)
        {
            if (b.t == null) return;
            wide = Mathf.Max(0.001f, wide); tall = Mathf.Max(0.001f, tall);
            var s = Vector3.one * wide; s[b.upAxis] = tall;
            b.t.localScale = s;
        }

        void Brow(in Bone b, float side, float angle, float height)
        {
            if (b.t == null) return;
            b.t.localPosition = b.pos + Vector3.up * height * unit;       // the head bone's Y points up
            b.t.localRotation = b.rot * Quaternion.Euler(0f, angle * side, 0f);
        }

        void LateUpdate()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f), now = Time.time;
            // ---------------------------------------------------------------- target expression
            float brow = 0f, height = 0f, lid = 0f, swirl = 0f, open = 0f, half = 0f; Vector2 look = Vector2.zero;
            switch (mood)                                                  // the sculpted face is already cross: + angle = relaxed / worried
            {
                case Mood.Calm: brow = painter ? 10f : 16f; height = 0.25f; break;
                case Mood.Smug: brow = 4f; half = 0.32f; break;
                case Mood.Alarmed: brow = 34f; height = 1.1f; lid = 1f; open = 0.45f; break;
                case Mood.Offended: brow = -8f; height = -0.25f; half = 0.42f; break;
                case Mood.Dizzy: brow = 26f; height = 0.7f; lid = 0.6f; swirl = 1f; open = 0.3f; break;
                case Mood.Suspicious: brow = -2f; height = -0.1f; half = 0.45f; look = new Vector2(Mathf.Sin(now * 5f) * 0.7f, 0f); break;
                case Mood.Angry: brow = -14f; height = -0.35f; open = 0.35f + 0.2f * Mathf.Sin(now * 14f); break;
                case Mood.Furious: brow = -27f; height = -0.75f; lid = 0.5f; open = 1.1f + 0.15f * Mathf.Sin(now * 34f); look = new Vector2(Mathf.Sin(now * 41f), Mathf.Sin(now * 37f)) * 0.22f; break;
                case Mood.Confused: brow = 30f; height = 0.8f; look = new Vector2(Mathf.Sin(now * 2f), 0.6f) * 0.8f; open = 0.2f; break;
                case Mood.Triumph: brow = 22f; height = 0.9f; half = 0.25f; open = 0.8f; break;
                case Mood.Innocent: brow = 46f + 12f * overact; height = 1.3f + 0.5f * overact; lid = 1f + 0.35f * overact; break;
                case Mood.Grumpy: brow = -17f; height = -0.5f; half = 0.36f; look = new Vector2(Mathf.Sin(now * 1.3f) * 0.5f, -0.25f); break;                                         // from under the brows
                case Mood.Boiling: brow = -26f; height = -0.8f; lid = 0.25f; open = 0.32f + 0.1f * Mathf.Sin(now * 38f); look = new Vector2(Mathf.Sin(now * 29f), 0f) * 0.16f; break;      // teeth, and eyes that cannot stand still
                case Mood.Weepy: brow = 48f; height = 1.05f; lid = 0.7f; half = 0.3f; open = 0.42f + 0.16f * Mathf.Sin(now * 9f); look = new Vector2(0f, 0.55f); break;
                case Mood.Melting: brow = 36f; height = 1.1f; half = 0.55f; open = 0.3f; look = new Vector2(0f, -0.3f); break;
                case Mood.Asleep: brow = 26f; height = 0.55f; half = 1f; break;
                case Mood.Happy: brow = 24f; height = 0.8f; half = 0.8f; open = 0.5f; break;
            }
            float r = 1f - Mathf.Exp(-14f * dt);
            k_brow = Mathf.Lerp(k_brow, brow, r); k_height = Mathf.Lerp(k_height, height, r); k_lid = Mathf.Lerp(k_lid, lid, r); k_swirl = Mathf.Lerp(k_swirl, swirl, r);
            float one = mood == Mood.Suspicious || mood == Mood.Confused ? 1f : 0f;        // one raised eyebrow
            Brow(browL, 1f, k_brow + one * 16f, k_height + one * 0.9f);
            Brow(browR, -1f, k_brow, k_height);
            Brow(lidL, 1f, k_brow * 0.5f, k_lid + k_height * 0.4f);
            Brow(lidR, -1f, k_brow * 0.5f, k_lid + k_height * 0.4f);

            blinkT -= dt;
            if (blinkT <= 0f) blinkT = mood == Mood.Innocent ? Random.Range(0.5f, 1.1f) : Random.Range(1.8f, 4.5f);
            float shut = blinkT < 0.13f ? 1f : Mathf.Max(half, drowse);
            if (mood == Mood.Dizzy || mood == Mood.Alarmed || mood == Mood.Furious || mood == Mood.Boiling) shut = 0f;
            blink = Mathf.MoveTowards(blink, shut, dt * 16f);
            Scale(blinkL, blink > 0.02f ? 1f : 0f, blink); Scale(blinkR, blink > 0.02f ? 1f : 0f, blink);
            Scale(swirlL, k_swirl, k_swirl); Scale(swirlR, k_swirl, k_swirl);
            if (swirlL.t != null && k_swirl > 0.05f)
            {
                swirlL.t.localRotation = swirlL.rot * Quaternion.Euler(0f, now * 420f, 0f);
                swirlR.t.localRotation = swirlR.rot * Quaternion.Euler(0f, -now * 420f, 0f);
            }
            if (now < mouthUntil) open = mouthSize * (0.85f + 0.2f * Mathf.Sin(now * 30f));
            mouthOpen = Mathf.Lerp(mouthOpen, open, 1f - Mathf.Exp(-22f * dt));
            Scale(mouth, mouthOpen > 0.04f ? 0.55f + 0.5f * mouthOpen : 0f, mouthOpen);
            if (whiskL.t != null)                                          // forward when curious, flat when scared; the head bone's Y points up
            {
                float w = mood == Mood.Alarmed || mood == Mood.Dizzy ? -30f : mood == Mood.Offended ? -16f : mood == Mood.Smug || mood == Mood.Happy ? 16f : lookAt.HasValue ? 20f : 0f;
                k_whisk = Mathf.Lerp(k_whisk, w, r);
                whiskL.t.localRotation = Quaternion.AngleAxis(k_whisk, Vector3.up) * whiskL.rot;
                whiskR.t.localRotation = Quaternion.AngleAxis(-k_whisk, Vector3.up) * whiskR.rot;
            }
            if (painter)
            {
                pupil = Vector2.Lerp(pupil, look, r); pupilL.t.localScale = pupilR.t.localScale = Vector3.one * pupils;
                pupilL.t.localPosition = pupilL.pos + pupilL.t.parent.InverseTransformVector(transform.right * pupil.x * 0.018f + Vector3.up * pupil.y * 0.012f);
                pupilR.t.localPosition = pupilR.pos + pupilR.t.parent.InverseTransformVector(transform.right * pupil.x * 0.018f + Vector3.up * pupil.y * 0.012f);
                float flap = mouthOpen * 12f + (mood == Mood.Angry ? Mathf.Sin(now * 22f) * 4f : mood == Mood.Furious ? Mathf.Sin(now * 47f) * 9f : mood == Mood.Boiling ? Mathf.Sin(now * 41f) * 6f - 5f : mood == Mood.Grumpy ? -9f : mood == Mood.Weepy ? -13f + Mathf.Sin(now * 9f) * 4f : 0f);
                stacheL.t.localRotation = Quaternion.AngleAxis(flap, Vector3.forward) * stacheL.rot;
                stacheR.t.localRotation = Quaternion.AngleAxis(-flap, Vector3.forward) * stacheR.rot;
            }

            // ---------------------------------------------------------------- body overlays
            if (head != null)
            {
                float yaw = 0f, pitch = 0f;
                if (lookAt.HasValue)
                {
                    Vector3 d = transform.InverseTransformDirection(lookAt.Value - head.position);
                    yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -75f, 75f);
                    pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -45f, 45f);
                }
                if (lookAt.HasValue) yaw -= turned / Mathf.Max(0.1f, lookWeight);
                headYaw = Mathf.Lerp(headYaw, yaw * lookWeight, 1f - Mathf.Exp(-lookRate * dt));
                headPitch = Mathf.Lerp(headPitch, pitch * lookWeight, 1f - Mathf.Exp(-lookRate * dt));
                if (Mathf.Abs(headYaw) + Mathf.Abs(headPitch) > 0.2f)
                    head.rotation = Quaternion.AngleAxis(headYaw, Vector3.up) * Quaternion.AngleAxis(headPitch, transform.right) * head.rotation;
            }
            Vector3 v = (transform.position - lastPos) / dt; lastPos = transform.position;
            if (v.sqrMagnitude > 400f) v = velocity;                       // teleport
            Vector3 acc = (v - velocity) / dt; velocity = v;
            acc = transform.InverseTransformDirection(Vector3.ClampMagnitude(acc, 120f));
            float stiff = painter ? 170f : 130f, damp = painter ? 9f : 8f, gain = (painter ? 0.9f : 1.5f) * Wobble;
            float h = Mathf.Min(dt, 0.033f);
            for (int i = 0; i < wobble.Length; i++)
            {
                if (wobble[i] == null) continue;
                float g = gain * (wobble[i].name.StartsWith("Tail") ? 0.5f : wobble[i].name == "Bell" ? 2.2f : 1f);
                Vector3 push = new Vector3(acc.z, 0f, -acc.x) * g + Vector3.right * -acc.y * g * 0.6f;
                wobbleVel[i] += (push * 6f - wobbleOff[i] * stiff - wobbleVel[i] * damp) * h;
                wobbleOff[i] = Vector3.ClampMagnitude(wobbleOff[i] + wobbleVel[i] * h, 32f);
                if (wobbleOff[i].sqrMagnitude > 0.05f)
                    wobble[i].rotation = transform.rotation * Quaternion.Euler(wobbleOff[i]) * Quaternion.Inverse(transform.rotation) * wobble[i].rotation;
            }
        }
    }
}
