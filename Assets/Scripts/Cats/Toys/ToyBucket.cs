using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Paint bucket. From the floor: a slippery puddle. Pushed off furniture onto the painter: a new hat.</summary>
    [DefaultExecutionOrder(420)]
    public class ToyBucket : CatToy
    {
        public bool galleryDrop;
        public Vector3 dropTarget;
        KnockablePaintBucket bucket;
        Rigidbody rb;
        PlayerCat by; PropChain chain;
        float until;
        bool flying, high, onHead, lob;
        Transform home; Vector3 homePos; Quaternion homeRot; Vector3 homeScale;
        Collider col; RigidbodyInterpolation smooth;

        public override string Verb => galleryDrop ? "Сбросить ведро" : high ? "Столкнуть" : "Опрокинуть";
        public override string Clip => galleryDrop || high ? "Nudge" : "Swipe";
        public bool High => high && !bucket.Spilled && !flying;
        public override Vector3 Point => transform.position + Vector3.up * 0.16f;

        void Awake()
        {
            bucket = GetComponent<KnockablePaintBucket>(); rb = GetComponent<Rigidbody>(); col = GetComponent<Collider>(); smooth = rb.interpolation;
            home = transform.parent; homePos = transform.position; homeRot = transform.rotation; homeScale = transform.localScale;
            high = homePos.y > 0.6f; reach = high ? 0.95f : 0.9f;
        }

        public override bool CanUse(PlayerCat cat) => !bucket.Spilled && !flying && !onHead;

        public override void Use(PlayerCat cat)
        {
            if (!CanUse(cat)) return;
            by = cat; flying = true; until = Time.time + 3f;
            if (galleryDrop)
            {
                ReleaseFromGallery();
                Noise(cat);
                return;
            }
            Vector3 dir = transform.position - cat.transform.position; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : cat.transform.forward;
            // paws aim for you: with the painter just below, the bucket goes his way
            var p = Painter;
            if (high && p != null)
            {
                Vector3 to = p.transform.position - transform.position; to.y = 0f;
                if (to.magnitude < 2.6f)
                {
                    // a cartoon lob: up, over and down on the newspaper hat
                    float g = -Physics.gravity.y, top = p.HeadPoint.y + 0.55f, rise = Mathf.Max(0.1f, top - transform.position.y);
                    float T = Mathf.Sqrt(2f * rise / g) + Mathf.Sqrt(2f * 0.45f / g);
                    lob = true; rb.isKinematic = false;
                    rb.linearVelocity = (to + p.body.Velocity * T * 0.8f) / T + Vector3.up * Mathf.Sqrt(2f * rise * g);
                    rb.angularVelocity = Vector3.zero;
                    AudioManager.Play(Sfx.Boing, transform.position, 0.7f);
                    Noise(cat); return;
                }
            }
            bucket.Knock(dir * (high ? 4f : 3.4f) + Vector3.up * 1f);
            Noise(cat);
        }

        /// <summary>Hit by a falling thing: the cat who started the chain answers for the paint too.</summary>
        public void Topple(PropChain c, Vector3 dir)
        {
            if (c == null || galleryDrop || !CanUse(c.By)) return;
            by = c.By; chain = c; c.Join(); flying = true; until = Time.time + 3f;
            bucket.Knock(dir * 3.4f + Vector3.up);
        }

        /// <summary>The floor, not the bucket itself: otherwise the puddle hangs in the air and spoils nothing.</summary>
        Vector3 FloorUnder(Vector3 p)
        {
            bool was = col.enabled; col.enabled = false;
            Vector3 at = EmergentMessSystem.ProjectToFloor(p); col.enabled = was;
            return at;
        }

        /// <summary>Whose puddle is this? Asked by the painter's slip, so that two buckets never get mixed up.</summary>
        public static PlayerCat SpilledBy(Vector3 p)
        {
            foreach (var t in All)
            {
                if (!(t is ToyBucket b) || !b.bucket.Spilled || b.by == null) continue;
                Vector3 d = b.bucket.SpillPoint - p; if (Mathf.Abs(d.y) > 0.6f) continue;
                d.y = 0f; if (d.magnitude < 1.1f) return b.by;
            }
            return null;
        }

        void ReleaseFromGallery()
        {
            Vector3 origin = transform.position;
            Vector3 aim = dropTarget;
            float gravity = -Physics.gravity.y;
            const float lift = 1.05f;
            float TimeToHeight(float y) => (lift + Mathf.Sqrt(lift * lift + 2f * gravity * Mathf.Max(0.1f, origin.y - y))) / gravity;
            float landingTime = TimeToHeight(aim.y);
            var painter = Painter;
            if (painter != null && painter.CanBeGagged && Mathf.Abs(painter.transform.position.y - aim.y) < 0.45f)
            {
                Vector3 offset = painter.transform.position - aim; offset.y = 0f;
                if (offset.sqrMagnitude < 2.6f * 2.6f)
                {
                    // Height crossing happens before the bucket reaches the floor.
                    float headTime = TimeToHeight(painter.HeadPoint.y);
                    Vector3 predicted = painter.HeadPoint + painter.body.Velocity * headTime * 0.55f;
                    predicted.y = aim.y;
                    Vector3 natural = Vector3.Lerp(origin, aim, headTime / landingTime);
                    natural.y = aim.y;
                    Vector3 nudge = Vector3.ClampMagnitude(predicted - natural, 0.5f);
                    if (!Physics.Linecast(origin + Vector3.up * 0.20f, painter.HeadPoint,
                        SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore))
                        aim += nudge * (landingTime / headTime);
                }
            }
            Vector3 launch = aim - origin; launch.y = 0f;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = launch / landingTime + Vector3.up * lift;
            rb.angularVelocity = Vector3.right * 1.25f;
            AudioManager.Play(Sfx.Thud, origin, 0.92f, 1.12f);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!galleryDrop || !flying || bucket.Spilled) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint contact = collision.GetContact(i);
                if (contact.normal.y < 0.55f) continue;
                // The shelf contact at release is not an impact.
                if (Time.time > until - 2.80f || contact.point.y < homePos.y - 0.35f)
                {
                    flying = false;
                    bucket.SpillAt(contact.point);
                    RuinFloor(contact.point);
                    return;
                }
            }
        }

        void Noise(PlayerCat cat)
        {
            if (cat != null) CatsBus.Commit(transform.position, cat);
            CatsBus.Hear(transform.position, CatsConfig.I.hearKnock, Cats.Noise.Knock, cat);
        }

        void Update()
        {
            if (onHead)
            {
                var p = Painter;
                if (p == null || p.CurrentGag != Gag.Bucket) PopOff();
                return;
            }
            if (!flying) return;
            if (chain != null && !bucket.Spilled && Vector3.Angle(transform.up, Vector3.up) > 40f) bucket.SpillAt(FloorUnder(transform.position + transform.up * 0.35f));
            var h = Painter;
            if (h != null && high && !bucket.Spilled && h.CanBeGagged
                && (!galleryDrop || Mathf.Abs(h.transform.position.y - dropTarget.y) < 0.45f))
            {
                Vector3 d = transform.position - h.HeadPoint;
                if (d.y > (galleryDrop ? -0.25f : -0.75f) && d.y < (galleryDrop ? 0.30f : 0.90f)
                    && new Vector2(d.x, d.z).magnitude < (galleryDrop ? 0.55f : 0.75f)
                    && (!galleryDrop || !Physics.Linecast(transform.position, h.HeadPoint,
                        SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore)))
                { OnHead(h); return; }
            }
            if (lob && (transform.position.y < 0.35f || Time.time > until - 1.2f)) { lob = false; bucket.Spill(); }
            if (bucket.Spilled || Time.time > until)
            {
                flying = false;
                if (chain != null && bucket.Spilled && Painter != null)
                    foreach (var cat in CatsRound.Instance.cats) if (cat != by && cat.Dirty && Vector3.Distance(cat.transform.position, bucket.SpillPoint) < 1.6f) Painter.PaintedBy(cat, by);
                if (chain != null) { var c = chain; chain = null; c.Leave(bucket.Spilled ? bucket.SpillPoint : transform.position, bucket.Spilled); }
                if (bucket.Spilled) RuinFloor(bucket.SpillPoint);
                else if (galleryDrop && Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out var hit,
                    0.75f, SfLayers.WorldMask & ~(1 << SfLayers.Pest), QueryTriggerInteraction.Ignore))
                {
                    bucket.SpillAt(hit.point);
                    RuinFloor(hit.point);
                }
            }
        }

        void RuinFloor(Vector3 p)
        {
            foreach (var z in RenovationZone.All)
            {
                if (!z.IsFloor) continue;
                var b = z.WorldBounds;
                if (Mathf.Abs(p.y - b.max.y) > 0.24f) continue;
                if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
                if (by != null) by.Wreck(z, 2.2f);
                break;
            }
        }

        void OnHead(PainterBrain p)
        {
            onHead = true; flying = lob = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.isKinematic = true; col.enabled = false; rb.interpolation = RigidbodyInterpolation.None;      // a smoothed body ignores its parent and hangs in the air behind him
            transform.SetParent(p.HatBone, true);
            transform.localScale = homeScale * 1.75f;                        // cartoon size: down to the nose
            transform.position = p.HeadPoint + Vector3.up * 0.40f;
            transform.rotation = p.transform.rotation * Quaternion.Euler(180f, 0f, 8f); middle = transform.InverseTransformPoint(SfUtil.RendererBounds(gameObject).center);
            p.HatVisible(false);
            p.BecomeVictim(Gag.Bucket, by);
            JuiceVfxPool.Play(Vfx.BigSplat, p.HeadPoint, Quaternion.identity, bucket.paintColor, 0.9f);
            AudioManager.Play(Sfx.Bonk, p.HeadPoint); AudioManager.Play(Sfx.PaintSplat, p.HeadPoint);
            CatsFeel.Hit(p.HeadPoint, 0.5f, 0.08f);
        }

        Vector3 middle;
        /// <summary>He leans and sways under it: after his pose is final the middle of the bucket goes over the middle of his head, a little loose.</summary>
        void LateUpdate()
        {
            var p = Painter; if (!onHead || p == null) return; float loose = 5f * Mathf.Sin(Time.time * 9f);
            transform.rotation = p.transform.rotation * Quaternion.Euler(180f + 6f, 0f, 6f + loose); transform.position += p.body.Head.position + Vector3.up * 0.25f + p.transform.forward * 0.04f - transform.TransformPoint(middle);
        }

        void PopOff()
        {
            onHead = false; col.enabled = true;
            transform.SetParent(home, true); transform.localScale = homeScale; rb.interpolation = smooth;
            if (Painter != null) Painter.HatVisible(true);
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.up * 4f + Random.insideUnitSphere;
            AudioManager.Play(Sfx.Pop, transform.position, 1f, 0.8f);
            if (!galleryDrop) bucket.Spill();
            else
            {
                flying = true;
                until = Time.time + 3f;
            }
        }

        public override void ResetForRound(bool full)
        {
            onHead = flying = lob = false; col.enabled = true; by = null; chain = null; rb.interpolation = smooth;
            transform.SetParent(home, true);
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.isKinematic = true;
            transform.SetPositionAndRotation(homePos, homeRot);
            transform.localScale = homeScale;
            if (Painter != null) Painter.HatVisible(true);
        }
    }
}
