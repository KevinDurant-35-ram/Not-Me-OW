using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    public enum CardSide { Painter, Pest }

    public enum ModifierId
    {
        PaintBazooka, SuperSlickVarnish, IndustrialVacuum, OverclockedCeilingFan, TurboWideRoller, GorillaGlueBucket,
        BlowTheFuse, ExplosivePigeon, ParkourCat, MouseCloneSwarm, BlackTarSabotage
    }

    [CreateAssetMenu(menuName = "60s of Fun/Modifier Card", fileName = "Card")]
    public class ModifierCardSO : ScriptableObject
    {
        public ModifierId id;
        public CardSide side;
        public string title;
        [TextArea] public string rule;
        public Color accent = Color.white;
        public string iconName;
        public Sprite icon;

        public struct Def
        {
            public ModifierId id; public CardSide side; public string title, rule, icon; public Color accent;
            public Def(ModifierId i, CardSide s, string t, string r, string ic, Color c) { id = i; side = s; title = t; rule = r; icon = ic; accent = c; }
        }

        public static readonly Def[] Definitions =
        {
            new Def(ModifierId.PaintBazooka, CardSide.Painter, "PAINT BAZOOKA", "LMB blasts 2x wall area + kickback that paints pests.", "bazooka", new Color(0.50f, 0.88f, 0.75f)),
            new Def(ModifierId.SuperSlickVarnish, CardSide.Painter, "SUPER-SLICK VARNISH", "+30% sprint on finished floors. Pests skid into stuff.", "varnish", new Color(0.98f, 0.80f, 0.36f)),
            new Def(ModifierId.IndustrialVacuum, CardSide.Painter, "INDUSTRIAL VACUUM", "Hold Q: suck up trash and yank tiny pests into your hands.", "vacuum", new Color(0.88f, 0.28f, 0.25f)),
            new Def(ModifierId.OverclockedCeilingFan, CardSide.Painter, "OVERCLOCKED CEILING FAN", "Turbo fan swats the Bird out of the Living Room sky.", "fan", new Color(0.62f, 0.78f, 0.98f)),
            new Def(ModifierId.TurboWideRoller, CardSide.Painter, "TURBO WIDE ROLLER", "+45% renovation speed and a wider swipe.", "roller", new Color(0.50f, 0.88f, 0.75f)),
            new Def(ModifierId.GorillaGlueBucket, CardSide.Painter, "GORILLA GLUE BUCKET", "Bigger glue puddles trap pests 4.5s. Still slows YOU.", "glue", new Color(0.96f, 0.83f, 0.23f)),
            new Def(ModifierId.BlowTheFuse, CardSide.Pest, "BLOW THE FUSE", "15s blackout mid-shift. Flip the Hallway fuse box!", "fuse", new Color(0.18f, 0.18f, 0.24f)),
            new Def(ModifierId.ExplosivePigeon, CardSide.Pest, "EXPLOSIVE PIGEON", "Bird drops splatter a huge radius with a shockwave.", "pigeon_bomb", new Color(0.25f, 0.48f, 1f)),
            new Def(ModifierId.ParkourCat, CardSide.Pest, "PARKOUR CAT", "Cat +35% faster and leaps across the furniture.", "parkour", new Color(0.95f, 0.55f, 0.16f)),
            new Def(ModifierId.MouseCloneSwarm, CardSide.Pest, "MOUSE CLONE SWARM", "2 decoy mice trip traps and sow panic.", "clones", new Color(1f, 0.31f, 0.71f)),
            new Def(ModifierId.BlackTarSabotage, CardSide.Pest, "BLACK TAR SABOTAGE", "Sabotage smears tar: +50% spot-fix time.", "tar", new Color(0.12f, 0.12f, 0.14f)),
        };

        public void Apply(Def d)
        {
            id = d.id; side = d.side; title = d.title; rule = d.rule; accent = d.accent; iconName = d.icon; name = "Card_" + d.id;
        }

        public static List<ModifierCardSO> CreateRuntimeDefaults()
        {
            var list = new List<ModifierCardSO>();
            foreach (var d in Definitions)
            {
                var c = CreateInstance<ModifierCardSO>();
                c.Apply(d);
                list.Add(c);
            }
            return list;
        }
    }
}
