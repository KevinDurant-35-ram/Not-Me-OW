using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>What he mutters while he works: one thing that belongs to the shift, then now and then a line for the step of his anger. Cats never talk. Quiet when he is busy with a prank, a chase or a scene: those have their own lines.</summary>
    public class GaryTalk : MonoBehaviour
    {
        static readonly string[][] Steps = { new[] { "Ровненько!", "Красота. И тишина." }, new[] { "Тут был угол. Целый угол!", "Показалось. Точно показалось." }, new[] { "Я вас ВИЖУ!", "Это был последний рулон!" }, new[] { "Мама говорила: иди в пекари.", "Стена, скажи хоть ты…" } };
        /// <summary>Shifts three and four have theirs at the tape and on the phone.</summary>
        static readonly string[] Shifts = { "Погоди. Коты?", "Два кота. Всего два.", null, null, "Одна стена. Всего одна!" };
        static readonly Color Soft = new Color(0.96f, 0.93f, 0.86f), Hot = new Color(0.94f, 0.56f, 0.47f);
        float next; bool greeted, sobbed; int round = -1; readonly int[] turn = new int[4];
        /// <summary>For the lab: what he said last.</summary>
        public static string Last { get; private set; }

        void Update()
        {
            var r = CatsRound.Instance; if (r == null || !Story.On || !Mischief.On || r.Phase != CatsPhase.Playing || r.Paused || r.painter == null) return; var p = r.painter; float now = Time.time;
            if (r.Shift != round) { round = r.Shift; greeted = sobbed = false; next = now + 7f; }
            if (p.State == PainterState.Breakdown) { if (!sobbed && p.ActStep >= 2 && p.StateTime > 4.2f) { sobbed = true; Say(p, 3, Soft); } return; }
            if (p.State != PainterState.Work || now < next) return; next = now + Random.Range(CatsConfig.I.storyTalk.x, CatsConfig.I.storyTalk.y); int day = CatsHouse.Instance.Now;
            if (!greeted) { greeted = true; if (day < Shifts.Length && Shifts[day] != null) { Say(p, Shifts[day], Soft); return; } }
            Say(p, Mathf.Min(2, Mischief.Instance.Stage), Mischief.Instance.Stage == 2 ? Hot : Soft);
        }
        void Say(PainterBrain p, int step, Color c) { Say(p, Steps[step][turn[step]++ % Steps[step].Length], c); }
        static void Say(PainterBrain p, string line, Color c) { Last = line; CatsBus.Say(p.HeadPoint + Vector3.up * 0.7f, line, c); p.body.Face.Shout(0.6f, 0.5f); }
    }
}
