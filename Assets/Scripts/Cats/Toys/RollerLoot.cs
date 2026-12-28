using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>The painter's roller once it has left his hand.</summary>
    [DefaultExecutionOrder(300)]
    public class RollerLoot : CatLoot, IRoundResettable
    {
        public static RollerLoot Instance { get; private set; }
        float dripT, nextSteal; bool dropped;
        public override string Icon => "roller";
        public override string HaveIt => "Валик у тебя";

        // ---- tied to a railing (ElasticHook)
        public bool Tied { get; private set; } public PlayerCat TiedBy { get; private set; } Transform grip;
        /// <summary>The loose end of the elastic: at the roller, or in his fist while he pulls.</summary>
        public Vector3 BandEnd => grip != null ? grip.position : transform.position;
        public void Tie(Vector3 at, PlayerCat c) { Forget(); Tied = true; TiedBy = c; grip = null; visual.SetActive(true); Land(at); }
        public void Grip(Transform hand) { grip = hand; visual.SetActive(false); }
        /// <summary>The elastic has it: out of his hand and away over the railing. A friend may catch it.</summary>
        public void Snap(Vector3 from, Vector3 v) { Untie(); LastHolder = null; transform.position = from; visual.SetActive(true); State = Where.Air; vel = v; target = null; airT = 9f; }
        void Untie() { Tied = false; TiedBy = null; grip = null; }

        PainterBrain Painter => CatsRound.Instance != null ? CatsRound.Instance.painter : null;
        /// <summary>Shift three: this is what the cats came for, so nobody spits it out.</summary>
        bool Wanted => CatsHouse.Hunts(Thing.Roller);

        void Awake() { Instance = this; visual.SetActive(false); }
        void Start() => MatchStateController.Instance?.RegisterResettable(this);
        void OnDestroy() { if (Instance == this) Instance = null; }
        public void ResetForRound(bool full) { Forget(); Untie(); LastHolder = null; State = Where.InHand; visual.SetActive(false); nextSteal = 0f; dropped = false; }

        public bool CanSteal(PlayerCat c)
        {
            var p = Painter;
            if (!CatsConfig.I.rollerTheft || State != Where.InHand || p == null || Time.time < nextSteal || !p.RollerExposed || CatsHouse.Has(Thing.Roller)) return false;
            Vector3 d = p.transform.position - c.transform.position; d.y = 0f;
            return d.magnitude < 1.45f && Mathf.Abs(c.transform.position.y - p.transform.position.y) < 0.45f && p.Target != c;
        }

        public void TryStealBy(PlayerCat c)
        {
            if (!CanSteal(c)) return;
            Take(c);
            Painter.RollerStolen(c);
            Mine(c);
        }

        void Mine(PlayerCat c)
        {
            CatsBus.Do(Feat.Stole, c);
            CatsBus.Say(c.Mid + Vector3.up * 0.5f, "МОЁ!", c.color);
            AudioManager.Play(Sfx.Pop, c.transform.position, 1f, 1.3f);
            CatsFeel.Hit(c.transform.position, 0.25f, 0.05f);
            c.Zoom();
        }

        /// <summary>He has let go of it himself: it lies here, whoever comes first has it.</summary>
        public void DropAt(Vector3 at) { if (State != Where.InHand) return; visual.SetActive(true); dropped = true; Land(at); }
        /// <summary>Picked up from the floor.</summary>
        public void Pick(PlayerCat c) { if (State != Where.Floor || !c.Free || c.Paw.Loot != null) return; bool first = dropped; dropped = false; Take(c); if (first) Mine(c); }

        /// <summary>Painter picks it up or takes it back.</summary>
        public void ReturnToHand()
        {
            Forget(); if (Tied) ElasticHook.Free(20f); Untie(); State = Where.InHand; visual.SetActive(false); nextSteal = Time.time + 5f;
            AudioManager.Play(Sfx.UiConfirm, transform.position, 0.7f);
        }

        protected override void Carried(float dt)
        {
            dripT -= dt;
            if (dripT <= 0f && Holder.Grounded && Holder.Velocity.magnitude > 1f)
            {
                dripT = 0.35f;
                EmergentMessSystem.Instance?.Splat(EmergentMessSystem.ProjectToFloor(Holder.transform.position), Vector3.up, new Color(0.5f, 0.88f, 0.75f), Random.Range(0.12f, 0.22f));
            }
            if (heldFor > CatsConfig.I.lootMaxSeconds && !Wanted) { CatsBus.Say(Holder.Mid + Vector3.up * 0.4f, "ТЬФУ!", Holder.color); Release(Vector3.up * 2f); }
        }

        protected override void Lies(float dt)
        {
            if (Wanted || Tied) return;                                        // then it has a prompt of its own (LootToy)
            foreach (var c in CatsRound.Instance.cats)
                if (floorSince > 0.7f && c.Free && !c.Innocent && c.Paw.Asking && Vector3.Distance(c.transform.position, transform.position) < 0.9f) { Take(c); break; }
        }
    }
}
