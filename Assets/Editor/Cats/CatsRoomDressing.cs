using System.Linq;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The job in progress: one work station per room and the furniture under covers. Repeatable: everything it makes lives under one object that is rebuilt.
    /// Nothing here has a collider, so cat routes, jump heights and the painter's NavMesh stay as they were. Hand-placed things are not touched.
    /// </summary>
    public static class CatsRoomDressing
    {
        const string Root = "RenovationDressing", Models = "Assets/Art/Models/RetroFlatA/Shared/SM_Shared_";

        const float Up = 3.05f, Lie = 0.014f;      // the room floors of Wreckage lie at 0.010

        [MenuItem("Tools/60s of Fun/Cats/Polish - Dress Rooms", priority = 143)]
        public static void All()
        {
            if (!Living()) return;
            // stage 1, stripping: scraper, knives, newspaper for the old paper
            var t = Begin("Dining");
            Put(t, "DropCloth_Floor", -2.15f, 0.012f, 4.02f, 0f, 0.72f); Put(t, "Scraper", -1.95f, 0.045f, 4.1f, 50f); Put(t, "PuttyKnife", -1.75f, 0.045f, 3.95f, 20f); Put(t, "Newspaper_Sheet", -2.95f, Lie, 3.65f, 25f); Put(t, "Newspaper_Sheet", 1.55f, Lie, 4.25f, -12f);
            t = Begin("Study");
            Put(t, "DropCloth_Floor", 5.93f, Up + 0.012f, 2.35f, 90f, 0.72f); Put(t, "Scraper", 5.85f, Up + 0.045f, 2.1f, 130f); Put(t, "PuttyKnife", 6.05f, Up + 0.045f, 2.45f, 70f); Put(t, "Newspaper_Sheet", 6.0f, Up + Lie, 3.45f, 80f); Put(t, "CordReel", 5.75f, Up + 0.01f, 1.2f, 30f);
            // stage 2, patching: filler knife, tape, brush, and lunch
            t = Begin("Kitchen");
            Put(t, "DropCloth_Floor", 7.0f, 0.012f, 0.4f, 0f, 0.68f); Put(t, "PuttyKnife", 6.85f, 0.045f, 0.45f, 35f); Put(t, "Brush_Flat", 7.15f, 0.045f, 0.3f, 110f); Put(t, "MaskingTape", 7.4f, 0.035f, 0.55f, 15f);
            Put(t, "Newspaper_Sheet", 8.65f, Lie, 0.35f, 8f); Put(t, "LunchBox", 9.05f, 0.012f, 0.1f, 200f); Put(t, "Thermos", 8.75f, 0.012f, 0.05f, 0f);
            t = Begin("Kids");
            Put(t, "DropCloth_Floor", -1.95f, Up + 0.012f, 2.55f, 90f, 0.72f); Put(t, "PuttyKnife", -1.95f, Up + 0.045f, 2.35f, 100f); Put(t, "MaskingTape", -2.1f, Up + 0.035f, 3.0f, 60f); Put(t, "Newspaper_Sheet", -1.85f, Up + Lie, 1.65f, 85f);
            // stage 3, papering: the next strip under the wall, rolls and brush
            t = Begin("Bedroom");
            Put(t, "DropCloth_Floor", -6.03f, Up + 0.012f, 2.65f, 90f, 0.72f); Put(t, "WallpaperStrip_Floor", -6.0f, Up + 0.052f, 2.6f, 3f, 0.62f); Put(t, "PasteBrush", -6.35f, Up + 0.05f, 2.2f, 40f); Put(t, "WallpaperRoll_A", -5.85f, Up + 0.012f, 1.75f, 80f); Put(t, "WallpaperRoll_B", -5.98f, Up + 0.012f, 1.62f, 95f);
            // rooms where only the floor was worked on
            t = Begin("Hall");
            Put(t, "Newspaper_Sheet", -4.4f, Lie, -0.65f, 5f); Put(t, "Newspaper_Sheet", -3.6f, Lie, -0.7f, -14f); Put(t, "Newspaper_Sheet", 6.9f, Lie, -0.65f, 10f); Put(t, "WallpaperRoll_B", 8.25f, 0.012f, -0.55f, 8f); Put(t, "WallpaperRoll_A", 8.3f, 0.012f, -0.72f, -4f); Put(t, "WallpaperRoll_B", 8.28f, 0.11f, -0.63f, 2f); Put(t, "Scraper", 6.8f, 0.03f, -0.7f, 60f);
            t = Begin("Laundry"); Put(t, "Newspaper_Sheet", 5.85f, Lie, -2.75f, 12f); Put(t, "Brush_Flat", 5.8f, 0.03f, -2.7f, 65f); Put(t, "MaskingTape", 6.2f, 0.012f, -2.65f, 20f);
            t = Begin("Bath"); Put(t, "Newspaper_Sheet", 5.0f, Up + Lie, -2.75f, -8f); Put(t, "PuttyKnife", 5.0f, Up + 0.03f, -2.7f, 40f); Put(t, "MaskingTape", 4.45f, Up + 0.012f, -2.65f, 0f);
            // the hall is the longest pair of walls in the house; now that they can be torn it weighs like a big wall, not like a strip of floor
            var hall = Object.FindObjectsByType<RenovationZone>(FindObjectsSortMode.None).First(z => z.zoneId == "Hall_Loop"); hall.weight = 18f; EditorUtility.SetDirty(hall);
            End();
        }

        static bool Living()
        {
            var room = Begin("Living");
            if (room == null) return false;
            // protect
            Put(room, "DropCloth_Sofa", -7.0f, 0f, 3.95f, 180f); Put(room, "DropCloth_Armchair", -4.75f, 0f, 3.2f, -115f);
            Put(room, "DropCloth_Floor", -9.22f, 0.012f, 0.72f, 90f, 0.72f);
            Put(room, "Newspaper_Sheet", -8.35f, Lie, 0.42f, 12f); Put(room, "Newspaper_Sheet", -7.75f, 0.017f, 0.36f, -20f);
            // station: the next strip lies pasted under the wall, brush and tape at hand, two rolls wait by the ladder
            Put(room, "WallpaperStrip_Floor", -9.12f, 0.052f, 1.75f, 4f, 0.85f);
            Put(room, "PasteBrush", -9.45f, 0.125f, 2.56f, 60f); Put(room, "MaskingTape", -8.82f, 0.03f, 2.75f, 35f);
            Put(room, "WallpaperRoll_A", -9.45f, 0.012f, 3.3f, 84f); Put(room, "WallpaperRoll_B", -9.33f, 0.012f, 3.42f, 97f); Put(room, "WallpaperRoll_A", -9.39f, 0.107f, 3.36f, 90f);
            return true;
        }

        static Transform Begin(string room)
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Dressing] open RetroFlat A in edit mode"); return null; }
            var apartment = GameObject.Find("Apartment").transform; var root = apartment.Find(Root);
            if (root == null) { root = new GameObject(Root).transform; root.SetParent(apartment, false); }
            var old = root.Find(room); if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var t = new GameObject(room).transform; t.SetParent(root, false); return t;
        }

        static GameObject Put(Transform room, string model, float x, float y, float z, float yaw, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, room); go.name = model;
            go.transform.SetPositionAndRotation(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); go.transform.localScale = Vector3.one * scale;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var c in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(c.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        static void End() { EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); EditorSceneManager.SaveOpenScenes(); Debug.Log("[Dressing] saved"); }
    }
}
