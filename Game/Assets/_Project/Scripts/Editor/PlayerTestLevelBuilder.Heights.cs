using System;
using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Rooms with height (0.8.1): stairs, railings, balconies, bridges, sunken floors and shallow water, and the first
    /// two rooms made from them. Doorways are always at the same level; the height is inside a room. Whatever can be
    /// fallen into has stairs out of it.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>How far above or below the doorways another level is.</summary>
        private const float Storey = 3.6f;
        private const float StairRun = 6.4f;
        private const float StairWidth = 2f;

        /// <summary>How far along a flight of stairs goes to climb this much.</summary>
        private static float RunFor(float rise) => StairRun * rise / Storey;
        private const float WaterDepth = 0.35f;
        private const string WaterMaterialPath = MaterialsFolder + "/ShallowWater.mat";

        /// <summary>What sets a room apart from the usual: a higher ceiling, or a sunken part.</summary>
        private sealed class RoomShape
        {
            public float height = RoomHeight;
            /// <summary>The sunken part, on the floor tiles' 4 m grid. Empty for none.</summary>
            public Rect pit;
            public float pitDepth = Storey;
            /// <summary>Any: worked out from the kind of room.</summary>
            public DungeonPlace place;
            /// <summary>No ceiling: the cavern shows above.</summary>
            public bool open;
            public bool HasPit => pit.width > 0f;
        }

        // ---------------------------------------------------------------- The room's own shape

        /// <summary>A floor with a sunken part: slabs round it, walls down into it and a floor below.</summary>
        private static void BuildSunkenFloor(Dressing dressing, Transform structure, float width, float depth, Rect pit, float deep, LevelMaterials m)
        {
            Block("Floor_S", structure, new Vector3(0f, -0.5f, 0f), new Vector3(width, 0f, pit.yMin), m.Floor);
            Block("Floor_N", structure, new Vector3(0f, -0.5f, pit.yMax), new Vector3(width, 0f, depth), m.Floor);
            Block("Floor_W", structure, new Vector3(0f, -0.5f, pit.yMin), new Vector3(pit.xMin, 0f, pit.yMax), m.Floor);
            Block("Floor_E", structure, new Vector3(pit.xMax, -0.5f, pit.yMin), new Vector3(width, 0f, pit.yMax), m.Floor);
            Block("Floor_Lower", structure, new Vector3(pit.xMin - 0.5f, -deep - 0.5f, pit.yMin - 0.5f), new Vector3(pit.xMax + 0.5f, -deep, pit.yMax + 0.5f), m.Floor);
            foreach (string slab in new[] { "Floor_S", "Floor_N", "Floor_W", "Floor_E", "Floor_Lower" })
            {
                // The tiles lie at the same height: drawing both made them flicker (0.8.9).
                dressing.Hide(structure.Find(slab).GetComponent<Renderer>());
            }

            TileFloor(dressing, new Rect(0f, 0f, width, depth), 0f, pit);
            TileFloor(dressing, pit, -deep, default);

            // Walls down into it. Set back a little behind the pack's stones, like every other wall.
            void Side(string name, Vector3 from, Vector3 to, Vector3 facing)
            {
                Vector3 back = -facing * WallThickness;
                Vector3 min = Vector3.Min(Vector3.Min(from, to), Vector3.Min(from, to) + back);
                Vector3 max = Vector3.Max(Vector3.Max(from, to), Vector3.Max(from, to) + back);
                min.y = -deep;
                max.y = -0.02f;
                HideBehindArt(dressing, Block(name, structure, min, max, m.Wall), facing);
                int pieces = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) / PackWallWidth));
                for (int i = 0; i < pieces; i++)
                {
                    WallFace(dressing, Vector3.Lerp(from, to, i / (float)pieces), Vector3.Lerp(from, to, (i + 1f) / pieces), facing, -deep, 0f);
                }

                // A kerb along the lip, so the edge can be seen.
                Vector3 lipMin = Vector3.Min(Vector3.Min(from, to), Vector3.Min(from, to) + back * 0.8f);
                Vector3 lipMax = Vector3.Max(Vector3.Max(from, to), Vector3.Max(from, to) + back * 0.8f);
                lipMin.y = -0.3f;
                lipMax.y = 0.05f;
                NoCollider(Block(name + "_Lip", structure, lipMin - facing * -0.04f, lipMax - facing * -0.04f, m.Feature));
            }

            Vector3 sw = new Vector3(pit.xMin, 0f, pit.yMin), se = new Vector3(pit.xMax, 0f, pit.yMin);
            Vector3 nw = new Vector3(pit.xMin, 0f, pit.yMax), ne = new Vector3(pit.xMax, 0f, pit.yMax);
            Side("Pit_S", sw, se, Vector3.forward);
            Side("Pit_N", nw, ne, Vector3.back);
            Side("Pit_W", sw, nw, Vector3.right);
            Side("Pit_E", se, ne, Vector3.left);
        }

        /// <summary>The pack's 4 m tiles over an area, leaving out any part that is sunken.</summary>
        private static void TileFloor(Dressing dressing, Rect area, float height, Rect except)
        {
            for (float x = area.xMin + 2f; x < area.xMax; x += 4f)
            {
                for (float z = area.yMin + 2f; z < area.yMax; z += 4f)
                {
                    if (except.width <= 0f || !except.Contains(new Vector2(x, z)))
                    {
                        Piece(dressing, "Tiles/FloorTIle", new Vector3(x, height, z), 0f, Vector3.one);
                    }
                }
            }
        }

        /// <summary>The part of a tall room's wall above the usual height.</summary>
        private static void BuildUpperWall(Transform parent, SocketInfo socket, Dressing dressing, LevelMaterials m, float height, int width, int depth)
        {
            Vector3 centre = RoomTemplate.DoorwayCentre(socket);
            Vector3 across = RoomTemplate.DoorwayAcross(socket.side);
            Vector2Int outward = socket.side.Offset();
            Vector3 inward = -new Vector3(outward.x, 0f, outward.y);
            HideBehindArt(dressing, WallPiece($"Upper_{socket.side}_{socket.cell.x}_{socket.cell.y}", parent, centre, across, inward,
                -Cell * 0.5f, Cell * 0.5f, RoomHeight, height, m.Wall), inward);
            Vector3 face = centre + inward * WallThickness;
            for (int i = 0; i < 3; i++)
            {
                WallFace(dressing, face + across * (-6f + i * 4f), face + across * (-2f + i * 4f), inward, RoomHeight, height);
            }
        }

        // ---------------------------------------------------------------- Pieces

        private static GameObject NoCollider(GameObject thing)
        {
            Object.DestroyImmediate(thing.GetComponent<Collider>());
            return thing;
        }

        /// <summary>
        /// A solid flight of steps rising one storey. <paramref name="foot"/> is the middle of its bottom edge and
        /// <paramref name="rising"/> the way it climbs. A smooth slope over the steps carries feet, so nobody judders.
        /// </summary>
        private static void Stairs(Transform parent, string name, Vector3 foot, Vector3 rising, LevelMaterials m, float width = StairWidth, float rise = -1f)
        {
            Transform stairs = Group(name, parent);
            Vector3 side = Vector3.Cross(Vector3.up, rising);
            rise = rise > 0f ? rise : Storey;
            float run = RunFor(rise);
            int steps = Mathf.Max(3, Mathf.RoundToInt(rise / 0.2f));
            for (int i = 0; i < steps; i++)
            {
                Vector3 a = foot + rising * (run * i / steps) - side * (width * 0.5f);
                Vector3 b = foot + rising * (run * (i + 1) / steps) + side * (width * 0.5f) + Vector3.up * (rise * (i + 1) / steps);
                Block($"Step_{i:00}", stairs, Vector3.Min(a, b), Vector3.Max(a, b), i % 2 == 0 ? m.Wall : m.Floor);
            }

            Vector3 low = foot - rising * (run / steps);
            Vector3 high = foot + rising * (run * (steps - 1) / steps) + Vector3.up * rise;
            Vector3 along = (high - low).normalized;
            Quaternion lie = Quaternion.LookRotation(along);
            GameObject slope = Box("Slope", stairs, (low + high) * 0.5f - lie * Vector3.up * 0.05f, new Vector3(width, 0.1f, Vector3.Distance(low, high)), lie, m.Floor);
            Object.DestroyImmediate(slope.GetComponent<Renderer>());
            Object.DestroyImmediate(slope.GetComponent<MeshFilter>());
        }

        /// <summary>A railing between two points on the floor it stands on. It stops people and enemies, but not shots.</summary>
        private static void Railing(Transform parent, Vector3 from, Vector3 to, LevelMaterials m)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length < 0.2f)
            {
                return;
            }

            Quaternion lie = Quaternion.LookRotation(along);
            Transform railing = Group("Railing", parent);
            NoCollider(Box("Bar", railing, (from + to) * 0.5f + Vector3.up * 1f, new Vector3(0.16f, 0.12f, length), lie, m.Wood));
            NoCollider(Box("Foot", railing, (from + to) * 0.5f + Vector3.up * 0.14f, new Vector3(0.1f, 0.08f, length), lie, m.Wood));
            int gaps = Mathf.Max(1, Mathf.RoundToInt(length / 0.5f));
            for (int i = 0; i <= gaps; i++)
            {
                bool post = i == 0 || i == gaps || i % 4 == 0;
                float height = post ? 1.16f : 0.95f;
                float thick = post ? 0.2f : 0.08f;
                NoCollider(Box(post ? "Post" : "Baluster", railing, Vector3.Lerp(from, to, i / (float)gaps) + Vector3.up * height * 0.5f, new Vector3(thick, height, thick), lie, m.Wood));
            }

            // Seen and shot through, like the gaps between its balusters.
            railing.gameObject.layer = 2;
            var solid = railing.gameObject.AddComponent<BoxCollider>();
            bool alongX = Mathf.Abs(along.x) > Mathf.Abs(along.z);
            solid.center = (from + to) * 0.5f + Vector3.up * 0.58f;
            solid.size = new Vector3(alongX ? length : 0.16f, 1.16f, alongX ? 0.16f : length);
        }

        /// <summary>A balcony on the floor tiles' grid, one storey up, with a stone edge.</summary>
        private static void Balcony(Transform room, string name, Rect area, LevelMaterials m)
        {
            GameObject slab = Block("Floor_" + name, room, new Vector3(area.xMin, Storey - 0.3f, area.yMin), new Vector3(area.xMax, Storey, area.yMax), m.Wall);
            TileFloor(DressingFor(room), area, Storey, default);

            // Under the tiles the slab shows a little lower, or the two flicker at the same height (0.8.9). Without the
            // pack this lies unseen inside it.
            DressingFor(room).Hide(slab.GetComponent<Renderer>());
            NoCollider(Block("Under_" + name, room, new Vector3(area.xMin + 0.005f, Storey - 0.295f, area.yMin + 0.005f), new Vector3(area.xMax - 0.005f, Storey - 0.04f, area.yMax - 0.005f), m.Wall));
        }

        /// <summary>A pillar that holds a balcony up.</summary>
        private static void BalconyPillar(Transform room, float x, float z, LevelMaterials m)
        {
            DressPillar(Block("Pillar", room, new Vector3(x - 0.35f, 0f, z - 0.35f), new Vector3(x + 0.35f, Storey - 0.3f, z + 0.35f), m.Wall));
        }

        private static void Pool(Transform room, Rect area, float bed, int lights = 2)
        {
            var water = new GameObject("Water");
            water.transform.SetParent(room, false);
            water.transform.localPosition = new Vector3(area.center.x, bed, area.center.y);
            water.AddComponent<ShallowWater>().Configure(new Vector3(area.width, WaterDepth, area.height));
            GameObject surface = NoCollider(Box("Surface", water.transform, new Vector3(0f, WaterDepth - 0.01f, 0f), new Vector3(area.width, 0.02f, area.height), Quaternion.identity, WaterMaterial()));
            surface.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < lights; i++)
            {
                float along = (i + 0.5f) / lights;
                Light glow = CreatePointLight("WaterGlow", water.transform, area.width > area.height ? new Vector3((along - 0.5f) * area.width, 1.5f, 0f) : new Vector3(0f, 1.5f, (along - 0.5f) * area.height), 11f, 2.2f);
                glow.color = new Color(0.32f, 0.85f, 0.8f);
            }
        }

        private static Material WaterMaterial()
        {
            var water = AssetDatabase.LoadAssetAtPath<Material>(WaterMaterialPath);
            bool made = water == null;
            if (made)
            {
                water = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "ShallowWater" };
            }

            water.SetFloat("_Surface", 1f);
            water.SetFloat("_Blend", 0f);
            water.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            water.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            water.SetFloat("_ZWrite", 0f);
            water.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            water.SetOverrideTag("RenderType", "Transparent");
            water.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            water.SetColor("_BaseColor", new Color(0.05f, 0.3f, 0.3f, 0.72f));
            // It would mirror a bright sky that is not there; the lights above still glint on it.
            water.SetFloat("_EnvironmentReflections", 0f);
            water.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            water.SetFloat("_Smoothness", 0.86f);
            water.EnableKeyword("_EMISSION");
            water.SetColor("_EmissionColor", new Color(0.004f, 0.03f, 0.03f));
            if (made)
            {
                AssetDatabase.CreateAsset(water, WaterMaterialPath);
            }
            else
            {
                EditorUtility.SetDirty(water);
            }

            return water;
        }

        // ---------------------------------------------------------------- The rooms

        /// <summary>A hall with balconies round three sides, reached by two flights that face each other across the middle.</summary>
        private static RoomTemplate BuildGalleryRoom(LevelMaterials m)
        {
            return BuildRoom("Room_GalleryHall", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Balcony(room, "Balcony_W", new Rect(0f, 8f, 4f, 16f), m);
                Balcony(room, "Balcony_N", new Rect(4f, 20f, 16f, 4f), m);
                Balcony(room, "Balcony_E", new Rect(20f, 8f, 4f, 16f), m);
                Stairs(room, "Stairs_W", new Vector3(4f + StairRun, 0f, 10f), Vector3.left, m);
                Stairs(room, "Stairs_E", new Vector3(20f - StairRun, 0f, 10f), Vector3.right, m);
                foreach (Vector2 p in new[] { new Vector2(3.6f, 14.5f), new Vector2(3.6f, 20.4f), new Vector2(12f, 20.4f), new Vector2(20.4f, 20.4f), new Vector2(20.4f, 14.5f), new Vector2(3.6f, 8.4f), new Vector2(20.4f, 8.4f) })
                {
                    BalconyPillar(room, p.x, p.y, m);
                }

                // Railings, with the heads of the stairs open and a few places where they have fallen away.
                Vector3 up = Vector3.up * Storey;
                foreach (float x in new[] { 3.9f, 20.1f })
                {
                    Railing(room, new Vector3(x, 0f, 8.1f) + up, new Vector3(x, 0f, 8.95f) + up, m);
                    Railing(room, new Vector3(x, 0f, 11.05f) + up, new Vector3(x, 0f, 15.5f) + up, m);
                    Railing(room, new Vector3(x, 0f, 17.5f) + up, new Vector3(x, 0f, 20.1f) + up, m);
                    Railing(room, new Vector3(x < 12f ? 0.5f : 20.1f, 0f, 8.1f) + up, new Vector3(x < 12f ? 3.9f : 23.5f, 0f, 8.1f) + up, m);
                }

                Railing(room, new Vector3(3.9f, 0f, 20.1f) + up, new Vector3(10.8f, 0f, 20.1f) + up, m);
                Railing(room, new Vector3(13.2f, 0f, 20.1f) + up, new Vector3(20.1f, 0f, 20.1f) + up, m);

                foreach (float x in new[] { 4.5f, 19.5f })
                {
                    CreatePointLight("Light_Upper", room, new Vector3(x, Storey + 2.9f, 17f), 13f, 3.2f);
                }

                Prop(room, "Furniture/Banner", new Vector3(10.58f, 8f, 2f * Cell - WallThickness), 180f);
                Prop(room, "Furniture/Banner", new Vector3(14.58f, 8f, 2f * Cell - WallThickness), 180f);
                Prop(room, "Furniture/Table_Big", new Vector3(12f, 0f, 15.5f), 0f, solid: true);
                Prop(room, "Clutter/Jug", new Vector3(12.9f, 0.83f, 15.4f), 0f);
                Prop(room, "Clutter/Mug", new Vector3(11.2f, 0.83f, 15.7f), 30f);
                Prop(room, "Furniture/Chair", new Vector3(10.7f, 0f, 14f), 180f, solid: true);
                Prop(room, "Furniture/Barrel_Closed", new Vector3(1.2f, 0f, 22.8f), 0f, solid: true);
                Prop(room, "Furniture/Barrel_Open", new Vector3(22.8f, 0f, 22.8f), 0f, solid: true);
                Prop(room, "Furniture/Barrel_Closed", new Vector3(22.8f, Storey, 22.8f), 20f, solid: true);
                Prop(room, "Clutter/Skull", new Vector3(8f, 0f, 3f), 120f);
                Prop(room, "Clutter/Bone", new Vector3(8.4f, 0f, 3.3f), 20f);

                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 18f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(7f, 0f, 14f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(17f, 0f, 5f), -45f);
                Marker(room, MarkerKind.Enemy, new Vector3(2.2f, Storey, 15f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, Storey, 22f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(21.8f, Storey, 15f), -90f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, Storey, 22.6f), 20f);
                Marker(room, MarkerKind.Crate, new Vector3(22.8f, 0f, 1.3f), 10f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 1.3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(17f, Storey, 22.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22f, Storey, 9.4f), 60f);
                Marker(room, MarkerKind.LooseItem, new Vector3(12f, 0f, 4f), 90f);
            }, shape: new RoomShape { height = 8.6f });
        }

        /// <summary>
        /// A walk round a flooded pit, with a bridge to a stack of stone in the middle. The far half of the bridge is
        /// broken: jump it, go back, or drop and wade to one of the two stairs.
        /// </summary>
        private static RoomTemplate BuildBrokenBridgeRoom(LevelMaterials m)
        {
            var pit = new Rect(4f, 4f, 16f, 16f);
            return BuildRoom("Room_BrokenBridge", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Dressing d = DressingFor(room);
                Pool(room, pit, -Storey);
                Stairs(room, "Stairs_NE", new Vector3(19f, -Storey, 20f - StairRun), Vector3.forward, m);
                Stairs(room, "Stairs_SW", new Vector3(5f, -Storey, 4f + StairRun), Vector3.back, m);

                // The stack in the middle, and the bridge to it.
                GameObject stack = Block("Floor_Stack", room, new Vector3(10f, -Storey, 10f), new Vector3(14f, 0f, 14f), m.Wall);
                foreach (Vector3 f in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                {
                    Vector3 side = new Vector3(f.z, 0f, -f.x) * 2f;
                    Vector3 face = new Vector3(12f, 0f, 12f) + f * 2.02f;
                    WallFace(d, face - side, face + side, f, -Storey, 0f);
                }

                // Its sides and top are all covered, so the plain block only shows without the art packs.
                d.Hide(stack.GetComponent<Renderer>());
                Piece(d, "Tiles/FloorTIle", new Vector3(12f, 0f, 12f), 0f, Vector3.one);
                void Span(string name, float from, float to)
                {
                    Block("Floor_" + name, room, new Vector3(10.8f, -0.24f, from), new Vector3(13.2f, 0.02f, to), m.Wood);
                    for (float z = from + 0.2f; z < to; z += 0.4f)
                    {
                        // Planks, a little uneven.
                        float jut = Mathf.Repeat(z * 7.3f, 1f) * 0.12f;
                        NoCollider(Block("Plank", room, new Vector3(10.7f - jut, 0f, z - 0.17f), new Vector3(13.3f + jut * 0.6f, 0.05f, z + 0.17f), m.Wood));
                    }

                    foreach (float x in new[] { 10.95f, 13.05f })
                    {
                        Railing(room, new Vector3(x, 0.02f, from + 0.1f), new Vector3(x, 0.02f, to - 0.1f), m);
                        NoCollider(Block("Beam", room, new Vector3(x - 0.12f, -0.5f, from), new Vector3(x + 0.12f, -0.2f, to), m.Wood));
                    }
                }

                Span("Bridge", 4f, 10f);
                Span("Stub_S", 14f, 16.1f);
                Span("Stub_N", 17.9f, 20f);

                // Railings round the edge, open at the stairs, the bridge and where they have fallen away.
                void Rim(Vector3 from, Vector3 to) => Railing(room, from, to, m);
                Rim(new Vector3(6.1f, 0f, 3.8f), new Vector3(10.7f, 0f, 3.8f));
                Rim(new Vector3(13.3f, 0f, 3.8f), new Vector3(20.2f, 0f, 3.8f));
                Rim(new Vector3(3.8f, 0f, 20.2f), new Vector3(10.7f, 0f, 20.2f));
                Rim(new Vector3(13.3f, 0f, 20.2f), new Vector3(17.9f, 0f, 20.2f));
                Rim(new Vector3(3.8f, 0f, 3.8f), new Vector3(3.8f, 0f, 11f));
                Rim(new Vector3(3.8f, 0f, 14f), new Vector3(3.8f, 0f, 20.2f));
                Rim(new Vector3(20.2f, 0f, 3.8f), new Vector3(20.2f, 0f, 8f));
                Rim(new Vector3(20.2f, 0f, 11f), new Vector3(20.2f, 0f, 20.2f));

                Prop(room, "Furniture/Barrel_Closed", new Vector3(22.8f, 0f, 22.8f), 0f, solid: true);
                Prop(room, "Clutter/Skull", new Vector3(2f, 0f, 21.6f), 120f);
                Prop(room, "Clutter/Bone", new Vector3(2.4f, 0f, 21.9f), 20f);
                Prop(room, "Clutter/Bucket", new Vector3(22.6f, 0f, 9.5f), 0f);
                Prop(room, "Furniture/Banner", new Vector3(12.58f, 4.6f, WallThickness), 0f);

                Marker(room, MarkerKind.Enemy, new Vector3(2.2f, 0f, 12f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(21.8f, 0f, 14f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(16f, 0f, 22f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(8f, -Storey, 16f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(16f, -Storey, 8f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(12f, 0f, 12.6f), 10f);
                Marker(room, MarkerKind.Crate, new Vector3(5.2f, -Storey, 18.8f), 30f);
                Marker(room, MarkerKind.Crate, new Vector3(18.8f, -Storey, 5.2f), 15f);
                Marker(room, MarkerKind.LooseItem, new Vector3(11f, 0f, 10.9f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22f, 0f, 2f), 45f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.8f, 0f, 1.8f), 90f);
            }, shape: new RoomShape { pit = pit });
        }
    }
}
