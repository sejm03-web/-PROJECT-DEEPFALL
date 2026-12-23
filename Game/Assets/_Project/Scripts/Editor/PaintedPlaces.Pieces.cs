using System;
using System.Collections.Generic;
using System.IO;
using Deepfall.World;
using UnityEditor;
using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;
using Object = UnityEngine.Object;
using Sides = Deepfall.EditorTools.PlaceShape.Sides;

namespace Deepfall.EditorTools
{
    /// <summary>What stands in rooms: arches, lamps, furniture and clutter. Each keeps the size and footing its name has always had.</summary>
    public static partial class PaintedPlaces
    {
        private const string PieceEdition = "5";

        /// <summary>A flame on a piece: where it burns, how large it is, and the light it gives.</summary>
        private readonly struct Flame
        {
            public readonly Vector3 At;
            public readonly float Size, Range, Strength;

            public Flame(float x, float y, float z, float size, float range, float strength)
            {
                At = new Vector3(x, y, z);
                Size = size;
                Range = range;
                Strength = strength;
            }
        }

        private sealed class Piece
        {
            public Action<PlaceShape> Shape;
            public Flame[] Flames = Array.Empty<Flame>();

            /// <summary>A part that moves by itself, such as a lid, with where it turns.</summary>
            public (string name, Vector3 at, Action<PlaceShape> shape)? Moving;
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);

        public static void AddEntries(List<DressingCatalogue.Entry> entries)
        {
            foreach (string key in Pieces().Keys)
            {
                entries.RemoveAll(e => e.key == key);
                entries.Add(new DressingCatalogue.Entry { key = key, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(key)) });
            }
        }

        internal static string PathOf(string key) => $"{Folder}/{key.Replace('/', '_')}.prefab";

        public static ICollection<string> Keys => Pieces().Keys;

        /// <summary>Makes every piece, if how they are made has changed.</summary>
        public static void BuildPieces()
        {
            const string path = Folder + "/Pieces.asset";
            Directory.CreateDirectory(Folder);
            Material[] materials = Materials;
            string mark = $"{PieceEdition}/{PlaceSurfaces.Sheet}/{File.GetLastWriteTimeUtc("Assets/_Project/Scripts/Editor/PaintedPlaces.Pieces.cs").Ticks}/{File.GetLastWriteTimeUtc("Assets/_Project/Scripts/Editor/PaintedPlaces.Clutter.cs").Ticks}/{File.GetLastWriteTimeUtc("Assets/_Project/Scripts/Editor/PaintedPlaces.Trimmings.cs").Ticks}/{File.GetLastWriteTimeUtc("Assets/_Project/Scripts/Editor/PaintedPlaces.Boards.cs").Ticks}";
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (importer != null && importer.userData == mark)
            {
                return;
            }

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<Stonework>(), path);
            Object store = AssetDatabase.LoadMainAssetAtPath(path);
            Material[] fire = { FireMaterial("FlameHeart", new Color(2.1f, 0.98f, 0.34f)), FireMaterial("Flame", new Color(1.7f, 0.62f, 0.1f)) };
            Mesh flame = FlameMesh();
            AssetDatabase.AddObjectToAsset(flame, store);
            int triangles = 0;
            foreach (KeyValuePair<string, Piece> each in Pieces())
            {
                var root = new GameObject(each.Key.Substring(each.Key.LastIndexOf('/') + 1));
                void Show(GameObject on, Action<PlaceShape> make, string name)
                {
                    var shape = new PlaceShape(StableHash(name));
                    make(shape);
                    Mesh mesh = shape.Finish(name);
                    triangles += shape.Triangles;
                    AssetDatabase.AddObjectToAsset(mesh, store);
                    on.AddComponent<MeshFilter>().sharedMesh = mesh;
                    on.AddComponent<MeshRenderer>().sharedMaterial = materials[0];
                }

                var body = new GameObject("Body");
                body.transform.SetParent(root.transform, false);
                Show(body, each.Value.Shape, each.Key);
                BoxCollider box = root.AddComponent<BoxCollider>();
                Bounds bounds = body.GetComponent<MeshFilter>().sharedMesh.bounds;
                if (each.Value.Moving.HasValue)
                {
                    (string name, Vector3 at, Action<PlaceShape> shape) = each.Value.Moving.Value;
                    var part = new GameObject(name);
                    part.transform.SetParent(root.transform, false);
                    part.transform.localPosition = at;
                    Show(part, shape, each.Key + "_" + name);
                    Bounds more = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                    more.center += at;
                    bounds.Encapsulate(more);
                }

                box.center = bounds.center;
                box.size = bounds.size;
                foreach (Flame f in each.Value.Flames)
                {
                    var burning = new GameObject("Flame");
                    burning.transform.SetParent(root.transform, false);
                    burning.transform.localPosition = f.At;
                    burning.transform.localScale = Vector3.one * f.Size;
                    burning.AddComponent<MeshFilter>().sharedMesh = flame;
                    var look = burning.AddComponent<MeshRenderer>();
                    look.sharedMaterials = fire;
                    look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (f.Range <= 0f)
                    {
                        continue;
                    }

                    var light = new GameObject("Light").AddComponent<Light>();
                    light.transform.SetParent(root.transform, false);
                    light.transform.localPosition = f.At + V(0f, f.Size * 0.6f, 0f);
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.52f, 0.22f);
                    light.range = f.Range;
                    light.intensity = f.Strength;
                    light.shadows = LightShadows.None;
                    light.gameObject.AddComponent<FireLight>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, PathOf(each.Key));
                Object.DestroyImmediate(root);
            }

            importer = AssetImporter.GetAtPath(path);
            importer.userData = mark;
            importer.SaveAndReimport();
            Debug.Log($"DEEPFALL: {Pieces().Count} pieces made, {triangles} triangles.");
        }

        private static Material FireMaterial(string name, Color colour)
        {
            string path = $"Assets/_Project/Materials/Painted/{name}.mat";
            var fire = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (fire == null)
            {
                fire = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(fire, path);
            }

            fire.SetColor("_BaseColor", colour);
            EditorUtility.SetDirty(fire);
            return fire;
        }

        /// <summary>A flame one high: a leaning, faceted tongue.</summary>
        private static Mesh FlameMesh()
        {
            // The heart of it first, then the darker tongue above.
            var shape = new PlaceShape(7);
            shape.Turned(Wax, 6, Vector3.zero, (0f, 0f), (0.2f, 0.12f), (0.26f, 0.3f), (0.21f, 0.46f));
            int heart = shape.Triangles;
            shape.Turned(Wax, 6, Vector3.zero, (0.21f, 0.46f), (0.13f, 0.66f), (0.05f, 0.87f), (0f, 1f));
            return shape.Finish("Flame", heart);
        }

        // ------------------------------------------------------------ Helpers

        /// <summary>A barrel standing on the floor.</summary>
        private static void Barrel(PlaceShape s, float r, float high, bool open, Matrix4x4 space)
        {
            Matrix4x4 was = s.Space;
            s.Space = was * space;
            float belly = r, end = r * 0.82f, lip = high * 0.97f;
            const int staves = 12;
            for (int i = 0; i < staves; i++)
            {
                float a = i * 30f;
                s.Another();
                Vector3 On(float q, float y, float of) => Quaternion.Euler(0f, a + of, 0f) * V(0f, y, q);
                float[] ys = { 0f, high * 0.25f, high * 0.5f, high * 0.75f, high }, rs = { end, belly * 0.965f, belly, belly * 0.965f, end };
                for (int k = 0; k < 4; k++)
                {
                    s.Face(Timber, On(1f, 0f, 0f), Vector3.up, On(rs[k], ys[k], -14.2f), On(rs[k], ys[k], 14.2f), On(rs[k + 1], ys[k + 1], 14.2f), On(rs[k + 1], ys[k + 1], -14.2f));
                    s.Face(DarkTimber, On(1f, 0f, 15f), Vector3.up, On(rs[k], ys[k], 14.2f), On(rs[k] * 0.985f, ys[k], 15f), On(rs[k + 1] * 0.985f, ys[k + 1], 15f), On(rs[k + 1], ys[k + 1], 14.2f));
                    s.Face(DarkTimber, On(1f, 0f, -15f), Vector3.up, On(rs[k], ys[k], -14.2f), On(rs[k] * 0.985f, ys[k], -15f), On(rs[k + 1] * 0.985f, ys[k + 1], -15f), On(rs[k + 1], ys[k + 1], -14.2f));
                }
            }

            foreach (float at in new[] { 0.06f, 0.28f, 0.72f, 0.94f })
            {
                float wide = Mathf.Lerp(end, belly, 1f - Mathf.Pow(Mathf.Abs(at - 0.5f) * 2f, 2f)) + 0.012f, y = high * at;
                s.Turned(Iron, 12, Vector3.zero, Turn(0f, 15f, 0f), (wide - 0.012f, y - 0.034f), (wide, y - 0.028f), (wide, y + 0.028f), (wide - 0.012f, y + 0.034f));
            }

            // Its bottom, for one that lies on its side.
            s.Turned(DarkTimber, 12, Vector3.zero, Turn(0f, 15f, 0f), (0f, 0.03f), (end * 0.925f, 0.03f), (end * 0.93f, 0f), (end, 0f));
            if (open)
            {
                s.Turned(DarkTimber, 12, Vector3.zero, Turn(0f, 15f, 0f), (end, high), (end * 0.9f, high));
                s.Turned(Soot, 12, V(0f, high, 0f), Turn(0f, 15f, 0f), (end * 0.9f, 0f), (end * 0.86f, high * -0.55f), (0f, high * -0.55f));
            }
            else
            {
                // The rim of the staves, and what the lid lies on.
                s.Turned(DarkTimber, 12, Vector3.zero, Turn(0f, 15f, 0f), (end, high), (end * 0.93f, high), (end * 0.925f, lip - 0.036f), (0f, lip - 0.036f));
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * end * 0.38f, deep = Mathf.Sqrt(Mathf.Max(0.01f, end * end * 0.86f - x * x));
                    s.Block(Timber, V(x, lip - 0.02f, 0f), V(end * 0.37f, 0.04f, deep * 2f), 0.008f, 0f, sides: Sides.Standing);
                }
            }

            s.Space = was;
        }

        private static void Leg(PlaceShape s, PlaceSurface of, float x, float z, float high, float wide, float foot = 0f) =>
            s.Beam(of, V(x + Mathf.Sign(x) * foot, 0f, z + Mathf.Sign(z) * foot), V(x, high, z), wide, wide, 0.01f);

        private static void Candle(PlaceShape s, Vector3 at, float high, float r = 0.026f)
        {
            s.Turned(Wax, 7, at, (r * 1.25f, 0f), (r, 0.02f), (r, high), (r * 0.5f, high - 0.004f), (0f, high - 0.004f));
            s.Turned(Soot, 4, at + Vector3.up * (high - 0.005f), (0.004f, 0f), (0.003f, 0.022f), (0f, 0.024f));
        }

        // ------------------------------------------------------------ The pieces

        private static Dictionary<string, Piece> Pieces()
        {
            var all = new Dictionary<string, Piece>();
            void Add(string key, Action<PlaceShape> shape, params Flame[] flames) => all[key] = new Piece { Shape = shape, Flames = flames };

            // Stone round a doorway two metres wide: its middle on the floor, standing a little out of the wall both ways.
            Add("Tiles/Arch", s => Arch(s, false, 0.27f));
            Add("Cathedral/Tiles/Arch", s => Arch(s, true, 0.27f));
            Add("Tiles/Pillar", s =>
            {
                s.Space = Matrix4x4.Translate(V(0f, 2.5f, 0f));
                Pillar(s, V(0.81f, 5f, 0.81f), 0);
            });
            for (int i = 1; i <= 5; i++)
            {
                Add("Tiles/FloorTIle" + i, s => WornFlags(s, 4f));
            }

            Add("Tiles/Door_Wooden_Round_Right", s =>
            {
                // Hung on its left edge; the size the doorway's stretch expects.
                const float wide = 1.29f, high = 2.17f;
                for (int i = 0; i < 6; i++)
                {
                    float x = (i + 0.5f) * wide / 6f;
                    s.Block(i % 3 == 1 ? DarkTimber : Timber, V(x, high * 0.5f, 0f), V(wide / 6f, high, 0.1f * s.Between(0.9f, 1f)), 0.01f, 0f);
                }

                foreach (float y in new[] { 0.34f, 1.08f, 1.74f })
                {
                    s.Block(Iron, V(wide * 0.46f, y, 0f), V(wide * 0.9f, 0.1f, 0.15f), 0.012f, 0.003f);
                    for (int i = 0; i < 6; i++)
                    {
                        s.Block(Iron, V((i + 0.5f) * wide / 6f, y, 0f), V(0.045f, 0.045f, 0.2f), 0.015f, 0f);
                    }
                }

                s.Turned(Iron, 8, V(wide * 0.86f, 1.4f, 0.09f), Turn(90f, 0f, 0f), (0.03f, 0f), (0.09f, 0.01f), (0.09f, 0.03f), (0.055f, 0.045f), (0.055f, 0.02f), (0f, 0.02f));
                s.Turned(Iron, 8, V(wide * 0.86f, 1.4f, -0.09f), Turn(-90f, 0f, 0f), (0.03f, 0f), (0.09f, 0.01f), (0.09f, 0.03f), (0.055f, 0.045f), (0.055f, 0.02f), (0f, 0.02f));
            });

            // ---- Lamps
            Add("Lamps/Torch_Wall", s =>
            {
                s.Block(Iron, V(0f, -0.08f, 0.02f), V(0.13f, 0.42f, 0.04f), 0.012f, 0.003f, top: V(0.7f, 1f, 1f));
                s.Beam(Iron, V(0f, -0.2f, 0.02f), V(0f, -0.05f, 0.21f), 0.035f, 0.035f);
                s.Beam(Iron, V(0f, 0.08f, 0.02f), V(0f, 0.08f, 0.2f), 0.03f, 0.03f);
                TorchHead(s, V(0f, -0.34f, 0.165f), V(0f, 0.28f, 0.255f));
            }, new Flame(0f, 0.24f, 0.25f, 0.34f, 12f, 6.5f));
            Add("Lamps/Torch", s => TorchHead(s, V(0f, -0.37f, 0f), V(0f, 0.3f, 0f)), new Flame(0f, 0.26f, 0f, 0.32f, 8f, 3f));
            Add("Lamps/Candlestick", s =>
            {
                s.Turned(Iron, 8, Vector3.zero, (0.15f, 0f), (0.15f, 0.02f), (0.06f, 0.06f), (0.022f, 0.1f), (0.022f, 0.24f), (0.04f, 0.27f), (0.022f, 0.3f), (0.022f, 0.44f), (0.075f, 0.48f), (0.075f, 0.5f), (0f, 0.5f));
                Candle(s, V(0f, 0.5f, 0f), 0.17f);
            }, new Flame(0f, 0.665f, 0f, 0.085f, 5.5f, 1.9f));
            Add("Lamps/Candlestick_Small", s =>
            {
                s.Turned(Brass, 8, Vector3.zero, (0.1f, 0f), (0.11f, 0.03f), (0.1f, 0.03f), (0.09f, 0.015f), (0.03f, 0.02f), (0.03f, 0.05f), (0f, 0.05f));
                s.Tube(Brass, 5, (V(0f, 0.025f, 0.09f), 0.009f), (V(0f, 0.06f, 0.13f), 0.009f), (V(0f, 0.03f, 0.145f), 0.009f));
                Candle(s, V(0f, 0.04f, 0f), 0.2f);
            }, new Flame(0f, 0.235f, 0f, 0.075f, 3.2f, 1.5f));
            Add("Lamps/Candlestick_Triple", s =>
            {
                s.Turned(Brass, 8, Vector3.zero, (0.15f, 0f), (0.15f, 0.025f), (0.05f, 0.07f), (0.022f, 0.12f), (0.022f, 0.27f), (0.05f, 0.31f), (0.025f, 0.35f), (0.022f, 0.46f), (0.06f, 0.49f), (0f, 0.49f));
                Candle(s, V(0f, 0.49f, 0f), 0.18f);
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Tube(Brass, 6, (V(0f, 0.3f, 0f), 0.016f), (V(x * 0.1f, 0.25f, 0f), 0.016f), (V(x * 0.21f, 0.27f, 0f), 0.014f), (V(x * 0.26f, 0.37f, 0f), 0.012f));
                    s.Turned(Brass, 7, V(x * 0.26f, 0.36f, 0f), (0.02f, 0f), (0.055f, 0.03f), (0f, 0.03f));
                    Candle(s, V(x * 0.26f, 0.385f, 0f), 0.15f);
                }
            }, new Flame(0f, 0.665f, 0f, 0.085f, 6f, 2.2f), new Flame(-0.26f, 0.53f, 0f, 0.08f, 0f, 0f), new Flame(0.26f, 0.53f, 0f, 0.08f, 0f, 0f));

            var candles = new Flame[9];
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                candles[i] = new Flame(Mathf.Cos(a) * 0.68f, -1.45f, Mathf.Sin(a) * 0.68f, 0.09f, 0f, 0f);
            }

            candles[8] = new Flame(0f, -1.5f, 0f, 0.001f, 11f, 3.2f);
            Add("Lamps/Chandelier", s =>
            {
                for (int link = 0; link < 12; link++)
                {
                    s.Block(Iron, V(0f, -0.06f - link * 0.085f, 0f), V(0.05f, 0.1f, 0.018f), 0.006f, 0f, Turn(0f, link % 2 * 90f, 0f));
                }

                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) * Mathf.PI / 4f, b = a + Mathf.PI / 4f;
                    Vector3 p = V(Mathf.Cos(a) * 0.68f, -1.68f, Mathf.Sin(a) * 0.68f), q = V(Mathf.Cos(b) * 0.68f, -1.68f, Mathf.Sin(b) * 0.68f);
                    s.Beam(DarkTimber, p, q, 0.075f, 0.1f, 0.012f);
                    s.Turned(Iron, 6, p + Vector3.up * 0.05f, (0.02f, 0f), (0.055f, 0.025f), (0f, 0.025f));
                    Candle(s, p + Vector3.up * 0.07f, 0.17f, 0.028f);
                    if (i % 2 == 0)
                    {
                        s.Tube(Iron, 4, (p, 0.011f), (V(0f, -1.05f, 0f), 0.011f));
                    }
                }

                s.Beam(DarkTimber, V(-0.66f, -1.7f, 0f), V(0.66f, -1.7f, 0f), 0.06f, 0.06f);
                s.Beam(DarkTimber, V(0f, -1.7f, -0.66f), V(0f, -1.7f, 0.66f), 0.06f, 0.06f);
            }, candles);

            // ---- Furniture
            Add("Furniture/Barrel_Closed", s => Barrel(s, 0.44f, 0.94f, false, Matrix4x4.identity));
            Add("Furniture/Barrel_Open", s => Barrel(s, 0.44f, 0.92f, true, Matrix4x4.identity));
            Add("Furniture/Barrel_Big", s =>
            {
                Barrel(s, 1.15f, 2f, false, Matrix4x4.TRS(V(0f, 1.45f, -1f), Turn(90f, 0f, 0f), Vector3.one));
                foreach (float z in new[] { -0.6f, 0.6f })
                {
                    s.Block(DarkTimber, V(0f, 0.16f, z), V(2.4f, 0.32f, 0.24f), 0.02f, 0.005f);
                    s.Block(DarkTimber, V(-0.92f, 0.5f, z), V(0.4f, 0.4f, 0.24f), 0.02f, 0f, Turn(0f, 0f, -38f));
                    s.Block(DarkTimber, V(0.92f, 0.5f, z), V(0.4f, 0.4f, 0.24f), 0.02f, 0f, Turn(0f, 0f, 38f));
                }

                s.Turned(Brass, 6, V(0f, 0.72f, 0.96f), Turn(90f, 0f, 0f), (0.05f, 0f), (0.05f, 0.05f), (0.025f, 0.06f), (0.025f, 0.12f), (0f, 0.12f));
            });
            Add("Furniture/Banner", BannerShape);
            Add("Furniture/WeaponRack_Big", s => Rack(s, 1.4f));
            Add("Furniture/WeaponRack_Small", s => Rack(s, 0.97f));
            Add("Furniture/Table_Big", s => Table(s, 3.98f, 1.96f, 0.83f, V(0f, 0f, -0.02f)));
            Add("Furniture/Table_Small", s => Table(s, 2.86f, 1.42f, 0.86f, V(0f, 0f, 0.02f)));
            Add("Furniture/Shelf", s =>
            {
                foreach (float x in new[] { -0.95f, 0.95f })
                {
                    s.Block(DarkTimber, V(x, 1.15f, 0f), V(0.09f, 2.3f, 0.52f), 0.014f, 0.003f);
                }

                foreach (float y in new[] { 0.12f, 0.68f, 1.22f, 1.76f, 2.26f })
                {
                    s.Block(Timber, V(0f, y, 0.13f), V(1.82f, 0.05f, 0.25f), 0.01f, 0f);
                    s.Block(Timber, V(0f, y, -0.12f), V(1.82f, 0.05f, 0.25f), 0.01f, 0f);
                }

                for (int i = 0; i < 6; i++)
                {
                    s.Block(DarkTimber, V(-0.76f + i * 0.304f, 1.15f, -0.255f), V(0.3f, 2.2f, 0.025f), 0.006f, 0f);
                }

                // Old books, leaning on each other, and a jar or two.
                PlaceSurface[] covers = { Leather, Banner, DarkTimber, Moss, Clay };
                foreach (float y in new[] { 0.705f, 1.245f, 1.785f })
                {
                    float x = -0.86f;
                    while (x < 0.8f)
                    {
                        float thick = s.Between(0.045f, 0.09f), high = s.Between(0.26f, 0.4f);
                        if (s.Chance(0.14f))
                        {
                            s.Turned(Clay, 7, V(x + 0.09f, y, 0.05f), (0.06f, 0f), (0.085f, 0.08f), (0.075f, 0.17f), (0.045f, 0.21f), (0.055f, 0.24f), (0f, 0.235f));
                            x += 0.2f;
                            continue;
                        }

                        BookAt(s, covers[(int)s.Between(0f, 4.99f)], V(x + thick * 0.5f, y, 0.04f), thick, high, s.Between(0.24f, 0.32f), s.Between(-4f, 4f));
                        x += thick + (s.Chance(0.12f) ? 0.2f : 0.01f);
                    }
                }
            });
            all["Furniture/Chest"] = new Piece
            {
                Shape = s => ChestBox(s, 0.98f, 0.45f, 0.58f, V(0f, 0f, 0.0f)),
                Moving = ("Chest_Lid", V(0f, 0.45f, -0.25f), s => ChestLid(s, 0.98f, 0.25f, 0.58f, V(0f, 0f, 0.25f))),
            };
            Add("Furniture/ChestSmall", s =>
            {
                ChestBox(s, 0.52f, 0.2f, 0.32f, Vector3.zero);
                ChestLid(s, 0.52f, 0.11f, 0.32f, V(0f, 0.2f, 0f));
            });
            Add("Furniture/Coffin", s =>
            {
                // Narrow at the feet, widest at the shoulders, its lid a little askew.
                Vector3[] Outline(float y, float grow) => new[] { V(-0.17f - grow, y, -0.68f - grow), V(0.17f + grow, y, -0.68f - grow), V(0.27f + grow, y, 0.32f), V(0.19f + grow, y, 0.68f + grow), V(-0.19f - grow, y, 0.68f + grow), V(-0.27f - grow, y, 0.32f) };
                void Box(PlaceSurface of, float low, float high, float grow, Quaternion turn)
                {
                    Vector3[] a = Outline(low, grow), b = Outline(high - 0.012f, grow), c = Outline(high, grow - 0.012f);
                    for (int i = 0; i < 6; i++)
                    {
                        int n = (i + 1) % 6;
                        Vector3 outward = (a[i] + a[n]) * 0.5f - V(0f, low, 0f);
                        s.Another();
                        s.Face(of, turn * outward, turn * (a[n] - a[i]), turn * a[i], turn * a[n], turn * b[n], turn * b[i]);
                        s.Face(of, turn * (outward + Vector3.up), turn * (a[n] - a[i]), turn * b[i], turn * b[n], turn * c[n], turn * c[i]);
                    }

                    s.Face(of, Vector3.up, turn * Vector3.forward, turn * c[0], turn * c[1], turn * c[2], turn * c[3], turn * c[4], turn * c[5]);
                    s.Face(of, Vector3.down, turn * Vector3.forward, turn * a[0], turn * a[1], turn * a[2], turn * a[3], turn * a[4], turn * a[5]);
                }

                Box(DarkTimber, 0f, 0.4f, 0f, Quaternion.identity);
                Box(Iron, 0.08f, 0.12f, 0.008f, Quaternion.identity);
                Box(Iron, 0.29f, 0.33f, 0.008f, Quaternion.identity);
                Quaternion askew = Turn(0f, 2.5f, 0f);
                Box(Timber, 0.402f, 0.455f, 0.02f, askew);
                s.Block(Iron, askew * V(0f, 0.465f, 0.12f), V(0.045f, 0.024f, 0.62f), 0.006f, 0f, askew);
                s.Block(Iron, askew * V(0f, 0.466f, 0.24f), V(0.25f, 0.024f, 0.045f), 0.006f, 0f, askew);
            });
            Add("Furniture/Bench", s =>
            {
                s.Block(Timber, V(0f, 0.5f, 0.1f), V(2.06f, 0.07f, 0.26f), 0.014f, 0.004f);
                s.Block(Timber, V(0f, 0.5f, -0.15f), V(2.06f, 0.07f, 0.22f), 0.014f, 0.004f);
                foreach (float x in new[] { -0.85f, 0.85f })
                {
                    s.Block(DarkTimber, V(x, 0.235f, -0.02f), V(0.1f, 0.47f, 0.5f), 0.016f, 0.004f);
                    s.Beam(DarkTimber, V(x, 0.4f, -0.27f), V(x, 1.12f, -0.33f), 0.09f, 0.07f);
                }

                s.Beam(DarkTimber, V(-0.84f, 0.2f, 0f), V(0.84f, 0.2f, 0f), 0.09f, 0.05f);
                s.Block(Timber, V(0f, 0.82f, -0.3f), V(2.06f, 0.15f, 0.04f), 0.01f, 0.003f, Turn(-5f, 0f, 0f));
                s.Block(Timber, V(0f, 1.03f, -0.325f), V(2.06f, 0.15f, 0.04f), 0.01f, 0.003f, Turn(-5f, 0f, 0f));
            });
            Add("Furniture/Chair", s =>
            {
                Leg(s, DarkTimber, -0.27f, 0.3f, 0.5f, 0.065f, 0.02f);
                Leg(s, DarkTimber, 0.27f, 0.3f, 0.5f, 0.065f, 0.02f);
                foreach (float x in new[] { -0.27f, 0.27f })
                {
                    s.Beam(DarkTimber, V(x, 0f, -0.32f), V(x, 1.42f, -0.36f), 0.07f, 0.07f);
                    s.Block(DarkTimber, V(x, 1.43f, -0.36f), V(0.085f, 0.08f, 0.085f), 0.022f, 0f);
                    s.Beam(DarkTimber, V(x, 0.18f, -0.3f), V(x, 0.18f, 0.3f), 0.04f, 0.04f);
                }

                s.Block(Timber, V(0f, 0.53f, 0.14f), V(0.66f, 0.055f, 0.33f), 0.012f, 0.003f);
                s.Block(Timber, V(0f, 0.53f, -0.17f), V(0.66f, 0.055f, 0.28f), 0.012f, 0.003f);
                s.Block(Timber, V(0f, 1.27f, -0.355f), V(0.5f, 0.17f, 0.035f), 0.01f, 0.003f);
                for (int i = -1; i <= 1; i++)
                {
                    s.Block(Timber, V(i * 0.15f, 0.87f, -0.345f), V(0.09f, 0.65f, 0.028f), 0.008f, 0.002f);
                }
            });
            Add("Furniture/Stool_square", s => Stool(s, false));
            Add("Furniture/Stool_round", s => Stool(s, true));
            Add("Furniture/Carpet_Red", s => Carpet(s, Banner));
            Add("Furniture/Desk", s =>
            {
                Table(s, 1.9f, 0.86f, 0.86f, Vector3.zero);
                s.Block(DarkTimber, V(0.62f, 0.55f, 0f), V(0.5f, 0.5f, 0.7f), 0.014f, 0.003f);
                s.Block(Timber, V(0.62f, 0.66f, 0.355f), V(0.42f, 0.18f, 0.03f), 0.01f, 0f);
                s.Block(Timber, V(0.62f, 0.44f, 0.355f), V(0.42f, 0.18f, 0.03f), 0.01f, 0f);
                s.Lump(Brass, V(0.62f, 0.66f, 0.385f), V(0.02f, 0.02f, 0.02f), 0f, sides: 5, rows: 3);
                s.Lump(Brass, V(0.62f, 0.44f, 0.385f), V(0.02f, 0.02f, 0.02f), 0f, sides: 5, rows: 3);
            });
            Add("Furniture/Throne", s =>
            {
                s.Block(Trim, V(0f, 0.21f, 0f), V(0.72f, 0.42f, 0.8f), 0.02f, 0.004f, sides: Sides.Standing);
                s.Block(Banner, V(0f, 0.44f, 0.05f), V(0.44f, 0.06f, 0.62f), 0.02f, 0.004f);
                s.Block(Trim, V(0f, 0.95f, -0.31f), V(0.6f, 1.08f, 0.17f), 0.02f, 0.004f, top: V(0.9f, 1f, 1f));
                s.Block(Trim, V(0f, 1.57f, -0.31f), V(0.3f, 0.18f, 0.14f), 0.02f, 0f, top: V(0.1f, 1f, 0.7f));
                s.Block(Banner, V(0f, 0.92f, -0.215f), V(0.36f, 0.8f, 0.03f), 0.012f, 0.004f);
                foreach (float x in new[] { -0.31f, 0.31f })
                {
                    s.Block(DarkStone, V(x, 0.6f, 0.02f), V(0.1f, 0.36f, 0.72f), 0.016f, 0.003f);
                    s.Block(Trim, V(x, 0.8f, 0.04f), V(0.12f, 0.06f, 0.76f), 0.016f, 0f);
                    SkullAt(s, V(x, 0.83f, 0.34f), 0.75f, 0f);
                    s.Block(Trim, V(x, 1.53f, -0.31f), V(0.09f, 0.2f, 0.12f), 0.014f, 0f, top: V(0.1f, 1f, 0.1f));
                }
            });
            Add("Furniture/Fireplace", s =>
            {
                foreach (float x in new[] { -0.92f, 0.92f })
                {
                    s.Block(Trim, V(x, 0.12f, 0.68f), V(0.42f, 0.24f, 1.3f), 0.03f, 0.004f, sides: Sides.Standing);
                    for (int i = 0; i < 4; i++)
                    {
                        s.Block(i % 2 == 0 ? Stone : Trim, V(x, 0.24f + i * 0.31f + 0.155f, 0.66f), V(0.36f, 0.31f, 1.2f), 0.03f, 0.008f);
                    }
                }

                s.Block(DarkStone, V(0f, 0.75f, 0.12f), V(1.6f, 1.5f, 0.14f), 0.01f, 0f);
                s.Block(Trim, V(0f, 0.05f, 0.75f), V(1.5f, 0.1f, 1.2f), 0.02f, 0f);
                s.Block(DarkTimber, V(0f, 1.6f, 0.72f), V(2.24f, 0.26f, 1.34f), 0.03f, 0.008f);
                for (int i = 0; i < 6; i++)
                {
                    float y = 1.73f + i * 0.43f, k = Mathf.Lerp(1.8f, 0.95f, i / 5f), z = Mathf.Lerp(1.05f, 0.62f, i / 5f);
                    foreach (float side in new[] { -0.25f, 0.25f })
                    {
                        s.Block(i % 2 == 0 ? Stone : DarkStone, V(side * k, y + 0.215f, 0.05f + z * 0.5f), V(k * 0.5f, 0.43f, z), 0.03f, 0.008f);
                    }
                }

                s.Tube(DarkTimber, 6, (V(-0.45f, 0.17f, 0.6f), 0.08f), (V(0.42f, 0.17f, 0.72f), 0.075f));
                s.Tube(DarkTimber, 6, (V(-0.38f, 0.17f, 0.9f), 0.075f), (V(0.44f, 0.18f, 0.86f), 0.07f));
                s.Tube(DarkTimber, 6, (V(-0.3f, 0.2f, 0.62f), 0.065f), (V(0.2f, 0.36f, 0.92f), 0.06f));
                s.Lump(Ash, V(0f, 0.1f, 0.75f), V(0.6f, 0.07f, 0.42f), 0.2f);
            }, new Flame(0f, 0.24f, 0.76f, 0.7f, 10f, 4.5f), new Flame(-0.24f, 0.2f, 0.72f, 0.46f, 0f, 0f), new Flame(0.25f, 0.22f, 0.8f, 0.5f, 0f, 0f));

            AddClutter(Add);
            AddTrimmings(Add);
            AddBoards(Add);
            return all;
        }

        private static void TorchHead(PlaceShape s, Vector3 from, Vector3 to)
        {
            Vector3 way = (to - from).normalized;
            s.Tube(DarkTimber, 6, (from, 0.02f), (Vector3.Lerp(from, to, 0.6f), 0.027f), (to, 0.034f));
            s.Tube(Linen, 7, (to - way * 0.13f, 0.036f), (to - way * 0.1f, 0.052f), (to - way * 0.02f, 0.056f), (to, 0.04f));
            s.Tube(Iron, 7, (to - way * 0.16f, 0.044f), (to - way * 0.13f, 0.047f));
        }

        /// <summary>How far an arch reaches back into the wall: to where the next room begins.</summary>
        private const float ArchBack = 0.2f;

        /// <summary>Cut stones round a doorway: two jambs and a ring of wedges, round or pointed.</summary>
        private static void Arch(PlaceShape s, bool pointed, float deep)
        {
            const float gap = 1f, wide = 0.42f;
            float spring = pointed ? 1.75f : 1.95f;
            foreach (float side in new[] { -1f, 1f })
            {
                float y = 0f;
                for (int i = 0; y < spring - 0.01f; i++)
                {
                    float high = i == 0 ? 0.34f : Mathf.Min(0.4f + (i % 2) * 0.07f, spring - y), w = i == 0 ? wide + 0.1f : wide + (i % 2 == 0 ? 0.1f : -0.02f);
                    if (spring - y - high < 0.2f)
                    {
                        high = spring - y;
                    }

                    // Back to the middle of the wall, where the next room's arch begins.
                    float front = i == 0 ? deep + 0.04f : deep;
                    s.Block(Trim, V(side * (gap + w * 0.5f), y + high * 0.5f, (front - ArchBack) * 0.5f), V(w, high, front + ArchBack), 0.03f, 0f);
                    y += high;
                }
            }

            // The ring stands clear of the doorway's square top, which is 2.6 high.
            const float top = 2.62f;
            const int stones = 11;
            Vector3 On(float t, float grow)
            {
                // From the right foot over the top to the left.
                float x = Mathf.Cos(t * Mathf.PI), y;
                if (pointed)
                {
                    float d = 1f - Mathf.Abs(x);
                    x = Mathf.Sign(x) * (1f - d);
                    y = Mathf.Pow(d, 0.62f);
                }
                else
                {
                    y = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)), 0.55f);
                }

                float rise = pointed ? 1.25f : top - spring;
                return V(x * (gap + grow), spring + y * (rise + grow), 0f);
            }

            for (int i = 0; i < stones; i++)
            {
                float a = i / (float)stones, b = (i + 1f) / stones;
                bool key = i == stones / 2;
                float reach = key ? wide + 0.16f : wide + (i % 2) * 0.05f, z = key ? deep + 0.05f : deep;
                Vector3 p = On(a, 0f), q = On(b, 0f), r = On(b, reach), t = On(a, reach), middle = (p + q + r + t) * 0.25f;
                Wedge(s, Trim, new[] { p, q, r, t }, middle, z);
            }
        }

        /// <summary>A flat four-sided stone standing out both ways, with its edges worn.</summary>
        private static void Wedge(PlaceShape s, PlaceSurface of, Vector3[] ring, Vector3 middle, float deep)
        {
            s.Another();
            const float worn = 0.03f;
            foreach (float side in new[] { -1f, 1f })
            {
                float reach = side > 0f ? deep : ArchBack;
                var face = new Vector3[4];
                for (int i = 0; i < 4; i++)
                {
                    face[i] = Vector3.MoveTowards(ring[i], middle, worn * 1.3f) + Vector3.forward * side * reach;
                }

                s.Face(of, Vector3.forward * side, Vector3.right, face);
                for (int i = 0; i < 4; i++)
                {
                    int n = (i + 1) % 4;
                    Vector3 back = Vector3.forward * side * (reach - worn), rear = Vector3.back * (ArchBack - worn), outward = (ring[i] + ring[n]) * 0.5f - middle;
                    s.Face(of, outward + Vector3.forward * side * 0.2f, ring[n] - ring[i], face[i], face[n], ring[n] + back, ring[i] + back);
                    if (side > 0f)
                    {
                        s.Face(of, outward, ring[n] - ring[i], ring[i] + back, ring[n] + back, ring[n] + rear, ring[i] + rear);
                    }
                }
            }
        }

        private static void BannerShape(PlaceShape s)
        {
            s.Beam(DarkTimber, V(-1.03f, 0f, 0.16f), V(1.03f, 0f, 0.16f), 0.07f, 0.07f, 0.016f);
            foreach (float x in new[] { -1f, 1f })
            {
                s.Lump(Brass, V(x * 1.04f, 0f, 0.16f), V(0.07f, 0.07f, 0.07f), 0f, sides: 6, rows: 4);
                s.Beam(Iron, V(x * 0.8f, 0f, 0f), V(x * 0.8f, 0f, 0.16f), 0.04f, 0.04f);
            }

            const int across = 8, rows = 9;
            var cloth = new Vector3[rows + 1][];
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;
                cloth[r] = new Vector3[across + 1];
                for (int i = 0; i <= across; i++)
                {
                    float u = i / (float)across, x = (u - 0.5f) * 1.7f * Mathf.Lerp(1f, 0.95f, t);
                    float end = -3.05f - 0.55f * (1f - Mathf.Abs(u - 0.5f) * 2f) + (r == rows ? s.Between(-0.16f, 0.1f) : 0f);
                    cloth[r][i] = V(x, Mathf.Lerp(-0.02f, end, t), 0.16f + Mathf.Sin(u * 14f + t * 2f) * 0.035f * (0.3f + t));
                }
            }

            s.Cloth(Banner, Vector3.forward, cloth);

            // A border and a device in tarnished gold, sewn on.
            Vector3 On(float u, float t)
            {
                float fi = Mathf.Clamp(u * across, 0f, across - 0.001f), fr = Mathf.Clamp(t * rows, 0f, rows - 0.001f);
                int i = (int)fi, r = (int)fr;
                return Vector3.Lerp(Vector3.Lerp(cloth[r][i], cloth[r][i + 1], fi - i), Vector3.Lerp(cloth[r + 1][i], cloth[r + 1][i + 1], fi - i), fr - r) + V(0f, 0f, 0.012f);
            }

            void Sewn(float u0, float t0, float u1, float t1, float wide)
            {
                const int steps = 9;
                Vector2 run = new Vector2((u1 - u0) * 1.7f, (t1 - t0) * 3.3f).normalized, side = new Vector2(-run.y / 1.7f, run.x / 3.3f) * wide * 0.5f;
                for (int k = 0; k < steps; k++)
                {
                    float a = k / (float)steps, b = (k + 1f) / steps;
                    Vector3 P(float f, float w) => On(Mathf.Lerp(u0, u1, f) + side.x * w, Mathf.Lerp(t0, t1, f) + side.y * w);
                    s.Face(Brass, Vector3.forward, Vector3.up, P(a, -1f), P(b, -1f), P(b, 1f), P(a, 1f));
                }
            }

            Sewn(0.07f, 0.03f, 0.07f, 0.88f, 0.045f);
            Sewn(0.93f, 0.03f, 0.93f, 0.88f, 0.045f);
            Sewn(0.07f, 0.045f, 0.93f, 0.045f, 0.045f);
            // A sword, point down, under a broken ring.
            Sewn(0.5f, 0.22f, 0.5f, 0.72f, 0.09f);
            Sewn(0.32f, 0.34f, 0.68f, 0.34f, 0.07f);
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-0.35f, 1.35f, i / 7f) * Mathf.PI, b = Mathf.Lerp(-0.35f, 1.35f, (i + 0.86f) / 7f) * Mathf.PI;
                Sewn(0.5f + Mathf.Cos(a) * 0.29f, 0.46f - Mathf.Sin(a) * 0.15f, 0.5f + Mathf.Cos(b) * 0.29f, 0.46f - Mathf.Sin(b) * 0.15f, 0.05f);
            }
        }

        private static void Rack(PlaceShape s, float high)
        {
            foreach (float x in new[] { -0.52f, 0.52f })
            {
                s.Beam(DarkTimber, V(x, 0f, -0.33f), V(x, high, 0f), 0.085f, 0.07f);
                s.Beam(DarkTimber, V(x, 0f, 0.33f), V(x, high * 0.9f, 0.02f), 0.085f, 0.07f);
                s.Beam(DarkTimber, V(x, high * 0.28f, -0.24f), V(x, high * 0.28f, 0.24f), 0.05f, 0.06f);
            }

            s.Beam(Timber, V(-0.58f, high * 0.94f, 0f), V(0.58f, high * 0.94f, 0f), 0.09f, 0.07f);
            s.Beam(Timber, V(-0.58f, high * 0.3f, 0.2f), V(0.58f, high * 0.3f, 0.2f), 0.09f, 0.06f);
            for (int i = 0; i < 4; i++)
            {
                s.Tube(Iron, 5, (V(-0.36f + i * 0.24f, high * 0.94f, 0.04f), 0.012f), (V(-0.36f + i * 0.24f, high * 0.94f, 0.12f), 0.012f), (V(-0.36f + i * 0.24f, high * 0.98f, 0.14f), 0.01f));
            }
        }

        private static void Table(PlaceShape s, float wide, float deep, float high, Vector3 at)
        {
            Matrix4x4 was = s.Space;
            s.Space = was * Matrix4x4.Translate(at);
            int planks = Mathf.RoundToInt(deep / 0.27f);
            for (int i = 0; i < planks; i++)
            {
                s.Block(i % 3 == 1 ? DarkTimber : Timber, V(s.Between(-0.012f, 0.012f), high - 0.04f, (i + 0.5f) * deep / planks - deep * 0.5f), V(wide - 0.03f, 0.08f, deep / planks), 0.014f, 0.003f);
            }

            foreach (float x in new[] { -wide * 0.38f, wide * 0.38f })
            {
                s.Block(DarkTimber, V(x, high - 0.12f, 0f), V(0.13f, 0.1f, deep * 0.86f), 0.016f, 0.003f);
                s.Block(DarkTimber, V(x, 0.05f, 0f), V(0.15f, 0.1f, deep * 0.78f), 0.02f, 0.003f);
                s.Beam(Timber, V(x, 0.08f, -deep * 0.27f), V(x, high - 0.14f, -deep * 0.18f), 0.14f, 0.12f, 0.018f);
                s.Beam(Timber, V(x, 0.08f, deep * 0.27f), V(x, high - 0.14f, deep * 0.18f), 0.14f, 0.12f, 0.018f);
            }

            s.Beam(DarkTimber, V(-wide * 0.42f, high * 0.42f, 0f), V(wide * 0.42f, high * 0.42f, 0f), 0.09f, 0.12f, 0.016f);
            s.Space = was;
        }

        private static void Stool(PlaceShape s, bool round)
        {
            if (round)
            {
                s.Turned(Timber, 10, Vector3.zero, (0f, 0.42f), (0.22f, 0.42f), (0.235f, 0.435f), (0.235f, 0.465f), (0.22f, 0.48f), (0f, 0.48f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward;
                    s.Beam(DarkTimber, way * 0.21f, way * 0.13f + Vector3.up * 0.43f, 0.055f, 0.055f);
                }

                return;
            }

            s.Block(Timber, V(-0.115f, 0.455f, 0f), V(0.23f, 0.06f, 0.46f), 0.012f, 0.003f);
            s.Block(Timber, V(0.115f, 0.455f, 0f), V(0.23f, 0.06f, 0.46f), 0.012f, 0.003f);
            foreach (float x in new[] { -0.17f, 0.17f })
            {
                Leg(s, DarkTimber, x, -0.16f, 0.43f, 0.055f, 0.03f);
                Leg(s, DarkTimber, x, 0.16f, 0.43f, 0.055f, 0.03f);
                s.Beam(DarkTimber, V(x, 0.17f, -0.17f), V(x, 0.17f, 0.17f), 0.035f, 0.035f);
            }
        }

        private static void Carpet(PlaceShape s, PlaceSurface of)
        {
            // Laid in strips that rise and fall a finger's width.
            const int nx = 10, nz = 6;
            var y = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            {
                for (int k = 0; k <= nz; k++)
                {
                    y[i, k] = i == 0 || k == 0 || i == nx || k == nz ? 0.008f : s.Between(0.012f, 0.026f);
                }
            }

            Vector3 P(int i, int k) => V(-2.17f + 4.34f * i / nx, y[i, k], -1.5f + 3f * k / nz);
            for (int i = 0; i < nx; i++)
            {
                for (int k = 0; k < nz; k++)
                {
                    bool border = i == 0 || k == 0 || i == nx - 1 || k == nz - 1, inner = (i == 1 || i == nx - 2 || k == 1 || k == nz - 2) && !border;
                    s.Face(border ? DarkTimber : inner ? Leather : of, Vector3.up, Vector3.right, P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1));
                }
            }

            for (int i = 0; i < 40; i++)
            {
                float z = -1.46f + i * 0.075f;
                s.Face(Linen, Vector3.up, Vector3.right, V(-2.17f, 0.01f, z), V(-2.25f - s.Between(0f, 0.03f), 0.006f, z + 0.01f), V(-2.17f, 0.01f, z + 0.03f));
                s.Face(Linen, Vector3.up, Vector3.right, V(2.17f, 0.01f, z), V(2.25f + s.Between(0f, 0.03f), 0.006f, z + 0.01f), V(2.17f, 0.01f, z + 0.03f));
            }
        }

        private static void ChestBox(PlaceShape s, float wide, float high, float deep, Vector3 at)
        {
            float t = wide * 0.045f;
            int rows = high > 0.3f ? 3 : 2;
            for (int i = 0; i < rows; i++)
            {
                float y = (i + 0.5f) * high / rows;
                s.Block(i == 1 ? DarkTimber : Timber, at + V(0f, y, deep * 0.5f - t * 0.5f), V(wide - t, high / rows, t), 0.01f, 0f);
                s.Block(i == 1 ? DarkTimber : Timber, at + V(0f, y, -deep * 0.5f + t * 0.5f), V(wide - t, high / rows, t), 0.01f, 0f);
                s.Block(DarkTimber, at + V(wide * 0.5f - t * 0.5f, y, 0f), V(t, high / rows, deep - t), 0.01f, 0f);
                s.Block(DarkTimber, at + V(-wide * 0.5f + t * 0.5f, y, 0f), V(t, high / rows, deep - t), 0.01f, 0f);
            }

            s.Block(DarkTimber, at + V(0f, t * 0.5f, 0f), V(wide - t, t, deep - t), 0.006f, 0f);
            foreach (float x in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -1f, 1f })
                {
                    s.Block(Iron, at + V(x * (wide * 0.5f - t * 0.6f), high * 0.5f, z * (deep * 0.5f - t * 0.6f)), V(t * 1.7f, high, t * 1.7f), 0.01f, 0f);
                }
            }

            foreach (float z in new[] { -1f, 1f })
            {
                s.Block(Iron, at + V(0f, high - t * 0.7f, z * deep * 0.5f), V(wide, t * 1.1f, t * 0.6f), 0.008f, 0f);
            }

            s.Block(Iron, at + V(0f, high * 0.8f, deep * 0.5f + t * 0.35f), V(wide * 0.13f, high * 0.36f, t * 0.8f), 0.01f, 0f);
            s.Block(Soot, at + V(0f, high * 0.78f, deep * 0.5f + t * 0.77f), V(wide * 0.022f, high * 0.13f, 0.004f), 0.001f, 0f);
            s.Tube(Iron, 5, (at + V(wide * 0.5f, high * 0.62f, -deep * 0.14f), 0.012f), (at + V(wide * 0.53f, high * 0.48f, -deep * 0.12f), 0.012f), (at + V(wide * 0.53f, high * 0.48f, deep * 0.12f), 0.012f), (at + V(wide * 0.5f, high * 0.62f, deep * 0.14f), 0.012f));
            s.Tube(Iron, 5, (at + V(-wide * 0.5f, high * 0.62f, -deep * 0.14f), 0.012f), (at + V(-wide * 0.53f, high * 0.48f, -deep * 0.12f), 0.012f), (at + V(-wide * 0.53f, high * 0.48f, deep * 0.12f), 0.012f), (at + V(-wide * 0.5f, high * 0.62f, deep * 0.14f), 0.012f));
        }

        /// <summary>A coopered lid, hollow underneath, its rim at the height given.</summary>
        private static void ChestLid(PlaceShape s, float wide, float high, float deep, Vector3 at)
        {
            const int staves = 6;
            float half = deep * 0.5f, t = wide * 0.04f;
            Vector3 On(int i, float grow)
            {
                float a = Mathf.PI * i / staves;
                return at + V(0f, Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.8f) * (high + grow), Mathf.Cos(a) * (half + grow));
            }

            void Staves(PlaceSurface of, float from, float to, float grow, float thick, bool alternate)
            {
                for (int i = 0; i < staves; i++)
                {
                    s.Another();
                    Vector3 a = On(i, grow), b = On(i + 1, grow), c = On(i, grow - thick), d = On(i + 1, grow - thick), up = (a + b) * 0.5f - at + Vector3.up * 0.02f, l = Vector3.right * from, r = Vector3.right * to;
                    PlaceSurface it = alternate && i % 2 == 1 ? DarkTimber : of;
                    s.Face(it, up, Vector3.right, a + l, a + r, b + r, b + l);
                    s.Face(it, -up, Vector3.right, c + l, c + r, d + r, d + l);
                    s.Face(it, Vector3.left, Vector3.up, a + l, b + l, d + l, c + l);
                    s.Face(it, Vector3.right, Vector3.up, a + r, b + r, d + r, c + r);
                    if (i == 0)
                    {
                        s.Face(it, Vector3.down, Vector3.right, a + l, a + r, c + r, c + l);
                    }

                    if (i == staves - 1)
                    {
                        s.Face(it, Vector3.down, Vector3.right, b + l, b + r, d + r, d + l);
                    }
                }
            }

            Staves(Timber, -wide * 0.5f + t, wide * 0.5f - t, 0f, t, true);
            foreach (float x in new[] { -wide * 0.5f + t, 0f, wide * 0.5f - t })
            {
                Staves(Iron, x - t, x + t, 0.012f, t * 0.6f, false);
            }

            foreach (float x in new[] { -1f, 1f })
            {
                var end = new List<Vector3>();
                for (int i = 0; i <= staves; i++)
                {
                    end.Add(On(i, -t * 0.4f) + Vector3.right * x * (wide * 0.5f - t));
                }

                s.Face(DarkTimber, Vector3.right * x, Vector3.forward, end.ToArray());
                s.Face(DarkTimber, Vector3.left * x, Vector3.forward, end.ConvertAll(p => p - Vector3.right * x * t * 0.6f).ToArray());
            }

            s.Block(Iron, at + V(0f, high * 0.02f, half + t * 0.5f), V(wide * 0.09f, high * 0.55f, t * 0.8f), 0.008f, 0f);
        }
    }
}
