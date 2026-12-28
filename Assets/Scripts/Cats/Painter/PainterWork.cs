using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>Chooses the next surface (most square metres per second, walking included) and works on it.</summary>
    public class PainterWork : MonoBehaviour
    {
        public PainterBody body;
        public RenovationZone Zone { get; private set; }
        /// <summary>True in the frame a surface became finished.</summary>
        public bool JustFinished { get; private set; }
        public bool Working { get; private set; }
        /// <summary>The face of the job he stands at; a room is one job with several walls.</summary>
        Panel face;
        public bool OnFloor => face != null ? face.floor : Zone != null && Zone.IsFloor;
        Vector3 stand, aim;
        float think, side, sfx, dropped;
        RenovationZone avoid;
        /// <summary>The surface under the roller: a point on it and where it looks.</summary>
        public bool Wall(out Vector3 at, out Vector3 normal)
        {
            at = aim; normal = face != null ? face.n : Zone != null ? Zone.Normal : Vector3.zero;
            return Zone != null && !OnFloor && normal.sqrMagnitude > 0.5f;
        }

        /// <summary>Where he is going to stand and which wall he will work on, known as soon as he has made up his mind.</summary>
        public bool Next(out Vector3 at, out Vector3 normal) { at = stand; normal = face != null ? face.n : Zone != null ? Zone.Normal : Vector3.zero; return Zone != null && !OnFloor && normal.sqrMagnitude > 0.5f; }

        MatchStateController MS => MatchStateController.Instance;

        public void Reset() { Zone = avoid = null; think = 0f; Working = JustFinished = false; }
        /// <summary>Cannot get there: try something else for a while.</summary>
        public void GiveUp() { avoid = Zone; dropped = Time.time + 8f; Zone = null; }

        static float Seconds(RenovationZone z)
        {
            var b = MatchStateController.Balance;
            return (z.IsFloor ? b.simpleFloorSeconds : b.simpleWallSeconds) * Mathf.Max(0.05f, 1f - z.Clean);
        }

        float Score(RenovationZone z)
        {
            if (z != null && z.room == RoomId.Bathroom && Revenge.Instance != null && Revenge.Instance.Up) return -1f;
            if (z == null || z.Clean > 0.985f || (z == avoid && Time.time < dropped)) return -1f;
            Vector3 c = z.IsFloor ? z.WorldBounds.center : z.WorldBounds.center + z.Normal;
            return (1f - z.Clean) * z.weight / (Vector3.Distance(transform.position, c) * 1.25f / CatsConfig.I.walkSpeed + Seconds(z) + 0.8f);
        }

        void Choose()
        {
            if (Zone != null && Zone.Clean < 0.985f && Mischief.On && Mischief.Instance.Taken) return;          // somebody lies on his paper: he goes there and nowhere else
            RenovationZone best = null; float bs = 0f;
            foreach (var z in MS.Zones) { float s = Score(z); if (s > bs) { bs = s; best = z; } }
            if (Zone != null && Zone.Clean < 0.985f && bs < Score(Zone) * 1.4f) return;      // finish what you started
            Zone = best;
            if (Zone != null) Stand();
        }

        void Stand()
        {
            var b = Zone.WorldBounds; face = Wreckage.Focus(Zone);
            if (OnFloor)
            {
                Vector3 me = transform.position; aim = b.center; aim.y = b.max.y;
                stand = new Vector3(Mathf.Clamp(me.x, b.min.x + 0.5f, b.max.x - 0.5f), aim.y, Mathf.Clamp(me.z, b.min.z + 0.5f, b.max.z - 0.5f));
                stand = Vector3.Lerp(stand, aim, 0.45f);
                if (body.Sample(stand, 1.25f, out var sampled)) stand = sampled;
            }
            else
            {
                Vector3 normal = face != null ? face.n : Zone.Normal, right = Vector3.Cross(Vector3.up, normal);
                float half = Mathf.Max(0f, (face != null ? face.size.x : Zone.transform.lossyScale.x) * 0.5f - 0.5f), best = float.MaxValue;
                Vector3 c = face != null ? face.Centre : b.center; c.y = face != null ? face.origin.y : b.min.y;
                // furniture stands along the walls: take the spot where he can get closest to the wallpaper
                for (int i = -4; i <= 4; i++)
                {
                    Vector3 p = c + right * (half * i / 4f) + normal * 0.72f;
                    if (!body.Sample(p, 1.2f, out var on)) continue;
                    float s = Vector3.Distance(on, p) * 3f + Vector3.Distance(on, transform.position) * 0.35f;
                    if (s < best) { best = s; stand = on; aim = c + right * Vector3.Dot(on - c, right); }
                }
                if (best == float.MaxValue) { stand = c + normal; aim = c; }
                aim.y = c.y + 1.3f;
            }
        }

        /// <summary>One frame of honest labour. False = everything is done.</summary>
        public bool Tick(float dt, float speed, bool hasRoller, float rate = 1f)
        {
            JustFinished = false; Working = false;
            think -= dt;
            if (think <= 0f || Zone == null) { think = 0.5f; Choose(); }
            if (Zone == null) { body.Stop(); body.Hold(hasRoller ? Tool.Roller : Tool.None); body.Locomotion(); return false; }
            bool floor = OnFloor, paper = !floor;
            body.Hold(!hasRoller ? Tool.None : floor ? Tool.Mop : Tool.Roller);
            if (!body.MoveTo(stand, speed, 0.35f))
            {
                body.Locomotion(Mischief.On && Mischief.Instance.Stage > 0 ? "Stomp" : "Hurry");
                if (body.Stuck) { body.ClearStuck(); GiveUp(); }
                return true;
            }
            if (!hasRoller) return true;
            Working = true;
            if (floor)
            {
                // strolls over the floor while mopping
                side += dt;
                Vector3 p = aim + new Vector3(Mathf.Sin(side * 1.1f) * Zone.WorldBounds.extents.x * 0.5f, 0f, Mathf.Cos(side * 0.8f) * Zone.WorldBounds.extents.z * 0.4f);
                body.FaceTo(p, 200f);
                body.Clips.Play("Mop", 0.15f, 1.2f * rate);
            }
            else { body.FaceTo(aim); body.Clips.Play(paper ? "Wallpaper" : "RollWall", 0.15f, 1.2f * rate); }
            float before = Zone.Clean;
            Zone.ApplyWork(dt, rate);
            Zone.LastWorkPoint = aim; Zone.LastWorkTime = Time.time;
            sfx -= dt;
            if (sfx <= 0f) { sfx = 0.5f; AudioManager.Play(floor ? Sfx.MopSlosh : paper ? Sfx.BrushSweep : Sfx.RollerSquelch, transform.position, 0.9f); }
            if (Zone.Clean >= 0.999f && before < 0.999f) { JustFinished = true; Zone = null; think = 0f; }
            return true;
        }
    }
}
