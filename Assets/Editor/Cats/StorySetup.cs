using System.Collections.Generic;
using System.Linq;
using SixtyFun.Cats;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    /// <summary>Collects the models of stage 5 and the bones of the actors at rest into Resources/Story/StoryKit.asset. Safe to run again; needed after a character has been imported anew.</summary>
    public static class StorySetup
    {
        [MenuItem("Tools/60s of Fun/Cats/Story - Collect Kit", priority = 107)]
        public static void Go()
        {
            const string At = "Assets/Resources/Story/StoryKit.asset", M = "Assets/Art/Models/RetroFlatA/"; var k = AssetDatabase.LoadAssetAtPath<StoryKit>(At); if (k == null) { k = ScriptableObject.CreateInstance<StoryKit>(); AssetDatabase.CreateAsset(k, At); }
            GameObject G(string p) { var g = AssetDatabase.LoadAssetAtPath<GameObject>(M + p + ".fbx"); if (g == null) Debug.LogError("[Story] missing " + p); return g; }
            k.home = G("Story/SM_Story_CatHome"); k.mat = G("Story/SM_Story_CatMat"); k.bowl = G("Story/SM_Story_CatBowl"); k.spoon = G("Story/SM_Story_Spoon"); k.van = G("Exterior/SM_Exterior_Van"); k.window = G("Kit/Kit_Window_Sash"); k.bucket = G("Shared/SM_Shared_PaintBucket_M"); k.roll = G("Shared/SM_Shared_WallpaperRoll_A"); k.hat = G("Shared/SM_Shared_NewspaperHat"); k.rag = G("Mischief/SM_Mischief_Rag"); k.sheet = G("Shared/SM_Shared_Newspaper_Sheet");
            k.toon = k.hat.GetComponentInChildren<Renderer>().sharedMaterial; k.rigs = new[] { "CatGinger", "CatTuxedo", "Painter" }.Select(Rig).ToArray();
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Story" }))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)); if (t.alphaIsTransparency && t.wrapMode == TextureWrapMode.Clamp && t.npotScale == TextureImporterNPOTScale.ToLarger) continue; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.npotScale = TextureImporterNPOTScale.ToLarger; t.mipmapEnabled = true; t.SaveAndReimport();
            }
            EditorUtility.SetDirty(k); AssetDatabase.SaveAssets(); Debug.Log("[Story] kit ready");
        }

        static StoryKit.Rig Rig(string name)
        {
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/" + name + ".fbx").GetComponentsInChildren<SkinnedMeshRenderer>().First(x => x.name.EndsWith("_Body")); var top = skin.transform.root; var bones = new List<string>(); var pos = new List<Vector3>(); var rot = new List<Quaternion>();
            for (int i = 0; i < skin.bones.Length; i++) { var m = top.worldToLocalMatrix * skin.transform.localToWorldMatrix * skin.sharedMesh.bindposes[i].inverse; bones.Add(skin.bones[i].name); pos.Add(m.GetColumn(3)); rot.Add(m.rotation); }
            return new StoryKit.Rig { name = name, bones = bones.ToArray(), pos = pos.ToArray(), rot = rot.ToArray() };
        }
    }
}
