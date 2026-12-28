using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>A thing of the painter's once a cat has it: in the teeth, flying between friends, or on the floor. The roller (RollerLoot) and the thing of the shift (House/Trophy) are both this.</summary>
    [DefaultExecutionOrder(300)]                                      // after the cat's body and head have been posed, so it sits in the teeth
    public abstract class CatLoot : MonoBehaviour
    {
        public enum Where { InHand, Mouth, Air, Floor }
        public Where State { get; protected set; }
        public PlayerCat Holder { get; set; }
        public PlayerCat LastHolder { get; protected set; }
        public GameObject visual;
        public Vector3 Position => State == Where.Mouth && Holder != null ? Holder.Mid : transform.position;
        /// <summary>The cat runs at this share of its speed with it.</summary>
        public virtual float Pace => 0.93f;
        /// <summary>Icon and words of the chip of the cat that has it; the words are Russian originals.</summary>
        public abstract string Icon { get; }
        public abstract string HaveIt { get; }

        protected Vector3 vel; protected PlayerCat target; protected float heldFor, floorSince, airT; protected Transform socket;

        protected virtual void Take(PlayerCat c)
        {
            State = Where.Mouth; Holder = LastHolder = c; c.Paw.Loot = this; target = null; heldFor = 0f;
            socket = SfUtil.FindDeep(c.transform, "LootSocket"); visual.SetActive(true);
        }

        /// <summary>Toss to the friend when he is in range, otherwise forward.</summary>
        public void Throw(PlayerCat from)
        {
            PlayerCat friend = null;
            foreach (var c in CatsRound.Instance.cats)
                if (c != from && c.Free && Vector3.Distance(c.transform.position, from.transform.position) < CatsConfig.I.throwRange
                    && !Physics.Linecast(from.Mid + Vector3.up * 0.3f, c.Mid + Vector3.up * 0.3f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)) friend = c;
            Vector3 v;
            if (friend != null)
            {
                float t = Mathf.Clamp(Vector3.Distance(friend.transform.position, from.transform.position) / 11f, 0.28f, 0.8f);
                Vector3 to = friend.Mid + friend.Velocity * t * 0.8f - transform.position;
                v = to / t + Vector3.up * 4.9f * t; airT = t;
            }
            else { v = from.transform.forward * 6.5f + Vector3.up * 3f; airT = 9f; }
            Release(v);
            target = friend;
            AudioManager.Play(Sfx.Whoosh, transform.position, 0.8f, 1.2f);
        }

        public virtual void Release(Vector3 v)
        {
            if (State != Where.Mouth) return;
            if (Holder != null) { Holder.Paw.Loot = null; Holder = null; }
            State = Where.Air; vel = v; target = null; airT = 9f;
        }

        /// <summary>Nobody has it any more and nothing of it is left on the holder.</summary>
        protected void Forget() { if (Holder != null) Holder.Paw.Loot = null; Holder = target = null; }

        protected virtual void Hang() => transform.SetPositionAndRotation(socket.position, Quaternion.AngleAxis(Holder.Motion.Sway * 1.4f, Holder.transform.forward) * Holder.transform.rotation * Quaternion.Euler(0f, 90f, 90f));
        protected virtual void Carried(float dt) { }
        /// <summary>On the floor: who may pick it up again, and how.</summary>
        protected virtual void Lies(float dt) { }

        protected virtual void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            switch (State)
            {
                case Where.Mouth:
                    if (Holder == null) { State = Where.Floor; break; }
                    Hang(); heldFor += dt; Carried(dt);
                    break;
                case Where.Air:
                    airT -= dt;
                    vel += Vector3.down * 9.8f * dt;
                    Vector3 step = vel * dt;
                    int mask = SfLayers.WorldMask & ~(1 << SfLayers.Pest);
                    if (Physics.SphereCast(transform.position, 0.08f, step.normalized, out var hit, step.magnitude + 0.02f, mask, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.normal.y > 0.6f) { Land(hit.point); break; }
                        vel = Vector3.Reflect(vel, hit.normal) * 0.35f;
                    }
                    else transform.position += step;
                    transform.Rotate(0f, 0f, 900f * dt, Space.Self);
                    foreach (var c in CatsRound.Instance.cats)
                        if (c != LastHolder && c.Free && !c.Innocent && Vector3.Distance(c.Mid, transform.position) < (c == target ? 0.85f : 0.5f))
                        {
                            var from = LastHolder;
                            Take(c);
                            c.Act("Catch", 3, null, 0.22f, 1.4f);
                            if (from != null) CatsBus.Do(Feat.Passed, from);
                            CatsBus.Say(c.Mid + Vector3.up * 0.5f, "ПЕРЕХВАТ!", c.color);
                            AudioManager.Play(Sfx.Pop, c.transform.position, 1f, 1.1f);
                            break;
                        }
                    if (State == Where.Air && transform.position.y < 0f) Land(new Vector3(transform.position.x, 0f, transform.position.z));
                    break;
                case Where.Floor:
                    floorSince += dt; Lies(dt);
                    break;
            }
        }

        protected virtual void Land(Vector3 p)
        {
            State = Where.Floor; floorSince = 0f; LastHolder = null;
            transform.SetPositionAndRotation(p + Vector3.up * 0.06f, Quaternion.Euler(0f, Random.Range(0f, 360f), 90f));
            AudioManager.Play(Sfx.Thud, p, 0.6f, 1.5f);
        }
    }
}
