using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Low-poly meshes built in code for creatures no art pack has (0.7.2), kept in the project so they need no pack.
    /// </summary>
    public sealed class CreatureShapes
    {
        public const string Store = "Assets/_Project/Models/Creatures.asset";

        public const float UpperLength = 0.36f;
        public const float LowerLength = 0.5f;

        private readonly List<Vector3> _points = new List<Vector3>();

        /// <summary>Makes every mesh again, keeping its place in the asset so prefabs stay linked.</summary>
        public static Dictionary<string, Mesh> Make()
        {
            var made = new Dictionary<string, Mesh>
            {
                ["Sac"] = Sac(),
                ["Shoulders"] = Blob(Vector3.zero, new Vector3(0.31f, 0.22f, 0.27f), 9, 6, 0.12f, 5),
                ["Head"] = Head(),
                ["Boil"] = Blob(Vector3.zero, Vector3.one * 0.5f, 8, 5, 0.1f, 3),
                ["UpperLimb"] = Limb((0f, 0.085f), (0.12f, 0.08f), (0.27f, 0.052f), (UpperLength, 0.062f)),
                ["LowerLimb"] = Claw(),
                ["Spike"] = Spike(),
                ["Shroud"] = Shroud(),
                ["Hood"] = Hood(),
                ["Sleeve"] = Limb((0f, 0.06f), (0.1f, 0.085f), (0.3f, 0.1f), (0.48f, 0.15f), (0.42f, 0.05f)),
            };

            return Keep(Store, made);
        }

        /// <summary>Saves meshes together in one asset, over any of the same name.</summary>
        internal static Dictionary<string, Mesh> Keep(string store, Dictionary<string, Mesh> made)
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Models"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Models");
            }

            var kept = new Dictionary<string, Mesh>();
            foreach (UnityEngine.Object old in AssetDatabase.LoadAllAssetsAtPath(store))
            {
                if (old is Mesh mesh)
                {
                    kept[mesh.name] = mesh;
                }
            }

            // Unity names an asset's first mesh after its file, so that one is never found again by name: empty it, as nothing uses it.
            string first = System.IO.Path.GetFileNameWithoutExtension(store);
            if (kept.TryGetValue(first, out Mesh stray) && !made.ContainsKey(first))
            {
                stray.Clear();
                EditorUtility.SetDirty(stray);
            }

            foreach (string name in new List<string>(made.Keys))
            {
                Mesh fresh = made[name];
                fresh.name = name;
                if (kept.TryGetValue(name, out Mesh mesh))
                {
                    EditorUtility.CopySerialized(fresh, mesh);
                    made[name] = mesh;
                    UnityEngine.Object.DestroyImmediate(fresh);
                }
                else if (AssetDatabase.LoadMainAssetAtPath(store) == null)
                {
                    AssetDatabase.CreateAsset(fresh, store);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(fresh, store);
                }
            }

            AssetDatabase.SaveAssets();
            return made;
        }

        /// <summary>A taut, sagging belly: wider and heavier at the back, lumpy on top.</summary>
        private static Mesh Sac()
        {
            var random = new System.Random(29);
            return new CreatureShapes().Ball(13, 9, way =>
            {
                float back = Mathf.Clamp01(-way.z), low = Mathf.Clamp01(-way.y);
                var size = new Vector3(0.44f * (1f + 0.12f * back + 0.1f * low), way.y > 0f ? 0.37f : 0.33f, 0.47f);
                float lump = 1f + 0.055f * Mathf.Sin(way.x * 7f + 1f) * Mathf.Sin(way.z * 6f) + 0.05f * ((float)random.NextDouble() - 0.5f);
                return Vector3.Scale(way, size) * lump;
            });
        }

        /// <summary>A robe with nobody in it: narrow at the waist, torn along the hem, hollow underneath.</summary>
        private static Mesh Shroud() => new CreatureShapes().Ball(16, 11, way =>
        {
            float up = (way.y + 1f) * 0.5f;
            if (up < 0.001f)
            {
                return new Vector3(0f, 0.5f, 0f);
            }

            float round = Mathf.Atan2(way.x, way.z);
            float wide = up < 0.55f ? Mathf.Lerp(0.42f, 0.2f, Mathf.SmoothStep(0f, 1f, up / 0.55f))
                : up < 0.86f ? Mathf.Lerp(0.2f, 0.27f, (up - 0.55f) / 0.31f)
                : Mathf.Lerp(0.27f, 0.07f, (up - 0.86f) / 0.14f);
            float torn = Mathf.Pow(1f - up, 4f) * (0.2f + 0.2f * Mathf.Sin(round * 5f) + 0.12f * Mathf.Sin(round * 9f + 1f));
            float fold = 1f + 0.12f * (1f - up) * Mathf.Sin(round * 8f);
            return new Vector3(Mathf.Sin(round) * wide * fold, up * 1.55f + torn, Mathf.Cos(round) * wide * fold * 0.82f);
        });

        /// <summary>A hood drawn up to a point behind, sunk in at the front where a face would be.</summary>
        private static Mesh Hood() => new CreatureShapes().Ball(12, 8, way =>
        {
            float front = Mathf.Clamp01(way.z) * Mathf.Clamp01(1f - Mathf.Abs(way.y) * 1.1f);
            float back = Mathf.Clamp01(-way.z) * Mathf.Clamp01(way.y + 0.2f);
            return new Vector3(way.x * 0.175f, way.y * 0.225f + 0.04f * back, way.z * 0.2f * (1f - 0.85f * front) - 0.1f * back);
        });

        /// <summary>A gaunt skull hung low, its jaw open.</summary>
        private static Mesh Head()
        {
            var shape = new CreatureShapes();
            shape.AddBall(9, 7, way =>
            {
                float brow = way.y > 0f ? 1f : 0.82f;
                return Vector3.Scale(way, new Vector3(0.115f * brow, 0.13f, 0.145f * (way.z > 0f && way.y < 0f ? 0.85f : 1f)));
            });
            shape.AddBall(8, 4, way => new Vector3(0f, -0.145f, 0.035f) + Vector3.Scale(way, new Vector3(0.078f, 0.03f, 0.11f)));
            return shape.Finish();
        }

        private static Mesh Limb(params (float z, float r)[] rings)
        {
            var shape = new CreatureShapes();
            shape.AddTube(Vector3.zero, Quaternion.identity, 6, rings);
            return shape.Finish();
        }

        /// <summary>The forearm, ending in three splayed claws that reach forward along the floor.</summary>
        private static Mesh Claw()
        {
            var shape = new CreatureShapes();
            shape.AddTube(Vector3.zero, Quaternion.identity, 6, (-0.02f, 0.05f), (0.06f, 0.06f), (0.3f, 0.034f), (LowerLength - 0.03f, 0.045f), (LowerLength, 0.03f));
            foreach (float spread in new[] { -34f, 0f, 34f })
            {
                shape.AddTube(new Vector3(0f, 0.01f, LowerLength - 0.03f), Quaternion.AngleAxis(spread, Vector3.forward) * Quaternion.Euler(-66f, 0f, 0f), 4,
                    (0f, 0.024f), (0.08f, 0.018f), (0.15f, 0.001f));
            }

            return shape.Finish();
        }

        /// <summary>A narrow blade along +z, 1 m long and 1 m wide before scaling.</summary>
        private static Mesh Spike()
        {
            var shape = new CreatureShapes();
            shape.AddTube(Vector3.zero, Quaternion.Euler(0f, 0f, 45f), 4, (0f, 0.42f), (0.06f, 0.5f), (0.75f, 0.42f), (1f, 0.01f));
            return shape.Finish();
        }

        private static Mesh Blob(Vector3 at, Vector3 size, int sides, int rows, float rough, int seed)
        {
            var random = new System.Random(seed);
            return new CreatureShapes().Ball(sides, rows, way => at + Vector3.Scale(way, size) * (1f - rough * (float)random.NextDouble()));
        }

        private Mesh Ball(int sides, int rows, Func<Vector3, Vector3> at)
        {
            AddBall(sides, rows, at);
            return Finish();
        }

        /// <summary>A closed ball of flat faces, each corner moved to wherever <paramref name="at"/> puts its direction.</summary>
        private void AddBall(int sides, int rows, Func<Vector3, Vector3> at)
        {
            var grid = new Vector3[rows + 1, sides];
            for (int row = 0; row <= rows; row++)
            {
                float up = Mathf.PI * (row / (float)rows - 0.5f);
                Vector3 pole = row == 0 ? at(Vector3.down) : row == rows ? at(Vector3.up) : Vector3.zero;
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + row * 0.5f) * Mathf.PI * 2f / sides;
                    grid[row, s] = row == 0 || row == rows ? pole : at(new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)));
                }
            }

            for (int row = 0; row < rows; row++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Face(grid[row, s], grid[row + 1, s], grid[row, n]);
                    Face(grid[row, n], grid[row + 1, s], grid[row + 1, n]);
                }
            }
        }

        /// <summary>A tube along its own +z, with a width at each point, closed at both ends.</summary>
        private void AddTube(Vector3 from, Quaternion turn, int sides, params (float z, float r)[] rings)
        {
            Vector3 P(int ring, int side)
            {
                float a = side * Mathf.PI * 2f / sides;
                return from + turn * new Vector3(Mathf.Cos(a) * rings[ring].r, Mathf.Sin(a) * rings[ring].r, rings[ring].z);
            }

            Vector3 first = from + turn * new Vector3(0f, 0f, rings[0].z), last = from + turn * new Vector3(0f, 0f, rings[rings.Length - 1].z);
            for (int s = 0; s < sides; s++)
            {
                for (int i = 0; i + 1 < rings.Length; i++)
                {
                    Face(P(i, s), P(i, s + 1), P(i + 1, s));
                    Face(P(i, s + 1), P(i + 1, s + 1), P(i + 1, s));
                }

                Face(first, P(0, s + 1), P(0, s));
                Face(last, P(rings.Length - 1, s), P(rings.Length - 1, s + 1));
            }
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude > 1e-14f)
            {
                _points.Add(a);
                _points.Add(b);
                _points.Add(c);
            }
        }

        private Vector3 _at;

        /// <summary>Where the next pieces go.</summary>
        internal CreatureShapes At(Vector3 at)
        {
            _at = at;
            return this;
        }

        /// <summary>A bar along +z with eight sides: at each point its height, half width and half height. Closed at both ends.</summary>
        internal CreatureShapes Loft(params (float z, float y, float w, float h)[] rings)
        {
            Vector3 P(int ring, int side)
            {
                float a = (side + 0.5f) * Mathf.PI * 0.25f;
                (float z, float y, float w, float h) = rings[ring];
                return _at + new Vector3(Mathf.Cos(a) * w * 1.08f, y + Mathf.Sin(a) * h * 1.08f, z);
            }

            int end = rings.Length - 1;
            for (int s = 0; s < 8; s++)
            {
                for (int i = 0; i < end; i++)
                {
                    Face(P(i, s), P(i, s + 1), P(i + 1, s));
                    Face(P(i, s + 1), P(i + 1, s + 1), P(i + 1, s));
                }

                Face(_at + new Vector3(0f, rings[0].y, rings[0].z), P(0, s + 1), P(0, s));
                Face(_at + new Vector3(0f, rings[end].y, rings[end].z), P(end, s), P(end, s + 1));
            }

            return this;
        }

        internal Mesh Finish()
        {
            var mesh = new Mesh();
            mesh.SetVertices(_points);
            var order = new int[_points.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            mesh.SetTriangles(order, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
