using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>MatchStateController wants a painter command source; in this mode nobody plays the painter and CatsRound owns pause and restart.</summary>
    public class CatMatchInput : MonoBehaviour, IPainterCommandSource { public PainterCommands Read() => default; }
}
