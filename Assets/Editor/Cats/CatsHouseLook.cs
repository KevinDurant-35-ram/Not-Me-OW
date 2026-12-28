using System.Collections.Generic;
using System.Linq;
using SixtyFun.Cats;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The look of the house, source of Assets/Data/Cats/HouseLook.asset and of the scene object "HouseLook" (Docs/Visual_Style_Guide.md). Safe to run again: it rewrites the numbers
    /// and rebuilds only what it made itself. A lamp that was moved by hand in the scene stays where it is.
    /// </summary>
    public static class CatsHouseLook
    {
        const string Asset = "Assets/Data/Cats/HouseLook.asset", Mats = "Assets/Art/Materials/RetroFlatA/", Lamp = "Assets/Art/Models/RetroFlatA/Shared/SM_Shared_WorkLamp.fbx", Root = "HouseLook", Art = "Assets/Art/Textures/Look/", Models = "Assets/Art/Models/RetroFlatA/", Papers = "Assets/Art/Models/Look/";
        static Color H(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        static Vector4 G(float r, float g, float b, float sat) => new Vector4(r, g, b, sat);
        /// <summary>One number for the zone he works on and for the same floor around it.</summary>
        static readonly Vector4 wood = G(1.25f, 1.05f, 0.88f, 0.85f), lino = G(0.33f, 0.35f, 0.39f, 0.8f), tile = G(0.45f, 0.40f, 0.35f, 0.4f), rose = G(0.36f, 0.32f, 0.42f, 0.7f), blue = G(0.80f, 0.81f, 0.90f, 0.72f);

        /// <summary>Sheets made by Tools/Textures/look_*.py. Scaled up to a power of two: Unity leaves any other size with mipmaps as raw RGBA32, four times the memory per pixel.</summary>
        static Texture2D Tex(string name, TextureWrapMode wrap = TextureWrapMode.Repeat, int max = 2048)
        {
            string p = Art + name + ".png"; var t = (TextureImporter)AssetImporter.GetAtPath(p); if (t == null) { Debug.LogWarning("[Look] no " + p); return null; }
            if (t.maxTextureSize != max || t.wrapMode != wrap || t.npotScale != TextureImporterNPOTScale.ToLarger || t.filterMode != FilterMode.Trilinear || t.anisoLevel != 8 || t.textureCompression != TextureImporterCompression.CompressedHQ) { t.maxTextureSize = max; t.wrapMode = wrap; t.npotScale = TextureImporterNPOTScale.ToLarger; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 8; t.mipmapEnabled = true; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        static HouseLookData.Room Room(RoomId id, Vector4 paper, Vector4 dado, Vector4 floor, string tornLo, string tornHi, string rawLo = "5A627C", string rawHi = "8A8E9C", string dustLo = "6C6672", string dustHi = "A09894") => new HouseLookData.Room
        {
            room = id, paper = paper, dado = dado, floor = floor, tornLo = H(tornLo), tornHi = H(tornHi), boardLo = H(id == RoomId.Living ? "5C4438" : "4E3A34"), boardHi = H(id == RoomId.Living ? "AE8867" : "967660"),
            rawLo = H(rawLo), rawHi = H(rawHi), dustLo = H(dustLo), dustHi = H(dustHi)
        };

        static void Fill(HouseLookData d)
        {
            d.sunAngles = new Vector3(30f, 212f, 0f); d.sunColor = H("86A6F0"); d.sunPower = 0.8f; d.sky = H("8EA2D0"); d.side = H("7F8EBA"); d.ground = H("7A749A"); d.window = new Color(1.05f, 1.05f, 1.12f); d.backdrop = Tex("T_Backdrop_Dusk", TextureWrapMode.Repeat, 4096);
            d.lamp = H("FFD3A0"); d.glow = 0.30f; d.glowNoLamp = 0.75f;
            d.ginger = new Color(1.30f, 1.16f, 1.10f); d.bordo = new Color(0.37f, 0.345f, 0.41f); d.painter = new Color(1.10f, 1.08f, 1.12f); d.painterRim = 1.7f; d.rim = H("D6E6FF"); d.rimPower = 1.8f; d.heroLift = 0.5f;
            d.props = G(0.90f, 0.90f, 0.94f, 0.88f); d.line = new Vector4(0.5f, 1f, 6f, 0.36f); d.calm = 0f; d.draught = 0.12f; d.sheet = G(0.34f, 0.35f, 0.41f, 1f); d.linen = G(0.26f, 0.32f, 0.42f, 1f); d.tablecloth = G(0.42f, 0.42f, 0.46f, 1f);
            d.exposure = 0.3f; d.contrast = 10f; d.saturation = 10f; d.bloom = 0.5f; d.vignette = 0.17f;
            d.nightSky = H("B4CAFF"); d.nightSide = H("7690D4"); d.nightGround = H("7888C4"); d.nightSun = H("9DB8FF"); d.nightSunPower = 2.2f; d.nightFill = 0.55f; d.nightExposure = 0.7f; d.nightRim = 3.5f; d.nightHeroLift = 1.7f;
            // Under its lamp a wall should end at L 32 to 45: darker than the ginger cat and the painter, lighter than Bordo
            d.rooms = new[]
            {
                Room(RoomId.Living, G(0.15f, 0.33f, 0.40f, 0.10f), G(0.80f, 0.90f, 1.05f, 0.7f), wood, "4A3048", "90647C"),
                Room(RoomId.Dining, G(0.29f, 0.18f, 0.20f, 0.5f), G(0.34f, 0.30f, 0.32f, 0.6f), wood, "1E3E34", "487260", "34504E", "587876", "544E58", "807874"),
                Room(RoomId.Kitchen, G(0.19f, 0.225f, 0.215f, 0.8f), G(0.26f, 0.27f, 0.28f, 0.6f), lino, "5E4A26", "8C7844", "3C4A3A", "64745C", "4E4C54", "766E6A"),
                Room(RoomId.Bedroom, G(0.30f, 0.21f, 0.26f, 0.8f), G(0.34f, 0.29f, 0.32f, 0.6f), rose, "242E56", "566694", "3C486E", "606E94", "544E5C", "80767A"),
                Room(RoomId.Kids, G(0.23f, 0.25f, 0.30f, 0.8f), G(0.26f, 0.25f, 0.26f, 0.6f), blue, "643C32", "94644E", "3E385A", "635A7C", "5C5768", "847C84"),
                Room(RoomId.Study, G(0.95f, 0.95f, 0.95f, 0.9f), G(0.7f, 0.7f, 0.7f, 0.7f), wood, "584830", "8C7850", "444A38", "6C7058", "544E50", "80786C"),
                Room(RoomId.Hallway, G(0.50f, 0.52f, 0.50f, 0.8f), G(0.8f, 0.85f, 0.95f, 0.45f), wood, "5E3A34", "9C6A58", "604A4C", "8A726E", "5E565C", "8C827C"),
                Room(RoomId.Laundry, G(0.28f, 0.28f, 0.30f, 0.5f), G(0.27f, 0.28f, 0.30f, 0.6f), tile, "1E3E50", "4C7488", "324E5C", "587884", "4C4A50", "726C6A"),
                Room(RoomId.Bathroom, G(0.26f, 0.29f, 0.27f, 0.8f), G(0.26f, 0.29f, 0.27f, 0.8f), tile, "623626", "94624C", "3C564E", "64827A", "4C4A50", "726C6A"),
            };
            var living = d.rooms[0]; living.under = Tex("T_Living_Under"); living.underSide = Tex("T_Living_UnderSide"); living.raw = Tex("T_Living_Raw"); living.underFloor = Tex("T_Living_UnderFloor"); living.rawFloor = Tex("T_Living_RawFloor");
            // the race track: sheets of 10 m, or five times the same joke on one wall
            var hall = d.rooms.First(r => r.room == RoomId.Hallway); hall.under = Tex("T_Hall_Under", TextureWrapMode.Repeat, 4096); hall.raw = Tex("T_Hall_Raw", TextureWrapMode.Repeat, 4096); hall.underFloor = Tex("T_Hall_UnderFloor", TextureWrapMode.Repeat, 4096); hall.rawFloor = Tex("T_Hall_RawFloor", TextureWrapMode.Repeat, 4096); hall.sheet = new Vector4(10f, 3.05f, 10f, 1.95f); hall.rawPanelling = true;
            // a table laid for guests who will not come
            Texture2D Big(string n) => Tex(n, TextureWrapMode.Repeat, 4096); var din = d.rooms.First(r => r.room == RoomId.Dining); din.under = Big("T_Dining_Under"); din.underSide = Big("T_Dining_UnderSide"); din.raw = Big("T_Dining_Raw"); din.rawSide = Big("T_Dining_RawSide"); din.underFloor = Big("T_Dining_UnderFloor"); din.rawFloor = Big("T_Dining_RawFloor"); din.sheet = new Vector4(7f, 3.05f, 6.5f, 4.9f);
            // soup and paste from one recipe
            var kit = d.rooms.First(r => r.room == RoomId.Kitchen); kit.under = Big("T_Kitchen_Under"); kit.underSide = Big("T_Kitchen_UnderSide"); kit.raw = Big("T_Kitchen_Raw"); kit.rawSide = Big("T_Kitchen_RawSide"); kit.underFloor = Big("T_Kitchen_UnderFloor"); kit.rawFloor = Big("T_Kitchen_RawFloor"); kit.sheet = new Vector4(7f, 3.05f, 6.5f, 4.9f);
            // he would love a nap
            var bed = d.rooms.First(r => r.room == RoomId.Bedroom); bed.under = Big("T_Bedroom_Under"); bed.underSide = Big("T_Bedroom_UnderSide"); bed.raw = Big("T_Bedroom_Raw"); bed.rawSide = Big("T_Bedroom_RawSide"); bed.underFloor = Big("T_Bedroom_UnderFloor"); bed.rawFloor = Big("T_Bedroom_RawFloor"); bed.sheet = new Vector4(5f, 3.05f, 4.5f, 4f);
            // the family with too many cats, and the contract with the small print
            foreach (var (id, n) in new[] { (RoomId.Kids, "Kids"), (RoomId.Study, "Study") })
            {
                var r = d.rooms.First(x => x.room == id); r.under = Big("T_" + n + "_Under"); r.underSide = Big("T_" + n + "_UnderSide"); r.raw = Big("T_" + n + "_Raw"); r.rawSide = Big("T_" + n + "_RawSide"); r.underFloor = Big("T_" + n + "_UnderFloor"); r.rawFloor = Big("T_" + n + "_RawFloor"); r.sheet = new Vector4(5f, 3.05f, 4.5f, 4f);
            }
            // what he hangs: a print as high as the wall, a frieze under the ceiling, and on every one of them a cat that got into the pattern (Tools/Textures/look_fresh.py)
            foreach (var (id, n) in new[] { (RoomId.Living, "Living"), (RoomId.Dining, "Dining"), (RoomId.Kitchen, "Kitchen"), (RoomId.Bedroom, "Bedroom"), (RoomId.Kids, "Kids"), (RoomId.Study, "Study"), (RoomId.Hallway, "Hall"), (RoomId.Laundry, "Laundry") }) d.rooms.First(x => x.room == id).fresh = Tex("T_" + n + "_Fresh");
            // the missing socks, and the fish under the tiles: no work wall, one long sheet that every wall reads from its own place
            foreach (var (id, n) in new[] { (RoomId.Laundry, "Laundry"), (RoomId.Bathroom, "Bathroom") })
            {
                var r = d.rooms.First(x => x.room == id); r.under = Big("T_" + n + "_Under"); r.raw = Big("T_" + n + "_Raw"); r.underFloor = Big("T_" + n + "_UnderFloor"); r.rawFloor = Big("T_" + n + "_RawFloor"); r.sheet = new Vector4(10f, 3.05f, 4.5f, 4f); r.rawPanelling = r.spread = true;
            }
        }

        /// <summary>Walls nobody can tear, ceilings, landings: the grade sits on the shared material and is read only by the new look.</summary>
        static readonly Dictionary<string, Vector4> Still = new Dictionary<string, Vector4>
        {
            { "MT_PaperB", G(0.15f, 0.33f, 0.40f, 0.10f) }, { "MT_WP_Living", G(0.15f, 0.33f, 0.40f, 0.10f) },            // the rolls and the strip on the floor are what he hangs here
            { "MT_CeilPlanks", G(0.80f, 0.98f, 1.25f, 0.55f) }, { "MT_Plaster", G(0.45f, 0.45f, 0.50f, 0.6f) }, { "MT_FreshPaint", G(0.45f, 0.45f, 0.50f, 0.6f) }, { "MT_WP_Gallery", G(0.32f, 0.36f, 0.42f, 0.6f) },
            { "MT_WP_Hall", G(0.50f, 0.52f, 0.50f, 0.8f) }, { "MT_WP_Dining", G(0.29f, 0.18f, 0.20f, 0.5f) }, { "MT_DA_Cream", G(0.42f, 0.40f, 0.42f, 0.6f) }, { "MT_DA_Walnut", G(0.8f, 0.85f, 0.95f, 0.45f) },
            { "MT_Parquet", wood }, { "MT_SmallTile", tile }, { "MT_Lino", lino }, { "MT_CarpetPink", rose }, { "MT_CarpetBlue", blue },
        };

        [MenuItem("Tools/60s of Fun/Cats/Style - Set Up House Look", priority = 162)]
        public static void SetUp()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Look] open the level in edit mode"); return; }
            var d = AssetDatabase.LoadAssetAtPath<HouseLookData>(Asset); if (d == null) { d = ScriptableObject.CreateInstance<HouseLookData>(); AssetDatabase.CreateAsset(d, Asset); }
            Fill(d); EditorUtility.SetDirty(d);
            foreach (var kv in Still) { var m = AssetDatabase.LoadAssetAtPath<Material>(Mats + kv.Key + ".mat"); if (m == null) { Debug.LogWarning("[Look] no " + kv.Key); continue; } if (m.GetVector("_Grade") != kv.Value) { m.SetVector("_Grade", kv.Value); EditorUtility.SetDirty(m); } }

            // the new light reads SSAO, so now it may be strong enough to ground things
            var ao = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset").rendererFeatures.First(f => f != null && f.name == "ScreenSpaceAmbientOcclusion"); var set = new SerializedObject(ao);
            set.FindProperty("m_Settings.Intensity").floatValue = 1.6f; set.FindProperty("m_Settings.Radius").floatValue = 0.22f; set.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.35f; set.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(ao);

            // thin ink lines need real samples (two are enough together with FXAA, four cost 1 ms more on a Radeon 780M); the players' cameras keep FXAA on top for torn edges, which are drawn inside a surface
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset"); if (rp.msaaSampleCount != 2) { rp.msaaSampleCount = 2; EditorUtility.SetDirty(rp); }

            var root = GameObject.Find(Root); if (root == null) root = new GameObject(Root); var look = root.GetComponent<HouseLook>(); if (look == null) look = root.AddComponent<HouseLook>(); look.data = d;
            var lights = new List<Light>(); var bulbs = new List<Renderer>();
            // on the owners' coffee table, of course
            Work(root.transform, "WorkLamp_Living", new Vector3(-7.34f, 0.462f, 2.92f), 242f, 34f, 82f, 9f, lights, bulbs);
            Alive(lights[0]);
            // one main lamp per room. The painter's lamp stands where the owners would hate it; where a room has a lamp of its own, that one does the work
            var rooms = new List<RoomId> { RoomId.Living }; Transform rt = root.transform;
            Work(rt, "WorkLamp_Kitchen", new Vector3(7.24f, 0.945f, 4.18f), 183f, 42f, 88f, 9f, lights, bulbs); Alive(lights[1]); rooms.Add(RoomId.Kitchen);              // on the stove
            Work(rt, "WorkLamp_Kids", new Vector3(-3.25f, 3.645f, 4.30f), 138f, 28f, 92f, 8f, lights, bulbs); Alive(lights[2]); rooms.Add(RoomId.Kids);                  // on the toy chest: the rocking horse gets a giant shadow
            Own(rt, "Lamp_Dining", new Vector3(0f, 3.52f, 2.55f), new Vector3(0f, 0f, 2.95f), 32f, 126f, 9f, "FFD3A0", lights); rooms.Add(RoomId.Dining);
            Own(rt, "Lamp_Bedroom", new Vector3(-7.72f, 4.02f, 4.20f), new Vector3(-5.5f, 3.6f, 2.0f), 20f, 112f, 8f, "FFC692", lights); rooms.Add(RoomId.Bedroom);
            Own(rt, "Lamp_Study", new Vector3(6.71f, 4.16f, 4.14f), new Vector3(5.4f, 3.6f, 2.0f), 22f, 112f, 8f, "FFDCA8", lights); rooms.Add(RoomId.Study);
            foreach (var (n, x) in new[] { ("Lamp_HallW", -6.4f), ("Lamp_HallMid", -0.5f), ("Lamp_HallE", 5.4f) }) 
            {
                var h = Prop(rt, n.Replace("Lamp_", "Lantern_"), Models + "Hall/SM_Hall_Lantern.fbx", new Vector3(x, 2.83f, -1.35f), 0f); if (h.GetComponent<ShyProp>() == null) h.AddComponent<ShyProp>(); bulbs.AddRange(h.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))));
                Own(rt, n, new Vector3(x, 2.33f, -1.355f), new Vector3(x, 0f, -1.355f), 12f, 142f, 7f, "FFD3A0", lights); rooms.Add(RoomId.Hallway);
            }
            Own(rt, "Lamp_Laundry", new Vector3(4.8f, 2.33f, -3.3f), new Vector3(4.8f, 0.9f, -4.7f), 13f, 150f, 6.5f, "FFE2BE", lights);        // the bare bulb: the washing throws its shadow on the wall behind it
            rooms.Add(RoomId.Laundry);
            Own(rt, "Lamp_Bathroom", new Vector3(5.60f, 4.95f, -3.85f), new Vector3(3.6f, 3.2f, -3.75f), 13f, 128f, 7f, "FFEBD0", lights); rooms.Add(RoomId.Bathroom);
            // nobody works here, but cats run through: a pendant like the ones downstairs, each with its own pool of light
            foreach (var (n, x, z, room) in new[] { ("GalleryW", -6.5f, -0.9f, RoomId.Gallery), ("GalleryMid", 0f, -0.9f, RoomId.Gallery), ("GalleryE", 6.5f, -0.9f, RoomId.Gallery), ("Attic", 3.35f, 2.65f, RoomId.Attic) })
            {
                var p = Prop(rt, "Pendant_" + n, Models + "Shared/SM_Shared_PendantLamp.fbx", new Vector3(x, 5.95f, z), 0f); if (p.GetComponent<ShyProp>() == null) p.AddComponent<ShyProp>(); bulbs.AddRange(p.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))));
                Own(rt, "Lamp_" + n, new Vector3(x, 5.11f, z - 0.005f), new Vector3(x, 3f, z - 0.005f), room == RoomId.Attic ? 10f : 9f, 136f, 6.5f, "FFD3A0", lights); rooms.Add(room);
            }
            // the stairs are no room, but everybody runs there
            { var p = Prop(rt, "Pendant_Stairs", Models + "Shared/SM_Shared_PendantLamp.fbx", new Vector3(-0.25f, 5.95f, -4.6f), 0f); if (p.GetComponent<ShyProp>() == null) p.AddComponent<ShyProp>(); bulbs.AddRange(p.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit")))); Own(rt, "Lamp_Stairs", new Vector3(-0.25f, 5.11f, -4.6f - 0.005f), new Vector3(-0.25f, 1f, -4.6f + 0.3f), 20f, 128f, 9f, "FFD3A0", lights); rooms.Add(RoomId.Outside); }
            var lamps = root.GetComponent<HouseLamps>(); if (lamps == null) lamps = root.AddComponent<HouseLamps>(); lamps.lamps = lights.Select((l, i) => new HouseLamps.Lamp { beam = l, room = rooms[i], keep = rooms[i] == RoomId.Kitchen ? 0.85f : rooms[i] == RoomId.Bedroom ? 0.55f : rooms[i] == RoomId.Dining ? 0.5f : 0f, place = l.name == "Lamp_Stairs" ? new Bounds(new Vector3(-0.25f, 3.0f, -4.55f), new Vector3(3.8f, 6f, 4.3f)) : default }).ToArray(); EditorUtility.SetDirty(lamps);
            var gone = new List<Renderer>(); var lampOld = GameObject.Find("Pendant_Living"); if (lampOld != null) gone.AddRange(lampOld.GetComponentsInChildren<Renderer>(true)); 
            var star = Prop(root.transform, "Sputnik_Living", Models + "Living/SM_Living_Sputnik.fbx", new Vector3(-6.9f, 2.83f, 2f), 0f); bulbs.AddRange(star.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))));
            if (star.GetComponent<ShyProp>() == null) star.AddComponent<ShyProp>();
            Prop(root.transform, "Mug_Living", Models + "Shared/SM_Shared_Mug.fbx", new Vector3(-7.00f, 0.464f, 3.07f), 205f);
            Prop(root.transform, "Mug_Study", Models + "Shared/SM_Shared_Mug.fbx", new Vector3(6.92f, 3.812f, 4.04f), 140f);
            // dust sheets cut for this sofa and this armchair: the old ones lay 24 cm above the seat, so a cat sank into them. The furniture under them is not drawn, its colliders stay
            foreach (var (name, model, under) in new[] { ("Cover_Sofa", "SM_Living_SofaCover", "Living_Sofa"), ("Cover_Armchair", "SM_Living_ArmchairCover", "Living_Armchair") })
            {
                var f = GameObject.Find(under); if (f == null) { Debug.LogWarning("[Look] no " + under); continue; }
                Prop(root.transform, name, Models + "Living/" + model + ".fbx", f.transform.position, f.transform.eulerAngles.y); gone.AddRange(f.GetComponentsInChildren<Renderer>(true));
            }
            foreach (var n in new[] { "DropCloth_Sofa", "DropCloth_Armchair" }) { var old = GameObject.Find("Apartment/RenovationDressing/Living/" + n); if (old != null) gone.AddRange(old.GetComponentsInChildren<Renderer>(true)); }
            foreach (var n in new[] { "Pendant_HallW", "Pendant_HallE", "Pendant_Kitchen", "Pendant_Bedroom", "Pendant_Kids", "Pendant_Study", "Pendant_Laundry" }) { var old = GameObject.Find(n); if (old != null) gone.AddRange(old.GetComponentsInChildren<Renderer>(true)); }
            foreach (var r in GameObject.Find("Apartment").GetComponentsInChildren<Renderer>(true)) { string own = r.transform.parent != null ? r.transform.parent.name : ""; if (own == "Dining_FruitBowl" || own == "Dining_Plate" || own == "Dining_Glass" || r.name.StartsWith("SM_Dining_FruitBowl")) gone.Add(r); }
            Prop(root.transform, "Party_Dining", Models + "Dining/SM_Dining_Party.fbx", new Vector3(0f, 0.800f, 3.32f), 0f);
            Prop(root.transform, "Pots_Kitchen", Models + "Kitchen/SM_Kitchen_Pots.fbx", new Vector3(8.25f, 0.750f, 1.60f), 0f);
            var pan = Prop(root.transform, "Lamp_Pot", Models + "Kitchen/SM_Kitchen_PotLamp.fbx", new Vector3(6.1f, 2.83f, 1.9f), 0f); if (pan.GetComponent<ShyProp>() == null) pan.AddComponent<ShyProp>(); bulbs.AddRange(pan.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))));
            var moon = Prop(root.transform, "Lamp_Moon", Models + "Bedroom/SM_Bedroom_MoonLamp.fbx", new Vector3(-7.7f, 5.95f, 2.5f), 78f); if (moon.GetComponent<ShyProp>() == null) moon.AddComponent<ShyProp>(); bulbs.AddRange(moon.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))));
            Prop(root.transform, "Valerian_Bedroom", Models + "Bedroom/SM_Bedroom_Valerian.fbx", new Vector3(-6.12f, 3.790f, 1.09f), 14f);
            foreach (var (n, model, at, yaw) in new[] { ("Lamp_Balloon", "Nursery/SM_Nursery_BalloonLamp", new Vector3(-3.4f, 5.95f, 2.4f), 20f), ("Lamp_Banker", "Study/SM_Study_BankerLamp", new Vector3(7.3f, 5.95f, 2.5f), 0f), ("Lamp_Bulb", "Laundry/SM_Laundry_Bulb", new Vector3(4.8f, 2.83f, -3.3f), 25f), ("Lamp_Mirror", "Bathroom/SM_Bathroom_MirrorLamp", new Vector3(6.018f, 4.98f, -3.85f), 270f) })
            {
                var l = Prop(root.transform, n, Models + model + ".fbx", at, yaw); if (n != "Lamp_Mirror" && l.GetComponent<ShyProp>() == null) l.AddComponent<ShyProp>(); bulbs.AddRange(l.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))));
            }
            look.replaced = gone.Distinct().ToArray();
            // paper jokes: on the wall they are above the claws, so a torn wall leaves them hanging on their pins
            Paper(root.transform, "Wanted", new RectInt(0, 0, 640, 900), 0.34f, new Vector3(-9.68f, 1.46f, 4.612f), Vector3.back, 2.5f); Paper(root.transform, "Calendar", new RectInt(640, 0, 560, 760), 0.30f, new Vector3(-7.64f, 1.56f, -0.212f), Vector3.forward, -1.5f);
            Paper(root.transform, "Plan", new RectInt(1200, 0, 600, 800), 0.36f, new Vector3(-8.12f, 1.70f, -0.212f), Vector3.forward, 2f); Paper(root.transform, "Photo", new RectInt(640, 760, 420, 420), 0.17f, new Vector3(-9.68f, 1.10f, 4.612f), Vector3.back, -6f);
            Paper(root.transform, "Tag", new RectInt(0, 900, 520, 260), 0.24f, new Vector3(-9.115f, 0.90f, 3.45f), Vector3.right, 4f); Paper(root.transform, "Shopping", new RectInt(1200, 800, 420, 560), 0.14f, new Vector3(-6.98f, 0.4655f, 2.63f), Vector3.up, 118f);
            Paper(root.transform, "Sofa", new RectInt(0, 1170, 520, 220), 0.30f, new Vector3(-7.02f, 0.72f, 4.005f), Vector3.back, 5f);
            // the hall: the rules by the keys, the neighbours by the telephone, the speed limit where they come out of the kitchen
            var js = new Vector2(1024f, 1024f); Paper(root.transform, "Rules", new RectInt(0, 0, 500, 690), 0.36f, new Vector3(-4.62f, 1.56f, -2.308f), Vector3.forward, 1.5f, "T_JokesHall", js); Paper(root.transform, "Neighbours", new RectInt(512, 452, 500, 330), 0.24f, new Vector3(-2.22f, 1.16f, -0.392f), Vector3.back, -5f, "T_JokesHall", js); Paper(root.transform, "Speed", new RectInt(512, 0, 440, 440), 0.32f, new Vector3(3.85f, 1.32f, -0.392f), Vector3.back, 3f, "T_JokesHall", js);
            // the dining room: who sits where, what there is to eat, who is not coming, three name cards, and a garland for all of them
            void Din(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesDining", js);
            Din("Seats", new RectInt(0, 0, 500, 600), 0.40f, new Vector3(-0.95f, 1.62f, 4.612f), Vector3.back, -2f); Din("Menu", new RectInt(512, 0, 400, 560), 0.32f, new Vector3(0.95f, 1.62f, 4.612f), Vector3.back, 1.5f); Din("Sorry", new RectInt(512, 572, 480, 300), 0.26f, new Vector3(2.902f, 1.32f, 3.05f), Vector3.left, 4f);
            var up = new Vector3(0f, 0.42f, -1f).normalized; Din("Card_Ginger", new RectInt(0, 612, 240, 130), 0.17f, new Vector3(-0.46f, 0.852f, 3.30f), up, -3f); Din("Card_Bordo", new RectInt(250, 612, 240, 130), 0.17f, new Vector3(0.42f, 0.852f, 3.29f), up, 4f); Din("Card_Painter", new RectInt(0, 752, 300, 130), 0.20f, new Vector3(0.70f, 0.852f, 3.60f), up, -2f);
            Garland(root.transform, "Garland_Dining", new Vector3(-3.51f, 3.0f, 4.12f), new Vector3(2.91f, 3.0f, 4.12f), 0.30f, 12, "T_JokesDining");
            // the kitchen: one recipe with two names, two labels nobody reads, a warning about liars, and who washes up
            void Kit(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesKitchen", js); var lab = new Vector3(-0.894f, 0f, 0.447f);
            Kit("Recipe", new RectInt(0, 0, 460, 640), 0.30f, new Vector3(6.52f, 1.50f, -0.210f), Vector3.forward, -2f); Kit("Fed", new RectInt(472, 0, 540, 340), 0.34f, new Vector3(9.355f, 1.24f, 0.55f), Vector3.left, 2.5f); Kit("Dishes", new RectInt(472, 352, 460, 520), 0.34f, new Vector3(3.098f, 1.24f, 2.86f), Vector3.right, -1.5f);
            Kit("Label_Soup", new RectInt(0, 660, 240, 130), 0.105f, new Vector3(8.135f, 0.815f, 1.60f) + lab * 0.103f, lab, 3f); Kit("Label_Glue", new RectInt(0, 802, 240, 130), 0.105f, new Vector3(8.365f, 0.808f, 1.60f) + lab * 0.107f, lab, -4f);
            // the bedroom: his timetable of sleep, a plea on the door side, a prescription, and who has the bed
            void Nap(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesBedroom", js);
            Nap("Sleep", new RectInt(0, 0, 500, 700), 0.36f, new Vector3(-5.548f, 4.80f, 1.14f), Vector3.left, 1.5f); Nap("Wake", new RectInt(512, 0, 480, 320), 0.32f, new Vector3(-8.64f, 4.46f, 0.748f), Vector3.forward, -3f); Nap("Drops", new RectInt(512, 332, 400, 480), 0.24f, new Vector3(-6.58f, 4.36f, 3.930f), Vector3.back, 3f);
            Nap("Taken", new RectInt(0, 712, 460, 240), 0.34f, new Vector3(-8.80f, 3.42f, 2.366f), Vector3.back, -2f); Nap("Label_Drops", new RectInt(512, 824, 260, 150), 0.085f, new Vector3(-6.149f, 3.8795f, 1.097f), Vector3.up, 14f);
            // the nursery: the family portrait, quiet hours, a cat's school report, a warning on the toy chest
            void Kid(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesKids", js);
            Kid("Family", new RectInt(0, 0, 640, 470), 0.50f, new Vector3(-5.362f, 4.76f, 1.95f), Vector3.right, 2f); Kid("Quiet", new RectInt(652, 0, 360, 480), 0.30f, new Vector3(-4.62f, 4.50f, 0.748f), Vector3.forward, -2f); Kid("Diary", new RectInt(0, 482, 480, 520), 0.34f, new Vector3(-4.12f, 4.58f, 4.612f), Vector3.back, 2f); Kid("Chest", new RectInt(492, 492, 480, 200), 0.36f, new Vector3(-2.95f, 3.36f, 4.008f), Vector3.back, -3f);
            // the study: the contract, the estimate, a note that gives the safe away, and what the typewriter wrote when nobody looked
            void Desk(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesStudy", js);
            Desk("Contract", new RectInt(0, 0, 520, 700), 0.34f, new Vector3(6.27f, 4.27f, 0.748f), Vector3.forward, -1.5f); Desk("Bill", new RectInt(532, 0, 440, 480), 0.32f, new Vector3(9.362f, 4.60f, 1.14f), Vector3.left, 2f); Desk("Safe", new RectInt(532, 492, 480, 210), 0.30f, new Vector3(8.62f, 4.075f, 0.748f), Vector3.forward, -2f); Desk("Typed", new RectInt(0, 712, 380, 300), 0.20f, new Vector3(7.66f, 3.8125f, 4.10f), Vector3.up, 168f);
            // the laundry: a missing person, what to look for in the drum, an exchange offer, and how to iron a cat
            void Wash(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesLaundry", js);
            Wash("Missing", new RectInt(0, 0, 480, 640), 0.36f, new Vector3(6.512f, 1.66f, -2.76f), Vector3.left, 2f); Wash("Drum", new RectInt(492, 0, 480, 420), 0.34f, new Vector3(3.088f, 1.98f, -2.72f), Vector3.right, -2f); Wash("Found", new RectInt(492, 432, 480, 230), 0.30f, new Vector3(5.62f, 1.14f, -5.462f), Vector3.forward, 3f); Wash("IronCat", new RectInt(0, 652, 440, 230), 0.32f, new Vector3(6.512f, 1.28f, -3.42f), Vector3.left, -3f);
            // the bathroom: who sits here and when, a note on the mirror, the witness, and the first law of this house
            void Tub(string n, RectInt c, float w, Vector3 at, Vector3 face, float turn) => Paper(root.transform, n, c, w, at, face, turn, "T_JokesBathroom", js);
            Tub("Hours", new RectInt(0, 0, 480, 560), 0.36f, new Vector3(3.088f, 4.62f, -2.90f), Vector3.right, 1.5f); Tub("Handsome", new RectInt(492, 0, 460, 260), 0.17f, new Vector3(5.662f, 4.33f, -3.72f), Vector3.left, 5f); Tub("Duck", new RectInt(492, 272, 460, 300), 0.22f, new Vector3(4.60f, 4.02f, -5.462f), Vector3.forward, -3f); Tub("NoWash", new RectInt(0, 572, 560, 250), 0.52f, new Vector3(3.82f, 4.56f, -5.462f), Vector3.forward, 1.5f);
            // two dust sheets lay in the same place and flickered at the ginger cat's feet
            var cloth = GameObject.Find("Apartment/RenovationDressing/Living/DropCloth_Floor"); if (cloth != null && Mathf.Abs(cloth.transform.position.z - 1.05f) < 0.01f) cloth.transform.position = new Vector3(-9.22f, 0.012f, 0.72f);
            look.workLights = lights.ToArray(); look.workBulbs = bulbs.ToArray(); EditorUtility.SetDirty(look);
            EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets(); Debug.Log("[Look] ready, " + lights.Count + " work lamps");
        }

        static GameObject Prop(Transform root, string name, string model, Vector3 at, float yaw)
        {
            var t = root.Find(name); if (t != null) return t.gameObject;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(model), root); go.name = name; go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false; return go;
        }

        /// <summary>A sheet of paper cut from T_Jokes (cells as in look_props.py), its lower corners curling off the wall. face = where it looks, turn = how crooked it hangs.</summary>
        static void Paper(Transform root, string name, RectInt cell, float wide, Vector3 at, Vector3 face, float turn, string sheet = "T_Jokes", Vector2 px = default)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art/Models/Look")) AssetDatabase.CreateFolder("Assets/Art/Models", "Look");
            if (px == default) px = new Vector2(2048f, 1536f);
            const int N = 6; string p = Papers + "Paper_" + name + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(p); bool made = mesh == null; if (made) mesh = new Mesh { name = "Paper_" + name }; else mesh.Clear();
            float tall = wide * cell.height / cell.width; var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>(); bool flat = Vector3.Dot(face, Vector3.up) > 0.9f;
            for (int y = 0; y <= N; y++) for (int x = 0; x <= N; x++)
            {
                float u = x / (float)N, v = y / (float)N, side = Mathf.Abs(u - 0.5f) * 2f, curl = Mathf.Pow(side, 3f) * Mathf.Pow(1f - v, 2f) * 0.055f + Mathf.Pow(1f - v, 3f) * 0.012f;
                vs.Add(new Vector3((0.5f - u) * wide, (v - 0.5f) * tall, 0.002f + curl * (flat ? 0.35f : 1f))); uv.Add(new Vector2((cell.x + 3 + u * (cell.width - 6)) / px.x, 1f - (cell.y + 3 + (1f - v) * (cell.height - 6)) / px.y));
            }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { int a = y * (N + 1) + x, b = a + 1, c = a + N + 1, e = c + 1; ts.AddRange(new[] { a, c, b, b, c, e }); }
            mesh.SetVertices(vs); mesh.SetUVs(0, uv); mesh.SetTriangles(ts, 0); mesh.RecalculateNormals(); if (mesh.normals[N * (N + 1) + N / 2].z < 0f) { ts.Reverse(); mesh.SetTriangles(ts, 0); mesh.RecalculateNormals(); } mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, p); else EditorUtility.SetDirty(mesh);
            string mp = Mats + sheet.Replace("T_", "MT_") + ".mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp); if (mat == null) { mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(Mats + "MT_DA_Cream.mat")) { name = sheet.Replace("T_", "MT_") }; AssetDatabase.CreateAsset(mat, mp); }
            mat.SetTexture("_BaseMap", Tex(sheet, TextureWrapMode.Clamp)); mat.SetTextureScale("_BaseMap", Vector2.one); mat.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.86f)); mat.SetVector("_Grade", Vector4.one); EditorUtility.SetDirty(mat);
            var t = root.Find("Paper_" + name); if (t == null) { t = new GameObject("Paper_" + name, typeof(MeshFilter), typeof(MeshRenderer)).transform; t.SetParent(root, false); t.SetPositionAndRotation(at, Quaternion.LookRotation(face, flat ? Vector3.forward : Vector3.up) * Quaternion.Euler(0f, 0f, turn)); }
            t.GetComponent<MeshFilter>().sharedMesh = mesh; t.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>Flags on a string, one letter each: cells of 80 x 116 pixels in a row from (0, 900) of a 1024 sheet. The last one has come off at one corner.</summary>
        static void Garland(Transform root, string name, Vector3 from, Vector3 to, float sag, int count, string sheet)
        {
            string p = Papers + name + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(p); bool made = mesh == null; if (made) mesh = new Mesh { name = name }; else mesh.Clear(); var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>();
            Vector3 along = (to - from).normalized, side = Vector3.Cross(along, Vector3.up); Vector3 At(float t) => Vector3.Lerp(from, to, t) - from + Vector3.down * sag * 4f * t * (1f - t); Vector2 Px(float x, float y) => new Vector2(x / 1024f, 1f - y / 1024f);
            void Both(params int[] t) { ts.AddRange(t); for (int i = 0; i < t.Length; i += 3) ts.AddRange(new[] { t[i], t[i + 2], t[i + 1] }); }
            for (int i = 0; i <= 24; i++) { var c = At(i / 24f); vs.Add(c + Vector3.up * 0.004f); vs.Add(c - Vector3.up * 0.004f); uv.Add(Px(996, 950)); uv.Add(Px(996, 960)); if (i > 0) { int k = vs.Count - 4; Both(k, k + 2, k + 1, k + 2, k + 3, k + 1); } }
            const float W = 0.29f, H = 0.40f;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count; var c = At(t); Vector3 r = (At(t + 0.01f) - At(t - 0.01f)).normalized; float turn = i == count - 1 ? 27f : Mathf.Sin(i * 2.4f) * 3f, lean = Mathf.Sin(i * 1.7f) * 0.05f; Vector3 corner = c - r * W * 0.5f; var q = Quaternion.AngleAxis(turn, side * -1f); int k = vs.Count; float px = i * 80f;
                foreach (var (x, y) in new[] { (0f, 0f), (1f, 0f), (1f, 1f), (0.5f, 0.84f), (0f, 1f) }) { vs.Add(corner + q * (r * x * W + Vector3.down * y * H) + side * (lean * y + 0.004f)); uv.Add(Px(px + 2f + x * 76f, 901f + y * 113f)); }
                Both(k, k + 1, k + 3, k + 1, k + 2, k + 3, k, k + 3, k + 4);
            }
            mesh.SetVertices(vs); mesh.SetUVs(0, uv); mesh.SetTriangles(ts, 0); mesh.SetNormals(vs.Select(_ => side).ToList()); mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, p); else EditorUtility.SetDirty(mesh);
            var g = root.Find(name); if (g == null) { g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform; g.SetParent(root, false); g.position = from; }
            g.GetComponent<MeshFilter>().sharedMesh = mesh; g.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Mats + sheet.Replace("T_", "MT_") + ".mat");
        }

        /// <summary>Shake, stutter, dust and a moth for a lamp of the painter.</summary>
        static void Alive(Light beam)
        {
            var t = beam.transform.parent; var life = t.GetComponent<LampLife>(); if (life == null) life = t.gameObject.AddComponent<LampLife>(); life.beam = beam; life.head = t.GetComponentsInChildren<Transform>().First(x => x.name.EndsWith("_Head")); EditorUtility.SetDirty(life);
        }

        /// <summary>The light of a lamp that already stands or hangs in the room.</summary>
        static void Own(Transform root, string name, Vector3 at, Vector3 aim, float power, float angle, float range, string colour, List<Light> lights)
        {
            var t = root.Find(name); if (t == null) { t = new GameObject(name).transform; t.SetParent(root, false); Vector3 d = (aim - at).normalized; t.SetPositionAndRotation(at, Quaternion.LookRotation(d, Mathf.Abs(d.y) > 0.99f ? Vector3.forward : Vector3.up)); }
            lights.Add(Shine(t.gameObject, power, angle, range, H(colour)));
        }

        static Light Shine(GameObject go, float power, float angle, float range, Color colour)
        {
            var l = go.GetComponent<Light>(); if (l == null) l = go.AddComponent<Light>(); var ex = go.GetComponent<UniversalAdditionalLightData>(); if (ex == null) ex = go.AddComponent<UniversalAdditionalLightData>();
            l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.62f; l.range = range; l.intensity = power; l.color = colour; l.shadows = LightShadows.Soft; l.shadowNearPlane = 0.2f; l.shadowBias = 0.05f; l.shadowNormalBias = 0.4f; l.lightmapBakeType = LightmapBakeType.Realtime;
            var so = new SerializedObject(ex); so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh; so.ApplyModifiedPropertiesWithoutUndo(); return l;
        }

        static void Work(Transform root, string name, Vector3 at, float yaw, float power, float angle, float range, List<Light> lights, List<Renderer> bulbs)
        {
            var t = root.Find(name);
            if (t == null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Lamp), root); go.name = name; t = go.transform; t.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            }
            var beam = t.Find("Beam"); if (beam == null) { beam = new GameObject("Beam").transform; beam.SetParent(t, false); beam.localPosition = new Vector3(0f, 0.27f, 0.135f); beam.localRotation = Quaternion.Euler(-9f, 0f, 0f); }
            var l = Shine(beam.gameObject, power, angle, range, H("FFD3A0"));
            lights.Add(l); foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMaterials.Any(m => m != null && m.name.EndsWith("__emit"))) bulbs.Add(r);
        }

        /// <summary>
        /// The cameras drew the furniture of the whole house through the walls: 7.5 ms for half a screen in the bedroom. Walls, floors and ceilings hide what is behind them, fixed things can be hidden.
        /// Only flags of things that never move are touched. Run again after moving furniture or walls by hand, or a thing may vanish at its new place.
        /// </summary>
        [MenuItem("Tools/60s of Fun/Cats/Style - Bake What Walls Hide", priority = 163)]
        public static void Hide()
        {
            if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != SixtySecondsPrototypeBuilder.CatsAtticScenePath) { Debug.LogWarning("[Look] open the level in edit mode"); return; }
            var apt = GameObject.Find("Apartment").transform; int solid = 0, things = 0;
            foreach (var r in apt.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = GameObjectUtility.GetStaticEditorFlags(r.gameObject); var want = f;
                if (r.name.StartsWith("Zone_")) want |= StaticEditorFlags.OccluderStatic;                    // a work wall changes its picture, never its place. The other walls are marked already
                else if ((f & StaticEditorFlags.BatchingStatic) != 0) want |= StaticEditorFlags.OccludeeStatic;      // what is batched cannot move
                if (want != f) GameObjectUtility.SetStaticEditorFlags(r.gameObject, want); if ((want & StaticEditorFlags.OccluderStatic) != 0) solid++; else if ((want & StaticEditorFlags.OccludeeStatic) != 0) things++;
            }
            StaticOcclusionCulling.smallestOccluder = 0.6f; StaticOcclusionCulling.smallestHole = 0.1f; StaticOcclusionCulling.backfaceThreshold = 100f; var clock = System.Diagnostics.Stopwatch.StartNew(); bool ok = StaticOcclusionCulling.Compute();
            EditorSceneManager.MarkSceneDirty(apt.gameObject.scene); EditorSceneManager.SaveOpenScenes(); Debug.Log("[Look] occlusion " + (ok ? "ready" : "FAILED") + ", " + solid + " solid, " + things + " things, " + StaticOcclusionCulling.umbraDataSize / 1024 + " KB, " + clock.Elapsed.TotalSeconds.ToString("0") + " s");
        }

        [MenuItem("Tools/60s of Fun/Cats/Style - Old Look (before pictures)", priority = 163)]
        static void Old() => SessionState.SetBool(HouseLook.OldLook, !SessionState.GetBool(HouseLook.OldLook, false));
        [MenuItem("Tools/60s of Fun/Cats/Style - Old Look (before pictures)", true)]
        static bool OldTick() { Menu.SetChecked("Tools/60s of Fun/Cats/Style - Old Look (before pictures)", SessionState.GetBool(HouseLook.OldLook, false)); return true; }
    }
}
