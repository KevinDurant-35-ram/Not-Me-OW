using System;
using System.Collections;
using SixtyFun.Cats.Sound;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SixtyFun.Cats.Menu
{
    /// <summary>
    /// The little show behind the menu, a list of short scenes and no AI: he paints, admires, a cat ruins it, he turns, everybody is innocent,
    /// he sighs and starts over. A meow breaks into the show; focus and choices of the menu are answered by the props.
    /// </summary>
    public class MenuStage : MonoBehaviour
    {
        public enum Prop { Door, Mailbox, Van, Fence }

        public MenuActor painter;
        public MenuActor[] cats;                                   // ginger, tuxedo
        public Camera cam;
        public Transform doorLeaf, mailFlap, mailFlag, van, bucket, strip, smear, splash;
        public Transform[] wallPaws;
        public GameObject lamps;
        [Tooltip("Door, mailbox, van, fence: same order as Prop")] public GameObject[] props;

        /// <summary>Icon above his head ("question", "alert" or null).</summary>
        public string Sign { get; private set; }
        public int MeowsInRow { get; private set; }
        public bool Calm => reaction == null;
        public string Scene { get; private set; } = "";
        public event Action<int> Meowed;

        const float PaintYaw = 30f, TurnYaw = 165f, StripLength = 1.8f, CalmAfter = 5.5f, VoiceGap = 4f;
        static readonly Vector3 StripTop = new Vector3(2.34f, 2.49f, -0.1f);
        static readonly SfxProfile Voice = new SfxProfile { bus = SfxBus.Pest, gain = 0.95f, pitchVar = 0.03f, priority = 30 };
        static readonly SfxProfile Mutter = new SfxProfile { bus = SfxBus.Pest, gain = 0.6f, pitchVar = 0.03f, priority = 60 };
        static readonly int Width = Shader.PropertyToID("_OutlineWidth"), Col = Shader.PropertyToID("_OutlineColor"), Mix = Shader.PropertyToID("_OutlineTintMix"), Far = Shader.PropertyToID("_OutlineMaxDist");

        Vector3[] homePos; float[] homeYaw; Coroutine[] catJob; bool[] away;
        Coroutine cycle, reaction, propJob;
        MaterialPropertyBlock mpb;
        Vector3 camPos, bucketPos, vanPos; Quaternion camRot, bucketRot;
        float yaw = PaintYaw, lastVoice = -9f, lastMeow = -9f, lookUntil, tilt = -10f, length = 1f, splashSize, smearSize;
        readonly float[] paw = { 1f, 1f }; float[] pawSize;
        int nextCat, lit = -1, lastPrank = -1; bool leaving, farewell;

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            homePos = Array.ConvertAll(cats, c => c.transform.position); homeYaw = Array.ConvertAll(cats, c => c.transform.eulerAngles.y);
            catJob = new Coroutine[cats.Length]; away = new bool[cats.Length];
            camPos = cam.transform.position; camRot = cam.transform.rotation;
            bucketPos = bucket.position; bucketRot = bucket.rotation; vanPos = van.position;
            pawSize = Array.ConvertAll(wallPaws, p => p.localScale.x);
            lamps.SetActive(false); Marks();
            cycle = StartCoroutine(Show());
        }

        // ------------------------------------------------------------------ the show
        IEnumerator Show()
        {
            while (true)
            {
                // he paints over whatever is there: prints vanish, the strip gets straight and long again
                Scene = "paint"; Sign = null; yaw = PaintYaw; painter.Face.lookAt = null; painter.Face.mood = Mood.Calm;
                painter.Clips.Play("RollWall", 0.2f);
                float time = Random.Range(6f, 9f), tilt0 = tilt, len0 = length, next = 0.4f;
                for (float t = 0f; t < time; t += Time.deltaTime)
                {
                    float k = t / time;
                    tilt = Mathf.Lerp(tilt0, 0f, Mathf.SmoothStep(0f, 1f, k * 1.4f)); length = Mathf.Lerp(len0, 1f, k);
                    for (int i = 0; i < 2; i++) paw[i] = Mathf.Min(paw[i], Mathf.InverseLerp(0.55f + 0.25f * i, 0.4f + 0.25f * i, k));
                    splashSize = Mathf.Min(splashSize, 1f - k); smearSize = Mathf.Min(smearSize, 1f - k * 1.6f); Marks();
                    if (t > next) { next = t + 1.17f; AudioManager.Play(Sfx.RollerSquelch, null, 0.22f); }
                    yield return null;
                }
                Scene = "admire"; painter.Clips.Play("Admire", 0.2f); painter.Face.mood = Mood.Happy;
                yield return Wait(Random.Range(1.4f, 2f));

                Scene = "prank"; int prank = lastPrank < 0 ? 0 : Random.value < 0.75f ? 1 - lastPrank : lastPrank; lastPrank = prank;
                catJob[prank] = StartCoroutine(prank == 0 ? SwatStrip() : SwatBucket());
                yield return catJob[prank]; catJob[prank] = null;
                yield return Wait(Random.Range(0.2f, 0.6f));

                Scene = "suspect"; yaw = TurnYaw; Sign = "question"; painter.Face.mood = Mood.Suspicious; Say("Painter_Hm");
                painter.Clips.Play(Random.value < 0.6f ? "LookAround" : "Suspicious", 0.15f, 1f, true);
                painter.Face.lookAt = Head(cats[prank]); Innocent(0); Innocent(1);
                yield return Wait(Random.Range(1.9f, 2.6f));
                if (Random.value < 0.4f) { painter.Clips.Play("Doubt", 0.15f, 1f, true); painter.Face.mood = Mood.Confused; yield return Wait(1.4f); }

                Scene = "sigh"; Sign = null; painter.Face.lookAt = null; painter.Face.mood = Mood.Offended; Say("Painter_Sigh"); painter.Clips.Play("Idle", 0.3f);
                yield return Wait(Random.Range(0.9f, 1.6f));
                yaw = PaintYaw; Rest(0); Rest(1);
                yield return Wait(0.35f);
            }
        }

        static WaitForSeconds Wait(float s) => new WaitForSeconds(s);

        /// <summary>Ginger walks to the edge of the scaffold and wipes the fresh strip.</summary>
        IEnumerator SwatStrip()
        {
            var c = cats[0]; away[0] = true; c.Face.mood = Mood.Smug;
            yield return Move(0, homePos[0] + new Vector3(-0.22f, 0f, 0.2f), 0.6f, "Walk"); yield return Turn(0, 290f, 0.15f);
            for (int i = 0; i < 2; i++)
            {
                c.Clips.Play("Swat", 0.06f, 0.8f, true); yield return Wait(0.2f);
                AudioManager.Play(Sfx.PaintSplat, null, 0.35f, i == 0 ? 1f : 1.15f, true);
                paw[i] = 1f; float from = tilt; float len = length;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f) { tilt = Mathf.Lerp(from, i == 0 ? -5f : -10f, t); length = Mathf.Lerp(len, i == 0 ? 0.94f : 0.88f, t); Marks(); yield return null; }
                yield return Wait(0.2f);
            }
            yield return Home(0, 0.4f, "Run");
        }

        /// <summary>Tuxedo runs to the bucket, taps it and is back before the splash dries.</summary>
        IEnumerator SwatBucket()
        {
            var c = cats[1]; away[1] = true; c.Face.mood = Mood.Smug;
            yield return Move(1, new Vector3(bucketPos.x - 0.42f, homePos[1].y, bucketPos.z - 0.4f), 0.75f, "Run"); yield return Turn(1, 45f, 0.08f);
            c.Clips.Play("Swipe", 0.06f, 0.8f, true); yield return Wait(0.2f);
            AudioManager.Play(Sfx.PaintSplat, null, 0.35f, 0.9f, true); AudioManager.Play(Sfx.PotRattle, null, 0.3f);
            StartCoroutine(Rock());
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f) { splashSize = t; Marks(); yield return null; }
            splashSize = 1f; Marks();
            yield return Wait(0.2f);
            yield return Home(1, 0.7f, "Run");
        }

        IEnumerator Rock()
        {
            for (float t = 0f; t < 0.8f; t += Time.deltaTime) { bucket.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 22f) * 11f * (1f - t / 0.8f)) * bucketRot; yield return null; }
            bucket.rotation = bucketRot;
        }

        // ------------------------------------------------------------------ moving the cats
        IEnumerator Move(int i, Vector3 to, float time, string clip, float hop = 0f)
        {
            var tr = cats[i].transform; Vector3 from = tr.position, d = to - from; d.y = 0f;
            if (clip == "Walk" || clip == "Run") cats[i].Clips.Locomote(d.magnitude / time, 0.08f); else cats[i].Clips.Play(clip, 0.08f);
            float y0 = tr.eulerAngles.y, y1 = d.sqrMagnitude > 0.001f ? Quaternion.LookRotation(d).eulerAngles.y : y0;
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                tr.position = Vector3.Lerp(from, to, t) + Vector3.up * (hop * 4f * t * (1f - t));
                tr.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(y0, y1, t * 5f), 0f);
                yield return null;
            }
            tr.position = to;
        }

        IEnumerator Turn(int i, float to, float time)
        {
            var tr = cats[i].transform; float from = tr.eulerAngles.y;
            for (float t = 0f; t < 1f; t += Time.deltaTime / time) { tr.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(from, to, t), 0f); yield return null; }
            tr.rotation = Quaternion.Euler(0f, to, 0f);
        }

        IEnumerator Home(int i, float time, string clip)
        {
            if ((cats[i].transform.position - homePos[i]).sqrMagnitude > 0.0025f) yield return Move(i, homePos[i], time, clip);
            yield return Turn(i, homeYaw[i], 0.12f);
            away[i] = false; Innocent(i);
        }

        void Innocent(int i) { if (away[i]) return; cats[i].Face.mood = Mood.Innocent; cats[i].Clips.Play("Innocent", 0.12f); }
        void Rest(int i) { if (!away[i]) cats[i].Face.mood = Mood.Smug; }
        static Vector3 Head(MenuActor a) => a.transform.position + Vector3.up * 0.6f;

        // ------------------------------------------------------------------ meow
        public void Meow()
        {
            if (leaving) return;
            int i = nextCat; nextCat = 1 - nextCat;
            var c = cats[i];
            AudioManager.PlayClip(CatsClips.Take(i == 0 ? "Ginger_Meow" : "Tuxedo_Meow"), Voice, null);
            c.Face.Shout(0.55f); if (!away[i]) c.Clips.Play("Meow", 0.05f, 1f, true);
            Meowed?.Invoke(i);
            if (farewell) return;                                  // he is too happy to notice
            MeowsInRow = Time.time - lastMeow > CalmAfter && reaction == null ? 1 : MeowsInRow + 1;
            lastMeow = Time.time;
            StopShow();
            if (reaction != null) StopCoroutine(reaction);
            reaction = StartCoroutine(React(i));
        }

        void StopShow()
        {
            if (cycle != null) { StopCoroutine(cycle); cycle = null; }
            for (int i = 0; i < cats.Length; i++)
            {
                if (catJob[i] != null) { StopCoroutine(catJob[i]); catJob[i] = null; }
                if (away[i]) catJob[i] = StartCoroutine(Home(i, 0.45f, "Run"));
            }
        }

        IEnumerator React(int who)
        {
            int step = Mathf.Min(MeowsInRow, 3); Scene = "meow" + step;
            painter.Face.lookAt = Head(cats[who]); yaw = who == 0 ? 120f : 175f;
            if (step == 1)
            {
                Sign = "question"; painter.Face.mood = Mood.Confused; painter.Clips.Play("Idle", 0.05f); Say("Painter_Hm", true);
                yield return Wait(0.45f); painter.Clips.Play("LookAround", 0.15f, 1f, true);
            }
            else if (step == 2)
            {
                Sign = "alert"; painter.Face.mood = Mood.Suspicious; painter.Clips.Play("Suspicious", 0.08f, 1f, true); Say("Painter_Grumble", true);
            }
            else
            {
                Sign = "alert"; painter.Face.mood = Mood.Angry; bool fist = MeowsInRow % 2 == 1;
                painter.Clips.Play(fist ? "ShakeFist" : "Tantrum", 0.08f, 1f, true); Say("Painter_Grumble", true);
                AudioManager.Play(Sfx.RollerSquelch, null, 0.35f, 0.8f, true);
                float from = tilt, s0 = smearSize;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f) { tilt = Mathf.Lerp(from, -16f, t); smearSize = Mathf.Lerp(s0, 1f, t); Marks(); yield return null; }
                if (!fist) { yield return Wait(1.1f); painter.Clips.Play("Idle", 0.2f); }
            }
            yield return Wait(0.5f); Innocent(0); Innocent(1);
            while (Time.time - lastMeow < CalmAfter)
            {
                if (painter.Clips.Finished) painter.Clips.Play(step == 3 ? "Suspicious" : "LookAround", 0.2f, 0.8f, true);
                yield return null;
            }
            Sign = null; painter.Face.lookAt = null; painter.Face.mood = Mood.Offended; Say("Painter_Sigh", true); painter.Clips.Play("Idle", 0.3f);
            yield return Wait(0.9f); Rest(0); Rest(1);
            MeowsInRow = 0; reaction = null; cycle = StartCoroutine(Show());
        }

        /// <summary>Not a word more often than every four seconds, except as an answer to a meow.</summary>
        void Say(string set, bool answer = false)
        {
            if (!answer && Time.time - lastVoice < VoiceGap) return;
            lastVoice = Time.time; AudioManager.PlayClip(CatsClips.Take(set), answer ? Voice : Mutter, null);
        }

        // ------------------------------------------------------------------ answers to the menu
        public void Focus(Prop p)
        {
            if (lit == (int)p) { lookUntil = Time.time + 2.5f; return; }
            if (lit >= 0) Outline(props[lit], false);
            lit = (int)p; Outline(props[lit], true); lookUntil = Time.time + 2.5f;
        }

        void Outline(GameObject g, bool on)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.GetPropertyBlock(mpb);
                if (on) { mpb.SetFloat(Width, 4f); mpb.SetColor(Col, CatsUi.Cream); mpb.SetFloat(Mix, 0f); mpb.SetFloat(Far, 16f); } else mpb.Clear();
                r.SetPropertyBlock(mpb);
            }
        }

        public void OpenMailbox(bool open) { Prop1(Swing(open)); if (open) AudioManager.Play(Sfx.LatchClank, null, 0.5f); }

        public void WakeVan(bool on)
        {
            if (on) { AudioManager.Play(Sfx.Honk, null, 0.35f); Prop1(Hop()); } else { if (propJob != null) StopCoroutine(propJob); van.position = vanPos; lamps.SetActive(false); }
        }

        void Prop1(IEnumerator e) { if (propJob != null) StopCoroutine(propJob); propJob = StartCoroutine(e); }

        IEnumerator Swing(bool open)
        {
            Quaternion a = mailFlap.localRotation, b = Quaternion.Euler(open ? 80f : 0f, 0f, 0f), fa = mailFlag.localRotation, fb = Quaternion.Euler(open ? -90f : 0f, 0f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f) { mailFlap.localRotation = Quaternion.Slerp(a, b, t); mailFlag.localRotation = Quaternion.Slerp(fa, fb, t); yield return null; }
            mailFlap.localRotation = b; mailFlag.localRotation = fb;
        }

        IEnumerator Hop()
        {
            lamps.SetActive(true);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                van.position = vanPos + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 12.5f)) * 0.07f * (1f - t * 2f));
                lamps.SetActive(t < 0.12f || t > 0.22f); yield return null;
            }
            van.position = vanPos; lamps.SetActive(true);
        }

        /// <summary>The only thing that makes him truly happy: somebody wants to leave.</summary>
        public void Farewell(bool on)
        {
            if (farewell == on) return;
            farewell = on; StopShow(); if (reaction != null) { StopCoroutine(reaction); reaction = null; }
            MeowsInRow = 0; Sign = null; painter.Face.lookAt = on ? cam.transform.position : (Vector3?)null;
            if (on) { Scene = "farewell"; yaw = 185f; painter.Face.mood = Mood.Happy; painter.Clips.Play("Triumph", 0.15f); Say("Painter_Laugh", true); }
            else cycle = StartCoroutine(Show());
        }

        /// <summary>The door bursts open and the cats are in. Seconds until the curtain may come.</summary>
        public float Leave()
        {
            leaving = true; StopAllCoroutines(); reaction = null; Scene = "leave";
            StartCoroutine(Burst()); StartCoroutine(RunIn(0, 0.06f)); StartCoroutine(RunIn(1, 0.12f));
            Sign = "alert"; yaw = 230f; painter.Face.mood = Mood.Alarmed; painter.Face.lookAt = new Vector3(0f, 0.5f, -0.5f); painter.Clips.Play("Tantrum", 0.1f); Say("Painter_Shout", true);
            return 0.72f;
        }

        IEnumerator Burst()
        {
            AudioManager.Play(Sfx.DoorSlam, null, 0.7f, 1f, true);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f) { doorLeaf.localRotation = Quaternion.Euler(0f, 112f * Mathf.Sin(t * Mathf.PI * 0.5f), 0f); yield return null; }
            doorLeaf.localRotation = Quaternion.Euler(0f, 112f, 0f);
        }

        IEnumerator RunIn(int i, float delay)
        {
            cats[i].Face.mood = Mood.Triumph; cats[i].Face.lookAt = null; yield return Wait(delay);
            if (i == 0) yield return Move(0, new Vector3(0.75f, 0f, -1.1f), 0.32f, "Jump", 0.5f);
            else { yield return Move(1, new Vector3(0f, homePos[1].y, -2.6f), 0.22f, "Run"); yield return Move(1, new Vector3(-0.05f, 0f, -1.4f), 0.12f, "Run", 0.1f); }
            yield return Move(i, new Vector3(0f, 0f, 0.95f), 0.22f, "Run"); cats[i].gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            var pt = painter.transform; pt.rotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(pt.eulerAngles.y, yaw, Time.deltaTime * 420f), 0f);
            if (!leaving)
                foreach (var c in cats)
                    c.Face.lookAt = lit >= 0 && Time.time < lookUntil ? Center(props[lit]) : (Vector3?)null;
            float t = Time.unscaledTime;                           // barely breathing
            cam.transform.position = camPos + new Vector3(Mathf.Sin(t * 0.31f) * 0.05f, Mathf.Sin(t * 0.23f + 1f) * 0.025f, 0f);
            cam.transform.rotation = camRot * Quaternion.Euler(Mathf.Sin(t * 0.27f) * 0.08f, Mathf.Sin(t * 0.19f + 2f) * 0.12f, 0f);
        }

        static Vector3 Center(GameObject g) { var r = g.GetComponentInChildren<MeshRenderer>(); return r != null ? r.bounds.center : g.transform.position; }

        /// <summary>Put the paint where the numbers say.</summary>
        void Marks()
        {
            strip.rotation = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, 90f + tilt, 0f);
            Vector3 down = strip.right.y > 0f ? -strip.right : strip.right;
            strip.position = StripTop + down * (StripLength * length * 0.5f);
            strip.localScale = new Vector3(StripLength * length / 0.7f, 1f, strip.localScale.z);
            for (int i = 0; i < wallPaws.Length; i++) Size(wallPaws[i], paw[i] * pawSize[i]);
            Size(splash, splashSize); Size(smear, smearSize);
        }

        static void Size(Transform t, float s) { bool on = s > 0.02f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (on) t.localScale = Vector3.one * s; }
    }
}
