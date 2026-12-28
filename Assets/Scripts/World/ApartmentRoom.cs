using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SixtyFun
{
    /// <summary>Room volume used for "which room is the Painter in", pest play-calling and diegetic pings.</summary>
    public class ApartmentRoom : MonoBehaviour
    {
        public RoomId id;
        public Vector3 size = new Vector3(4, 3.1f, 4);
        public Transform flyPoint;     // bird cruise point
        public Transform archPoint;    // doorway into the hallway - or into <see cref="via"/> (bird routing)
        public RoomId via = RoomId.Hallway;   // the room this one opens into (v6 rooms off other rooms)
        public static readonly List<ApartmentRoom> All = new List<ApartmentRoom>();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public bool Contains(Vector3 p)
        {
            var local = p - transform.position;
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f && local.y >= -0.5f && local.y <= size.y + 0.5f;
        }

        public static RoomId Locate(Vector3 p)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].Contains(p)) return All[i].id;
            return RoomId.Outside;
        }

        public static ApartmentRoom Get(RoomId id)
        {
            for (int i = 0; i < All.Count; i++) if (All[i].id == id) return All[i];
            return null;
        }
    }
}
