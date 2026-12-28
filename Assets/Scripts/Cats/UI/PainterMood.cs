using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// What the players need to know about the painter, in two words: does the bar grow right now, and if not, why. And why he came for this cat.
    /// Reads the brain and the bus from outside; the painter does not know about it.
    /// </summary>
    public class PainterMood
    {
        public string Text { get; private set; } = "";
        public string Icon { get; private set; } = "roller";
        /// <summary>The roller is on the wall: the bar grows.</summary>
        public bool Working { get; private set; }
        /// <summary>On his way to the next surface: not growing, but nobody stopped him.</summary>
        public bool Between { get; private set; }

        readonly string[] why = new string[2]; Noise heard; float heardAt = -9f; PainterState before; PlayerCat target; bool framed;

        public PainterMood() { CatsBus.Heard += OnHeard; CatsBus.Did += OnDid; }
        public void Dispose() { CatsBus.Heard -= OnHeard; CatsBus.Did -= OnDid; }
        void OnHeard(Vector3 p, float r, Noise n, PlayerCat by) { if (n == Noise.Scratch || n == Noise.Knock || n == Noise.Rescue) { heard = n; heardAt = Time.time; } }
        void OnDid(Feat f, PlayerCat c, float n) { if (f == Feat.Framed) framed = true; }

        /// <summary>Why this cat was hunted last, in the past tense about him: "услышал когти".</summary>
        public string Why(PlayerCat c) => c != null && c.slot < 2 ? why[c.slot] : null;

        public void Tick(PainterBrain b)
        {
            var s = b.State;
            if (b.Target != null && b.Target != target) why[b.Target.slot] = Reason(b.Target);
            if (s != PainterState.Investigate) framed = false;
            target = b.Target; before = s;

            Working = s == PainterState.Work && b.HasRoller && b.work.Working; Between = s == PainterState.Work && b.HasRoller && !b.work.Working;
            (Text, Icon) = s switch
            {
                PainterState.Work when Working => (b.work.OnFloor ? "Моет пол" : "Клеит обои", "roller"),
                PainterState.Work when Between => ("Идёт работать", "roller"),
                PainterState.Gagged => (b.CurrentGag == Gag.Glue ? "Прилип!" : b.CurrentGag == Gag.Bucket ? "Ведро на голове!" : "Шлёпнулся!", b.CurrentGag == Gag.Glue ? "glue" : b.CurrentGag == Gag.Bucket ? "bucket" : "door"),
                PainterState.Suspicious or PainterState.Investigate or PainterState.LookAround => ("Ищет, кто шумел", "question"),
                PainterState.Doubt => ("Поверил!", "innocent"),
                PainterState.Chase or PainterState.Windup or PainterState.ReachUp or PainterState.Spray or PainterState.Miss => ("Гонится", "alert"),
                PainterState.Hurl => ("Кидает тапок!", "throw"),
                PainterState.Dive => ("Прыгнул!", "jump"),
                PainterState.Scold => ("Орёт на кота", "caught"),
                PainterState.Grab or PainterState.Carry or PainterState.Stuff or PainterState.DustOff => ("Возится с котом", "caught"),
                PainterState.ToFuse or PainterState.FixFuse => ("Чинит свет", "bolt"),
                PainterState.Admire => ("Любуется", "eye"),
                PainterState.Tired => ("Выдохся", "run"),
                PainterState.Charmed => ("Гладит кота", "innocent"),
                PainterState.Answer => ("Открывает дверь", "door"),
                PainterState.Pinked => (b.ActStep < 3 ? "Красит… розовым" : "Оттирает розовое", "bucket"),
                PainterState.Breakdown => ("Сорвался!", "alert"),
                PainterState.Errand => ("Ушёл за рулоном", "door"),
                PainterState.Taping => ("Заклеивает дверь", "caught"), PainterState.Socking => ("Надевает носки", "caught"), PainterState.Phone => (b.ActStep >= 0 ? "Говорит с мамой" : "", "meow"), PainterState.Papers => ("Ловит листы", "run"), PainterState.Climb => ("Лезет на лестницу", "jump"), PainterState.Riding => ("Едет!", "alert"), PainterState.Tug => ("Тянет валик", "roller"), PainterState.Plea => ("Умоляет: не надо!", "eye"), PainterState.Trail => ("Оттирает следы", "paw"),
                PainterState.Teased => Tease(b),
                PainterState.Scripted => ("…", "roller"),
                _ => ("Без валика!", "roller")
            };
        }

        static (string, string) Tease(PainterBrain b) => b.Act switch
        {
            Micro.LastWord => (b.MicroStep < 3 ? "Спорит с котом" : "Нет слов", "meow"), Micro.Underfoot => ("Танцует через кота", "run"), Micro.Scratch => ("Видит царапину", "eye"), Micro.Laces => ("Шнурки!", "run"), Micro.Slipper => ("Получил тапком", "throw"),
            Micro.Tea => (b.MicroStep < 2 ? "Пьёт чай" : "Чай с шерстью!", "bucket"), Micro.Sneeze => ("Апчхи!", "alert"), Micro.Radio => ("Идёт к радио", "meow"), Micro.Carton => ("Подозревает коробку", "question"), Micro.Wrap => (b.MicroStep == 1 ? "Лопает пузырьки" : "Идёт на хлопки", "paw"), Micro.Rider => ("Им рулит кот", "cat"), _ => ("Фотографирует", "eye")
        };

        string Reason(PlayerCat c)
        {
            if (framed) return "подставил друг";
            if (c.Paw.Loot is Trophy) return "увидел, что ты тащишь";
            if (c.Paw.Loot != null || before == PainterState.NoRoller) return "искал свой валик";
            if (before == PainterState.Investigate && Time.time - heardAt < 9f) return heard == Noise.Scratch ? "услышал когти" : heard == Noise.Rescue ? "услышал возню" : "услышал грохот";
            if (c.Dirty && c.GuiltUntil < Time.time + 1.3f) return "увидел грязные лапы";
            return c.Paw.Scratching ? "увидел, как ты дерёшь" : "видел, что ты натворил";
        }
    }
}
