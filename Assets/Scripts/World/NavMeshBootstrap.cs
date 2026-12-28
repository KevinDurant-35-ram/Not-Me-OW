using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace SixtyFun
{
    /// <summary>
    /// Bakes the pest NavMesh at load (&lt;50ms for this apartment) with a custom small-agent profile (r=0.1m) so the Mouse can hug
    /// baseboards and the Cat can squeeze past furniture. Runtime baking keeps the scene builder idempotent and the NavMesh
    /// always in sync with procedurally placed props.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class NavMeshBootstrap : MonoBehaviour
    {
        public const int PestAgentTypeId = 671924; // Apartment Pest in NavMeshAreas.asset
        public static bool Baked { get; private set; }
        public NavMeshSurface surface;
        public float bakeMs;

        void Awake()
        {
            if (surface == null) surface = GetComponent<NavMeshSurface>();
            if (surface == null) surface = gameObject.AddComponent<NavMeshSurface>();
            surface.agentTypeID = PestAgentTypeId;
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            int exclude = (1 << SfLayers.Pest) | (1 << SfLayers.Viewmodel) | (1 << 2);
            surface.layerMask = ~exclude;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.04f;
            float t0 = Time.realtimeSinceStartup;
            surface.BuildNavMesh();
            bakeMs = (Time.realtimeSinceStartup - t0) * 1000f;
            Baked = surface.navMeshData != null;
        }
    }
}
