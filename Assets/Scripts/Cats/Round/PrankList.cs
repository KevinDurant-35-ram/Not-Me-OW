using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Three random pranks per shift: a reason to try something other than wallpaper.</summary>
    public class PrankList
    {
        public class Prank
        {
            public string text, icon; public Feat feat; public float need, have; public bool duo, clean;
            public bool Done;
        }

        static Prank P(string text, string icon, Feat f, float need = 1f, bool duo = false) => new Prank { text = text, icon = icon, feat = f, need = need, duo = duo };
        static List<Prank> Book() => new List<Prank>
        {
            P("Ведро маляру на голову", "bucket", Feat.Bucketed),
            P("Приклеить маляра к полу", "glue", Feat.Glued),
            P("Прокатить маляра по краске", "bucket", Feat.Slipped),
            P("Дверцей по носу", "door", Feat.Bonked),
            P("Вырубить свет", "bolt", Feat.Blackout),
            P("Украсть валик", "roller", Feat.Stole),
            P("Обмануть честными глазами", "innocent", Feat.Fooled),
            P("Удрать от погони дважды", "run", Feat.Escaped, 2f),
            P("Проехать по вентиляции дважды", "vent", Feat.Vent, 2f),
            P("Испортить 25 м²", "claw", Feat.Damage, 25f),
            P("Вытащить друга из плена", "rescue", Feat.Rescued, 1f, true),
            P("Перекинуть валик другу", "throw", Feat.Passed, 1f, true),
            P("Подставить друга", "caught", Feat.Framed, 1f, true),
            new Prank { text = "Не попасться ни разу", icon = "paw", feat = Feat.Caught, need = 1f, clean = true },
        };

        public readonly List<Prank> items = new List<Prank>();
        /// <summary>A prank was just completed.</summary>
        public event System.Action<Prank> Completed;
        public int DoneCount { get { int n = 0; foreach (var p in items) if (p.Done) n++; return n; } }

        public void Roll(int count, bool duo)
        {
            items.Clear();
            var book = Book(); if (Mischief.On) book.AddRange(new[] { P("Растопить маляра", "innocent", Feat.Charmed), P("Позвонить и спрятаться", "door", Feat.Rang), P("Подсунуть розовую краску", "bucket", Feat.Pinked) }); if (Revenge.On) book.Add(P("Провести маляра по следам", "paw", Feat.Tracked)); if (Revenge.On) book.Add(P("Столкнуть, глядя в глаза", "eye", Feat.Smashed)); if (BigPranks.On) book.AddRange(new[] { P("Позвонить его маме", "meow", Feat.Called), P("Пустить листы по ветру", "run", Feat.Blown), P("Прокатить маляра на лестнице", "run", Feat.Rolled) }); if (MicroPranks.On) { book.Add(P("Порвать маляру нервы", "alert", Feat.Nerved)); if (MicroPranks.Open(Micro.Slipper)) book.Add(P("Отбить тапок в лоб", "throw", Feat.Parried)); if (MicroPranks.Open(Micro.Laces)) book.Add(P("Уронить на шнурках", "run", Feat.Tripped)); if (MicroPranks.Open(Micro.Rider)) book.Add(P("Порулить маляром", "cat", Feat.Rode)); if (MicroPranks.Open(Micro.Photo)) book.Add(P("Влезть в фотоотчёт", "eye", Feat.Posed)); } if (Revenge.On && !CatsHouse.Hunts(Thing.Roller)) book.Add(P("Валик на резинке", "roller", Feat.Snapped)); book.RemoveAll(p => p.duo && !duo);
            if (count > 0 && CatsHouse.On && CatsHouse.Instance.HasThing) { var k = CatsHouse.Instance.Kind; items.Add(P(CatsHouse.Goal(k), CatsHouse.Icons[(int)k], Feat.Housed)); if (k == Thing.Roller) book.RemoveAll(p => p.feat == Feat.Stole); }
            while (items.Count < count && book.Count > 0) { int i = Random.Range(0, book.Count); items.Add(book[i]); book.RemoveAt(i); }
        }

        public void On(Feat f, float n)
        {
            foreach (var p in items)
            {
                if (p.Done || p.feat != f) continue;
                p.have += n;
                if (p.clean || p.have < p.need) continue;
                p.Done = true;
                Completed?.Invoke(p);
            }
        }

        public void Finish(CatTally[] t) { foreach (var p in items) if (p.clean) p.Done = t[0].caught + t[1].caught == 0; }
    }
}
