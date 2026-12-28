using UnityEngine;

namespace SixtyFun
{
    public enum RoomId { Hallway, Living, Kitchen, Bedroom, Bathroom, Outside, Study, Kids, Dining, Laundry, Gallery, Attic }
    public enum PestKind { Cat, Bird, Mouse }
    public enum DifficultyPreset { Chill, Chaotic, Nightmare }

    /// <summary>Small shared helpers (no reflection, no allocations in hot paths).</summary>
    public static class SfUtil
    {
        public static Transform FindDeep(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            if (layer < 0 || go == null) return;
            go.layer = layer;
            var t = go.transform;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i).gameObject, layer);
        }

        public static float Damp(float a, float b, float lambda, float dt) => Mathf.Lerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        public static Vector3 Damp(Vector3 a, Vector3 b, float lambda, float dt) => Vector3.Lerp(a, b, 1f - Mathf.Exp(-lambda * dt));
        public static Quaternion Damp(Quaternion a, Quaternion b, float lambda, float dt) => Quaternion.Slerp(a, b, 1f - Mathf.Exp(-lambda * dt));

        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        public static Color PestColor(PestKind k)
        {
            switch (k)
            {
                case PestKind.Cat: return new Color(0.95f, 0.55f, 0.16f);
                case PestKind.Bird: return new Color(0.25f, 0.48f, 1f);
                default: return new Color(1f, 0.31f, 0.71f);
            }
        }

        public static string RoomName(RoomId r)
        {
            switch (r)
            {
                case RoomId.Living: return "LIVING ROOM";
                case RoomId.Kitchen: return "KITCHEN";
                case RoomId.Bedroom: return "BEDROOM";
                case RoomId.Bathroom: return "BATHROOM";
                case RoomId.Hallway: return "HALLWAY";
                case RoomId.Study: return "STUDY";
                case RoomId.Kids: return "KIDS ROOM";
                default: return "OUTSIDE";
            }
        }

        public static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }

    public static class SfLayers
    {
        public const string ViewmodelName = "Viewmodel";
        public const string PestName = "Pest";
        static int _vm = -2, _pest = -2;
        public static int Viewmodel { get { if (_vm == -2) _vm = LayerMask.NameToLayer(ViewmodelName); return _vm < 0 ? 0 : _vm; } }
        public static int Pest { get { if (_pest == -2) _pest = LayerMask.NameToLayer(PestName); return _pest < 0 ? 0 : _pest; } }
        public static int ViewmodelMask => 1 << Viewmodel;
        public static int WorldMask => ~(1 << Viewmodel) & ~(1 << 2); // everything except viewmodel + IgnoreRaycast
    }
}
