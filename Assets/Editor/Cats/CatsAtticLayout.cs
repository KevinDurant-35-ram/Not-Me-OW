using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SixtyFun.EditorTools
{
    public static partial class SixtySecondsPrototypeBuilder
    {
        /// <summary>
        /// RetroFlat A, built from the RetroFlat A model set (Docs/RetroFlatA). 19.5 x 11.4 m. Topology kept: loop around the dining room,
        /// gallery over it, one staircase, attic storeroom on the upper floor, one-way cat chute attic -> kitchen, bucket line at x = 0.
        /// Walls are plain boxes for physics; the wallpaper is a thin skin per side, so every room has its own.
        /// </summary>
        sealed class CatsAtticLayout : MapLayout
        {
            public const float Upper = 3.05f;
            const float CeilLow = 2.83f, CeilHigh = Upper + 2.9f;
            public static readonly Vector3 BucketHome = new Vector3(0f, Upper + 0.252f, 0.74f);
            public static readonly Vector3 BucketLanding = new Vector3(0f, 0f, 1.45f);
            public static readonly Vector3 AtticMouth = new Vector3(3.78f, Upper, 4.60f);
            public static readonly Vector3 KitchenMouth = new Vector3(3.78f, 0f, 4.60f);
            public static readonly Vector3 FrontDoor = new Vector3(-9.05f, 0f, -2.4f);
            public override MapId Id => MapId.RetroFlat;

            const string Set = "RetroFlatA/", SkinName = "Skin_";
            static Transform skins;

            public CatsAtticLayout()
            {
                painterSpawn = At(6.1f, 0f, 2.2f); painterYaw = 245f;
                catSpawn = At(-8.6f, 0.02f, 1.35f); catYaw = 90f;
                tutorialMarker = At(-6.6f, 0f, 0.6f);
            }

            static Vector3 At(float x, float y, float z) => new Vector3(x, y, z);
            static Opening Door(float centre, float width = 1.42f) => new Opening(centre, width, 0f, 2.28f);
            static Opening Window(float centre) => new Opening(centre, 1.45f, 0.9f, 2.45f);

            // ------------------------------------------------------------------ surfaces
            /// <summary>Material by texture name; floors and ceilings have their own material names.</summary>
            static Material Tile(string n)
            {
                string slot = n == "FL_Attic" ? "AtticBoards" : n == "CL_Planks" ? "CeilPlanks" : n.StartsWith("FL_") ? n.Substring(3) : n;
                var m = AssetDatabase.LoadAssetAtPath<Material>(RetroFlatAImporter.Materials + "MT_" + slot + ".mat");
                if (m == null) throw new System.IO.FileNotFoundException("MT_" + slot + " (run Art / RetroFlat A - Materials + Reimport)");
                return m;
            }

            struct Side { public string paper, dado; public bool trim; public float ceiling; }
            /// <summary>One face of a wall: wallpaper, panelling below 0.9 m (none = paper to the floor), skirting and cornice.</summary>
            static Side Face(string paper, string dado = null, bool trim = true, float ceiling = -1f) => new Side { paper = paper, dado = dado, trim = trim, ceiling = ceiling };
            static Side None => new Side();

            static readonly Side Living = Face("WP_Living", "DA_Teal"), Dining = Face("WP_Dining", "DA_Cream"), Kitchen = Face("WP_Kitchen", "WT_White"), Hall = Face("WP_Hall", "DA_Walnut"),
                Laundry = Face("FreshPaint", "WT_Laundry"), Stairs = Face("WP_Hall", null, false), Bedroom = Face("WP_Bedroom", "DA_Cream"), Kids = Face("WP_Nursery", "DA_Cream"),
                Study = Face("WP_Study", "DA_Walnut"), Attic = Face("Bare"), Bath = Face("WT_Bathroom"), Gallery = Face("WP_Gallery", "DA_Cream"), Void = Face("WP_Dining", null, false), Plain = Face("Plaster", null, false);

            static GameObject Quad(string name, Vector3 origin, Vector3 right, Vector3 up, float w, float h, Vector2 uv0, Vector2 uv1, Material m)
            {
                var mesh = new Mesh { name = name };
                mesh.vertices = new[] { origin, origin + right * w, origin + right * w + up * h, origin + up * h };
                mesh.uv = new[] { uv0, new Vector2(uv1.x, uv0.y), uv1, new Vector2(uv0.x, uv1.y) };
                Vector3 n = Vector3.Cross(up, right).normalized;                       // clockwise seen from the front
                mesh.normals = new[] { n, n, n, n };
                mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(skins, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = m;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                return go;
            }

            /// <summary>Wall between two points on its centre line. front = the side of Cross(up, a->b): south of an east-west wall, east of a north-south wall.</summary>
            static void Build(string name, float y, Vector3 a, Vector3 b, float height, Side front, Side back, params Opening[] ops)
            {
                a.y = b.y = y;
                var parent = new GameObject("Wall_" + name).transform; parent.SetParent(apartment, false);
                Vector3 dir = b - a; float len = dir.magnitude; dir /= len;
                Vector3 normal = Vector3.Cross(Vector3.up, dir);
                int k = 0;
                void Section(float u0, float u1, float y0, float y1)
                {
                    if (u1 - u0 < 0.01f || y1 - y0 < 0.01f) return;
                    // the ends reach into the crossing wall, so corners have no gap
                    float e0 = u0 <= 0.001f ? T * 0.5f : 0f, e1 = u1 >= len - 0.001f ? T * 0.5f : 0f;
                    var go = Box(parent.name + "_" + k++, parent, a + dir * ((u0 - e0 + u1 + e1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f), Vector3.one, mats["DoorTrim"]);
                    go.transform.rotation = Quaternion.LookRotation(normal);
                    go.transform.localScale = new Vector3(u1 - u0 + e0 + e1, y1 - y0, T);
                    foreach (float s in new[] { 1f, -1f })
                    {
                        var f = s > 0f ? front : back;
                        if (f.paper == null) continue;
                        Vector3 n = normal * s, at = a + n * (T * 0.5f + 0.003f);
                        float split = f.dado != null ? 0.9f : 0f;
                        void Paint(float lo, float hi, string mat, float tileH)
                        {
                            if (hi - lo < 0.005f) return;
                            // seen from the front, right is Cross(n, up)
                            Vector3 r = Vector3.Cross(n, Vector3.up); float from = Vector3.Dot(r, dir) > 0f ? u0 - e0 : -(u1 + e1);
                            float w = u1 - u0 + e0 + e1;
                            var q = Quad(SkinName + go.name + (s > 0f ? "_F" : "_B"), at + r * from + Vector3.up * lo, r, Vector3.up, w, hi - lo,
                                new Vector2(from / 0.5f, lo / tileH), new Vector2((from + w) / 0.5f, hi / tileH), Tile(mat));
                            q.transform.SetParent(skins, false);
                        }
                        Paint(Mathf.Max(y0, split), y1, f.paper, 0.5f);
                        if (split > 0f) Paint(y0, Mathf.Min(y1, split), f.dado, 0.9f);
                    }
                }
                void Trims(float u0, float u1, bool low)
                {
                    if (u1 - u0 < 0.05f) return;
                    foreach (float s in new[] { 1f, -1f })
                    {
                        var f = s > 0f ? front : back; if (f.paper == null || !f.trim) continue;
                        Vector3 at = a + dir * ((u0 + u1) * 0.5f) + normal * s * T * 0.5f; float yaw = Quaternion.LookRotation(normal * s).eulerAngles.y; var scale = new Vector3(u1 - u0, 1f, 1f);
                        if (low) { Put("Kit/Kit_Trim_Skirting_1m", "Skirting", at, yaw, false, scale, parent); if (f.dado != null) Put("Kit/Kit_Trim_DadoRail_1m", "DadoRail", at + Vector3.up * 0.9f, yaw, false, scale, parent); }
                        else Put("Kit/Kit_Trim_Crown_1m", "Crown", at + Vector3.up * ((f.ceiling > 0f ? f.ceiling : y > 1f ? CeilHigh : CeilLow) - y), yaw, false, scale, parent);
                    }
                }
                float cursor = 0f;
                foreach (var o in ops.OrderBy(o => o.center))
                {
                    float u0 = o.center - o.width * 0.5f, u1 = o.center + o.width * 0.5f;
                    Section(cursor, u0, 0f, height); Section(u0, u1, o.top, height); Section(u0, u1, 0f, o.bottom);
                    Trims(cursor, u0 - (o.bottom < 0.01f ? 0.09f : 0f), true);
                    if (o.bottom > 0.01f) Trims(u0, u1, true);
                    else if (o.width > 1.3f)
                    {
                        var sx = new Vector3(o.width / 1.42f, 1f, 1f); Vector3 c = a + dir * o.center;
                        foreach (float s in new[] { 1f, -1f }) Put("Kit/Kit_Trim_Casing_Door", "Casing", c + normal * s * T * 0.5f, Quaternion.LookRotation(normal * s).eulerAngles.y, false, sx, parent);
                        Put("Kit/Kit_Door_Frame_Single", "Lining", c, Quaternion.LookRotation(normal).eulerAngles.y, false, sx, parent);
                    }
                    cursor = u1 + (o.bottom < 0.01f ? 0.09f : 0f);
                    if (o.bottom < 0.01f) Section(u1, u1 + 0.09f, 0f, height);
                }
                Section(cursor, len, 0f, height); Trims(cursor, len, true); Trims(0f, len, false);
            }

            /// <summary>East-west wall. south / north = how that side looks.</summary>
            static void EW(string name, float y, float z, float west, float east, Side south, Side north, params Opening[] doors)
                => Build(name, y, At(west, y, z), At(east, y, z), y > 1f ? 3.1f : Upper, south, north, doors.Select(o => { o.center -= west; return o; }).ToArray());
            static void NS(string name, float y, float x, float south, float north, Side west, Side east, params Opening[] doors)
                => Build(name, y, At(x, y, south), At(x, y, north), y > 1f ? 3.1f : Upper, east, west, doors.Select(o => { o.center -= south; return o; }).ToArray());

            /// <summary>Floor or ceiling plate: a box for physics, tiled skins above and below.</summary>
            static void Slab(string name, float top, float west, float east, float south, float north, string floor, string ceiling)
            {
                Box(name, apartment, At((west + east) * 0.5f, top - 0.11f, (south + north) * 0.5f), At(east - west, 0.22f, north - south), mats["DoorTrim"]);
                float w = east - west, d = north - south;
                if (floor != null) Quad(SkinName + name, At(west, top + 0.002f, south), Vector3.right, Vector3.forward, w, d, new Vector2(west, south), new Vector2(east, north), Tile(floor));
                if (ceiling != null) Quad(SkinName + name + "_C", At(east, top - 0.222f, south), Vector3.left, Vector3.forward, w, d, new Vector2(-east, south), new Vector2(-west, north), Tile(ceiling));
            }

            // ------------------------------------------------------------------ models
            static GameObject Put(string model, string name, Vector3 pos, float yaw, bool solid = true, Vector3? scale = null, Transform parent = null)
            {
                var go = models.Spawn(Set + model, name, parent != null ? parent : props);
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                if (scale.HasValue) go.transform.localScale = scale.Value;
                if (!solid) foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                GameObjectUtilityStatic(go);
                return go;
            }
            /// <summary>Furniture and standing things: Room_Name -> Room/SM_Room_Name.</summary>
            static GameObject Set_(string n, float x, float y, float z, float yaw, bool solid = true) => Put(n.Substring(0, n.IndexOf('_')) + "/SM_" + n, n, At(x, y, z), yaw, solid);
            /// <summary>Small or hanging things: nothing for the camera or the paws to catch on.</summary>
            static GameObject Deco(string n, float x, float y, float z, float yaw) => Set_(n, x, y, z, yaw, false);
            /// <summary>Parts are animated by a script, so nothing here is batched.</summary>
            static GameObject Live(GameObject go) { foreach (var t in go.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0); return go; }

            static void Glazing(string name, Vector3 wall, Vector3 inward, bool torn = false)
            {
                float yaw = Quaternion.LookRotation(inward).eulerAngles.y; Vector3 r = Vector3.Cross(Vector3.up, inward), face = wall + inward * T * 0.5f;
                Put("Kit/Kit_Window_Sash", name, wall + Vector3.up * 0.9f, yaw);
                Put("Kit/Kit_Trim_Casing_Window", name + "_Casing", face, yaw, false);
                Put("Kit/Kit_Curtain_Rod", name + "_Rod", face + Vector3.up * 2.58f, yaw);
                Put("Kit/Kit_Curtain_" + (torn ? "Torn" : "Open"), name + "_CurtainL", face + r * 0.93f + inward * 0.13f + Vector3.up * 2.55f, yaw, false);
                Put("Kit/Kit_Curtain_Open", name + "_CurtainR", face - r * 0.93f + inward * 0.13f + Vector3.up * 2.55f, yaw, false);
            }

            // ------------------------------------------------------------------ shell
            public override void Shell()
            {
                skins = new GameObject("Skins").transform; skins.SetParent(apartment, false);
                const float N = 4.7f, M = -0.3f, S = -2.4f, G = 0.65f, W = -10.05f, E = 9.45f;

                Slab("Ground_LivingDining", 0f, W, 3.0f, M, N, "FL_Parquet", null);
                Slab("Ground_Kitchen", 0f, 3.0f, E, M, N, "FL_Lino", null);
                Slab("Ground_Hall", 0f, W, E, S, M, "FL_Parquet", null);
                Slab("Ground_Laundry", 0f, 3.0f, 6.6f, -5.55f, S, "FL_SmallTile", null);
                Slab("Ground_Doorstep", 0f, W, -8.05f, -3.8f, S, "FL_Attic", null);

                EW("Living_N", 0, N, W, -3.6f, Living, None, Window(-7.0f));
                EW("Dining_N", 0, N, -3.6f, 3.0f, Face("WP_Dining", null, true, 90f), None);
                EW("Kitchen_N", 0, N, 3.0f, E, Kitchen, None);
                NS("Living_W", 0, W, M, N, None, Face("WP_Living"));
                NS("Hall_W", 0, W, S, M, None, Hall);
                NS("Kitchen_E", 0, E, M, N, Kitchen, None, Window(3.2f));
                NS("Hall_E", 0, E, S, M, Hall, None);
                NS("Living_Dining", 0, -3.6f, M, N, Living, Dining, Door(1.8f));
                NS("Dining_Kitchen", 0, 3.0f, M, N, Dining, Kitchen, Door(1.8f));
                EW("Living_Hall", 0, M, W, -3.6f, Hall, Living, Door(-6.6f));
                EW("Dining_Hall", 0, M, -3.6f, 3.0f, Hall, Dining);
                EW("Kitchen_Hall", 0, M, 3.0f, E, Hall, Face("WP_Kitchen"), Door(5.4f));
                EW("Hall_S", 0, S, W, E, Plain, Hall, Door(FrontDoor.x, 1.2f), Door(-1.2f, 1.52f), Door(4.6f));
                NS("Laundry_W", 0, 3.0f, -5.55f, S, None, Laundry);
                EW("Laundry_S", 0, -5.55f, 3.0f, 6.6f, None, Laundry);
                NS("Laundry_E", 0, 6.6f, -5.55f, S, Laundry, None);
                NS("Doorstep_W", 0, W, -3.8f, S, None, Face("WP_Facade", "DA_Stone", false));
                NS("Doorstep_E", 0, -8.05f, -3.8f, S, Face("WP_Facade", "DA_Stone", false), None);
                EW("Doorstep_S", 0, -3.8f, W, -8.05f, None, Face("WP_Facade", "DA_Stone", false));

                Slab("Upper_Gallery", Upper, W, E, S, G, "FL_Parquet", "CL_Planks");
                Slab("Upper_Bedroom", Upper, W, -5.45f, G, N, "FL_CarpetPink", "CL_Planks");
                Slab("Upper_Kids", Upper, -5.45f, -1.35f, G, N, "FL_CarpetBlue", "CL_Planks");
                Slab("Upper_Attic", Upper, 1.35f, 5.35f, G, N, "FL_Attic", "CL_Planks");
                Slab("Upper_Study", Upper, 5.35f, E, G, N, "FL_Parquet", "CL_Planks");
                Slab("Upper_Bath", Upper, 3.0f, 6.6f, -5.55f, S, "FL_SmallTile", "Plaster");
                Slab("Ceiling_Doorstep", Upper, W, -8.05f, -3.8f, S, null, "Plaster");

                EW("Bed_N", Upper, N, W, -5.45f, Bedroom, None, Window(-7.7f));
                EW("Kids_N", Upper, N, -5.45f, -1.35f, Kids, None);
                EW("Void_N", Upper, N, -1.35f, 1.35f, Void, None, Window(0f));
                EW("Attic_N", Upper, N, 1.35f, 5.35f, Attic, None);
                EW("Study_N", Upper, N, 5.35f, E, Study, None);
                NS("Bed_W", Upper, W, G, N, None, Bedroom);
                NS("Gallery_W", Upper, W, S, G, None, Gallery);
                NS("Study_E", Upper, E, G, N, Study, None, Window(2.95f));
                NS("Gallery_E", Upper, E, S, G, Gallery, None);
                NS("Bed_Kids", Upper, -5.45f, G, N, Face("WP_Bedroom"), Kids);
                NS("Kids_Void", Upper, -1.35f, G, N, Face("WP_Nursery"), Void);
                NS("Void_Attic", Upper, 1.35f, G, N, Void, Attic);
                NS("Attic_Study", Upper, 5.35f, G, N, Attic, Face("WP_Study"));
                EW("Bed_Gallery", Upper, G, W, -5.45f, Gallery, Bedroom, Door(-7.7f));
                EW("Kids_Gallery", Upper, G, -5.45f, -1.35f, Gallery, Kids, Door(-3.4f));
                EW("Attic_Gallery", Upper, G, 1.35f, 5.35f, Gallery, Attic, Door(3.0f));
                EW("Study_Gallery", Upper, G, 5.35f, E, Gallery, Study, Door(7.3f));
                EW("Gallery_S", Upper, S, W, E, Plain, Gallery, Door(0.7f, 1.52f), Door(4.4f));
                EW("Bath_S", Upper, -5.55f, 3.0f, 6.1f, None, Bath);
                NS("Bath_W", Upper, 3.0f, -5.55f, S, None, Bath);
                NS("Bath_E", Upper, 6.1f, -5.55f, S, Bath, None);

                foreach (var c in new[] { ("Bedroom", W, -5.45f, G, N, "Plaster"), ("Kids", -5.45f, -1.35f, G, N, "Plaster"), ("DiningVoid", -1.35f, 1.35f, G, N, "Plaster"), ("Attic", 1.35f, 5.35f, G, N, "CL_Planks"), ("Study", 5.35f, E, G, N, "Plaster"),
                    ("Gallery", W, E, S, G, "Plaster"), ("Stairs", -2.15f, 1.65f, -6.7f, S, "Plaster"), ("Bath", 3.0f, 6.1f, -5.55f, S, "Plaster") })
                    Slab("Ceiling_" + c.Item1, CeilHigh + 0.22f, c.Item2, c.Item3, c.Item4, c.Item5, null, c.Item6);

                Staircase(S);
                Rail();
                foreach (float z in new[] { 1.75f, 3.55f }) Put("Kit/Kit_Attic_Truss", "AtticTruss", At(3.35f, Upper, z), 0f, true, At(0.96f, 1f, 1f));
            }

            static void Staircase(float hallWall)
            {
                const float half = Upper * 0.5f, south = -6.7f, hall = -2.38f, landing = -5.25f;
                var side = Stairs;
                NS("Stair_W", 0, -2.15f, south, hallWall, None, side); NS("Stair_E", 0, 1.65f, south, hallWall, side, None); EW("Stair_S", 0, south, -2.15f, 1.65f, None, side);
                NS("Stair_W_Upper", Upper, -2.15f, south, hallWall, None, side); NS("Stair_E_Upper", Upper, 1.65f, south, hallWall, side, None); EW("Stair_S_Upper", Upper, south, -2.15f, 1.65f, None, side);
                Put("Kit/Kit_Stair_Landing", "Stair_Landing", At(-0.25f, half, -5.96f), 0f);
                Slab("Stair_LandingPlate", half - 0.02f, -2.15f, 1.65f, south, landing + 0.04f, null, "CL_Planks");
                Put("Kit/Kit_Stair_Flight", "Stair_Lower", At(-1.2f, 0f, hall), 0f);
                Put("Kit/Kit_Stair_Flight", "Stair_Upper", At(0.7f, half, landing), 180f);
                // a wall between the flights: nobody drops behind it, and the space under the upper flight stays closed
                Build("Stair_Divider", 0, At(-0.25f, 0f, landing + 0.12f), At(-0.25f, 0f, hall - 0.05f), 3.92f, side, side);
                Put("Kit/Kit_Stair_Handrail", "Handrail_Lower", At(-0.42f, 0f, hall), 0f, false);
                Put("Kit/Kit_Stair_Handrail", "Handrail_Upper", At(-0.08f, half, landing), 180f, false);
                // the slope starts a hand's width in front of the first riser: no lip for the painter's feet
                Box("Stair_Sill", apartment, At(-1.2f, -0.05f, hall + 0.02f), At(1.6f, 0.1f, 0.2f), mats["DoorTrim"]);
            }

            static void Rail()
            {
                const float z = 0.67f;
                Put("Kit/Kit_Rail_1m", "GalleryRail_Left", At(-0.90f, Upper, z), 0f, true, At(0.80f, 1f, 1f));
                Put("Kit/Kit_Rail_1m", "GalleryRail_Right", At(0.80f, Upper, z), 0f, true, At(1.0f, 1f, 1f));
                Put("Kit/Kit_Rail_Post", "GalleryPost", At(-0.46f, Upper, z), 0f); Put("Kit/Kit_Rail_Post", "GalleryPost", At(0.28f, Upper, z), 0f);
                Put("Kit/Kit_Rail_Gap", "DropEdge", At(-0.09f, Upper, z), 0f, true, At(0.82f, 1f, 1f));
                Put("Shared/SM_Shared_BucketSupport", "BucketShelf", At(0f, Upper, 0.50f), 0f);
            }

            // ------------------------------------------------------------------ renovation zones
            /// <summary>Worn surface that turns into this room's own paper, paint or floor while the painter works.</summary>
            static Material Finish(string clean, bool wall, float cleanScale)
            {
                return Mat("RFA_" + clean, () =>
                {
                    Texture2D Load(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(RetroFlatAImporter.Textures + "T_" + n + ".png");
                    var m = new Material(Shader.Find("SixtyFun/RenovationSurface"));
                    // walls start as bare plaster, floors as a dusty version of themselves
                    m.SetTexture("_OldTex", Load(wall ? "Bare" : clean)); m.SetTextureScale("_OldTex", Vector2.one * (wall ? 0.667f : cleanScale));
                    m.SetColor("_OldTint", wall ? new Color(1.45f, 1.38f, 1.32f) : new Color(1.0f, 0.93f, 0.9f));
                    m.SetTexture("_CleanTex", Load(clean)); m.SetTextureScale("_CleanTex", Vector2.one * cleanScale);
                    m.SetTexture("_SabotageTex", Tex("sabotage")); m.SetTextureScale("_SabotageTex", Vector2.one * 0.6f); m.SetTexture("_MidTex", Tex("clean_paint"));
                    m.SetFloat("_CleanSmoothness", 0.35f); m.SetFloat("_WipeStripes", 6);
                    return m;
                });
            }

            public override List<RenovationZone> Zones()
            {
                var zones = new List<RenovationZone>();
                void Floor(string name, RoomId room, float x, float y, float z, float w, float l, string tex)
                {
                    bool tile = tex == "FL_Lino" || tex == "FL_SmallTile";
                    var zone = Zone(name, room, tile ? ZoneSurface.TileFloor : ZoneSurface.WoodFloor, At(x, y + 0.012f, z), Vector3.up, w, l, false, Color.white);
                    zone.GetComponent<Renderer>().sharedMaterial = Finish(tex, false, tex == "FL_SmallTile" ? 2f : 1f);
                    zone.texScale = new Vector2(w, l); zones.Add(zone);
                }
                void Paper(string name, RoomId room, float x, float y, float z, Vector3 normal, string tex)
                {
                    var zone = Zone(name, room, ZoneSurface.Wallpaper, At(x, y + 1.6f, z) + normal * (T * 0.5f), normal, 1f, 1f, false, Color.white);
                    var r = zone.GetComponent<Renderer>(); r.sharedMaterials = new[] { Finish(tex, true, 2f), r.sharedMaterials[1] };
                    var size = zone.transform.localScale; zone.weight = size.x * size.y; zone.texScale = new Vector2(size.x, size.y); zones.Add(zone);
                    // the finished paper is the zone's own face now
                    string skin = SkinName + zone.transform.parent.name;
                    var b = r.bounds; b.Expand(0.03f); int gone = 0;              // renderer bounds: collider bounds are stale until physics syncs
                    foreach (var q in skins.Cast<Transform>().Where(q => q.name.StartsWith(skin + "_")).ToList())
                    {
                        var m = q.GetComponent<MeshFilter>().sharedMesh;
                        if (Vector3.Dot(m.normals[0], normal) > 0.9f && b.Contains(m.bounds.center)) { Object.DestroyImmediate(q.gameObject); gone++; }
                    }
                    if (gone == 0) throw new System.InvalidOperationException("Finished wallpaper still covers zone " + name);
                }
                Floor("Living_RugSide", RoomId.Living, -7.2f, 0f, 1.35f, 3.6f, 1.95f, "FL_Parquet");
                Floor("Dining_DropFloor", RoomId.Dining, 0f, 0f, 1.31f, 3.8f, 2.65f, "FL_Parquet");
                Floor("Kitchen_Main", RoomId.Kitchen, 5.6f, 0f, 1.6f, 3.9f, 2.6f, "FL_Lino");
                Floor("Hall_Loop", RoomId.Hallway, -4.2f, 0f, -1.35f, 5.0f, 1.30f, "FL_Parquet");
                // floors keep clear of the spot in front of an appliance: a paw held there must rescue, not scratch
                Floor("Laundry_Approach", RoomId.Laundry, 4.7f, 0f, -3.2f, 2.4f, 1.5f, "FL_SmallTile");
                Floor("Bedroom_BedSide", RoomId.Bedroom, -6.95f, Upper, 2.35f, 2.6f, 2.55f, "FL_CarpetPink");
                Floor("Kids_DeskSide", RoomId.Kids, -3.2f, Upper, 2.0f, 2.65f, 2.0f, "FL_CarpetBlue");
                Floor("Study_WalkLane", RoomId.Study, 7.3f, Upper, 2.2f, 2.8f, 2.25f, "FL_Parquet");
                Floor("Bath_Center", RoomId.Bathroom, 4.3f, Upper, -3.3f, 2.0f, 1.65f, "FL_SmallTile");
                Paper("Living_W", RoomId.Living, -10.05f, 0f, 2.2f, Vector3.right, "WP_Living");
                Paper("Dining_N", RoomId.Dining, -0.3f, 0f, 4.7f, Vector3.back, "WP_Dining");
                Paper("Kitchen_S", RoomId.Kitchen, 7.8f, 0f, -0.3f, Vector3.forward, "WP_Kitchen");
                Paper("Bedroom_Kids", RoomId.Bedroom, -5.45f, Upper, 2.7f, Vector3.left, "WP_Bedroom");
                Paper("Kids_Void", RoomId.Kids, -1.35f, Upper, 2.7f, Vector3.left, "WP_Nursery");
                Paper("Study_Attic", RoomId.Study, 5.35f, Upper, 2.7f, Vector3.right, "WP_Study");
                return zones;
            }

            public override List<ApartmentRoom> Rooms()
            {
                var list = new List<ApartmentRoom>();
                var root = new GameObject("Rooms").transform;
                void Add(RoomId id, float y, float x0, float x1, float z0, float z1) => Room(root, list, id, At((x0 + x1) * 0.5f, y, (z0 + z1) * 0.5f), At(x1 - x0, H, z1 - z0), null);
                Add(RoomId.Living, 0f, -10.05f, -3.6f, -0.3f, 4.7f); Add(RoomId.Dining, 0f, -3.6f, 3.0f, -0.3f, 4.7f); Add(RoomId.Kitchen, 0f, 3.0f, 9.45f, -0.3f, 4.7f);
                Add(RoomId.Hallway, 0f, -10.05f, 9.45f, -2.4f, -0.3f); Add(RoomId.Laundry, 0f, 3.0f, 6.6f, -5.55f, -2.4f);
                Add(RoomId.Bedroom, Upper, -10.05f, -5.45f, 0.65f, 4.7f); Add(RoomId.Kids, Upper, -5.45f, -1.35f, 0.65f, 4.7f); Add(RoomId.Attic, Upper, 1.35f, 5.35f, 0.65f, 4.7f);
                Add(RoomId.Study, Upper, 5.35f, 9.45f, 0.65f, 4.7f); Add(RoomId.Gallery, Upper, -10.05f, 9.45f, -2.4f, 0.65f); Add(RoomId.Bathroom, Upper, 3.0f, 6.1f, -5.55f, -2.4f);
                return list;
            }

            // ------------------------------------------------------------------ props
            const float N0 = 4.625f, S0 = -0.225f;                    // inner faces of the north and south wall of the ground rooms
            const float HN = -0.375f, HS = -2.325f;                   // hall
            const float US = 0.725f, GN = 0.575f;                     // upper rooms, gallery side of the same wall

            public override PropRefs Props(List<Light> lights, List<Renderer> bulbs)
            {
                var refs = new PropRefs();
                Gameplay(refs);
                LivingRoom(lights, bulbs); DiningRoom(lights, bulbs); KitchenRoom(); HallAndStairs(); LaundryRoom();
                GalleryFloor(); BedroomRoom(lights, bulbs); Nursery(); StudyRoom(lights, bulbs); BathroomRoom(); AtticRoom(); Outside();

                void Pendant(string n, float x, float y, float z, Color c, float power, float range)
                {
                    var l = Put("Shared/SM_Shared_PendantLamp", "Pendant_" + n, At(x, y, z), 0f, false); CollectBulbs(l, bulbs);
                    PointLight("Light_" + n, At(x, y - 0.95f, z), c, power, range, lights);
                }
                Pendant("Living", -6.9f, CeilLow, 2.0f, Warm, 2.5f, 7.0f); Pendant("Kitchen", 6.1f, CeilLow, 1.9f, KitchenWarm, 2.5f, 7.0f); Pendant("Laundry", 4.8f, CeilLow, -3.3f, Warm, 2.1f, 5.2f);
                Pendant("HallW", -6.4f, CeilLow, -1.35f, Warm, 1.8f, 6.0f); Pendant("HallE", 5.4f, CeilLow, -1.35f, Warm, 1.8f, 6.0f);
                Pendant("Bedroom", -7.7f, CeilHigh, 2.5f, Warm, 2.2f, 6.0f); Pendant("Kids", -3.4f, CeilHigh, 2.4f, Warm, 2.2f, 5.8f); Pendant("Study", 7.3f, CeilHigh, 2.5f, Warm, 2.2f, 5.8f);
                PointLight("DiningFill", At(0f, 2.3f, 1.2f), Warm, 1.5f, 5.0f, lights);
                PointLight("AtticPractical", At(3.3f, Upper + 1.75f, 2.6f), KitchenWarm, 2.2f, 5.0f, lights);
                var vent = new Color(0.63f, 0.84f, 0.68f);
                PointLight("AtticVentLight", AtticMouth + At(0f, 0.55f, -0.75f), vent, 1.1f, 2.2f, lights); PointLight("KitchenVentLight", KitchenMouth + At(0f, 0.45f, -0.6f), vent, 1.1f, 2.2f, lights);
                PointLight("GalleryPractical", At(0f, Upper + 2.3f, -0.9f), Warm, 2.0f, 6.5f, lights); PointLight("GalleryWest", At(-7f, Upper + 2.3f, -0.9f), Warm, 1.7f, 6f, lights); PointLight("GalleryEast", At(7f, Upper + 2.3f, -0.9f), Warm, 1.7f, 6f, lights);
                PointLight("StairPractical", At(-0.25f, 4.4f, -6.0f), Warm, 2.2f, 5.6f, lights); PointLight("BathLamp", At(4.5f, Upper + 2.45f, -4.0f), Cool, 1.9f, 4.6f, lights);
                return refs;
            }

            static void Gameplay(PropRefs refs)
            {
                // front door: +z of the model looks into the house, the leaf opens outwards
                var door = Live(Put("Exterior/SM_Exterior_FrontDoor", "FrontDoor", FrontDoor, 0f)); var sfd = door.AddComponent<SwingingFrontDoor>();
                sfd.insidePoint = Point(door.transform, "InsidePoint", FrontDoor + Vector3.forward * 0.85f, Quaternion.identity); sfd.outsidePoint = Point(door.transform, "OutsidePoint", FrontDoor + At(0f, 1f, -1.1f), Quaternion.identity);

                Vector3 fuseAt = At(-3.0f, 1.22f, HS);
                var fuse = Live(Put("Hall/SM_Hall_BreakerBox", "FuseBox", fuseAt, 0f)); fuse.AddComponent<FuseBox>(); refs.fuseSpark = Point(fuse.transform, "SparkPoint", fuseAt + Vector3.forward * 0.22f, Quaternion.identity);
                Live(Put("Shared/SM_Shared_PasteBucket", "GlueBucket", At(-5.2f, 0f, -2.0f), 25f)).AddComponent<GlueBucket>();

                Live(Put("Kitchen/SM_Kitchen_Fridge", "RetroFridge", At(8.25f, 0f, 4.22f), 180f)).AddComponent<RetroFridge>();
                Live(Put("Laundry/SM_Laundry_WashingMachine", "WashingMachine", At(5.0f, 0f, -5.13f), 0f)).AddComponent<WashingMachine>();
                Live(Put("Laundry/SM_Laundry_LinenCloset", "LinenCloset", At(3.62f, 0f, -5.17f), 0f)).AddComponent<LinenCloset>();
                Live(Put("Laundry/SM_Laundry_Basket", "LaundryBasket", At(6.05f, 0f, -4.75f), 0f)).AddComponent<LaundryBasket>();
                Live(Put("Laundry/SM_Laundry_LinenCloset", "UpperLinenCloset", At(5.5f, Upper, -5.17f), 0f)).AddComponent<LinenCloset>();

                Bucket("PaintBucket_Gallery", "Hero", BucketHome, 0.9f, new Color(1f, 0.83f, 0.36f));
                Bucket("PaintBucket_Ground", "M", At(-9.2f, 0f, 0.35f), 1.1f, new Color(1f, 0.83f, 0.36f));
                Bucket("PaintBucket_Kitchen", "L", At(7.9f, 0f, 0.35f), 0.85f, new Color(0.5f, 0.89f, 0.76f));

                void Mouth(string n, Vector3 at) => refs.vents.Add(Point(props, n, at + Vector3.back * 0.3f, Quaternion.LookRotation(Vector3.back)));
                Put("Kit/Kit_Chute_AtticMouth", "Vent_AtticMouth", At(AtticMouth.x, Upper, N0), 180f); Put("Kit/Kit_Chute_KitchenExit", "Vent_KitchenMouth", At(KitchenMouth.x, 0.32f, N0), 180f);
                Mouth("AtticExit", AtticMouth); Mouth("KitchenExit", KitchenMouth);
            }

            static void Bucket(string name, string size, Vector3 at, float scale, Color paint)
            {
                var b = Live(Put("Shared/SM_Shared_PaintBucket_" + size, name, at, 20f, false, Vector3.one * scale));
                var all = b.GetComponentsInChildren<Transform>();
                foreach (var t in all.Where(t => t != null && t.name.EndsWith("_Lid")).ToList()) Object.DestroyImmediate(t.gameObject);      // an open bucket spills better
                var cc = b.AddComponent<CapsuleCollider>(); cc.radius = 0.16f / scale; cc.height = 0.33f / scale; cc.center = Vector3.up * (0.165f / scale);
                b.AddComponent<Rigidbody>().isKinematic = true;
                var kb = b.AddComponent<KnockablePaintBucket>(); kb.paintColor = paint; kb.paintSurface = b.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("_Paint"));
            }

            static void LivingRoom(List<Light> lights, List<Renderer> bulbs)
            {
                Glazing("Window_Living", At(-7.0f, 0f, 4.7f), Vector3.back);
                Set_("Living_Sofa", -7.0f, 0f, 3.95f, 180f); Set_("Living_CoffeeTable", -7.0f, 0f, 2.85f, 0f); Set_("Living_Rug", -7.0f, 0.004f, 3.0f, 0f, false); Deco("Living_Magazines", -6.8f, 0.465f, 2.85f, 170f);
                Set_("Living_RecordConsole", -9.05f, 0f, 4.34f, 180f); Set_("Living_SideTable", -5.45f, 0f, 4.2f, 0f); Deco("Living_Vase", -5.45f, 0.52f, 4.22f, 0f);
                var lamp = Set_("Living_FloorLamp", -4.95f, 0f, 4.3f, 0f); CollectBulbs(lamp, bulbs); PointLight("Light_FloorLamp", At(-4.95f, 1.3f, 4.1f), Warm, 1.0f, 3.2f, lights);
                Set_("Study_Bookcase", -3.86f, 0f, 3.55f, -90f); Set_("Living_Armchair", -4.75f, 0f, 3.2f, -115f);
                Set_("Living_TV", -8.45f, 0f, 0.02f, 0f); Set_("Living_FishbowlStand", -7.62f, 0f, 0.0f, 0f); Set_("Living_StandingRadio", -4.7f, 0f, -0.03f, 0f); Set_("Living_Ficus", -9.65f, 0f, -0.0f, 0f);
                Deco("Living_WallClock", -5.0f, 2.05f, N0, 180f); Deco("Living_Art_Shapes", -8.9f, 1.75f, N0, 180f); Deco("Living_Art_City", -4.7f, 1.75f, S0, 0f);
                Put("Shared/SM_Shared_DropCloth_Floor", "DropCloth", At(-9.25f, 0.015f, 2.25f), 90f, false, At(0.8f, 1f, 0.8f)); Put("Shared/SM_Shared_PaintTray", "PaintTray", At(-9.45f, 0.03f, 2.55f), 60f, false);
                Put("Shared/SM_Shared_Stepladder_S", "Stepladder", At(-9.45f, 0f, 3.45f), 90f);
            }

            static void DiningRoom(List<Light> lights, List<Renderer> bulbs)
            {
                Set_("Dining_Table", 0f, 0f, 3.3f, 0f); Set_("Dining_Tablecloth", 0f, 0f, 3.3f, 0f, false); Deco("Dining_FruitBowl", 0f, 0.8f, 3.3f, 0f); Deco("Dining_Plate", -0.45f, 0.802f, 3.15f, 0f); Deco("Dining_Plate", 0.45f, 0.802f, 3.15f, 0f); Deco("Dining_Glass", -0.25f, 0.802f, 3.05f, 0f);
                Set_("Dining_Chair", -0.45f, 0f, 2.62f, 0f); Set_("Dining_Chair", 0.5f, 0f, 2.58f, -8f); Set_("Dining_Chair", -1.2f, 0f, 3.3f, 90f); Set_("Dining_Chair", 1.2f, 0f, 3.35f, -95f);
                Set_("Dining_Chair", 2.6f, 0f, 3.2f, -90f); Set_("Dining_Buffet", -1.9f, 0f, 0.05f, 0f); Deco("Dining_PlateStack", -2.35f, 0.856f, 0.03f, 0f); Deco("Dining_Candlesticks", -1.35f, 0.856f, 0.03f, 0f); Deco("Dining_Vase", -1.85f, 0.856f, 0.0f, 0f);
                Deco("Dining_Mirror", -1.9f, 1.6f, S0, 0f); Deco("Gallery_Art_BirdA", 1.2f, 1.7f, S0, 0f); Deco("Gallery_Art_BirdB", 1.85f, 1.7f, S0, 0f);
                Put("Shared/SM_Shared_PaintCanStack", "PaintCanStack", At(-3.05f, 0f, 4.3f), 150f); Put("Shared/SM_Shared_Sawhorse", "Sawhorse", At(2.1f, 0f, 0.35f), 90f); Put("Shared/SM_Shared_WallpaperRoll_B", "WallpaperRoll", At(2.1f, 0.6f, 0.35f), 0f, false);
                Put("Shared/SM_Shared_WallpaperRoll_Unrolling", "WallpaperUnrolling", At(2.3f, 0.016f, 4.0f), 60f, false);
                var c = Set_("Dining_Chandelier", 0f, CeilHigh, 2.55f, 0f); CollectBulbs(c, bulbs); PointLight("Light_Chandelier", At(0f, CeilHigh - 2.3f, 2.55f), Warm, 2.6f, 7.0f, lights);
                Glazing("Window_DiningHigh", At(0f, Upper, 4.7f), Vector3.back);
            }

            static void KitchenRoom()
            {
                Glazing("Window_Kitchen", At(9.45f, 0f, 3.2f), Vector3.left);
                Set_("Kitchen_LowerCabinet_1m", 4.95f, 0f, 4.315f, 180f); Set_("Kitchen_SinkUnit", 5.95f, 0f, 4.315f, 180f); Set_("Kitchen_LowerCabinet_Drawers", 6.70f, 0f, 4.315f, 180f); Set_("Kitchen_Stove", 7.39f, 0f, 4.29f, 180f);
                Set_("Kitchen_UpperCabinet_1m", 4.95f, 1.3f, N0, 180f); Set_("Kitchen_UpperCabinet_1m", 5.95f, 1.3f, N0, 180f); Set_("Kitchen_UpperCabinet_05m", 6.70f, 1.3f, N0, 180f); Deco("Kitchen_PotRail", 7.4f, 2.05f, N0, 180f);
                Deco("Kitchen_Kettle", 7.6f, 0.94f, 4.15f, 200f); Deco("Kitchen_DishRack", 4.9f, 0.9f, 4.35f, 180f); Deco("Kitchen_BreadBox", 6.7f, 0.9f, 4.4f, 180f); Deco("Kitchen_Jars", 5.3f, 0.9f, 4.45f, 180f);
                Set_("Kitchen_Table", 8.35f, 0f, 1.95f, 90f); Set_("Kitchen_Stool", 7.75f, 0f, 1.55f, 0f); Set_("Kitchen_Stool", 8.5f, 0f, 1.15f, 0f); Deco("Kitchen_FlourBag", 8.4f, 0.75f, 2.2f, -90f); Deco("Kitchen_MilkBottle", 8.3f, 0.75f, 1.8f, -90f); Deco("Kitchen_Cup", 8.15f, 0.75f, 1.95f, 30f);
                Set_("Kitchen_TrashBin", 9.05f, 0f, 4.3f, 180f); Deco("Kitchen_Broom", 9.25f, 0f, 2.05f, -90f); Deco("Kitchen_Mop", 9.22f, 0f, 1.75f, -90f);
                Deco("Kitchen_WallClock", 8.25f, 2.15f, N0, 180f); Deco("Kitchen_Calendar", 3.075f, 1.6f, 3.3f, 90f); Deco("Kitchen_SpiceRack", 3.075f, 1.45f, 3.9f, 90f); Deco("Kitchen_TeaTowels", 3.075f, 1.05f, 0.4f, 90f); Deco("Kitchen_Art_Fruit", 3.075f, 1.7f, 0.4f, 90f);
            }

            static void HallAndStairs()
            {
                Set_("Hall_CoatRack", -9.6f, 0f, -0.78f, 135f); Deco("Hall_Doormat", -9.05f, 0.002f, -1.85f, 0f); Deco("Hall_UmbrellaStand", -7.95f, 0f, -2.08f, 0f); Set_("Hall_ShoeRack", -8.3f, 0f, HN - 0.17f, 180f);
                Set_("Hall_PhoneTable", -1.6f, 0f, HN - 0.21f, 180f); Deco("Hall_Phone", -1.6f, 0.705f, HN - 0.2f, 180f); Deco("Hall_Mirror", -1.6f, 1.6f, HN, 180f); Deco("Hall_KeyHooks", -7.75f, 1.5f, HS, 0f); Deco("Hall_MailShelf", -7.1f, 1.2f, HS, 0f);
                Deco("Stairs_FamilyPhoto_A", 0.6f, 1.9f, HN, 180f); Deco("Stairs_FamilyPhoto_B", 1.3f, 1.8f, HN, 180f); Deco("Stairs_FamilyPhoto_C", 1.9f, 1.95f, HN, 180f);
                Set_("Gallery_Bench", 1.6f, 0f, HN - 0.21f, 180f);
                Deco("Stairs_FamilyPhoto_B", -2.075f, 2.2f, -3.2f, 90f); Deco("Stairs_FamilyPhoto_A", -2.075f, 2.9f, -4.4f, 90f); Deco("Stairs_FamilyPhoto_C", 1.575f, 4.2f, -4.2f, -90f);
                Set_("Stairs_SmallTable", 1.3f, Upper * 0.5f, -6.35f, 0f); Deco("Stairs_WindowPlant", 1.3f, Upper * 0.5f + 0.62f, -6.35f, 0f); Deco("Living_Art_City", -0.25f, 3.3f, -6.625f, 0f);
                Put("Shared/SM_Shared_Newspaper_Stack", "Newspapers", At(8.9f, 0f, -0.65f), 160f); Put("Shared/SM_Shared_Stepladder_L", "TallLadder", At(8.95f, 0f, -1.75f), 90f);
            }

            static void LaundryRoom()
            {
                var line = Set_("Laundry_Clothesline", 4.8f, 2.12f, -4.35f, 0f, false); line.transform.localScale = At(1.13f, 0.9f, 1f);
                Set_("Laundry_IroningBoard", 6.2f, 0f, -3.35f, 90f); Deco("Laundry_Iron", 6.2f, 0.87f, -3.2f, 100f); Set_("Laundry_WashTub", 3.45f, 0f, -4.2f, 0f); Set_("Laundry_Shelf", 3.075f, 1.45f, -3.4f, 90f); Deco("Laundry_DetergentBox", 3.22f, 1.485f, -3.6f, 90f); Deco("Laundry_SoapFlakes", 3.22f, 1.485f, -3.2f, 90f);
            }

            static void GalleryFloor()
            {
                Set_("Gallery_Bench", -4.6f, Upper, HS + 0.22f, 0f); Set_("Gallery_PlantStand", 0.95f, Upper, 0.3f, 0f); Deco("Gallery_Art_BirdA", -5.0f, Upper + 1.7f, HS, 0f); Deco("Gallery_Art_BirdB", -4.2f, Upper + 1.7f, HS, 0f);
                foreach (float x in new[] { -9.0f, -5.45f, 5.35f, 9.0f }) Deco("Gallery_WallSconce", x, Upper + 1.75f, GN, 180f);
                Put("Shared/SM_Shared_PaintCanStack", "PaintCanStack", At(-1.05f, Upper, 0.3f), 0f, true, Vector3.one * 0.9f); Put("Shared/SM_Shared_Toolbox", "Toolbox", At(2.0f, Upper, 0.33f), 170f); Put("Shared/SM_Shared_Radio", "Radio", At(2.25f, Upper, -2.1f), 10f);
                Put("Shared/SM_Shared_Stepladder_L", "TallLadder", At(-9.4f, Upper, -1.0f), 90f); Put("Shared/SM_Shared_DropCloth_Folded", "Cloths", At(7.3f, Upper, -2.05f), 0f); Set_("Attic_Box_M", 8.95f, Upper, -1.9f, 12f);
            }

            static void BedroomRoom(List<Light> lights, List<Renderer> bulbs)
            {
                Glazing("Window_Bedroom", At(-7.7f, Upper, 4.7f), Vector3.back);
                Set_("Bedroom_Bed", -9.12f, Upper, 3.45f, 180f); Set_("Bedroom_Nightstand", -8.0f, Upper, 4.3f, 180f); Deco("Bedroom_AlarmClock", -8.1f, Upper + 0.495f, 4.25f, 180f);
                var l = Deco("Bedroom_TableLamp", -7.9f, Upper + 0.495f, 4.4f, 180f); CollectBulbs(l, bulbs);
                Set_("Bedroom_Wardrobe", -6.25f, Upper, 4.29f, 180f); Set_("Bedroom_ChestOfDrawers", -9.25f, Upper, US + 0.29f, 0f); Set_("Bedroom_Vanity", -6.2f, Upper, US + 0.24f, 0f); Deco("Bedroom_PerfumeSet", -6.45f, Upper + 0.74f, US + 0.26f, 0f); Deco("Bedroom_Vase", -5.85f, Upper + 0.74f, US + 0.2f, 0f);
                Deco("Bedroom_Slippers", -8.05f, Upper, 3.0f, 80f); Deco("Bedroom_Art_Flowers", -9.975f, Upper + 1.75f, 2.0f, 90f);
            }

            static void Nursery()
            {
                Set_("Nursery_ChildBed", -4.9f, Upper, 3.82f, 180f); Set_("Nursery_ToyChest", -2.95f, Upper, 4.33f, 180f); Deco("Nursery_PlushCat", -2.75f, Upper + 0.58f, 4.3f, 170f); Deco("Nursery_PlushBear", -4.95f, Upper + 0.47f, 4.25f, 180f);
                Set_("Nursery_RockingHorse", -1.95f, Upper, 4.0f, 215f); Set_("Nursery_ToyCar", -4.75f, Upper, 1.35f, 60f); Set_("Nursery_BlockTower", -2.0f, Upper, 1.15f, 200f); Set_("Nursery_ToyDrum", -4.05f, Upper, 4.35f, 0f); Set_("Nursery_Ball", -4.2f, Upper, 2.95f, 0f);
                Deco("Nursery_Mobile", -4.9f, CeilHigh, 3.4f, 0f); Deco("Nursery_HeightChart", -2.35f, Upper, US, 0f); Deco("Nursery_PictureBooks", -3.95f, Upper, 3.55f, 30f);
            }

            static void StudyRoom(List<Light> lights, List<Renderer> bulbs)
            {
                Glazing("Window_Study", At(9.45f, Upper, 2.95f), Vector3.left);
                Set_("Study_Desk", 7.2f, Upper, 4.29f, 180f); Deco("Study_Typewriter", 7.25f, Upper + 0.76f, 4.25f, 180f); Deco("Study_PencilCup", 7.7f, Upper + 0.76f, 4.35f, 0f);
                var l = Deco("Study_DeskLamp", 6.7f, Upper + 0.76f, 4.4f, 160f); CollectBulbs(l, bulbs);
                Set_("Study_SwivelChair", 7.35f, Upper, 3.55f, 20f); Set_("Study_FilingCabinet", 8.35f, Upper, 4.33f, 180f); Deco("Nursery_Globe", 8.35f, Upper + 1.3f, 4.33f, 200f); Set_("Study_Bookcase", 5.95f, Upper, 4.44f, 180f); Set_("Study_Wastebasket", 8.0f, Upper, 3.85f, 0f);
                Live(Deco("Study_PaintingSafe", 8.7f, Upper + 1.5f, US, 0f)); Deco("Study_WallMap", 7.2f, Upper + 1.75f, N0, 180f); Deco("Study_Diploma", 6.0f, Upper + 1.7f, US, 0f);
            }

            static void BathroomRoom()
            {
                Set_("Bathroom_Bathtub", 3.98f, Upper, -5.08f, 0f); Set_("Bathroom_Sink", 6.025f, Upper, -3.85f, -90f); Set_("Bathroom_MirrorCabinet", 6.025f, Upper + 1.15f, -3.85f, -90f); Deco("Bathroom_TowelRail", 3.075f, Upper + 1.1f, -3.5f, 90f); Set_("Bathroom_Hamper", 5.72f, Upper, -2.75f, -90f);
                Deco("Bathroom_BathMat", 4.0f, Upper + 0.015f, -4.35f, 0f); Deco("Bathroom_RubberDuck", 4.55f, Upper + 0.6f, -5.42f, 30f); Deco("Bathroom_ToiletPaper", 3.35f, Upper, -2.8f, 40f); Deco("Bathroom_Bottles", 3.4f, Upper + 0.6f, -5.42f, 0f);
            }

            static void AtticRoom()
            {
                Set_("Attic_Box_L", 4.85f, Upper, 4.25f, 185f); Set_("Attic_Box_M", 4.85f, Upper + 0.55f, 4.28f, 172f); Set_("Attic_Box_Open", 1.95f, Upper, 1.25f, 100f); Set_("Attic_Box_S", 3.05f, Upper, 4.35f, 170f);
                Set_("Attic_Trunk", 2.1f, Upper, 4.28f, 180f); Set_("Attic_SuitcaseStack", 1.85f, Upper, 3.35f, 95f); Set_("Attic_DressForm", 4.8f, Upper, 1.15f, 200f); Set_("Attic_SheetedChair", 4.58f, Upper, 2.85f, -90f);
                Deco("Attic_Frames", 5.275f, Upper, 2.0f, -90f); Deco("Attic_Lantern", 3.05f, Upper + 0.26f, 4.35f, 0f); Deco("Attic_XmasBox", 1.75f, Upper, 2.35f, 80f);
            }

            /// <summary>What the windows show. No colliders: nobody goes there, and the painter's NavMesh must not either.</summary>
            static void Outside()
            {
                for (int i = 0; i < 12; i++) for (int j = 0; j < 3; j++) Put("Exterior/SM_Exterior_Lawn_2m", "Lawn", At(-10f + i * 2f, -0.45f, 5.8f + j * 2f), 0f, false);
                for (int j = 0; j < 4; j++) for (int i = 0; i < 2; i++) Put("Exterior/SM_Exterior_Lawn_2m", "Lawn", At(10.6f + i * 2f, -0.45f, 3.8f - j * 2f), 0f, false);
                for (int i = 0; i < 12; i++) Put("Exterior/SM_Exterior_Fence_2m", "Fence", At(-10f + i * 2f, -0.45f, 10.9f), 180f, false);
                Put("Exterior/SM_Exterior_Van", "Van", At(-4.6f, -0.45f, 8.6f), -75f, false); Put("Exterior/SM_Exterior_Bush_A", "Bush", At(-8.8f, -0.45f, 7.6f), 0f, false); Put("Exterior/SM_Exterior_Bush_B", "Bush", At(-7.3f, -0.45f, 9.6f), 0f, false); Put("Exterior/SM_Exterior_Bush_A", "Bush", At(12.2f, -0.45f, 3.4f), 90f, false); Put("Exterior/SM_Exterior_Bush_B", "Bush", At(12.6f, -0.45f, 1.6f), 0f, false);
            }
        }
    }
}
