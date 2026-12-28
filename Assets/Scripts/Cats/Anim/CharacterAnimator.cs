using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Plays clips by name with cross-fades, no Animator Controller graph to maintain. Gameplay moments hang on clip marks
    /// (<see cref="Act"/>): the swat connects on the frame where the paw connects, whatever the playback speed.
    /// Gaits (<see cref="Locomote"/>, <see cref="Gait"/>) share one step phase and run at the real ground speed, so legs never tangle or slide.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class CharacterAnimator : MonoBehaviour
    {
        public const float Fps = 30f;
        public CharacterClips set;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] playables;
        float[] weights;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();
        int current = -1;
        int[] gaitOf;                             // clip -> index in set.gaits, -1 = ordinary clip
        bool[] stepping;                          // clip time is driven by the shared phase
        float fadeRate = 8f, markTime = -1f, tailSpeed, phase, ground;
        int pace;                                 // 0 idle, 1 walk, 2 trot, 3 gallop
        /// <summary>The clip of the fastest pace: "Run", or "Zoom" during zoomies.</summary>
        public string Gallop = "Run";
        /// <summary>Share of the step cycle, 0..1.</summary>
        public float Phase => phase;
        static readonly string[] Paces = { "Idle", "Walk", "Trot", "Run" };
        static readonly float[] PaceUp = { 0.25f, 0.9f, 2.8f }, PaceDown = { 0.18f, 0.75f, 2.4f };
        Action onMark, onEnd;

        // the second layer: head or whole front half, on top of whatever the legs are doing
        AnimationLayerMixerPlayable layers;
        AnimationMixerPlayable upper;
        AnimationClipPlayable[] uppers;
        AvatarMask headMask, frontMask;
        int over = -1;
        float overWeight, overIn, overOut, overHold;
        bool acting;                              // the clip on screen is a one-shot action: its rest may be handed to the second layer

        public string Current { get; private set; } = "";
        public float ClipTime => current < 0 ? 0f : (float)playables[current].GetTime();
        public float Length => current < 0 ? 0f : playables[current].GetAnimationClip().length;
        public bool Looping => current >= 0 && playables[current].GetAnimationClip().isLooping;
        public bool Finished => current >= 0 && !Looping && ClipTime >= Length - 0.001f;
        public bool Has(string clip) => index.ContainsKey(clip);
        /// <summary>Standing or walking on the floor: the paws may follow the ground.</summary>
        public bool Stepping => current >= 0 && (stepping[current] || Current == "Idle");
        /// <summary>The clip is a pose arc driven from outside (<see cref="Scrub"/>).</summary>
        public bool Scrubbing { get; private set; }
        /// <summary>Metres per step cycle of the gait on screen, 0 when there is none.</summary>
        public float Stride => current >= 0 && stepping[current] ? set.gaits[gaitOf[current]].stride : 0f;
        /// <summary>A paw of the current gait touches down: 0 back left, 1 front left, 2 back right, 3 front right.</summary>
        public event Action<int> PawDown;

        void Awake() => Build();

        void Build()
        {
            if (graph.IsValid() || set == null || set.clips == null) return;
            graph = PlayableGraph.Create(name + ".Anim");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, set.clips.Length);
            playables = new AnimationClipPlayable[set.clips.Length];
            weights = new float[set.clips.Length];
            gaitOf = new int[set.clips.Length]; stepping = new bool[set.clips.Length];
            for (int i = 0; i < set.clips.Length; i++)
            {
                playables[i] = AnimationClipPlayable.Create(graph, set.clips[i]);
                playables[i].SetApplyFootIK(false);
                playables[i].Pause();
                graph.Connect(playables[i], 0, mixer, i);
                index[set.clips[i].name] = i;
                string clip = set.clips[i].name;
                gaitOf[i] = set.gaits == null ? -1 : Array.FindIndex(set.gaits, g => g.clip == clip);
            }
            var output = AnimationPlayableOutput.Create(graph, "out", GetComponent<Animator>());
            if (SfUtil.FindDeep(transform, "PawF.L") == null) output.SetSourcePlayable(mixer);      // two-legged: one layer
            else
            {
                headMask = Mask("Neck"); frontMask = Mask("Chest");
                upper = AnimationMixerPlayable.Create(graph, set.clips.Length); uppers = new AnimationClipPlayable[set.clips.Length];
                for (int i = 0; i < uppers.Length; i++)
                {
                    uppers[i] = AnimationClipPlayable.Create(graph, set.clips[i]);
                    uppers[i].SetApplyFootIK(false); uppers[i].Pause();
                    graph.Connect(uppers[i], 0, upper, i);
                }
                layers = AnimationLayerMixerPlayable.Create(graph, 2);
                graph.Connect(mixer, 0, layers, 0); graph.Connect(upper, 0, layers, 1);
                layers.SetInputWeight(0, 1f); layers.SetInputWeight(1, 0f);
                layers.SetLayerMaskFromAvatarMask(1, frontMask);
                output.SetSourcePlayable(layers);
            }
            graph.Play();
        }

        /// <summary>Everything that hangs on this bone.</summary>
        AvatarMask Mask(string root)
        {
            var all = GetComponentsInChildren<Transform>(true); var top = SfUtil.FindDeep(transform, root);
            var m = new AvatarMask { transformCount = all.Length };
            for (int i = 0; i < all.Length; i++)
            {
                string path = "";
                for (var t = all[i]; t != transform; t = t.parent) path = path == "" ? t.name : t.name + "/" + path;
                m.SetTransformPath(i, path); m.SetTransformActive(i, top != null && all[i].IsChildOf(top));
            }
            return m;
        }

        /// <summary>Play a one-shot on the head (or the whole front half) while the legs go on with their own clip.</summary>
        public void Overlay(string clip, float spd = 1f, float fadeIn = 0.06f, float hold = 0.4f, float fadeOut = 0.2f, bool headOnly = true)
        {
            Build();
            if (uppers == null || !index.TryGetValue(clip, out int i)) return;
            Lay(i, 0f, spd, headOnly);
            overIn = 1f / Mathf.Max(0.01f, fadeIn); overOut = 1f / Mathf.Max(0.01f, fadeOut); overHold = hold;
        }

        void Lay(int i, float time, float spd, bool headOnly)
        {
            if (over >= 0) { upper.SetInputWeight(over, 0f); uppers[over].Pause(); }
            over = i; upper.SetInputWeight(i, 1f);
            uppers[i].SetTime(time); uppers[i].SetTime(time); uppers[i].SetSpeed(spd); uppers[i].Play();
            layers.SetLayerMaskFromAvatarMask(1, headOnly ? headMask : frontMask);
        }

        /// <summary>The legs are needed elsewhere: the unfinished action fades out in the front half instead of being cut.</summary>
        void HandOver()
        {
            if (!acting) return;
            acting = false;
            if (uppers == null || Looping || Finished) return;
            Lay(current, ClipTime, (float)playables[current].GetSpeed(), false);
            overWeight = 1f; overIn = 1000f; overHold = 0.04f; overOut = 1f / 0.24f;
            layers.SetInputWeight(1, 1f);
        }

        void StepOverlay(float dt)
        {
            if (over < 0) return;
            overHold -= dt;
            overWeight = Mathf.MoveTowards(overWeight, overHold > 0f ? 1f : 0f, (overHold > 0f ? overIn : overOut) * dt);
            if (uppers[over].GetTime() >= set.clips[over].length) uppers[over].SetTime(set.clips[over].length);
            layers.SetInputWeight(1, Mathf.SmoothStep(0f, 1f, overWeight));
            if (overWeight > 0f || overHold > 0f) return;
            uppers[over].Pause(); upper.SetInputWeight(over, 0f); over = -1;
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        /// <summary>Cross-fade to a state clip. Calling it every frame with the same name only updates the speed.</summary>
        public void Play(string clip, float fade = 0.12f, float spd = 1f, bool restart = false)
        {
            if (over >= 0) { overHold = 0f; overOut = Mathf.Max(overOut, 12f); }                    // a whole-body state wins
            State(clip, fade, spd, restart);
        }

        void State(string clip, float fade, float spd = 1f, bool restart = false)
        {
            Build();
            if (!index.TryGetValue(clip, out int i)) { Debug.LogWarning("[Cats] no clip " + clip + " on " + name); return; }
            if (i == current && !restart && !stepping[i] && !Scrubbing) { playables[i].SetSpeed(spd); return; }
            Switch(i, fade, spd);
            stepping[i] = false;
            playables[i].SetTime(0); playables[i].SetTime(0);
        }

        void Switch(int i, float fade, float spd)
        {
            onMark = onEnd = null; markTime = -1f; tailSpeed = 0f; Scrubbing = false;
            acting = false;
            current = i; Current = set.clips[i].name;
            playables[i].SetSpeed(spd);
            playables[i].Play();
            fadeRate = fade <= 0f ? 1000f : 1f / fade;
        }

        /// <summary>Idle, walk, trot or gallop by real speed. Call it every frame; the step phase survives every change of gait and every action.</summary>
        public void Locomote(float metresPerSecond, float fade = 0.1f)
        {
            while (pace < 3 && metresPerSecond > PaceUp[pace]) pace++;
            while (pace > 0 && metresPerSecond < PaceDown[pace - 1]) pace--;
            if (pace == 0) { HandOver(); State(Paces[0], 0.15f); } else Gait(pace == 3 ? Gallop : Paces[pace], metresPerSecond, fade);
        }

        /// <summary>One particular gait at this ground speed.</summary>
        public void Gait(string clip, float metresPerSecond, float fade = 0.1f)
        {
            Build();
            if (!index.TryGetValue(clip, out int i) || gaitOf[i] < 0) { Play(clip, fade); return; }
            ground = metresPerSecond;
            if (i == current && stepping[i]) return;
            HandOver();
            Switch(i, fade, 0f);
            stepping[i] = true;
        }

        /// <summary>Speed of the ordinary clip on screen, without starting anything.</summary>
        public void SetSpeed(float spd) { if (current >= 0 && !stepping[current] && !Scrubbing) playables[current].SetSpeed(spd); }

        /// <summary>Jump into the cycle, e.g. to the moment the front paws land.</summary>
        public void SetPhase(float share) => phase = Mathf.Repeat(share, 1f);

        /// <summary>Show a clip at a given place (0..1) instead of playing it.</summary>
        public void Scrub(string clip, float place, float fade = 0.1f)
        {
            Build();
            if (!index.TryGetValue(clip, out int i)) return;
            if (i != current || !Scrubbing) { HandOver(); Switch(i, fade, 0f); stepping[i] = false; Scrubbing = true; }
            playables[i].SetTime(Mathf.Clamp01(place) * set.clips[i].length);
        }

        /// <summary>
        /// One-shot action: mark = the frame (30 fps) where it lands, end = when the clip is over.
        /// endFrame stretches the part after the mark so that the end comes later than the clip was drawn.
        /// </summary>
        public void Act(string clip, int markFrame, Action mark, Action end = null, float fade = 0.06f, float spd = 1f, int endFrame = 0)
        {
            Play(clip, fade, spd, true); acting = true;
            markTime = markFrame / Fps; onMark = mark; onEnd = end;
            tailSpeed = endFrame > markFrame ? spd * (Length - markTime) / (endFrame / Fps - markTime) : 0f;
        }

        /// <summary>Freeze the pose for a moment (an impact). Nobody else notices.</summary>
        public void Hold(float seconds) => holdUntil = Mathf.Max(holdUntil, Time.time + seconds);
        float holdUntil; bool held;

        void Update()
        {
            if (current < 0) return;
            bool hold = Time.time < holdUntil;
            if (hold != held) { held = hold; if (layers.IsValid()) layers.SetSpeed(hold ? 0 : 1); else mixer.SetSpeed(hold ? 0 : 1); }
            if (hold) return;
            float dt = Time.deltaTime, sum = 0f;
            Step(dt); StepOverlay(dt);
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = Mathf.MoveTowards(weights[i], i == current ? 1f : 0f, fadeRate * dt);
                if (weights[i] <= 0f && i != current && playables[i].GetPlayState() == PlayState.Playing) playables[i].Pause();
                sum += weights[i];
            }
            for (int i = 0; i < weights.Length; i++) mixer.SetInputWeight(i, sum > 0f ? weights[i] / sum : i == current ? 1f : 0f);
            float t = ClipTime;
            if (!Looping && t >= Length) playables[current].SetTime(Length);     // hold the last pose
            if (markTime >= 0f && t >= markTime) 
            {
                if (tailSpeed > 0f) playables[current].SetSpeed(tailSpeed);
                markTime = -1f; var m = onMark; onMark = null; m?.Invoke();
            }
            if (onEnd != null && Finished) { var e = onEnd; onEnd = null; e(); }
        }

        /// <summary>All visible gaits stand at the same share of their cycle, also the one that is fading out.</summary>
        void Step(float dt)
        {
            int lead = -1;
            for (int i = 0; i < weights.Length; i++) if (stepping[i] && (i == current || (weights[i] > 0f && lead < 0))) { lead = i; if (i == current) break; }
            if (lead < 0) return;
            var g = set.gaits[gaitOf[lead]];
            float from = phase, move = Mathf.Clamp(ground / g.speed, 0.55f, 2.2f) * g.speed / g.stride * dt;
            phase = Mathf.Repeat(phase + move, 1f);
            for (int i = 0; i < weights.Length; i++) if (stepping[i] && (i == current || weights[i] > 0f)) playables[i].SetTime(phase * set.clips[i].length);
            if (lead != current || PawDown == null) return;
            for (int k = 0; k < g.land.Length; k++) { float d = Mathf.Repeat(g.land[k] - from, 1f); if (d > 0f && d <= move) PawDown(k); }
        }
    }
}
