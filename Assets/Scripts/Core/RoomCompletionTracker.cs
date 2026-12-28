using System.Collections.Generic;
using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v7.5 territory payoff: the flat reads as 7 rooms, not 15 disconnected walls. The first time in a shift that every
    /// zone of a room which started dirty hits 100%, the room is celebrated: "LIVING ROOM DONE!", confetti + chime at the
    /// room, and a small hustle (speed) reward. Lives on the MatchState object (added by MatchStateController).
    /// </summary>
    public class RoomCompletionTracker : MonoBehaviour, IRoundResettable
    {
        public const float BonusBoostSeconds = 2.5f, BonusBoostMultiplier = 1.15f;

        public static RoomCompletionTracker Instance { get; private set; }
        public int RoomsCompleted => celebrated.Count;
        public RoomId LastRoom { get; private set; } = RoomId.Outside;
        public int Celebrations { get; private set; }
        public bool IsEligible(RoomId r) => eligible.Contains(r);
        public bool IsCelebrated(RoomId r) => celebrated.Contains(r);

        readonly HashSet<RoomId> eligible = new HashSet<RoomId>();
        readonly HashSet<RoomId> celebrated = new HashSet<RoomId>();
        bool armed;
        float pollT;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Start() { MatchStateController.Instance?.RegisterResettable(this); }

        public void ResetForRound(bool full)
        {
            eligible.Clear();
            celebrated.Clear();
            armed = false;
            pollT = 0f;
        }

        void Update()
        {
            var ms = MatchStateController.Instance;
            if (ms == null || !ms.IsPlaying) return;
            if (!armed)
            {
                // a room only counts if it actually had work to do at the start of the shift
                foreach (var z in ms.Zones) if (z != null && !z.IsFinished) eligible.Add(z.room);
                armed = true;
                return;
            }
            pollT -= Time.deltaTime;
            if (pollT > 0f) return;
            pollT = 0.15f;
            foreach (var room in eligible)
            {
                if (celebrated.Contains(room)) continue;
                bool done = true;
                foreach (var z in ms.Zones) if (z != null && z.room == room && !z.IsFinished) { done = false; break; }
                if (done) { Celebrate(ms, room); break; }   // one beat per poll keeps simultaneous finishes readable
            }
        }

        void Celebrate(MatchStateController ms, RoomId room)
        {
            celebrated.Add(room);
            LastRoom = room;
            Celebrations++;
            var r = ApartmentRoom.Get(room);
            Vector3 at = r != null ? r.transform.position + Vector3.up * 1.4f : ms.painter != null ? ms.painter.transform.position + Vector3.up * 1.6f : Vector3.zero;
            GameEventBus.Banner(SfUtil.RoomName(room) + " DONE!", VintageUiStyleSheet.Mint, 1.2f);
            JuiceVfxPool.Play(Vfx.Confetti, at);
            AudioManager.Play(Sfx.ChimeComplete, null, 1f, 1.08f, true);
            FeelDirector.Popup(at + Vector3.up * 0.3f, "ROOM DONE!", VintageUiStyleSheet.Mint, 1.4f);
            if (ms.painter != null) ms.painter.GrantSpeedBoost(BonusBoostSeconds, BonusBoostMultiplier);   // hustle bonus
            GameEventBus.Publish(new RoomCompletedEvent { room = room, position = at });
        }
    }
}
