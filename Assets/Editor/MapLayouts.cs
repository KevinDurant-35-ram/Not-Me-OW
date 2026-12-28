using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SixtyFun.EditorTools
{
    /// <summary>
    /// The two playable maps. Both contain the same five rooms (hallway, living room, kitchen, bedroom, bathroom), the
    /// same gameplay furniture (3 windows, front door, supply stack, fuse box, glue bucket, 5 appliances, 3 vents,
    /// 3 traps, 3 paint buckets) and ~11 renovation zones, so every system works on both - but the floor plans, room
    /// sizes, sight lines, routes and mood are different.
    /// </summary>
    public static partial class SixtySecondsPrototypeBuilder
    {
        class PropRefs { public Transform fuseSpark; public List<Transform> vents = new List<Transform>(); public List<Transform> perches = new List<Transform>(); }

        abstract class MapLayout
        {
            public abstract MapId Id { get; }
            public string ScenePath => ScenePathFor(Id);
            public float ceiling = 3.1f;
            // mood
            // v8 5.6: RetroFlat sunset keeps a warm key but gets a cool sky fill + cooler ambient (was all-orange)
            public Color sunColor = new Color(1f, 0.8f, 0.6f);
            public float sunIntensity = 2.2f;
            public Vector3 sunDirection = new Vector3(0.86f, -0.42f, 0.28f);
            public Color fillColor = new Color(0.6f, 0.72f, 1f);
            public float fillIntensity = 0.45f;
            public Vector3 fillDirection = new Vector3(-0.55f, -0.55f, -0.35f);
            public Color skyTint = new Color(0.62f, 0.55f, 0.5f), groundColor = new Color(0.42f, 0.36f, 0.3f);
            public float skyExposure = 1.25f, atmosphere = 1.25f;
            public Color ambientSky = new Color(0.58f, 0.6f, 0.66f), ambientEquator = new Color(0.52f, 0.47f, 0.42f), ambientGround = new Color(0.3f, 0.25f, 0.22f);
            public float postExposure = -0.04f, saturation = 4f, temperature = 2f;
            public Color colorFilter = new Color(1f, 0.97f, 0.93f), vignetteColor = new Color(0.16f, 0.1f, 0.08f), bloomTint = new Color(1f, 0.9f, 0.78f);
            // spawns & cameras
            public Vector3 painterSpawn, catSpawn, birdSpawn, orbitCenter, tutorialMarker, previewEye, previewLook;
            public float painterYaw, catYaw, birdYaw;

            public abstract void Shell();
            public abstract List<RenovationZone> Zones();
            public abstract List<ApartmentRoom> Rooms();
            public abstract PropRefs Props(List<Light> lights, List<Renderer> bulbs);
        }

        // =========================================================================================== shared props
        static Color Warm => new Color(1f, 0.74f, 0.48f);
        static Color KitchenWarm => new Color(1f, 0.82f, 0.62f);
        static Color Cool => new Color(0.86f, 0.9f, 1f);

        static ApartmentRoom Room(Transform root, List<ApartmentRoom> list, RoomId id, Vector3 c, Vector3 size, Vector3? arch)
        {
            var go = new GameObject("Room_" + id);
            go.transform.SetParent(root, false);
            go.transform.position = c;
            var r = go.AddComponent<ApartmentRoom>();
            r.id = id; r.size = size;
            r.flyPoint = Point(go.transform, "FlyPoint", c + new Vector3(0.8f, 1.95f, 0.7f), Quaternion.identity);
            if (arch.HasValue) r.archPoint = Point(go.transform, "ArchPoint", arch.Value, Quaternion.identity);
            list.Add(r);
            return r;
        }

        /// <summary>Open vintage window (bird entry, yeet exit). wallPoint = wall centre line at floor level.</summary>
        static void WindowAt(string n, RoomId room, Vector3 wallPoint, Vector3 inward)
        {
            var w = Place("Props/Prop_VintageWindow", n, wallPoint + Vector3.up * 0.9f, Quaternion.LookRotation(inward).eulerAngles.y, false);
            bool loft = buildingMap == MapId.SunnyLoft;
            Decor(loft ? "Env_LoftBlind" : "Env_RetroDrapes", n + "_Dressing",
                wallPoint + Vector3.up * 0.9f, Quaternion.LookRotation(inward).eulerAngles.y, false);
            var sill = Box(n + "_Sill", props, wallPoint + Vector3.up * 0.87f + inward * 0.11f,
                new Vector3(1.93f, 0.065f, 0.29f), mats[loft ? "LoftTrim" : "DoorTrim"], true, false);
            sill.transform.rotation = Quaternion.LookRotation(inward);
            var bc = w.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.75f, 0); bc.size = new Vector3(1.6f, 1.5f, 0.2f); bc.isTrigger = false;
            var wl = w.AddComponent<WindowLatch>();
            wl.room = room;
            wl.insidePoint = Point(w.transform, "InsidePoint", wallPoint + inward * 1.2f, Quaternion.LookRotation(inward));
            wl.outsidePoint = Point(w.transform, "OutsidePoint", wallPoint - inward * 1.8f + Vector3.up * 0.9f, Quaternion.LookRotation(inward));
        }

        static void SupplyAt(Vector3 pos, float yaw, Vector3 chew)
        {
            var supply = Place("Props/Prop_SupplyStack", "SupplyStack", pos, yaw);
            var ss = supply.AddComponent<SupplyStack>();
            ss.chewPoint = Point(supply.transform, "ChewPoint", chew, Quaternion.identity);
            var debris = new GameObject("ChewedDebris"); debris.transform.SetParent(supply.transform, false);
            for (int i = 0; i < 7; i++)
            {
                var d = Box("Scrap" + i, debris.transform, chew + new Vector3(Random.Range(-0.6f, 0.6f), 0.02f, Random.Range(-0.3f, 0.2f)), new Vector3(0.12f, 0.03f, 0.08f), mats["Debris"], false, false);
                d.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            }
            debris.SetActive(false);
            ss.chewedDebris = debris;
        }

        static void GlueAt(Vector3 pos, float yaw) { Place("Props/Prop_GlueBucket", "GlueBucket", pos, yaw).AddComponent<GlueBucket>(); }

        static void FuseAt(PropRefs refs, Vector3 pos, float yaw, Vector3 inward)
        {
            var fuse = Place("Props/Prop_FuseBox", "FuseBox", pos, yaw);
            fuse.AddComponent<FuseBox>();
            refs.fuseSpark = Point(fuse.transform, "SparkPoint", pos + inward * 0.15f, Quaternion.LookRotation(inward));
        }

        static void VentAt(PropRefs refs, string n, Vector3 wallSurface, Vector3 inward)
        {
            var v = Place("Props/Prop_VentGrate", n, wallSurface + inward * 0.035f, Quaternion.LookRotation(inward).eulerAngles.y, false);
            refs.vents.Add(Point(v.transform, "MouseExit", wallSurface + inward * 0.3f, Quaternion.LookRotation(inward)));
        }

        /// <summary>Front door in a wall opening. inward = direction into the flat.</summary>
        static void FrontDoorAt(Vector3 pos, Vector3 inward)
        {
            float yaw = Quaternion.LookRotation(inward).eulerAngles.y;
            var door = Place("Props/Prop_FrontDoor", "FrontDoor", pos, yaw, false);
            var sfd = door.AddComponent<SwingingFrontDoor>();
            sfd.insidePoint = Point(door.transform, "InsidePoint", pos + inward * 0.85f, Quaternion.LookRotation(inward));
            sfd.outsidePoint = Point(door.transform, "OutsidePoint", pos - inward * 1.8f + Vector3.up, Quaternion.LookRotation(inward));
            var leaf = SfUtil.FindDeep(door.transform, "DoorLeaf_Pivot");
            if (leaf != null) { var bc = leaf.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0.6f, 1.09f, 0); bc.size = new Vector3(1.18f, 2.18f, 0.08f); }
        }

        static void PendantAt(string n, Vector3 floorPos, Color c, float intensity, float range, List<Light> lights, List<Renderer> bulbs)
        {
            var pl = Place("Environment/Env_PendantLamp", "Pendant_" + n, new Vector3(floorPos.x, H, floorPos.z), 0f, false);
            CollectBulbs(pl, bulbs);
            PointLight("Light_" + n, new Vector3(floorPos.x, H - 0.85f, floorPos.z), c, intensity, range, lights);
        }

        static void BucketAt(string n, Vector3 p, Color c, string matName)
        {
            var b = Place("Props/Prop_PaintBucket", n, p, Random.Range(0f, 360f), false);
            var cc = b.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 0.16f, 0); cc.radius = 0.16f; cc.height = 0.32f;
            b.AddComponent<Rigidbody>().isKinematic = true;
            var kb = b.AddComponent<KnockablePaintBucket>();
            kb.paintColor = c;
            var surf = SfUtil.FindDeep(b.transform, "Paint_Surface");
            if (surf != null && matName != null) foreach (var r in surf.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mats[matName];
        }

        static void TrapAt(string n, Vector3 p, float yaw)
        {
            var t = Place("Props/Prop_Mousetrap", n, p, yaw, false);
            var bc = t.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.03f, 0); bc.size = new Vector3(0.14f, 0.06f, 0.24f);
            t.AddComponent<Mousetrap>();
            // v6: mice must be able to step ONTO traps - never carve them out of the NavMesh
            t.AddComponent<Unity.AI.Navigation.NavMeshModifier>().ignoreFromBuild = true;
        }

        static void Perch(PropRefs refs, string n, Vector3 p) => refs.perches.Add(Point(props, "Perch_" + n, p, Quaternion.identity));

        /// <summary>Set dressing (no gameplay): fitted box collider unless it is flat.</summary>
        static GameObject Decor(string model, string n, Vector3 p, float yaw, bool collider = true)
        {
            var go = Place("Environment/" + model, n, p, yaw, collider);
            GameObjectUtilityStatic(go);
            return go;
        }

        static void GameObjectUtilityStatic(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>())
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(t.gameObject, UnityEditor.StaticEditorFlags.BatchingStatic);
        }

        static void FloorLampAt(string n, Vector3 p, List<Light> lights, List<Renderer> bulbs)
        {
            var l = Decor("Env_FloorLamp", n, p, 0f);
            CollectBulbs(l, bulbs);
            PointLight("Light_" + n, p + Vector3.up * 1.45f, Warm, 1.1f, 3.6f, lights);
        }

        static void Tree(Transform parent, Vector3 p, float s)
        {
            Box("Trunk", parent, p + Vector3.up * 1.6f * s, new Vector3(0.35f, 3.2f, 0.35f) * s, mats["TreeTrunk"], true, false);
            var a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(a.GetComponent<Collider>());
            a.name = "Canopy"; a.transform.SetParent(parent, false);
            a.transform.position = p + Vector3.up * 4f * s; a.transform.localScale = new Vector3(3.2f, 2.8f, 3.2f) * s;
            a.GetComponent<Renderer>().sharedMaterial = mats["TreeLeaves"];
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.name = "Canopy2"; b.transform.SetParent(parent, false);
            b.transform.position = p + new Vector3(0.8f, 4.9f, 0.4f) * s; b.transform.localScale = new Vector3(2.2f, 2f, 2.2f) * s;
            b.GetComponent<Renderer>().sharedMaterial = mats["TreeLeavesLight"];
        }

        // ###########################################################################################
        // MAP 1 - RETRO FLAT: cross-shaped 70s flat around a central hallway (reworked & re-dressed)
        // ###########################################################################################
        class RetroFlat : MapLayout
        {
            public override MapId Id => MapId.RetroFlat;

            public RetroFlat()
            {
                ceiling = 3.1f;
                painterSpawn = new Vector3(0.2f, 0f, -0.1f); painterYaw = -90f;
                catSpawn = new Vector3(-6.4f, 0, 1.2f); catYaw = 90f;
                birdSpawn = new Vector3(5.2f, 1.9f, -1.1f); birdYaw = -90f;
                orbitCenter = new Vector3(0, 1.9f, 0);
                tutorialMarker = new Vector3(-4.25f, 0f, 0f);
                previewEye = new Vector3(-3.6f, 1.75f, -2.1f);
                previewLook = new Vector3(-7.8f, 0.85f, 1.4f);
            }

            public override void Shell()
            {
                var plaster = mats["WallPlaster"]; var hall = mats["HallWallpaper"]; var bath = mats["BathTiles"];
                // Living (west) x[-8.6,-3.1] z[-2.5,2.5]
                Wall("Wall_Living_W", new Vector3(-8.6f, 0, -2.5f), new Vector3(-8.6f, 0, 2.5f), plaster, true, new Opening(2.5f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Living_N", new Vector3(-8.6f, 0, 2.5f), new Vector3(-3.1f, 0, 2.5f), plaster);
                Wall("Wall_Living_S", new Vector3(-3.1f, 0, -2.5f), new Vector3(-8.6f, 0, -2.5f), plaster, true, new Opening(1.15f, 1.1f, 0f, 2.3f));   // v6: door to the kids room
                Wall("Wall_Living_Hall", new Vector3(-3.1f, 0, 2.5f), new Vector3(-3.1f, 0, -2.5f), hall, true, new Opening(2.5f, 1.5f, 0f, 2.4f));
                // Kitchen (east) x[3.1,8.1] z[-2.25,2.25]
                Wall("Wall_Kitchen_E", new Vector3(8.1f, 0, 2.25f), new Vector3(8.1f, 0, -2.25f), plaster, true, new Opening(2.25f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Kitchen_N", new Vector3(3.1f, 0, 2.25f), new Vector3(8.1f, 0, 2.25f), plaster);
                Wall("Wall_Kitchen_S", new Vector3(8.1f, 0, -2.25f), new Vector3(3.1f, 0, -2.25f), plaster, true, new Opening(0.85f, 1.1f, 0f, 2.3f));   // v6: door to the study
                Wall("Wall_Kitchen_Hall", new Vector3(3.1f, 0, -2.25f), new Vector3(3.1f, 0, 2.25f), hall, true, new Opening(2.25f, 1.5f, 0f, 2.4f));
                // Hallway spine x[-3.1,3.1] z[-1.4,1.4]
                Wall("Wall_Hall_N", new Vector3(-3.1f, 0, 1.4f), new Vector3(3.1f, 0, 1.4f), hall, true, new Opening(3.1f, 1.5f, 0f, 2.4f));
                Wall("Wall_Hall_S", new Vector3(3.1f, 0, -1.4f), new Vector3(-3.1f, 0, -1.4f), hall, true, new Opening(4.7f, 1.5f, 0f, 2.2f), new Opening(1.3f, 1.2f, 0f, 2.2f));
                // Bedroom (north) x[-2.4,2.4] z[1.4,5.9]
                Wall("Wall_Bed_W", new Vector3(-2.4f, 0, 1.4f), new Vector3(-2.4f, 0, 5.9f), plaster);
                Wall("Wall_Bed_E", new Vector3(2.4f, 0, 5.9f), new Vector3(2.4f, 0, 1.4f), plaster);
                Wall("Wall_Bed_N", new Vector3(-2.4f, 0, 5.9f), new Vector3(2.4f, 0, 5.9f), plaster, true, new Opening(2.4f, 1.6f, 0.9f, 2.4f));
                // Bathroom nook (south) x[-2.9,-0.3] z[-3.8,-1.4]
                Wall("Wall_Bath_W", new Vector3(-2.9f, 0, -1.4f), new Vector3(-2.9f, 0, -3.8f), bath, false);
                Wall("Wall_Bath_E", new Vector3(-0.3f, 0, -3.8f), new Vector3(-0.3f, 0, -1.4f), bath, false);
                Wall("Wall_Bath_S", new Vector3(-2.9f, 0, -3.8f), new Vector3(-0.3f, 0, -3.8f), bath, false);
                // Outside landing behind the front door (dim stairwell)
                Wall("Wall_Landing_W", new Vector3(0.6f, 0, -1.4f), new Vector3(0.6f, 0, -3.6f), mats["Concrete"], false);
                Wall("Wall_Landing_E", new Vector3(3.1f, 0, -3.6f), new Vector3(3.1f, 0, -1.4f), mats["Concrete"], false);
                Wall("Wall_Landing_S", new Vector3(0.6f, 0, -3.6f), new Vector3(3.1f, 0, -3.6f), mats["Concrete"], false);

                // v6 KIDS ROOM (south of the living room) x[-8.6,-3.1] z[-6,-2.5]
                var kidsWall = mats["WallPlaster"];
                Wall("Wall_Kids_W", new Vector3(-8.6f, 0, -2.5f), new Vector3(-8.6f, 0, -6f), kidsWall, true, new Opening(1.75f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Kids_S", new Vector3(-8.6f, 0, -6f), new Vector3(-3.1f, 0, -6f), kidsWall);
                Wall("Wall_Kids_E", new Vector3(-3.1f, 0, -6f), new Vector3(-3.1f, 0, -2.5f), kidsWall);
                // v6 STUDY (south of the kitchen) x[3.25,8.1] z[-5.6,-2.25]
                Wall("Wall_Study_E", new Vector3(8.1f, 0, -2.25f), new Vector3(8.1f, 0, -5.6f), plaster, true, new Opening(1.675f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Study_S", new Vector3(8.1f, 0, -5.6f), new Vector3(3.25f, 0, -5.6f), plaster);
                Wall("Wall_Study_W", new Vector3(3.25f, 0, -5.6f), new Vector3(3.25f, 0, -2.25f), plaster);
                var ceilK = Box("Ceiling_Kids", apartment, new Vector3(-5.85f, H + 0.05f, -5.0f), new Vector3(5.7f, 0.1f, 2.2f), mats["Ceiling"]);
                ceilK.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                var ceilS = Box("Ceiling_Study", apartment, new Vector3(5.675f, H + 0.05f, -4.8f), new Vector3(5.15f, 0.1f, 1.8f), mats["Ceiling"]);
                ceilS.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

                Floor("Floor_Hall", -3.1f, 3.1f, -1.4f, 1.4f, mats["Parquet"]);
                Floor("Floor_Living", -8.6f, -3.1f, -2.5f, 2.5f, mats["Parquet"]);
                Floor("Floor_Bath", -2.9f, -0.3f, -3.8f, -1.4f, mats["BathTiles"]);
                Floor("Floor_Landing", 0.6f, 3.1f, -3.6f, -1.4f, mats["Concrete"]);
                var ceil = Box("Ceiling", apartment, new Vector3(-0.25f, H + 0.05f, 1.05f), new Vector3(17f, 0.1f, 9.9f), mats["Ceiling"]);
                ceil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;

                // a cosy facade across the street, seen through the windows
                var street = new GameObject("StreetBackdrop").transform; street.SetParent(apartment, false);
                Box("Facade_East", street, new Vector3(21f, 4f, 0f), new Vector3(1f, 20f, 30f), mats["Facade"], true, false);
                Box("Facade_North", street, new Vector3(0f, 4f, 19f), new Vector3(30f, 20f, 1f), mats["Facade"], true, false);
                Box("Street", street, new Vector3(0f, -4.3f, 0f), new Vector3(90f, 0.2f, 90f), mats["Street"], true, false);
                for (int i = 0; i < 6; i++)
                {
                    Box("FacadeWin_E" + i, street, new Vector3(20.45f, 1.5f + (i % 2) * 3f, -6f + (i / 2) * 6f), new Vector3(0.1f, 1.6f, 1.2f), mats["FacadeWindow"], true, false);
                    Box("FacadeWin_N" + i, street, new Vector3(-6f + (i / 2) * 6f, 1.5f + (i % 2) * 3f, 18.45f), new Vector3(1.2f, 1.6f, 0.1f), mats["FacadeWindow"], true, false);
                }
            }

            public override List<RenovationZone> Zones()
            {
                var list = new List<RenovationZone>();
                Color mint = new Color(0.62f, 0.92f, 0.8f), yellow = new Color(1f, 0.88f, 0.55f), white = Color.white;
                float wy = 1.3f, wh = 2.3f;
                Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
                list.Add(Zone("Living_WallN", RoomId.Living, ZoneSurface.Wallpaper, V(-5.85f, wy, 2.425f), Vector3.back, 5.2f, wh, false, white));
                list.Add(Zone("Living_WallS", RoomId.Living, ZoneSurface.Wallpaper, V(-6.675f, wy, -2.425f), Vector3.forward, 3.55f, wh, false, white));
                list.Add(Zone("Kitchen_WallN", RoomId.Kitchen, ZoneSurface.Paint, V(5.6f, wy, 2.175f), Vector3.back, 4.7f, wh, false, mint,
                    new[] { V(4.8f, 1.7f, 2.175f), V(5.7f, 1.35f, 2.175f), V(6.5f, 1.55f, 2.175f) }));
                list.Add(Zone("Kitchen_WallS", RoomId.Kitchen, ZoneSurface.Paint, V(4.9f, wy, -2.175f), Vector3.forward, 3.4f, wh, false, mint,
                    new[] { V(4.1f, 1.4f, -2.175f), V(5.8f, 1.85f, -2.175f), V(6.2f, 1.0f, -2.175f) }));
                list.Add(Zone("Kitchen_FloorA", RoomId.Kitchen, ZoneSurface.TileFloor, V(4.35f, 0f, 0f), Vector3.up, 2.5f, 4.5f, true, white));
                list.Add(Zone("Kitchen_FloorB", RoomId.Kitchen, ZoneSurface.TileFloor, V(6.85f, 0f, 0f), Vector3.up, 2.5f, 4.5f, false, white));
                list.Add(Zone("Bedroom_WallW", RoomId.Bedroom, ZoneSurface.Paint, V(-2.325f, wy, 3.65f), Vector3.right, 4.2f, wh, false, yellow,
                    new[] { V(-2.325f, 1.5f, 2.2f), V(-2.325f, 1.0f, 3.2f), V(-2.325f, 1.9f, 4.0f) }));
                list.Add(Zone("Bedroom_WallE", RoomId.Bedroom, ZoneSurface.Paint, V(2.325f, wy, 3.65f), Vector3.left, 4.2f, wh, false, yellow,
                    new[] { V(2.325f, 1.2f, 2.0f), V(2.325f, 1.75f, 2.9f), V(2.325f, 1.6f, 4.8f) }));
                list.Add(Zone("Bedroom_WallNW", RoomId.Bedroom, ZoneSurface.Paint, V(-1.6f, wy, 5.825f), Vector3.back, 1.4f, wh, false, yellow,
                    new[] { V(-1.6f, 1.45f, 5.825f) }));
                list.Add(Zone("Bedroom_FloorS", RoomId.Bedroom, ZoneSurface.WoodFloor, V(0f, 0f, 2.525f), Vector3.up, 4.8f, 2.25f, true, white,
                    new[] { V(-1.8f, 0, 2.0f), V(-0.6f, 0, 2.8f), V(0.9f, 0, 2.05f), V(1.8f, 0, 2.9f), V(-1.2f, 0, 3.3f), V(1.2f, 0, 1.7f) }));
                list.Add(Zone("Bedroom_FloorN", RoomId.Bedroom, ZoneSurface.WoodFloor, V(0f, 0f, 4.775f), Vector3.up, 4.8f, 2.25f, false, white,
                    new[] { V(-1.2f, 0, 4.1f), V(-0.4f, 0, 5.0f), V(0.3f, 0, 4.2f), V(-1.4f, 0, 5.5f), V(-0.9f, 0, 4.6f), V(0.2f, 0, 5.5f) }));
                // v6 rooms
                Color pink = new Color(1f, 0.78f, 0.82f), sage = new Color(0.78f, 0.88f, 0.72f);
                list.Add(Zone("Kids_WallS", RoomId.Kids, ZoneSurface.Paint, V(-5.85f, wy, -5.925f), Vector3.forward, 5.2f, wh, false, pink));
                list.Add(Zone("Kids_Floor", RoomId.Kids, ZoneSurface.WoodFloor, V(-5.85f, 0f, -4.25f), Vector3.up, 5.5f, 3.5f, false, white));
                list.Add(Zone("Study_WallS", RoomId.Study, ZoneSurface.Wallpaper, V(5.675f, wy, -5.525f), Vector3.forward, 4.5f, wh, false, sage));
                list.Add(Zone("Study_Floor", RoomId.Study, ZoneSurface.TileFloor, V(5.675f, 0f, -3.925f), Vector3.up, 4.85f, 3.35f, true, white));
                return list;
            }

            public override List<ApartmentRoom> Rooms()
            {
                var root = new GameObject("Rooms").transform;
                var list = new List<ApartmentRoom>();
                Room(root, list, RoomId.Hallway, new Vector3(0, 0, 0), new Vector3(6.2f, H, 2.8f), null);
                Room(root, list, RoomId.Living, new Vector3(-5.85f, 0, 0), new Vector3(5.5f, H, 5f), new Vector3(-3.1f, 1.9f, 0f));
                Room(root, list, RoomId.Kitchen, new Vector3(5.6f, 0, 0), new Vector3(5f, H, 4.5f), new Vector3(3.1f, 1.9f, 0f));
                Room(root, list, RoomId.Bedroom, new Vector3(0, 0, 3.65f), new Vector3(4.8f, H, 4.5f), new Vector3(0f, 1.9f, 1.4f));
                Room(root, list, RoomId.Bathroom, new Vector3(-1.6f, 0, -2.6f), new Vector3(2.6f, H, 2.4f), new Vector3(-1.6f, 1.8f, -1.4f));
                Room(root, list, RoomId.Kids, new Vector3(-5.85f, 0, -4.25f), new Vector3(5.5f, H, 3.5f), new Vector3(-4.25f, 1.9f, -2.5f)).via = RoomId.Living;
                Room(root, list, RoomId.Study, new Vector3(5.675f, 0, -3.925f), new Vector3(4.85f, H, 3.35f), new Vector3(7.25f, 1.9f, -2.25f)).via = RoomId.Kitchen;
                return list;
            }

            public override PropRefs Props(List<Light> lights, List<Renderer> bulbs)
            {
                var refs = new PropRefs();
                WindowAt("Window_Living", RoomId.Living, new Vector3(-8.6f, 0, 0), Vector3.right);
                WindowAt("Window_Kids", RoomId.Kids, new Vector3(-8.6f, 0, -4.25f), Vector3.right);
                WindowAt("Window_Study", RoomId.Study, new Vector3(8.1f, 0, -3.925f), Vector3.left);

                // ---- v6 kids room: bunk-ish bed, toy boxes, rug, a reading corner
                Place("Environment/Env_Bed", "Bed_Kids", new Vector3(-7.55f, 0, -5.0f), 90f);
                Decor("Env_Rug", "Rug_Kids", new Vector3(-5.6f, 0.002f, -4.3f), 90f, false);
                Decor("Env_Boxes", "ToyBoxes", new Vector3(-3.7f, 0, -5.45f), 25f);
                Decor("Env_Bookshelf", "Bookshelf_Kids", new Vector3(-3.38f, 0, -4.6f), -90f);
                Decor("Env_Plant", "Plant_Kids", new Vector3(-8.2f, 0, -2.95f), 10f);
                PendantAt("Kids", new Vector3(-5.85f, 0, -4.25f), Warm, 2.2f, 6f, lights, bulbs);
                Perch(refs, "KidsBed", new Vector3(-7.55f, 0.64f, -5.0f));
                BucketAt("PaintBucket_Kids", new Vector3(-4.4f, 0, -3.3f), new Color(1f, 0.78f, 0.82f), "PaintCoral");

                // ---- v6 study: reading chair, shelves, lamp, moving boxes
                Decor("Env_Armchair", "Armchair_Study", new Vector3(7.3f, 0, -4.9f), 225f);
                Decor("Env_Bookshelf", "Bookshelf_Study", new Vector3(3.55f, 0, -4.4f), 90f);
                Place("Environment/Env_Dresser", "Desk_Study", new Vector3(3.6f, 0, -3.1f), 90f);
                Decor("Env_Boxes", "Boxes_Study", new Vector3(4.25f, 0, -5.15f), -10f);
                FloorLampAt("FloorLamp_Study", new Vector3(7.7f, 0, -5.25f), lights, bulbs);
                PointLight("Light_Study", new Vector3(5.675f, 2.5f, -3.925f), KitchenWarm, 2.2f, 6f, lights);
                Perch(refs, "StudyChair", new Vector3(7.3f, 0.55f, -4.9f));
                Perch(refs, "Desk", new Vector3(3.6f, 0.95f, -3.1f));
                WindowAt("Window_Kitchen", RoomId.Kitchen, new Vector3(8.1f, 0, 0), Vector3.left);
                WindowAt("Window_Bedroom", RoomId.Bedroom, new Vector3(0, 0, 5.9f), Vector3.back);

                // ---- hallway
                SupplyAt(new Vector3(-2.2f, 0, 0.82f), 180f, new Vector3(-2.2f, 0, 0.22f));
                GlueAt(new Vector3(1.0f, 0, 1.05f), 200f);
                FuseAt(refs, new Vector3(2.7f, 1.45f, 1.305f), 180f, Vector3.back);
                VentAt(refs, "Vent_Hall_S", new Vector3(0.3f, 0, -1.325f), Vector3.forward);
                VentAt(refs, "Vent_Hall_N", new Vector3(1.6f, 0, 1.325f), Vector3.back);
                VentAt(refs, "Vent_Bedroom", new Vector3(-2.325f, 0, 5.2f), Vector3.right);
                FrontDoorAt(new Vector3(1.8f, 0, -1.4f), Vector3.forward);
                PendantAt("Hall0", new Vector3(-1.5f, 0, 0f), Cool, 1.6f, 5f, lights, bulbs);
                PendantAt("Hall1", new Vector3(1.5f, 0, 0f), Cool, 1.6f, 5f, lights, bulbs);
                Decor("Env_DropCloth", "DropCloth_Hall", new Vector3(-0.7f, 0, -0.45f), 12f, false);
                Decor("Env_Boxes", "MovingBoxes_Landing", new Vector3(2.45f, 0, -3.05f), -15f);

                // ---- living room: sofa corner + reading nook + TV wall
                Place("Environment/Env_Sofa", "Sofa", new Vector3(-5.85f, 0, -1.55f), 0f);
                Place("Environment/Env_CoffeeTable", "CoffeeTable", new Vector3(-5.85f, 0, -0.35f), 0f);
                Decor("Env_Rug", "Rug_Living", new Vector3(-5.85f, 0.002f, -0.55f), 0f, false);
                Place("Environment/Env_Radiator", "Radiator", new Vector3(-8.43f, 0, 0f), 90f);
                Decor("Env_Bookshelf", "Bookshelf", new Vector3(-8.36f, 0, 1.7f), 90f);
                Decor("Env_Armchair", "Armchair", new Vector3(-4.1f, 0, 1.55f), 205f);
                FloorLampAt("FloorLamp_Living", new Vector3(-7.75f, 0, 2.05f), lights, bulbs);
                Decor("Env_RecordConsole", "RecordConsole", new Vector3(-3.41f, 0, -1.64f), -90f);
                Decor("Env_Plant", "Plant_Living", new Vector3(-8.15f, 0, -2.05f), 30f);
                var pic = Place("Environment/Env_FramedPicture", "FramedPicture_Crooked", new Vector3(-3.225f, 1.75f, 1.75f), -90f, false);
                pic.transform.rotation = Quaternion.Euler(0, -90f, 7f);
                var chand = Place("Props/Prop_ChandelierFan", "ChandelierFan", new Vector3(-5.85f, H, 0.6f), 0f, false);
                chand.AddComponent<ChandelierFan>();
                var cbc = chand.AddComponent<BoxCollider>(); cbc.center = new Vector3(0, -0.5f, 0); cbc.size = new Vector3(1.1f, 0.45f, 1.1f);
                CollectBulbs(chand, bulbs);
                PointLight("Light_Living", new Vector3(-5.85f, 2.3f, 0.6f), Warm, 3.2f, 7.5f, lights);
                Perch(refs, "Sofa", new Vector3(-5.85f, 0.64f, -1.55f));
                Perch(refs, "CoffeeTable", new Vector3(-5.85f, 0.47f, -0.35f));
                Perch(refs, "Armchair", new Vector3(-4.1f, 0.55f, 1.55f));

                // ---- kitchen
                // v9 tone pass: no soup pot (pests are never cooked) - a laundry basket in front of a plain stove
                Place("Props/Prop_GasStove", "GasStove", new Vector3(7.35f, 0, 1.78f), 180f);
                Place("Props/Prop_LaundryBasket", "LaundryBasket", new Vector3(7.3f, 0, 0.92f), 180f).AddComponent<LaundryBasket>();
                var fridge = Place("Props/Prop_RetroFridge", "RetroFridge", new Vector3(3.78f, 0, 1.76f), 180f);
                fridge.AddComponent<RetroFridge>();
                Decor("Env_KitchenCounter", "KitchenCounter", new Vector3(5.55f, 0, 1.92f), 180f);
                PendantAt("Kitchen", new Vector3(5.6f, 0, 0f), KitchenWarm, 2.6f, 6.5f, lights, bulbs);
                Perch(refs, "Counter", new Vector3(5.2f, 0.95f, 1.92f));

                // ---- bedroom
                Place("Environment/Env_Bed", "Bed", new Vector3(1.5f, 0, 4.75f), 180f);
                Place("Environment/Env_Dresser", "Dresser", new Vector3(-2.05f, 0, 4.9f), 90f);
                Place("Environment/Env_Stepladder", "Stepladder", new Vector3(-1.4f, 0, 2.4f), 30f);
                Decor("Env_Plant", "Plant_Bedroom", new Vector3(-1.95f, 0, 5.55f), 0f);
                PendantAt("Bedroom", new Vector3(0f, 0, 3.65f), Warm, 2.2f, 6.5f, lights, bulbs);
                Perch(refs, "Bed", new Vector3(1.5f, 0.64f, 4.3f));
                Perch(refs, "Dresser", new Vector3(-2.05f, 0.95f, 4.9f));
                Perch(refs, "Ladder", new Vector3(-1.4f, 1.24f, 2.4f));

                // ---- bathroom
                var washer = Place("Props/Prop_WashingMachine", "WashingMachine", new Vector3(-2.45f, 0, -3.32f), 0f);
                washer.AddComponent<WashingMachine>();
                // v9 tone pass: the toilet became a linen closet (a TIME-OUT, not a flush)
                Place("Props/Prop_LinenCloset", "LinenCloset", new Vector3(-0.85f, 0, -3.42f), 0f).AddComponent<LinenCloset>();
                PointLight("Light_Bathroom", new Vector3(-1.6f, 2.6f, -2.6f), Cool, 1.8f, 4.5f, lights);

                BucketAt("PaintBucket_Living", new Vector3(-4.0f, 0, 1.9f) + new Vector3(0.3f, 0, -0.9f), new Color(0.5f, 0.88f, 0.75f), null);
                BucketAt("PaintBucket_Kitchen", new Vector3(5.0f, 0, -1.6f), new Color(1f, 0.83f, 0.36f), "PaintYellow");
                BucketAt("PaintBucket_Bedroom", new Vector3(1.9f, 0, 2.0f), new Color(1f, 0.43f, 0.38f), "PaintCoral");
                TrapAt("Mousetrap_Hall", new Vector3(-1.25f, 0, 0.28f), 15f);
                TrapAt("Mousetrap_Kitchen", new Vector3(3.6f, 0, -0.35f), 80f);
                TrapAt("Mousetrap_Bedroom", new Vector3(0.35f, 0, 1.95f), -20f);
                return refs;
            }
        }

        // ###########################################################################################
        // MAP 2 - SUNNY LOFT: open-plan living/kitchen in the south, long corridor, bedroom + big
        //         bathroom in the north. Brick and white walls, herringbone, park view, morning light.
        // ###########################################################################################
        class SunnyLoft : MapLayout
        {
            public override MapId Id => MapId.SunnyLoft;

            public SunnyLoft()
            {
                ceiling = 3.3f;
                sunColor = new Color(1f, 0.95f, 0.86f); sunIntensity = 2.6f; sunDirection = new Vector3(-0.35f, -0.62f, 0.7f);
                skyTint = new Color(0.45f, 0.62f, 0.85f); groundColor = new Color(0.4f, 0.48f, 0.36f); skyExposure = 1.35f; atmosphere = 0.9f;
                ambientSky = new Color(0.66f, 0.72f, 0.8f); ambientEquator = new Color(0.56f, 0.56f, 0.54f); ambientGround = new Color(0.32f, 0.3f, 0.27f);
                postExposure = 0.06f; saturation = 3f; temperature = -3f;
                fillColor = new Color(1f, 0.9f, 0.78f); fillIntensity = 0.25f; fillDirection = new Vector3(0.4f, -0.3f, -0.6f); // warm floor bounce
                colorFilter = new Color(0.98f, 0.99f, 1f); vignetteColor = new Color(0.08f, 0.1f, 0.14f); bloomTint = new Color(1f, 0.97f, 0.9f);
                painterSpawn = new Vector3(2.9f, 0f, 3.0f); painterYaw = -90f;
                catSpawn = new Vector3(-6.0f, 0, -2.2f); catYaw = 45f;
                birdSpawn = new Vector3(2.4f, 2.0f, -1.6f); birdYaw = 0f;
                orbitCenter = new Vector3(-1.2f, 1.9f, 3.0f);
                tutorialMarker = new Vector3(-3.0f, 0f, -0.6f);
                previewEye = new Vector3(-1.55f, 1.85f, -2.55f);
                previewLook = new Vector3(-6.6f, 0.85f, 1.3f);
            }

            public override void Shell()
            {
                var brick = mats["LoftBrick"]; var white = mats["LoftPlaster"]; var bath = mats["BathTiles"];
                // Living x[-7,-1] z[-3,2] | Kitchen x[-1,4.5] z[-3,2] (open plan through a wide arch)
                Wall("Wall_Living_W", new Vector3(-7f, 0, -3f), new Vector3(-7f, 0, 2f), brick, true, new Opening(2.5f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Living_S", new Vector3(-7f, 0, -3f), new Vector3(-1f, 0, -3f), white);
                Wall("Wall_Divider", new Vector3(-1f, 0, -3f), new Vector3(-1f, 0, 2f), brick, true, new Opening(2.7f, 2.8f, 0f, 2.6f));
                Wall("Wall_Kitchen_S", new Vector3(-1f, 0, -3f), new Vector3(4.5f, 0, -3f), white);
                Wall("Wall_Kitchen_E", new Vector3(4.5f, 0, 2f), new Vector3(4.5f, 0, -3f), brick, true, new Opening(2.5f, 1.2f, 0f, 2.3f));   // v6: door to the study
                // v6 STUDY x[4.5,8.5] z[-3,1.45] + KIDS ROOM x[4.5,8.5] z[-6.5,-3]
                Wall("Wall_Study_N", new Vector3(4.5f, 0, 1.45f), new Vector3(8.5f, 0, 1.45f), white);
                Wall("Wall_Study_E", new Vector3(8.5f, 0, 1.45f), new Vector3(8.5f, 0, -3f), brick, true, new Opening(2.25f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Study_S", new Vector3(8.5f, 0, -3f), new Vector3(4.5f, 0, -3f), white, true, new Opening(2f, 1.1f, 0f, 2.3f));
                Wall("Wall_Kids_E", new Vector3(8.5f, 0, -3f), new Vector3(8.5f, 0, -6.5f), brick, true, new Opening(1.75f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Kids_S", new Vector3(8.5f, 0, -6.5f), new Vector3(4.5f, 0, -6.5f), white);
                Wall("Wall_Kids_W", new Vector3(4.5f, 0, -6.5f), new Vector3(4.5f, 0, -3f), white);
                var ceilA = Box("Ceiling_EastStrip", apartment, new Vector3(8.075f, H + 0.05f, -2.5f), new Vector3(1.15f, 0.1f, 8.3f), mats["Ceiling"]);
                ceilA.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                var ceilB = Box("Ceiling_Kids", apartment, new Vector3(5.925f, H + 0.05f, -5.075f), new Vector3(3.15f, 0.1f, 3.15f), mats["Ceiling"]);
                ceilB.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                // Corridor x[-7,4.5] z[2,4]: arch to living, door to kitchen, doors to bedroom + bathroom, front door east
                Wall("Wall_Hall_S", new Vector3(-7f, 0, 2f), new Vector3(4.5f, 0, 2f), white, true, new Opening(1.2f, 1.4f, 0f, 2.5f), new Opening(9.5f, 1.4f, 0f, 2.3f));
                Wall("Wall_Hall_N", new Vector3(-7f, 0, 4f), new Vector3(4.5f, 0, 4f), white, true, new Opening(5f, 1.4f, 0f, 2.3f), new Opening(8.6f, 1.2f, 0f, 2.2f));
                Wall("Wall_Hall_W", new Vector3(-7f, 0, 2f), new Vector3(-7f, 0, 4f), white);
                Wall("Wall_Hall_E", new Vector3(4.5f, 0, 2f), new Vector3(4.5f, 0, 4f), brick, true, new Opening(1f, 1.5f, 0f, 2.2f));
                // Bedroom x[-7,-0.5] z[4,8.5]
                Wall("Wall_Bed_W", new Vector3(-7f, 0, 4f), new Vector3(-7f, 0, 8.5f), white);
                Wall("Wall_Bed_N", new Vector3(-7f, 0, 8.5f), new Vector3(-0.5f, 0, 8.5f), brick, true, new Opening(3.25f, 1.6f, 0.9f, 2.4f));
                Wall("Wall_Bed_E", new Vector3(-0.5f, 0, 8.5f), new Vector3(-0.5f, 0, 4f), white);
                // Bathroom x[-0.5,4.5] z[4,7.5]
                Wall("Wall_Bath_N", new Vector3(-0.5f, 0, 7.5f), new Vector3(4.5f, 0, 7.5f), bath, false);
                Wall("Wall_Bath_E", new Vector3(4.5f, 0, 7.5f), new Vector3(4.5f, 0, 4f), bath, false);
                // Landing behind the front door
                Wall("Wall_Landing_N", new Vector3(4.5f, 0, 4.4f), new Vector3(7f, 0, 4.4f), mats["Concrete"], false);
                Wall("Wall_Landing_E", new Vector3(7f, 0, 4.4f), new Vector3(7f, 0, 1.6f), mats["Concrete"], false);
                Wall("Wall_Landing_S", new Vector3(7f, 0, 1.6f), new Vector3(4.5f, 0, 1.6f), mats["Concrete"], false);

                Floor("Floor_Hall", -7f, 4.5f, 2f, 4f, mats["Herringbone"]);
                Floor("Floor_Bedroom", -7f, -0.5f, 4f, 8.5f, mats["Herringbone"]);
                Floor("Floor_Landing", 4.5f, 7f, 1.6f, 4.4f, mats["Concrete"]);
                var ceil = Box("Ceiling", apartment, new Vector3(0f, H + 0.05f, 2.75f), new Vector3(15f, 0.1f, 12.5f), mats["Ceiling"]);
                ceil.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
                // exposed ceiling beams
                for (int i = 0; i < 5; i++)
                {
                    var beam = Box("Beam" + i, apartment, new Vector3(-6f + i * 2.6f, H - 0.12f, -0.5f), new Vector3(0.18f, 0.24f, 5f), mats["LoftTrim"], true, false);
                    beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }

                // park outside: lawn, trees, a brick block across the green
                var park = new GameObject("ParkBackdrop").transform; park.SetParent(apartment, false);
                Box("Lawn", park, new Vector3(0f, -0.25f, 2f), new Vector3(80f, 0.2f, 80f), mats["Lawn"], true, false);
                Tree(park, new Vector3(-12f, 0, -5f), 1f);
                Tree(park, new Vector3(-13f, 0, 3f), 1.2f);
                Tree(park, new Vector3(9.5f, 0, -3f), 0.9f);
                Tree(park, new Vector3(11f, 0, 4f), 1.1f);
                Tree(park, new Vector3(-4f, 0, 13f), 1.1f);
                Tree(park, new Vector3(3f, 0, 14f), 0.95f);
                Box("Block_North", park, new Vector3(-2f, 5f, 22f), new Vector3(30f, 12f, 1f), mats["LoftFacade"], true, false);
                Box("Block_West", park, new Vector3(-24f, 5f, 0f), new Vector3(1f, 12f, 30f), mats["LoftFacade"], true, false);
                for (int i = 0; i < 6; i++)
                {
                    Box("BlockWin_N" + i, park, new Vector3(-10f + (i / 2) * 8f, 2.5f + (i % 2) * 3.5f, 21.45f), new Vector3(1.4f, 1.8f, 0.1f), mats["FacadeWindow"], true, false);
                    Box("BlockWin_W" + i, park, new Vector3(-23.45f, 2.5f + (i % 2) * 3.5f, -8f + (i / 2) * 8f), new Vector3(0.1f, 1.8f, 1.4f), mats["FacadeWindow"], true, false);
                }
            }

            public override List<RenovationZone> Zones()
            {
                var list = new List<RenovationZone>();
                Color mint = new Color(0.62f, 0.92f, 0.8f), sky = new Color(0.72f, 0.86f, 1f), peach = new Color(1f, 0.8f, 0.68f), white = Color.white;
                float wy = 1.3f, wh = 2.3f;
                Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
                list.Add(Zone("Living_WallS", RoomId.Living, ZoneSurface.Wallpaper, V(-4f, wy, -2.925f), Vector3.forward, 5.6f, wh, false, white));
                list.Add(Zone("Living_FloorW", RoomId.Living, ZoneSurface.WoodFloor, V(-5.5f, 0f, -0.5f), Vector3.up, 3f, 5f, true, white,
                    new[] { V(-6.3f, 0, -1.9f), V(-5.5f, 0, -2.5f), V(-4.5f, 0, -1.6f), V(-5.9f, 0, 0.6f), V(-4.5f, 0, 0.8f), V(-6.3f, 0, -0.2f) }));
                list.Add(Zone("Living_FloorE", RoomId.Living, ZoneSurface.WoodFloor, V(-2.5f, 0f, -0.5f), Vector3.up, 3f, 5f, false, white,
                    new[] { V(-3.6f, 0, -1.2f), V(-2.4f, 0, -1.6f), V(-1.6f, 0, -0.6f), V(-2.0f, 0, -2.5f), V(-3.3f, 0, -2.3f), V(-1.5f, 0, 0.75f) }));
                list.Add(Zone("Kitchen_WallS", RoomId.Kitchen, ZoneSurface.Paint, V(1.75f, wy, -2.925f), Vector3.forward, 5.2f, wh, false, mint,
                    new[] { V(0.1f, 1.6f, -2.925f), V(1.8f, 1.15f, -2.925f), V(3.3f, 1.8f, -2.925f) }));
                list.Add(Zone("Kitchen_FloorW", RoomId.Kitchen, ZoneSurface.TileFloor, V(0.375f, 0f, -0.5f), Vector3.up, 2.75f, 5f, false, white));
                list.Add(Zone("Kitchen_FloorE", RoomId.Kitchen, ZoneSurface.TileFloor, V(3.125f, 0f, -0.5f), Vector3.up, 2.75f, 5f, true, white));
                list.Add(Zone("Bedroom_WallW", RoomId.Bedroom, ZoneSurface.Wallpaper, V(-6.925f, wy, 6.25f), Vector3.right, 4.2f, wh, false, white));
                list.Add(Zone("Bedroom_WallE", RoomId.Bedroom, ZoneSurface.Paint, V(-0.575f, wy, 6.25f), Vector3.left, 4.2f, wh, false, peach,
                    new[] { V(-0.575f, 1.4f, 4.7f), V(-0.575f, 1.85f, 6.1f), V(-0.575f, 1.1f, 7.5f) }));
                list.Add(Zone("Bath_Floor", RoomId.Bathroom, ZoneSurface.TileFloor, V(2f, 0f, 5.75f), Vector3.up, 5f, 3.5f, false, white));
                list.Add(Zone("Hall_WallW", RoomId.Hallway, ZoneSurface.Paint, V(-6.925f, wy, 3f), Vector3.right, 1.7f, wh, false, sky,
                    new[] { V(-6.925f, 1.5f, 3f) }));
                // v6 rooms
                Color pink = new Color(1f, 0.78f, 0.82f), sage = new Color(0.78f, 0.88f, 0.72f);
                list.Add(Zone("Study_WallN", RoomId.Study, ZoneSurface.Wallpaper, V(6.5f, wy, 1.375f), Vector3.back, 3.7f, wh, false, sage));
                list.Add(Zone("Study_Floor", RoomId.Study, ZoneSurface.WoodFloor, V(6.5f, 0f, -0.775f), Vector3.up, 4f, 4.45f, false, white));
                list.Add(Zone("Kids_WallW", RoomId.Kids, ZoneSurface.Paint, V(4.575f, wy, -4.75f), Vector3.right, 3.2f, wh, false, pink));
                list.Add(Zone("Kids_Floor", RoomId.Kids, ZoneSurface.TileFloor, V(6.5f, 0f, -4.75f), Vector3.up, 4f, 3.5f, true, white));
                return list;
            }

            public override List<ApartmentRoom> Rooms()
            {
                var root = new GameObject("Rooms").transform;
                var list = new List<ApartmentRoom>();
                Room(root, list, RoomId.Hallway, new Vector3(-1.25f, 0, 3f), new Vector3(11.5f, H, 2f), null);
                Room(root, list, RoomId.Living, new Vector3(-4f, 0, -0.5f), new Vector3(6f, H, 5f), new Vector3(-5.8f, 1.9f, 2f));
                Room(root, list, RoomId.Kitchen, new Vector3(1.75f, 0, -0.5f), new Vector3(5.5f, H, 5f), new Vector3(2.5f, 1.9f, 2f));
                Room(root, list, RoomId.Bedroom, new Vector3(-3.75f, 0, 6.25f), new Vector3(6.5f, H, 4.5f), new Vector3(-2f, 1.9f, 4f));
                Room(root, list, RoomId.Bathroom, new Vector3(2f, 0, 5.75f), new Vector3(5f, H, 3.5f), new Vector3(1.6f, 1.8f, 4f));
                Room(root, list, RoomId.Study, new Vector3(6.5f, 0, -0.775f), new Vector3(4f, H, 4.45f), new Vector3(4.5f, 1.9f, -0.5f)).via = RoomId.Kitchen;
                Room(root, list, RoomId.Kids, new Vector3(6.5f, 0, -4.75f), new Vector3(4f, H, 3.5f), new Vector3(6.5f, 1.9f, -3f)).via = RoomId.Study;
                return list;
            }

            public override PropRefs Props(List<Light> lights, List<Renderer> bulbs)
            {
                var refs = new PropRefs();
                WindowAt("Window_Living", RoomId.Living, new Vector3(-7f, 0, -0.5f), Vector3.right);
                WindowAt("Window_Study", RoomId.Study, new Vector3(8.5f, 0, -0.8f), Vector3.left);
                WindowAt("Window_Kids", RoomId.Kids, new Vector3(8.5f, 0, -4.75f), Vector3.left);

                // ---- v6 study: desk, reading chair, shelves
                Place("Environment/Env_Dresser", "Desk_Study", new Vector3(7.95f, 0, 0.6f), -90f);
                Decor("Env_Armchair", "Armchair_Study", new Vector3(5.3f, 0, 0.7f), 160f);
                Decor("Env_Bookshelf", "Bookshelf_Study", new Vector3(4.78f, 0, -2.2f), 90f);
                Decor("Env_Plant", "Plant_Study", new Vector3(8.1f, 0, -2.6f), 0f);
                PendantAt("Study", new Vector3(6.5f, 0, -0.775f), Warm, 2.2f, 6f, lights, bulbs);
                Perch(refs, "Desk", new Vector3(7.95f, 0.95f, 0.6f));
                Perch(refs, "StudyChair", new Vector3(5.3f, 0.55f, 0.7f));

                // ---- v6 kids room
                Place("Environment/Env_Bed", "Bed_Kids", new Vector3(7.3f, 0, -5.6f), -90f);
                Decor("Env_Rug", "Rug_Kids", new Vector3(6.3f, 0.002f, -4.6f), 0f, false);
                Decor("Env_Boxes", "ToyBoxes", new Vector3(5.0f, 0, -6.0f), 30f);
                PointLight("Light_Kids", new Vector3(6.5f, 2.6f, -4.75f), Warm, 2f, 5.5f, lights);
                Perch(refs, "KidsBed", new Vector3(7.3f, 0.64f, -5.6f));
                BucketAt("PaintBucket_Kids", new Vector3(5.2f, 0, -3.6f), new Color(1f, 0.78f, 0.82f), "PaintCoral");
                WindowAt("Window_Bedroom", RoomId.Bedroom, new Vector3(-3.75f, 0, 8.5f), Vector3.back);

                // ---- corridor
                SupplyAt(new Vector3(-5.4f, 0, 3.42f), 180f, new Vector3(-5.4f, 0, 2.82f));
                GlueAt(new Vector3(-0.2f, 0, 2.35f), 160f);
                FuseAt(refs, new Vector3(3.5f, 1.45f, 3.905f), 180f, Vector3.back);
                VentAt(refs, "Vent_Hall_S", new Vector3(0.6f, 0, 2.075f), Vector3.forward);
                VentAt(refs, "Vent_Hall_N", new Vector3(-4.2f, 0, 3.925f), Vector3.back);
                VentAt(refs, "Vent_Bedroom", new Vector3(-6.925f, 0, 7.7f), Vector3.right);
                FrontDoorAt(new Vector3(4.5f, 0, 3f), Vector3.left);
                PendantAt("Hall0", new Vector3(-4.2f, 0, 3f), Cool, 1.5f, 5f, lights, bulbs);
                PendantAt("Hall1", new Vector3(1.2f, 0, 3f), Cool, 1.5f, 5f, lights, bulbs);
                Decor("Env_DropCloth", "DropCloth_Hall", new Vector3(-3.2f, 0, 3f), 85f, false);
                Decor("Env_Boxes", "MovingBoxes_Landing", new Vector3(6.3f, 0, 2.2f), 10f);

                // ---- living room (open plan)
                Place("Environment/Env_Sofa", "Sofa", new Vector3(-3.2f, 0, 1.35f), 180f);
                Place("Environment/Env_CoffeeTable", "CoffeeTable", new Vector3(-3.2f, 0, 0.15f), 0f);
                Place("Environment/Env_Radiator", "Radiator", new Vector3(-6.83f, 0, -0.5f), 90f);
                Decor("Env_Armchair", "Armchair", new Vector3(-5.0f, 0, -0.6f), 70f);
                Decor("Env_Bookshelf", "Bookshelf", new Vector3(-6.76f, 0, 1.35f), 90f);
                FloorLampAt("FloorLamp_Living", new Vector3(-6.55f, 0, -2.55f), lights, bulbs);
                Decor("Env_Plant", "Plant_Living", new Vector3(-1.5f, 0, -2.45f), 0f);
                Decor("Env_SunrisePrints", "SunriseTriptych", new Vector3(-3.2f, 1.85f, 1.90f), 180f, false);
                var chand = Place("Props/Prop_ChandelierFan", "ChandelierFan", new Vector3(-4f, H, -0.5f), 0f, false);
                chand.AddComponent<ChandelierFan>();
                var cbc = chand.AddComponent<BoxCollider>(); cbc.center = new Vector3(0, -0.5f, 0); cbc.size = new Vector3(1.1f, 0.45f, 1.1f);
                CollectBulbs(chand, bulbs);
                PointLight("Light_Living", new Vector3(-4f, 2.45f, -0.5f), Warm, 2.8f, 7.5f, lights);
                Perch(refs, "Sofa", new Vector3(-3.2f, 0.64f, 1.35f));
                Perch(refs, "CoffeeTable", new Vector3(-3.2f, 0.47f, 0.15f));
                Perch(refs, "Armchair", new Vector3(-5.0f, 0.55f, -0.6f));

                // ---- kitchen
                Decor("Env_KitchenCounter", "KitchenCounter", new Vector3(0.45f, 0, 1.6f), 180f);
                var fridge = Place("Props/Prop_RetroFridge", "RetroFridge", new Vector3(3.95f, 0, 1.55f), 180f);
                fridge.AddComponent<RetroFridge>();
                Place("Props/Prop_GasStove", "GasStove", new Vector3(4.05f, 0, -2.2f), -90f);
                Place("Props/Prop_LaundryBasket", "LaundryBasket", new Vector3(3.18f, 0, -2.25f), -90f).AddComponent<LaundryBasket>();
                PendantAt("Kitchen", new Vector3(1.75f, 0, -0.5f), KitchenWarm, 2.4f, 6.5f, lights, bulbs);
                Perch(refs, "Counter", new Vector3(0.1f, 0.95f, 1.6f));

                // ---- bedroom
                Place("Environment/Env_Bed", "Bed", new Vector3(-5.6f, 0, 7.33f), 180f);
                Place("Environment/Env_Dresser", "Dresser", new Vector3(-1.6f, 0, 8.17f), 180f);
                Place("Environment/Env_Stepladder", "Stepladder", new Vector3(-3.0f, 0, 5.6f), 30f);
                Decor("Env_Rug", "Rug_Bedroom", new Vector3(-3.6f, 0.002f, 6.1f), 90f, false);
                Decor("Env_Boxes", "Boxes_Bedroom", new Vector3(-6.35f, 0, 4.6f), 20f);
                PendantAt("Bedroom", new Vector3(-3.75f, 0, 6.25f), Warm, 2.1f, 6.5f, lights, bulbs);
                Perch(refs, "Bed", new Vector3(-5.6f, 0.64f, 7.0f));
                Perch(refs, "Dresser", new Vector3(-1.6f, 0.95f, 8.2f));
                Perch(refs, "Ladder", new Vector3(-3.0f, 1.24f, 5.6f));

                // ---- bathroom (big, with a tub)
                var washer = Place("Props/Prop_WashingMachine", "WashingMachine", new Vector3(0.15f, 0, 7.02f), 180f);
                washer.AddComponent<WashingMachine>();
                Place("Props/Prop_LinenCloset", "LinenCloset", new Vector3(1.45f, 0, 7.12f), 180f).AddComponent<LinenCloset>();
                Decor("Env_Bathtub", "Bathtub", new Vector3(4.03f, 0, 5.9f), 90f);
                Decor("Env_Plant", "Plant_Bath", new Vector3(2.7f, 0, 7.1f), 45f);
                PointLight("Light_Bathroom", new Vector3(2f, 2.8f, 5.75f), Cool, 2f, 5.5f, lights);

                BucketAt("PaintBucket_Living", new Vector3(-1.9f, 0, -1.1f), new Color(0.5f, 0.88f, 0.75f), null);
                BucketAt("PaintBucket_Kitchen", new Vector3(2.6f, 0, -1.8f), new Color(1f, 0.83f, 0.36f), "PaintYellow");
                BucketAt("PaintBucket_Bedroom", new Vector3(-1.2f, 0, 6.8f), new Color(1f, 0.43f, 0.38f), "PaintCoral");
                TrapAt("Mousetrap_Hall", new Vector3(-2.4f, 0, 2.5f), 15f);
                TrapAt("Mousetrap_Kitchen", new Vector3(0.2f, 0, -0.5f), 80f);
                TrapAt("Mousetrap_Bedroom", new Vector3(-4.6f, 0, 5.0f), -20f);
                return refs;
            }
        }
    }
}
