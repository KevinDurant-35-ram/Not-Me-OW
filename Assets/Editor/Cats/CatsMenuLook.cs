using System.Linq;
using SixtyFun.Cats;
using SixtyFun.Cats.Menu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>Puts the light of the game into the menu scene: one object, "MenuLook", with the painter's lamp. Nothing else in the scene is touched. Safe to run again; a lamp moved by hand stays where it is.</summary>
    public static class CatsMenuLook
    {
        const string Lamp = "Assets/Art/Models/RetroFlatA/Shared/SM_Shared_WorkLamp.fbx";

        [MenuItem("Tools/60s of Fun/Cats/Style - Set Up Menu Look", priority = 164)]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; string back = EditorSceneManager.GetActiveScene().path;
            var scene = back == SixtySecondsPrototypeBuilder.CatsMenuScenePath ? EditorSceneManager.GetActiveScene() : EditorSceneManager.OpenScene(SixtySecondsPrototypeBuilder.CatsMenuScenePath);
            var root = GameObject.Find("MenuLook"); if (root == null) root = new GameObject("MenuLook"); var look = root.GetComponent<MenuLook>(); if (look == null) look = root.AddComponent<MenuLook>();
            look.data = AssetDatabase.LoadAssetAtPath<HouseLookData>("Assets/Data/Cats/HouseLook.asset"); look.sun = GameObject.Find("Sun")?.GetComponent<Light>(); look.fill = GameObject.Find("Fill")?.GetComponent<Light>(); look.volume = Object.FindAnyObjectByType<Volume>(); look.backdrop = GameObject.Find("SunsetBackdrop")?.GetComponent<Renderer>();
            var t = root.transform.Find("WorkLamp_Menu");
            if (t == null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Lamp), root.transform); go.name = "WorkLamp_Menu"; t = go.transform; Vector3 at = new Vector3(1.42f, -0.45f, -2.85f), to = new Vector3(2.15f, 0f, 0f) - at; to.y = 0f; t.SetPositionAndRotation(at, Quaternion.LookRotation(to)); t.localScale = Vector3.one * 1.25f; foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }
            var b = t.Find("Beam"); if (b == null) { b = new GameObject("Beam").transform; b.SetParent(t, false); b.localPosition = new Vector3(0f, 0.27f, 0.135f); b.localRotation = Quaternion.Euler(-22f, 0f, 0f); }
            var l = b.GetComponent<Light>(); if (l == null) l = b.gameObject.AddComponent<Light>(); var ex = b.GetComponent<UniversalAdditionalLightData>(); if (ex == null) ex = b.gameObject.AddComponent<UniversalAdditionalLightData>();
            l.type = LightType.Spot; l.spotAngle = 96f; l.innerSpotAngle = 60f; l.range = 9f; l.intensity = look.beamPower; l.color = new Color(1f, 0.83f, 0.63f); l.shadows = LightShadows.Soft; l.shadowNearPlane = 0.2f; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f;
            var so = new SerializedObject(ex); so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh; so.ApplyModifiedPropertiesWithoutUndo(); look.beam = l;
            // the bulb of a lamp that is on
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in r.sharedMaterials.Where(m => m != null && m.name.EndsWith("__emit"))) Debug.Log("[Menu look] bulb " + r.name + " " + m.name);
            EditorUtility.SetDirty(look); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); if (back != "" && back != scene.path) EditorSceneManager.OpenScene(back); Debug.Log("[Look] ready, menu");
        }
    }
}
