using System;
using System.Collections.Generic;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The cave the hub stands in (0.18.1): one tall cavern with rooms cut into its walls on three heights. North is a chasm
    /// with a bridge across it. Places are given as a bearing from the fountain, clockwise from north, a distance and a height.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const float LedgeHeight = 3.2f;
        private const float GardenHeight = 5.2f;
        private const float TerraceHeight = 0.8f;
        private const float LedgeNear = 13.5f;
        private const float LedgeFar = 18.4f;
        private const float RoofHole = 19.6f;
        private const float ChasmEdge = 13f;
        private const float PortalBearing = 102f;
        private const float GardenBearing = 98f;
        private const float TunnelBearing = 283f;
        private const string CaveFolder = "Assets/_Project/Models/Places/Cavern";

        /// <summary>Where the front of an area stands, how wide it is, and how high its opening is.</summary>
        private readonly struct Cut
        {
            public readonly float Bearing, Distance, Height, Half, Tall;

            public Cut(float bearing, float distance, float height, float half = HouseHalf, float tall = HouseHeight)
            {
                Bearing = bearing;
                Distance = distance;
                Height = height;
                Half = half;
                Tall = tall;
            }
        }

        private static readonly Dictionary<string, Cut> Cuts = new Dictionary<string, Cut>
        {
            { "Area_Training", new Cut(151f, 17f, 0f, ArenaHalf, 5.6f) },
            { "Area_TrophyHall", new Cut(189f, 16f, 0f) },
            { "Area_Medical", new Cut(220.5f, 16f, 0f) },
            { "Area_Merchant", new Cut(252f, 16f, 0f) },
            { "Area_Smithy", new Cut(290f, 18f, LedgeHeight) },
            { "Area_Crafting", new Cut(324f, 18f, LedgeHeight) },
            { "Area_Library", new Cut(36f, 18f, LedgeHeight) },
            { "Area_Garden", new Cut(GardenBearing, 18.4f, GardenHeight) },
        };

        private static Vector3 Polar(float bearing, float distance, float height = 0f) =>
            Quaternion.Euler(0f, bearing, 0f) * Vector3.forward * distance + Vector3.up * height;

        /// <summary>A group whose +z points away from the fountain at a bearing.</summary>
        private static Transform Facing(string name, Transform parent, float bearing)
        {
            Transform group = Group(name, parent);
            group.localRotation = Quaternion.Euler(0f, bearing, 0f);
            return group;
        }

        private static void BuildCavern(Transform hub, LevelMaterials m)
        {
            RenderSettings.ambientLight = new Color(0.2f, 0.205f, 0.225f);
            RenderSettings.fogColor = new Color(0.03f, 0.036f, 0.045f);
            RenderSettings.fogDensity = 0.014f;

            Transform cave = Group("Cavern", hub);
            BuildCaveFloor(cave, m);
            Solid("Rock", cave, CaveMesh("Rock", 11, Rock));
            Solid("Growth", cave, CaveMesh("Growth", 12, Growth));
            BuildLedges(cave, m);
            BuildTerrace(cave, m);
            BuildChasm(cave, m);
            PrefabUtility.InstantiatePrefab(BuildCavernSky().gameObject, hub);
            LightCavern(hub, m);
            BuildWell(hub, m);
        }

        private static void BuildCaveFloor(Transform cave, LevelMaterials m)
        {
            Transform ground = Group("Ground", cave);
            Unseen(Block("Floor", ground, new Vector3(-34f, -1f, -34f), new Vector3(34f, 0f, 34f), m.Floor));
            Shape("Stones", ground, CaveMesh("Ground", 17, CaveGround), Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            NoCollider(Block("Lip", ground, new Vector3(-8f, -0.6f, 11.95f), new Vector3(8f, -0.01f, ChasmEdge), m.Wall));
            for (int i = 0; i < 9; i++)
            {
                // The worn edge of the drop.
                NoCollider(Box("Kerb", ground, new Vector3(-4.4f + i * 1.1f, 0.03f, ChasmEdge - 0.22f), new Vector3(1.05f, 0.14f + i % 3 * 0.03f, 0.5f), Quaternion.Euler(0f, i * 37 % 7 - 3, 0f), m.Wall));
            }

            Scatter(ground);
            for (int i = 0; i < 16; i++)
            {
                float length = 1.6f + i * 37 % 11 * 0.28f;
                Shape("Roots", ground, PaintedPlaces.HangingRoots(Mathf.Round(length * 2f) / 2f, i % 3), Polar(i * 22.5f + i % 3 * 5f, 4.5f + i % 4 * 0.5f, 19.4f), Quaternion.Euler(0f, i * 22.5f, 0f), 1.4f, PaintedPlaces.Materials[3]);
            }
        }

        /// <summary>Stones, teeth and mushrooms where the walls meet the floor.</summary>
        private static void Scatter(Transform ground)
        {
            Transform things = Group("Growing", ground);
            // Grit and pebbles between the slabs, thickest by the walls.
            Shape("Gravel", things, CaveMesh("Gravel", 61, s =>
            {
                for (int i = 0; i < 620; i++)
                {
                    float b = s.Between(28f, 332f), r = 15.4f - Mathf.Pow(s.Between(0f, 1f), 1.7f) * 9.5f, e = s.Between(0.025f, 0.075f) * (s.Chance(0.08f) ? 1.9f : 1f);
                    if (Between(b, 77f, 127f) && r > 11.6f)
                    {
                        continue;
                    }

                    s.Another();
                    s.Lump(s.Chance(0.3f) ? PlaceSurface.Stone : PlaceSurface.DarkStone, Polar(b, r, e * 0.3f), new Vector3(e * 1.3f, e * 0.8f, e), 0.3f, Quaternion.Euler(0f, i * 47f, 0f), 5, 3);
                }
            }), Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            Material rock = PaintedPlaces.Materials[3], cap = Lit("Cavern_Cap", new Color(0.16f, 0.5f, 0.56f), new Color(0.03f, 0.2f, 0.25f));
            foreach ((float bearing, float distance, float height, int seed, bool teeth) in new[]
            {
                (131f, 15.4f, 0f, 1, false), (128f, 14.2f, 0f, 2, true), (174.6f, 15.1f, 0f, 3, true), (237.8f, 15f, 0f, 1, false), (271f, 15.1f, 0f, 2, false), (273.6f, 14.2f, 0f, 1, true),
                (296f, 13f, 0f, 3, false), (292f, 12.8f, 0f, 2, true), (47f, 13f, 0f, 2, false), (-15f, 12.4f, 0f, 1, false), (15f, 12.5f, 0f, 3, false),
                (308.6f, 18f, LedgeHeight, 1, true), (338f, 18f, LedgeHeight, 2, false), (56f, 18f, LedgeHeight, 3, false),
            })
            {
                GameObject thing = Shape(teeth ? "Teeth" : "Boulders", things, teeth ? PaintedPlaces.Stalagmites(seed) : PaintedPlaces.Boulders(seed), Polar(bearing, distance, height), Quaternion.Euler(0f, bearing * 7f, 0f), 0.85f, rock);
                thing.AddComponent<MeshCollider>().sharedMesh = thing.GetComponent<MeshFilter>().sharedMesh;
            }

            foreach ((float bearing, float distance, float height) in new[]
            {
                (129.6f, 13.9f, 0f), (174f, 14.4f, 0f), (270f, 14.5f, 0f), (274.6f, 13.6f, 0f), (281f, 15.4f, 0f), (294f, 12.5f, 0f), (300f, 12.9f, 0f), (49f, 12.6f, 0f), (-14f, 11.8f, 0f), (14f, 11.9f, 0f),
                (309.6f, 17.6f, LedgeHeight), (57f, 17.6f, LedgeHeight), (336.6f, 17.7f, LedgeHeight),
            })
            {
                int seed = 1 + (int)(bearing + 400f) % 3;
                Transform patch = Group("Mushrooms", things);
                patch.SetLocalPositionAndRotation(Polar(bearing, distance, height), Quaternion.Euler(0f, bearing * 5f, 0f));
                patch.localScale = Vector3.one * 1.25f;
                Shape("Stems", patch, PaintedPlaces.Mushrooms(seed, false), Vector3.zero, Quaternion.identity, 1f, rock);
                Shape("Caps", patch, PaintedPlaces.Mushrooms(seed, true), Vector3.zero, Quaternion.identity, 1f, cap);
                CreatePointLight("MushroomLight", patch, new Vector3(0f, 0.55f, 0f), 2.6f, 0.4f).color = new Color(0.35f, 0.9f, 1f);
            }
        }

        private static GameObject Unseen(GameObject thing)
        {
            thing.GetComponent<Renderer>().enabled = false;
            return thing;
        }

        // ---------------------------------------------------------------- Rock

        /// <summary>A shape cut for the cave, in a file of its own: the stonework's is as large as it should get.</summary>
        private static Mesh CaveMesh(string name, int seed, Action<PlaceShape> cut)
        {
            var shape = new PlaceShape(seed);
            cut(shape);
            Mesh fresh = shape.Finish("Cavern_" + name);
            if (!AssetDatabase.IsValidFolder(CaveFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Models/Places", "Cavern");
            }

            string path = $"{CaveFolder}/{name}.asset";
            var kept = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (kept == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }

            EditorUtility.CopySerialized(fresh, kept);
            // Or what is drawn before the editor restarts is the old shape.
            kept.UploadMeshData(false);
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(kept);
            return kept;
        }

        private static GameObject Solid(string name, Transform parent, Mesh mesh)
        {
            GameObject thing = Shape(name, parent, mesh, Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            thing.AddComponent<MeshCollider>().sharedMesh = mesh;
            return thing;
        }

        private static readonly float[] RockRows = { 0f, 0.8f, 1.6f, 2.4f, 3.2f, 4.05f, 4.9f, 5.6f, 6.4f, 7.2f, 8f, 9.2f, 10.2f, 11.5f, 13f, 14.5f, 16f, 17.5f, 18.7f, RoofHole };

        private static bool Between(float bearing, float from, float to) => Mathf.Repeat(bearing - from, 360f) <= Mathf.Repeat(to - from, 360f);

        /// <summary>Somewhere between 0 and 1, always the same for the same place.</summary>
        private static float Rough(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 1023) / 1023f;
            }
        }

        /// <summary>Slow swells over the rock, between -1 and 1, meeting where the circle closes.</summary>
        private static float Swell(float bearing, float height, int cells, float tall, int salt)
        {
            float u = Mathf.Repeat(bearing, 360f) / 360f * cells, v = height / tall + 50f;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            float a = Mathf.SmoothStep(0f, 1f, u - i), b = Mathf.SmoothStep(0f, 1f, v - j);
            float At(int x, int y) => Rough((x % cells) * 7 + salt, y * 13 + salt);
            return Mathf.Lerp(Mathf.Lerp(At(i, j), At(i + 1, j), a), Mathf.Lerp(At(i, j + 1), At(i + 1, j + 1), a), b) * 2f - 1f;
        }

        /// <summary>Rock that has to keep its shape, as something is built into it.</summary>
        private static bool Held(float bearing, float height)
        {
            foreach (Cut cut in Cuts.Values)
            {
                float off = Mathf.DeltaAngle(cut.Bearing, bearing) * Mathf.Deg2Rad;
                if (Mathf.Abs(off) < 1f && Mathf.Abs(Mathf.Tan(off)) * cut.Distance < cut.Half + 1.7f && height > cut.Height - 1f && height < cut.Height + cut.Tall + 0.9f)
                {
                    return true;
                }
            }

            return Mathf.Abs(Mathf.DeltaAngle(0f, bearing)) < 25f && height < 12.5f
                || Between(bearing, 74f, 130f) && height < 5.5f || Between(bearing, 60f, 80f) && height < LedgeHeight + 0.3f || Between(bearing, 275f, 291f) && height < 3.3f;
        }

        /// <summary>How far the rock is from the middle: flat beside what is cut into it, wild elsewhere, and closing over at the top.</summary>
        private static float RockAt(float bearing, float height, int row)
        {
            float rough = Rough(Mathf.RoundToInt(bearing / 3f), row);
            foreach (Cut cut in Cuts.Values)
            {
                float off = Mathf.DeltaAngle(cut.Bearing, bearing) * Mathf.Deg2Rad;
                if (Mathf.Abs(Mathf.Tan(off)) * cut.Distance < cut.Half + 0.9f && Mathf.Abs(off) < 1f && height > cut.Height - 0.4f && height < cut.Height + cut.Tall + 0.3f)
                {
                    return (cut.Distance - 0.12f) / Mathf.Cos(off);
                }
            }

            float far, foot = 0f;
            if (Between(bearing, 63f, 77f) && height < LedgeHeight - 0.1f)
            {
                far = 15f - rough * 0.4f;
            }
            else if (Between(bearing, 77f, 127f) && height < 4.8f)
            {
                return 14.6f / Mathf.Cos(Mathf.DeltaAngle(PortalBearing, bearing) * Mathf.Deg2Rad);
            }
            else if (Between(bearing, 278f, 288f) && height < 2.8f)
            {
                far = 21f;
            }
            else if (Between(bearing, 273f, 340f) || Between(bearing, 20f, 112f))
            {
                far = 18.7f - rough * 0.35f;
                foot = Between(bearing, 66f, 112f) ? GardenHeight : LedgeHeight;
            }
            else
            {
                far = (height < 4.3f ? 16.9f : 18f) - rough * 0.5f;
            }

            if (!Held(bearing, height))
            {
                // Hollows lean away from anyone walking beside them; shelves and noses only above head height.
                float wave = Swell(bearing, height, 11, 5.5f, 3) * 0.65f + Swell(bearing, height, 26, 2.4f, 9) * 0.35f;
                float up = Mathf.Clamp01((height - foot) / 2.2f);
                far += wave > 0f ? wave * 3.4f * up : wave * 2f * Mathf.Clamp01((height - foot - 3f) / 2f);
            }

            if (height > 7.9f)
            {
                float up = (height - 8f) / 12f, dome = 19f * Mathf.Sqrt(Mathf.Max(0f, 1f - up * up));
                float loose = Held(bearing, height) ? 0f : Mathf.Clamp01((height - 7.9f) / 2f) * Mathf.Clamp01((RoofHole - height) / 3f);
                dome += (Swell(bearing, height, 9, 4.5f, 21) * 2.1f + Swell(bearing, height, 21, 2f, 33) * 0.9f) * loose;
                far = Mathf.Min(far, dome - (height > 9.5f ? rough * 1.3f : 0f));
            }

            return far;
        }

        private static bool Open(float from, float to, float low, float high)
        {
            float middle = (from + to) * 0.5f;
            if (Mathf.Abs(Mathf.DeltaAngle(0f, middle)) < 20f && high < 10.3f)
            {
                return true;
            }

            foreach (Cut cut in Cuts.Values)
            {
                float Across(float b) => Mathf.Abs(Mathf.Tan(Mathf.DeltaAngle(cut.Bearing, b) * Mathf.Deg2Rad)) * cut.Distance;
                if (Mathf.Abs(Mathf.DeltaAngle(cut.Bearing, middle)) < 60f && Across(from) < cut.Half && Across(to) < cut.Half && low > cut.Height - 0.4f && high < cut.Height + cut.Tall + 0.1f)
                {
                    return true;
                }
            }

            return false;
        }

        private static void Rock(PlaceShape s)
        {
            Vector3 At(int bearing, int row)
            {
                bearing %= 360;
                float b = bearing, y = RockRows[row];
                if (row > 0 && row + 1 < RockRows.Length && !Held(b - 3f, y) && !Held(b + 3f, y) && !Held(b, y - 1f) && !Held(b, y + 1f))
                {
                    // No two faces alike.
                    b += (Rough(bearing, row + 60) - 0.5f) * 2.4f;
                    y += (Rough(row + 90, bearing) - 0.5f) * 0.75f;
                }

                return Polar(b, RockAt(b, y, row), row == 0 ? -0.3f : y);
            }
            void Facet(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized, inward = new Vector3(0f, 6f, 0f) - (a + b + c) / 3f;
                if (normal == Vector3.zero)
                {
                    return;
                }

                s.Another();
                normal = Vector3.Dot(normal, inward) < 0f ? -normal : normal;
                s.Face(PlaceSurface.DarkStone, normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up, a, b, c);
            }

            for (int row = 0; row + 1 < RockRows.Length; row++)
            {
                for (int b = 0; b < 360; b += 3)
                {
                    if (Open(b, b + 3, RockRows[row], RockRows[row + 1]))
                    {
                        continue;
                    }

                    Vector3 p = At(b, row), q = At(b + 3, row), r = At(b, row + 1), t = At(b + 3, row + 1);
                    if ((b / 3 + row) % 2 == 0)
                    {
                        Facet(p, q, r);
                        Facet(q, t, r);
                    }
                    else
                    {
                        Facet(p, q, t);
                        Facet(p, t, r);
                    }
                }
            }

            // The way up to the sky.
            for (int b = 0; b < 360; b += 15)
            {
                Vector3 Lip(int at, float r, float y) => Polar(at, r + Rough(at % 360, 77) * 0.6f, y);
                Facet(Lip(b, 4.3f, RoofHole - 0.6f), Lip(b + 15, 4.3f, RoofHole - 0.6f), Lip(b, 4.9f, 27f));
                Facet(Lip(b + 15, 4.3f, RoofHole - 0.6f), Lip(b + 15, 4.9f, 27f), Lip(b, 4.9f, 27f));
            }

            // Teeth of stone, in clusters round a few great ones.
            for (int i = 0; i < 62; i++)
            {
                bool great = i % 6 == 0;
                float b = i / 6 * 137.5f + (great ? 0f : s.Between(-9f, 9f)), r = Mathf.Clamp(6.8f + i / 6 * 47 % 9 + (great ? 0f : s.Between(-1.4f, 1.4f)), 6.4f, 16f);
                float up = 8f + 12f * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r / 361f)), wide = great ? s.Between(0.7f, 1.15f) : s.Between(0.14f, 0.42f), drop = great ? s.Between(3.8f, 6f) : s.Between(0.9f, 3.1f);
                s.Another();
                s.Turned(PlaceSurface.DarkStone, great ? 8 : 5, Polar(b, r, up - drop + 0.8f), Turned(s.Between(-4f, 4f), b, s.Between(-4f, 4f)), (0.02f, 0f), (wide * 0.3f, drop * 0.3f), (wide * 0.5f, drop * 0.55f), (wide * 0.85f, drop * 0.78f), (wide * 1.7f, drop), (wide * 2f, drop + 1.6f));
            }
        }

        private static Quaternion Turned(float x, float y, float z) => Quaternion.Euler(x, y, z);

        /// <summary>
        /// What makes the cave look grown rather than built (0.18.2): pillars of rock between the rooms, brows of rock round their
        /// fronts, and stones fallen along the foot of the walls.
        /// </summary>
        private static void Growth(PlaceShape s)
        {
            void Column(float bearing, float foot, float at, float low, float high, float wide)
            {
                var run = new List<(Vector3, float)>();
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f, y = Mathf.Lerp(low, high, t), waist = 1f - 0.45f * Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) + 0.75f * t * t;
                    float r = Mathf.Lerp(foot, at, t * t);
                    run.Add((Polar(bearing + s.Between(-0.7f, 0.7f) * (i > 0 ? 1f : 0f), r, y), wide * waist * s.Between(0.9f, 1.12f)));
                }

                s.Another();
                s.Tube(PlaceSurface.DarkStone, 9, run.ToArray());
            }

            Column(130.6f, 16.6f, 17.6f, -0.4f, 10.5f, 0.85f);
            Column(172.6f, 16.3f, 17.4f, -0.4f, 10.5f, 0.75f);
            Column(204.8f, 16.2f, 17.4f, -0.4f, 11f, 0.72f);
            Column(236.3f, 16.2f, 17.4f, -0.4f, 10.5f, 0.76f);
            Column(269.8f, 16.4f, 17.6f, -0.4f, 10.5f, 0.8f);
            Column(307f, 18.6f, 17.4f, LedgeHeight - 0.4f, 12f, 0.75f);
            Column(341.5f, 18.6f, 17.6f, LedgeHeight - 0.4f, 12f, 0.7f);
            Column(54f, 18.7f, 17.8f, LedgeHeight - 0.4f, 12f, 0.75f);
            Column(19f, 18.8f, 17.6f, LedgeHeight - 0.4f, 12f, 0.7f);

            foreach (KeyValuePair<string, Cut> each in Cuts)
            {
                Cut cut = each.Value;
                Quaternion turn = Quaternion.Euler(0f, cut.Bearing, 0f);
                Vector3 On(float x, float y, float z) => turn * new Vector3(x, 0f, cut.Distance + z) + Vector3.up * (cut.Height + y);
                int count = Mathf.RoundToInt(cut.Half * 2.6f);
                for (int i = 0; i <= count; i++)
                {
                    float x = Mathf.Lerp(-cut.Half - 0.2f, cut.Half + 0.2f, i / (float)count), size = s.Between(0.45f, 1f);
                    s.Another();
                    s.Lump(PlaceSurface.DarkStone, On(x, cut.Tall + 0.35f + size * 0.45f + s.Between(-0.1f, 0.25f), s.Between(-0.1f, 0.25f)), new Vector3(size * 0.85f, size * 0.7f, size * 0.7f), 0.28f, turn * Turned(s.Between(-20f, 20f), s.Between(-40f, 40f), s.Between(-20f, 20f)), 6, 4);
                    if (i % 3 == 1)
                    {
                        float drop = s.Between(0.35f, 0.9f);
                        s.Turned(PlaceSurface.DarkStone, 5, On(x, cut.Tall + 0.35f - drop, -0.25f), (0.01f, 0f), (0.07f, drop * 0.5f), (0.17f, drop), (0.24f, drop + 0.5f));
                    }
                }
            }

            // Along the foot of the walls under the ledges, and over the lips of the chasm.
            foreach ((float from, float to) in new[] { (290f, 306f), (45f, 60f) })
            {
                for (float b = from; b < to; b += s.Between(1.6f, 3.4f))
                {
                    float size = s.Between(0.25f, 0.6f);
                    s.Another();
                    s.Lump(PlaceSurface.DarkStone, Polar(b, LedgeNear - 0.05f, size * 0.4f), new Vector3(size, size * 0.8f, size * 0.7f), 0.26f, Turned(0f, b + s.Between(-30f, 30f), 0f), 6, 4);
                }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 22; i++)
                {
                    float size = s.Between(0.6f, 1.4f), r = 13.6f + i % 5 * 1.15f, y = 2.2f - i * 0.6f;
                    s.Another();
                    s.Lump(PlaceSurface.DarkStone, Polar(side * 20.4f, r, y) , new Vector3(size * 0.6f, size * 0.9f, size), 0.3f, Turned(s.Between(-20f, 20f), side * 20f, s.Between(-15f, 15f)), 6, 4);
                }
            }
        }

        private static bool Trodden(float bearing, float distance)
        {
            foreach (float way in new[] { 151f, 189f, 220.5f, 252f, 283f, 180f, PortalBearing, 32f, -32f, 0f })
            {
                float off = Mathf.DeltaAngle(way, bearing) * Mathf.Deg2Rad;
                if (Mathf.Abs(off) < 1f && Mathf.Abs(Mathf.Sin(off)) * distance < 1.3f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Flagstones somebody laid long ago: close together round the fountain and where people walk, scattered elsewhere.</summary>
        private static void Paving(PlaceShape s, float near, float far, float from, float to, float height, float kept, Func<float, float, bool> clear)
        {
            for (float r = near; r < far; r += 0.86f)
            {
                float step = 0.98f / r * Mathf.Rad2Deg;
                for (float b = from + s.Between(0f, step); b < to; b += step)
                {
                    bool middle = r < 6.4f, close = middle || Trodden(b, r) && r < 12f;
                    if (!s.Chance(middle ? 0.97f : close ? 0.8f : kept * Mathf.Clamp01(1.5f - (r - 7f) / 9f)) || !clear(b, r))
                    {
                        continue;
                    }

                    float loose = middle ? 0.02f : close ? 0.09f : 0.2f, top = height + s.Between(-0.012f, 0.014f);
                    s.Another();
                    s.Block(s.Chance(0.2f) ? PlaceSurface.Stone : PlaceSurface.Flag, Polar(b + s.Between(-loose, loose) * 3f, r + s.Between(-loose, loose), top - 0.05f), new Vector3(s.Between(middle ? 0.86f : 0.6f, 0.95f), 0.1f, s.Between(middle ? 0.76f : 0.55f, 0.84f)), 0.022f, 0.02f,
                        Turned(s.Between(-0.4f, 0.4f), b + s.Between(-90f, 90f) * loose, s.Between(-0.4f, 0.4f)), PlaceShape.Sides.Standing);
                }
            }
        }

        private static void CaveGround(PlaceShape s)
        {
            // Bare rock beneath, never above the level feet walk on.
            const int parts = 60;
            Vector3 At(int b, int ring) => Polar(b * 6f, 2.6f + ring * 1.3f, -0.03f - Rough(b % parts, ring + 20) * 0.1f);
            for (int ring = 0; ring < 14; ring++)
            {
                for (int b = 0; b < parts; b++)
                {
                    Vector3 p = At(b, ring), q = At(b + 1, ring), r = At(b, ring + 1), t = At(b + 1, ring + 1);
                    if (Mathf.Max(r.z, t.z) > ChasmEdge + 1.4f && Mathf.Abs(p.x) < 8f)
                    {
                        continue;
                    }

                    s.Another();
                    s.Face(PlaceSurface.DarkStone, Vector3.up, Vector3.forward, p, q, r);
                    s.Face(PlaceSurface.DarkStone, Vector3.up, Vector3.forward, q, t, r);
                }
            }

            bool Clear(float bearing, float distance)
            {
                Vector3 at = Polar(bearing, distance), way = Quaternion.Euler(0f, -PortalBearing, 0f) * at;
                if (at.z > 12.4f && Mathf.Abs(at.x) < 8f || way.z > 10.6f && Mathf.Abs(way.x) < 5.4f || way.z > 11.8f && Mathf.Abs(way.x) < 7.6f)
                {
                    return false;
                }

                // The fronts of the rooms, which have floors of their own.
                foreach (Cut cut in Cuts.Values)
                {
                    Vector3 local = Quaternion.Euler(0f, -cut.Bearing, 0f) * at;
                    if (cut.Height == 0f && Mathf.Abs(local.x) < cut.Half && local.z > cut.Distance - 0.45f)
                    {
                        return false;
                    }
                }

                return !(distance > LedgeNear - 0.3f && (Between(bearing, 273f, 340f) && !Between(bearing, 278.4f, 287.6f) || Between(bearing, 20f, 76f)));
            }

            Paving(s, 3.2f, 16.4f, 0f, 360f, 0f, 0.34f, Clear);
            Paving(s, LedgeNear + 0.45f, LedgeFar - 0.3f, 274f, 339f, LedgeHeight + 0.012f, 0.95f, (b, r) => true);
            Paving(s, LedgeNear + 0.45f, LedgeFar - 0.3f, 21f, 62f, LedgeHeight + 0.012f, 0.95f, (b, r) => true);
        }

        /// <summary>Part of a ring of rock, flat on top.</summary>
        private static GameObject Sector(string name, Transform parent, float from, float to, float near, float far, float bottom, float top)
        {
            return Solid(name, parent, CaveMesh(name, name.Length * 31, s =>
            {
                int parts = Mathf.Max(1, Mathf.RoundToInt((to - from) / 4f));
                for (int i = 0; i < parts; i++)
                {
                    float a = Mathf.Lerp(from, to, i / (float)parts), b = Mathf.Lerp(from, to, (i + 1f) / parts);
                    Vector3 out_ = Polar((a + b) * 0.5f, 1f);
                    s.Another();
                    s.Face(PlaceSurface.Flag, Vector3.up, out_, Polar(a, near, top), Polar(a, far, top), Polar(b, far, top), Polar(b, near, top));
                    const int rows = 4, across = 2;
                    Vector3 On(int x, int y)
                    {
                        float at = Mathf.Lerp(a, b, x / (float)across), t = y / (float)rows;
                        float bulge = y == rows || y == 0 && bottom > 0f ? 0f : (0.1f + Rough(Mathf.RoundToInt(at * 10f), y + (int)(top * 10f)) * 0.42f) * Mathf.Min(1f, (top - bottom) / 2f);
                        return Polar(at, near - bulge, Mathf.Lerp(bottom, top, t));
                    }

                    for (int x = 0; x < across; x++)
                    {
                        for (int y = 0; y < rows; y++)
                        {
                            s.Another();
                            s.Face(PlaceSurface.DarkStone, -out_, Vector3.up, On(x, y), On(x + 1, y), On(x, y + 1));
                            s.Face(PlaceSurface.DarkStone, -out_, Vector3.up, On(x + 1, y), On(x + 1, y + 1), On(x, y + 1));
                        }
                    }

                    if (bottom > 0f)
                    {
                        s.Face(PlaceSurface.DarkStone, Vector3.down, out_, Polar(a, near, bottom), Polar(a, far, bottom), Polar(b, far, bottom), Polar(b, near, bottom));
                    }
                }

                foreach ((float at, float way) in new[] { (from, -90f), (to, 90f) })
                {
                    s.Face(PlaceSurface.DarkStone, Polar(at + way, 1f), Vector3.up, Polar(at, near, bottom), Polar(at, near, top), Polar(at, far, top), Polar(at, far, bottom));
                }
            }));
        }

        // ---------------------------------------------------------------- Heights

        private static void RailRound(Transform parent, float from, float to, float distance, float height, LevelMaterials m)
        {
            int parts = Mathf.Max(1, Mathf.RoundToInt((to - from) / 9f));
            for (int i = 0; i < parts; i++)
            {
                Railing(parent, Polar(Mathf.Lerp(from, to, i / (float)parts), distance, height), Polar(Mathf.Lerp(from, to, (i + 1f) / parts), distance, height), m);
            }
        }

        private static void BuildLedges(Transform cave, LevelMaterials m)
        {
            Transform ledges = Group("Ledges", cave);
            const float slab = LedgeHeight - 0.5f;
            Sector("Ledge_West_A", ledges, 273f, 278.4f, LedgeNear, LedgeFar, 0f, slab);
            Sector("Ledge_West_B", ledges, 287.6f, 340f, LedgeNear, LedgeFar, 0f, slab);
            Sector("Ledge_West", ledges, 273f, 340f, LedgeNear, LedgeFar, slab, LedgeHeight);
            Sector("Ledge_East", ledges, 20f, 63f, LedgeNear, LedgeFar, 0f, LedgeHeight);
            Sector("Ledge_Garden", ledges, 74f, 87f, 15.2f, LedgeFar + 0.2f, GardenHeight - 0.3f, GardenHeight);

            RailRound(ledges, 273.6f, 296.5f, LedgeNear + 0.15f, LedgeHeight, m);
            RailRound(ledges, 307.5f, 339.5f, LedgeNear + 0.15f, LedgeHeight, m);
            RailRound(ledges, 20.5f, 52.5f, LedgeNear + 0.15f, LedgeHeight, m);
            Railing(ledges, Polar(273.6f, LedgeNear + 0.15f, LedgeHeight), Polar(273.6f, 18.1f, LedgeHeight), m);
            Railing(ledges, Polar(62.7f, LedgeNear + 0.15f, LedgeHeight), Polar(62.7f, 15.4f, LedgeHeight), m);

            // A flight either side of the chasm, rising away from it.
            foreach (float side in new[] { -1f, 1f })
            {
                Transform flight = Facing(side < 0f ? "Flight_West" : "Flight_East", ledges, side * 42f);
                float run = RunFor(LedgeHeight);
                const float near = 11.4f, far = 13.4f;
                float foot = side * -3.1f, head = foot + side * run;
                Stairs(flight, "Stairs", new Vector3(foot, 0f, (near + far) * 0.5f), Vector3.right * side, m, far - near, LedgeHeight);
                float end = head + side * 2.2f;
                Block("Landing", flight, new Vector3(Mathf.Min(head, end), 0f, near), new Vector3(Mathf.Max(head, end), LedgeHeight, far + 0.6f), m.Wall);
                Railing(flight, new Vector3(foot, 0f, near + 0.1f), new Vector3(head, LedgeHeight, near + 0.1f), m);
                Railing(flight, new Vector3(head, LedgeHeight, near + 0.1f), new Vector3(end - side * 0.1f, LedgeHeight, near + 0.1f), m);
                Railing(flight, new Vector3(end - side * 0.1f, LedgeHeight, near + 0.1f), new Vector3(end - side * 0.1f, LedgeHeight, far - 0.4f), m);
            }

            // On up to the garden.
            Transform climb = Facing("Climb", ledges, 68.5f);
            float rise = GardenHeight - LedgeHeight, length = RunFor(rise);
            Stairs(climb, "Stairs", new Vector3(-length * 0.5f, LedgeHeight, 16.7f), Vector3.right, m, 2.4f, rise);
            Unseen(Block("Under", climb, new Vector3(-length * 0.5f - 0.6f, LedgeHeight - 1f, 15.5f), new Vector3(length * 0.5f + 0.3f, LedgeHeight, 17.9f), m.Wall));
            Railing(climb, new Vector3(-length * 0.5f, LedgeHeight, 15.6f), new Vector3(length * 0.5f, GardenHeight, 15.6f), m);

            Transform balcony = Facing("Balcony", ledges, GardenBearing);
            Block("Slab", balcony, new Vector3(-4.6f, GardenHeight - 0.3f, 15.2f), new Vector3(5.2f, GardenHeight, 18.5f), m.Floor);
            RailRound(ledges, 74.6f, 85f, 15.35f, GardenHeight, m);
            Railing(balcony, new Vector3(-3.6f, GardenHeight, 15.35f), new Vector3(5.05f, GardenHeight, 15.35f), m);
            Railing(balcony, new Vector3(5.05f, GardenHeight, 15.35f), new Vector3(5.05f, GardenHeight, 18.3f), m);
            Unseen(Block("Barrier", balcony, new Vector3(4.95f, GardenHeight, 15.2f), new Vector3(5.2f, GardenHeight + 5f, 18.5f), m.Wall));
        }

        private static void BuildTerrace(Transform cave, LevelMaterials m)
        {
            Transform terrace = Facing("Terrace", cave, PortalBearing);
            terrace.gameObject.AddComponent<Dressing>();
            Block("Top", terrace, new Vector3(-7.1f, 0f, 12.2f), new Vector3(7.1f, TerraceHeight, 15f), m.Wall);
            Stairs(terrace, "Steps", new Vector3(0f, 0f, 12.2f - RunFor(TerraceHeight)), Vector3.forward, m, 9.6f, TerraceHeight);
            foreach (float x in new[] { -6.6f, 6.6f })
            {
                Brazier(terrace, new Vector3(x, TerraceHeight, 12.75f), m);
            }
        }

        // ---------------------------------------------------------------- The chasm

        private static void BuildChasm(Transform cave, LevelMaterials m)
        {
            Transform chasm = Group("Chasm", cave);
            Block("Cliff", chasm, new Vector3(-9f, -22f, 11.8f), new Vector3(9f, -0.6f, ChasmEdge), m.Wall);
            foreach (float side in new[] { -1f, 1f })
            {
                Transform cheek = Facing("Cheek", chasm, side * 20f);
                Block("Cliff", cheek, new Vector3(Mathf.Min(0f, side * 1.2f), -22f, 12.6f), new Vector3(Mathf.Max(0f, side * 1.2f), 0f, LedgeFar + 0.4f), m.Wall);
            }

            Shape("Walls", chasm, CaveMesh("Chasm", 5, ChasmWalls), Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);

            Transform bridge = Group("Bridge", cave);
            Block("Deck", bridge, new Vector3(-5.9f, LedgeHeight - 0.22f, 14f), new Vector3(5.9f, LedgeHeight, 16.3f), m.Wood);
            foreach (float z in new[] { 14.15f, 16.15f })
            {
                NoCollider(Block("Beam", bridge, new Vector3(-6.2f, LedgeHeight - 0.6f, z - 0.15f), new Vector3(6.2f, LedgeHeight - 0.22f, z + 0.15f), m.OldWood));
                Railing(bridge, new Vector3(z < 15f ? -5f : -5.8f, LedgeHeight, z), new Vector3(z < 15f ? 5f : 5.8f, LedgeHeight, z), m);
                foreach (float x in new[] { -2.8f, 2.8f })
                {
                    NoCollider(Box("Strut", bridge, new Vector3(x * 1.35f, LedgeHeight - 1.6f, z), new Vector3(0.22f, 3.4f, 0.22f), Quaternion.Euler(0f, 0f, Mathf.Sign(x) * -48f), m.OldWood));
                }
            }

            // Along the edge, and round the ends of the ledges. Nobody can fall, whatever they climb.
            Railing(chasm, new Vector3(-4.8f, 0f, ChasmEdge - 0.25f), new Vector3(4.8f, 0f, ChasmEdge - 0.25f), m);
            Unseen(Block("Barrier_Near", chasm, new Vector3(-4.8f, 0f, ChasmEdge - 0.1f), new Vector3(4.8f, 9f, 14f), m.Wall));
            Unseen(Block("Barrier_Far", chasm, new Vector3(-6.7f, 0f, 16.3f), new Vector3(6.7f, 9f, 17f), m.Wall));

            // Water falling past, mist below, and somebody's lights a long way off.
            Material water = Water("FarFall", 3, new Color(0.34f, 0.52f, 0.68f), 0.85f, 1.3f, -19f, 12f), mist = Glow("Cavern_Mist", new Color(0.1f, 0.15f, 0.2f, 0.16f)), far = Glow("Cavern_Far", new Color(0.8f, 0.5f, 0.22f));
            foreach ((float x, float z, float wide, float top) in new[] { (-3.4f, 31f, 4.6f, 13f), (-2.4f, 30.6f, 2.2f, 13f), (-4.6f, 30.2f, 1.3f, 13f), (4.9f, 31.4f, 1.7f, 13f), (5.6f, 31f, 0.8f, 13f), (1.2f, 38f, 1.6f, 14f) })
            {
                GameObject fall = Shape("Fall", chasm, SmokeCard(), new Vector3(x, -20f, z), Quaternion.identity, 1f, water);
                fall.transform.localScale = new Vector3(wide, top + 20f, 1f);
                fall.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Spray standing where they land, and drifting up past the railings.
            Material spray = PortalMaterial("Cavern_Spray", "PortalSmoke");
            spray.SetColor("_Colour", new Color(0.4f, 0.55f, 0.68f));
            spray.SetFloat("_Strength", 0.55f);
            foreach ((float x, float y, float z, float wide, float high) in new[] { (-4f, -9f, 28f, 13f, 11f), (4f, -10f, 27f, 12f, 11f), (0f, -9f, 21f, 15f, 9f), (-3f, -8f, 17.5f, 10f, 8f), (4f, -8.5f, 18.5f, 10f, 8f) })
            {
                GameObject cloud = Shape("Spray", chasm, SmokeCard(), new Vector3(x, y, z), Quaternion.identity, 1f, spray);
                cloud.transform.localScale = new Vector3(wide, high, 1f);
                cloud.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            for (int i = 0; i < 4; i++)
            {
                NoCollider(Block("Mist", chasm, new Vector3(-22f, -8f - i * 1.6f, 13.2f), new Vector3(22f, -7.99f - i * 1.6f, 60f), mist));
            }

            foreach ((float x, float y, float z) in new[] { (-9f, 1.5f, 55f), (-7.6f, 2.2f, 56f), (6f, -1f, 58f), (7.1f, -0.4f, 58f), (10.5f, 3f, 57f) })
            {
                NoCollider(Box("Light", chasm, new Vector3(x, y, z), new Vector3(0.22f, 0.32f, 0.22f), Quaternion.identity, far));
            }

            // Where it goes on out of sight.
            NoCollider(Block("Depth", chasm, new Vector3(-40f, -30f, 60f), new Vector3(40f, 30f, 60.1f), Glow("Cavern_Depth", new Color(0.022f, 0.04f, 0.065f))));
            CreatePointLight("ChasmDeep", chasm, new Vector3(1f, -3f, 40f), 26f, 60f).color = new Color(0.4f, 0.6f, 0.85f);
            CreatePointLight("ChasmLight", chasm, new Vector3(0f, 5f, 24f), 28f, 75f).color = new Color(0.45f, 0.68f, 0.95f);
        }

        /// <summary>The rock beyond the edge: a great cleft, open at its far end.</summary>
        private static void ChasmWalls(PlaceShape s)
        {
            Vector2[] section = { new Vector2(-1f, -22f), new Vector2(-1.05f, -12f), new Vector2(-0.95f, -4f), new Vector2(-1.05f, 3f), new Vector2(-0.97f, 8f), new Vector2(-1.35f, 9f), new Vector2(-1.1f, 13f), new Vector2(0f, 16f), new Vector2(1.1f, 13f), new Vector2(1.35f, 9f), new Vector2(0.97f, 8f), new Vector2(1.05f, 3f), new Vector2(0.95f, -4f), new Vector2(1.08f, -12f), new Vector2(1f, -22f) };
            Vector3 At(int p, int row)
            {
                // The mouth meets the cave's own wall, so it is kept true.
                float z = row == 0 ? 17.2f : 18f + row * 3f, wide = 6.9f + row * 0.75f, rough = row == 0 ? 0.15f : 1f;
                return new Vector3(section[p].x * wide + (Rough(p, row) - 0.5f) * 1.6f * rough, section[p].y + (Rough(row, p + 40) - 0.5f) * 1.4f * rough, z);
            }

            for (int row = 0; row < 13; row++)
            {
                for (int p = 0; p + 1 < section.Length; p++)
                {
                    Vector3 a = At(p, row), b = At(p + 1, row), c = At(p, row + 1), d = At(p + 1, row + 1);
                    foreach (Vector3[] f in new[] { new[] { a, b, c }, new[] { b, d, c } })
                    {
                        Vector3 normal = Vector3.Cross(f[1] - f[0], f[2] - f[0]).normalized, middle = (f[0] + f[1] + f[2]) / 3f;
                        normal = Vector3.Dot(normal, new Vector3(-middle.x, 2f - middle.y, 0f)) < 0f ? -normal : normal;
                        s.Another();
                        s.Face(PlaceSurface.DarkStone, normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up, f);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- What is hidden, and the light

        /// <summary>Falling water (0), a glowing pool (1) or a shaft of light (2).</summary>
        /// <summary>A plain painted colour that also gives a little light of its own.</summary>
        private static Material Lit(string name, Color colour, Color own)
        {
            Material material = Glow(name, colour);
            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", 0.35f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            material.SetColor("_EmissionColor", own);
            return material;
        }

        private static Material Water(string name, int kind, Color colour, float strength, float speed, float bottom, float top)
        {
            Material material = PortalMaterial("Cavern_" + name, "CavernWater");
            material.SetColor("_Colour", colour);
            material.SetFloat("_Kind", kind);
            material.SetFloat("_Strength", strength);
            material.SetFloat("_Speed", speed);
            material.SetVector("_Fade", new Vector4(bottom, top, 0f, 0f));
            return material;
        }

        private static void LightCavern(Transform hub, LevelMaterials m)
        {
            Transform lights = Group("CavernLight", hub);
            lights.gameObject.AddComponent<Dressing>();
            // Cold light from far above, so the cave can be read at a glance.
            for (int i = 0; i < 4; i++)
            {
                CreatePointLight("Cold", lights, Polar(45f + i * 90f, 12f, 11f), 26f, 42f).color = new Color(0.6f, 0.72f, 0.95f);
            }

            // What the fountain and the wet floor throw back, so walls and roof have a shape.
            CreatePointLight("Bounce", lights, Vector3.up * 6.5f, 27f, 85f).color = new Color(0.5f, 0.68f, 0.95f);
            CreatePointLight("RoofGlow", lights, Vector3.up * 14.5f, 15f, 70f).color = new Color(0.55f, 0.78f, 1f);
            Light day = CreatePointLight("Day", lights, Vector3.up * 24f, 34f, 900f);
            day.type = LightType.Spot;
            day.spotAngle = 40f;
            day.innerSpotAngle = 14f;
            day.color = new Color(0.62f, 0.82f, 1f);
            day.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            day.shadows = LightShadows.Soft;
            Shape("Sky", lights, Turned("Cavern_Sky", 16, new Vector2(0f, 0f), new Vector2(6f, 0.01f)), Vector3.up * 26.5f, Quaternion.identity, 1f, Glow("Cavern_Day", new Color(0.5f, 0.72f, 0.9f)));
            foreach ((float top, float foot) in new[] { (3.4f, 4.4f), (1.5f, 2.2f) })
            {
                Shape("Shaft", lights, Turned($"Cavern_Shaft_{(int)(top * 10f)}", 14, new Vector2(foot, 0f), new Vector2(top, 26f)), Vector3.up * 0.3f, Quaternion.identity, 1f, Water("Shaft", 2, new Color(0.5f, 0.74f, 0.95f), 0.125f, 1f, 0.2f, 26f));
            }

            foreach ((float bearing, float distance, float height) in new[]
            {
                (172.6f, 14.5f, 0f), (204.8f, 14.7f, 0f), (236.2f, 14.6f, 0f), (270.3f, 13.6f, 0f),
                (307f, 17.1f, LedgeHeight), (339f, 16.9f, LedgeHeight), (21.6f, 16.9f, LedgeHeight), (54f, 17.1f, LedgeHeight), (80.5f, 17.6f, GardenHeight),
            })
            {
                Brazier(lights, Polar(bearing, distance, height), m);
            }
        }

        /// <summary>The hole an area is cut from: rough rock behind whatever is built or ruined in it.</summary>
        private static void Hollow(Transform site, float side, bool arena, LevelMaterials m)
        {
            Transform hollow = Group("Hollow", site);
            float half = arena ? 7f : 4.85f, back = arena ? 20f : 15.25f, tall = arena ? 6.2f : 4.4f;
            Vector3 At(float x, float y, float z) => new Vector3(side * x, y, z);
            GameObject Slab(string part, Vector3 a, Vector3 b, Material material) => Block(part, hollow, Vector3.Min(a, b), Vector3.Max(a, b), material);
            Slab("Floor", At(HallSide - 0.1f, -0.3f, -half), At(back, -0.02f, half), m.Floor);
            Unseen(Slab("Back", At(back, 0f, -half), At(back + 0.5f, tall, half), m.Wall));
            Unseen(Slab("Top", At(HallSide, tall, -half), At(back, tall + 0.4f, half), m.Wall));
            foreach (float z in new[] { -1f, 1f })
            {
                Unseen(Slab("Side", At(HallSide, 0f, z * half), At(back, tall, z * (half + 0.4f)), m.Wall));
            }

            Mesh walls = CaveMesh(arena ? "Hollow_Arena" : "Hollow", arena ? 8 : 7, s =>
            {
                const int across = 5;
                void Sheet(Vector3 corner, Vector3 u, Vector3 v, Vector3 normal, int salt)
                {
                    Vector3 P(int i, int j)
                    {
                        bool edge = i == 0 || j == 0 || i == across || j == across;
                        return corner + u * i / across + v * j / across - normal * (edge ? 0f : Rough(i + salt * 9, j) * 0.3f);
                    }

                    for (int i = 0; i < across; i++)
                    {
                        for (int j = 0; j < across; j++)
                        {
                            foreach (Vector3[] f in new[] { new[] { P(i, j), P(i + 1, j), P(i, j + 1) }, new[] { P(i + 1, j), P(i + 1, j + 1), P(i, j + 1) } })
                            {
                                Vector3 way = Vector3.Cross(f[1] - f[0], f[2] - f[0]).normalized;
                                s.Another();
                                s.Face(PlaceSurface.DarkStone, Vector3.Dot(way, normal) < 0f ? -way : way, Mathf.Abs(normal.y) > 0.5f ? Vector3.forward : Vector3.up, f);
                            }
                        }
                    }
                }

                float deep = back - HallSide;
                Sheet(new Vector3(back, 0f, -half), Vector3.forward * half * 2f, Vector3.up * tall, Vector3.left, 1);
                Sheet(new Vector3(HallSide, 0f, -half), Vector3.right * deep, Vector3.up * tall, Vector3.forward, 2);
                Sheet(new Vector3(HallSide, 0f, half), Vector3.right * deep, Vector3.up * tall, Vector3.back, 3);
                Sheet(new Vector3(HallSide, tall, -half), Vector3.right * deep, Vector3.forward * half * 2f, Vector3.down, 4);
            });
            Shape("Walls", hollow, walls, Vector3.zero, Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f), 1f, PaintedPlaces.Materials[3]);
        }
    }
}
