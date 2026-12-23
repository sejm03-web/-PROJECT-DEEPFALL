using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Deepfall.Combat;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The game's own person (0.12.3): reads the shapes modelled in ArtSource/people.py, paints them from the shared sheet,
    /// and makes one figure with a skeleton and every piece it can wear. Nothing here comes from an art pack.
    /// </summary>
    public static class OwnPeople
    {
        public const string Source = "ArtSource/People.txt";
        /// <summary>The finer heads are each in a file of their own, with a picture of their skin beside the models (0.14.7).</summary>
        private const string Heads = "Head_*.txt";
        private const string Folder = "Assets/_Project/Models/People";
        public const string PrefabPath = "Assets/_Project/Resources/" + Deepfall.Player.PlayerFigure.ModelPath + ".prefab";

        /// <summary>A place on a piece: enough to paint it, bend it and light it.</summary>
        private sealed class Corner
        {
            public Vector3 At;
            public Vector3 Soft;
            public float Grime;
            /// <summary>Its place on a picture of its own, for a face.</summary>
            public Vector2 Spot;
            /// <summary>Where it goes when the face moves.</summary>
            public Dictionary<string, Vector3> Moves;
            public (int bone, float share)[] Weights;

            public static Corner Between(Corner a, Corner b, float t)
            {
                var shares = new Dictionary<int, float>();
                foreach ((int bone, float share) in a.Weights)
                {
                    shares[bone] = share * (1f - t);
                }

                foreach ((int bone, float share) in b.Weights)
                {
                    shares[bone] = (shares.TryGetValue(bone, out float had) ? had : 0f) + share * t;
                }

                return new Corner
                {
                    At = Vector3.Lerp(a.At, b.At, t),
                    Soft = Vector3.Lerp(a.Soft, b.Soft, t),
                    Grime = Mathf.Lerp(a.Grime, b.Grime, t),
                    Weights = shares.Select(s => (s.Key, s.Value)).ToArray(),
                };
            }
        }

        private sealed class Part
        {
            public string Name;

            /// <summary>How much nearer the middle the arms are for whoever this is cut for.</summary>
            public float Narrower;
            public readonly List<Corner> Points = new List<Corner>();
            public readonly List<(int[] corners, Surface surface)> Faces = new List<(int[], Surface)>();
        }

        /// <summary>Makes the figure, and gives its prefab.</summary>
        public static GameObject Build()
        {
            var joints = new List<(string name, string parent, Vector3 at)>();
            List<Part> parts = Read(Source, joints);
            foreach (string head in Directory.GetFiles(Path.GetDirectoryName(Source), Heads).OrderBy(f => f))
            {
                parts.AddRange(Read(head, joints));
            }

            if (!AssetDatabase.IsValidFolder(Folder))
            {
                Directory.CreateDirectory(Folder);
                AssetDatabase.Refresh();
            }

            var figure = new GameObject("Adventurer");
            var bones = new Dictionary<string, Transform>();
            foreach ((string name, string parent, Vector3 at) in joints)
            {
                Transform bone = new GameObject(name).transform;
                bone.SetParent(parent == "-" ? figure.transform : bones[parent], false);
                bone.position = at;
                bones[name] = bone;
            }

            Transform[] order = joints.Select(j => bones[j.name]).ToArray();
            Matrix4x4[] rest = order.Select(b => b.worldToLocalMatrix).ToArray();
            float narrower = parts.Max(p => p.Narrower);
            Transform left = bones["upperarm_l"], right = bones["upperarm_r"];
            left.position += Vector3.right * narrower;
            right.position += Vector3.left * narrower;
            Matrix4x4[] narrowRest = order.Select(b => b.worldToLocalMatrix).ToArray();
            left.position += Vector3.left * narrower;
            right.position += Vector3.right * narrower;
            Material[] grades = PaintedSurfaces.Materials();
            foreach (Part part in parts)
            {
                Mesh mesh = Keep(Paint(part), part.Narrower > 0f ? narrowRest : rest);
                var piece = new GameObject(part.Name);
                piece.transform.SetParent(figure.transform, false);
                var skin = piece.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = mesh;
                skin.bones = order;
                skin.rootBone = bones["spine_01"];
                skin.sharedMaterials = mesh.subMeshCount > 1 ? new[] { grades[0], Face(part.Name) } : new[] { grades[0] };
                skin.updateWhenOffscreen = true;
                piece.AddComponent<PaintedModel>().Configure(skin, grades);
                piece.SetActive(part.Name == "Body");
            }

            // Bodies, hands and feet are shared, and take on the skin of whoever has them.
            figure.AddComponent<Deepfall.Player.FigureSkins>().Configure(
                new[] { Surface.Skin, Surface.SkinPale, Surface.SkinDark, Surface.SkinPale, Surface.SkinOlive }.Select(PaintedSurfaces.ToSkin).ToArray(),
                new[] { false, false, false, false, true }, narrower);
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(figure, PrefabPath);
            UnityEngine.Object.DestroyImmediate(figure);
            return prefab;
        }

        /// <summary>Makes one bending model of everything in a file, all in one surface sheet, under a new thing's root.</summary>
        public static (Dictionary<string, Transform> bones, SkinnedMeshRenderer[] skins) Assemble(string source, Transform root, string folder, Material painted)
        {
            var joints = new List<(string name, string parent, Vector3 at)>();
            List<Part> parts = Read(source, joints);
            var bones = new Dictionary<string, Transform>();
            foreach ((string name, string parent, Vector3 at) in joints)
            {
                Transform bone = new GameObject(name).transform;
                bone.SetParent(parent == "-" ? root : bones[parent], false);
                bone.position = at;
                bones[name] = bone;
            }

            Transform[] order = joints.Select(j => bones[j.name]).ToArray();
            Matrix4x4[] rest = order.Select(b => b.worldToLocalMatrix).ToArray();
            return (bones, parts.Select(part =>
            {
                var piece = new GameObject(part.Name);
                piece.transform.SetParent(root, false);
                var skin = piece.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = Keep(Paint(part), rest, folder);
                skin.bones = order;
                skin.rootBone = order[0];
                skin.sharedMaterials = skin.sharedMesh.subMeshCount > 1 ? new[] { painted, Face(part.Name) } : new[] { painted };
                skin.updateWhenOffscreen = true;
                return skin;
            }).ToArray());
        }

        /// <summary>Everything in a file as plain shapes, for things the game moves part by part.</summary>
        public static Dictionary<string, Mesh> Shapes(string source, string folder)
        {
            return Read(source, new List<(string, string, Vector3)>()).ToDictionary(p => p.Name, p =>
            {
                Mesh mesh = Keep(Paint(p), new[] { Matrix4x4.identity }, folder);
                mesh.boneWeights = null;
                mesh.bindposes = Array.Empty<Matrix4x4>();
                EditorUtility.SetDirty(mesh);
                return mesh;
            });
        }

        private static List<Part> Read(string source, List<(string, string, Vector3)> joints)
        {
            var parts = new List<Part>();
            var numbers = joints.Select((j, i) => (j.Item1, i)).ToDictionary(j => j.Item1, j => j.i);
            float F(string text) => float.Parse(text, CultureInfo.InvariantCulture);
            foreach (string line in File.ReadLines(source))
            {
                string[] w = line.Split(' ');
                switch (w[0])
                {
                    case "joint":
                        numbers[w[1]] = joints.Count;
                        joints.Add((w[1], w[2], new Vector3(F(w[3]), F(w[4]), F(w[5]))));
                        break;
                    case "piece":
                        parts.Add(new Part { Name = w[1].Replace('_', ' '), Narrower = F(w[2]) });
                        break;
                    case "v":
                        string[] spot = w[w.Length - 1][0] == '@' ? w[w.Length - 1].Substring(1).Split(',') : null;
                        parts[parts.Count - 1].Points.Add(new Corner
                        {
                            Spot = spot != null ? new Vector2(F(spot[0]), F(spot[1])) : Vector2.zero,
                            At = new Vector3(F(w[1]), F(w[2]), F(w[3])),
                            Weights = w.Skip(4).Where(s => s[0] != '@').Select(s => s.Split(':')).Select(s => (numbers[s[0]], F(s[1]))).ToArray(),
                        });
                        break;
                    case "m":
                        Corner moved = parts[parts.Count - 1].Points[int.Parse(w[2])];
                        (moved.Moves ??= new Dictionary<string, Vector3>())[w[1]] = new Vector3(F(w[3]), F(w[4]), F(w[5]));
                        break;
                    case "f":
                        parts[parts.Count - 1].Faces.Add((w.Skip(2).Select(int.Parse).ToArray(), (Surface)Enum.Parse(typeof(Surface), w[1])));
                        break;
                }
            }

            return parts;
        }

        // ------------------------------------------------------------------ Painting

        /// <summary>How much a surface's facets are rounded off by the light: skin and cloth a little, metal not at all.</summary>
        /// <summary>Hair carved as one solid mass (heads.py), smooth but for the valleys between its locks.</summary>
        private static bool Carved(string name) => name.StartsWith("Hair ") || name.StartsWith("Beard ");

        private static float Softness(Surface surface)
        {
            switch (surface)
            {
                case Surface s when PaintedSurfaces.IsSkin(s): return 0.6f;
                case Surface.Eye: case Surface.Iris: return 0.9f;
                case Surface.Linen: case Surface.Cloth: case Surface.Wool: case Surface.RedWool: return 0.4f;
                case Surface s when PaintedSurfaces.IsHair(s): return 0.25f;
                case Surface.Leather: case Surface.Mail: return 0.3f;
                default: return 0.06f;
            }
        }

        private static Vector3 Normal(IReadOnlyList<Corner> ring)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 1; i < ring.Count - 1; i++)
            {
                sum += Vector3.Cross(ring[i].At - ring[0].At, ring[i + 1].At - ring[0].At);
            }

            // Unity calls anything this short nought, which would leave pinholes where the smallest faces are.
            float length = sum.magnitude;
            return length > 1e-12f ? sum / length : Vector3.zero;
        }

        private static (string, List<(Corner corner, Vector3 normal, Vector2 uv)>) Paint(Part part)
        {
            // Points in one place are one point, for finding edges and hollows.
            var welded = new Dictionary<Vector3Int, int>();
            int[] same = part.Points.Select(p =>
            {
                Vector3Int key = Vector3Int.RoundToInt(p.At * 20000f);
                return welded.TryGetValue(key, out int at) ? at : welded[key] = welded.Count;
            }).ToArray();
            var soft = new Vector3[welded.Count];
            var middle = new Vector3[welded.Count];
            var beside = new float[welded.Count];
            var edges = new Dictionary<(int, int), (Vector3 normal, Surface surface, int count)>();
            var normals = new Vector3[part.Faces.Count];
            for (int f = 0; f < part.Faces.Count; f++)
            {
                (int[] corners, Surface surface) = part.Faces[f];
                Corner[] ring = corners.Select(c => part.Points[c]).ToArray();
                normals[f] = Normal(ring);
                for (int i = 0; i < corners.Length; i++)
                {
                    int a = same[corners[i]], b = same[corners[(i + 1) % corners.Length]];
                    soft[a] += normals[f];
                    middle[a] += ring[(i + 1) % ring.Length].At;
                    beside[a] += 1f;
                    edges[(a, b)] = (normals[f], surface, 1);
                }
            }

            var random = new System.Random(4);
            for (int i = 0; i < part.Points.Count; i++)
            {
                Corner p = part.Points[i];
                p.Soft = soft[same[i]].normalized;
                float hollow = Vector3.Dot(p.Soft, ((middle[same[i]] / Mathf.Max(1f, beside[same[i]]) - p.At) * 1000f).normalized);
                p.Grime = Mathf.Clamp01(0.40f + hollow * 0.55f + ((float)random.NextDouble() - 0.5f) * 0.1f);
            }

            var made = new List<(Corner, Vector3, Vector2)>();
            for (int f = 0; f < part.Faces.Count; f++)
            {
                (int[] corners, Surface surface) = part.Faces[f];
                List<Corner> ring = corners.Select(c => part.Points[c]).ToList();
                Vector3 normal = normals[f];
                if (normal.sqrMagnitude < 0.5f)
                {
                    continue;
                }

                Vector3 centre = ring.Aggregate(Vector3.zero, (sum, c) => sum + c.At) / ring.Count;
                float width = PaintedSurfaces.IsSkin(surface) || PaintedSurfaces.IsHair(surface) ? 0f : PaintedSurfaces.EdgeWidth(surface) * 1.5f;
                float narrow = float.MaxValue;
                var lines = new List<(Vector3 from, Vector3 along, Vector3 inward)>();
                for (int i = 0; i < corners.Length && width > 0f; i++)
                {
                    int a = same[corners[i]], b = same[corners[(i + 1) % corners.Length]];
                    bool met = edges.TryGetValue((b, a), out (Vector3 normal, Surface surface, int count) other);
                    if (met && other.surface == surface && Vector3.Angle(normal, other.normal) < 27f)
                    {
                        continue;
                    }

                    Vector3 from = ring[i].At, along = ((ring[(i + 1) % ring.Count].At - from) * 1000f).normalized;
                    Vector3 inward = Vector3.Cross(normal, along);
                    if (Vector3.Dot(inward, centre - from) < 0f)
                    {
                        inward = -inward;
                    }

                    lines.Add((from, along, inward));
                    narrow = Mathf.Min(narrow, Vector3.Dot(inward, centre - from));
                }

                if (PaintedSurfaces.IsHair(surface) && (Carved(part.Name) || part.Name.StartsWith("Face ")))
                {
                    // Carved hair is one even colour: its shape does the work.
                    Fan(ring, c => PaintedSurfaces.At(surface, 0.31f + (c.At.x + c.At.y + c.At.z) * 0.02f, 0.5f + c.At.y * 0.02f));
                    continue;
                }

                // Trim and rivets are too small for a line of their own: they are worn all over.
                if (narrow < 0.0036f)
                {
                    Vector3 way = lines[0].along;
                    Fan(ring, c => PaintedSurfaces.Edge(surface, Vector3.Dot(c.At, way), 0.55f));
                    continue;
                }

                width = Mathf.Min(width, narrow * 0.6f);

                // The worn line along each sharp edge comes off first; what is left is face.
                foreach ((Vector3 from, Vector3 along, Vector3 inward) in lines)
                {
                    (List<Corner> strip, List<Corner> left) = Cut(ring, p => Vector3.Dot(p - from, inward) - width);
                    Fan(strip, c => PaintedSurfaces.Edge(surface, Vector3.Dot(c.At, along), Vector3.Dot(c.At - from, inward) / width));
                    ring = left;
                    if (ring.Count < 3)
                    {
                        break;
                    }
                }

                if (ring.Count < 3)
                {
                    continue;
                }

                if (surface == Surface.Face)
                {
                    Fan(ring, c => c.Spot + Vector2.up * OwnPicture);
                    continue;
                }

                if (PaintedSurfaces.IsSkin(surface))
                {
                    Fan(ring, c => PaintedSurfaces.At(surface, c.At.x + c.At.y * 0.6f + c.At.z * 0.8f, c.Grime));
                    continue;
                }

                // Laid on round the body, turned over at the end of each band so that it never breaks.
                Vector3 up = Mathf.Abs(normal.y) < 0.8f ? Vector3.up : Vector3.forward;
                Vector3 round = Vector3.Cross(up, normal).normalized;
                if (PaintedSurfaces.IsHair(surface))
                {
                    // Hair falls: its grain runs down.
                    (up, round) = (round, up);
                }

                bool woven = surface == Surface.Linen || surface == Surface.Cloth || surface == Surface.Wool || surface == Surface.RedWool;
                float stretch = woven ? 1.15f : 1.7f;
                float band = PaintedSurfaces.BandAcross * stretch;
                int first = Mathf.FloorToInt(ring.Min(c => Vector3.Dot(c.At, up)) / band), last = Mathf.FloorToInt(ring.Max(c => Vector3.Dot(c.At, up)) / band);
                for (int b = first; b <= last && ring.Count >= 3; b++)
                {
                    float top = (b + 1) * band;
                    (List<Corner> below, List<Corner> above) = b < last ? Cut(ring, p => Vector3.Dot(p, up) - top) : (ring, new List<Corner>());
                    int number = b;
                    Fan(below, c =>
                    {
                        float across = Mathf.Clamp01(Vector3.Dot(c.At, up) / band - number);
                        return PaintedSurfaces.At(surface, Vector3.Dot(c.At, round) / stretch, (number & 1) == 0 ? across : 1f - across);
                    });
                    ring = above;
                }

                void Fan(List<Corner> shape, Func<Corner, Vector2> place)
                {
                    // A face is all planes; a body is rounder.
                    float rounding = surface == Surface.Face ? 0.95f : PaintedSurfaces.IsHair(surface) && !part.Name.StartsWith("Face") && Carved(part.Name) ? 0.7f : Softness(surface) * (part.Name.StartsWith("Face") ? 0.5f : 1f);
                    for (int i = 1; i < shape.Count - 1; i++)
                    {
                        foreach (Corner c in new[] { shape[0], shape[i], shape[i + 1] })
                        {
                            made.Add((c, (Vector3.Dot(normal, c.Soft) > 0.35f ? Vector3.Lerp(normal, c.Soft, rounding).normalized : normal), place(c)));
                        }
                    }
                }
            }

            return (part.Name, made);
        }

        /// <summary>Parts a flat shape in two: where the measure is below nought, and the rest.</summary>
        private static (List<Corner> below, List<Corner> above) Cut(List<Corner> ring, Func<Vector3, float> measure)
        {
            var below = new List<Corner>();
            var above = new List<Corner>();
            for (int i = 0; i < ring.Count; i++)
            {
                Corner a = ring[i], b = ring[(i + 1) % ring.Count];
                float da = measure(a.At), db = measure(b.At);
                (da < 0f ? below : above).Add(a);
                if (da < 0f != db < 0f)
                {
                    Corner between = Corner.Between(a, b, da / (da - db));
                    below.Add(between);
                    above.Add(between);
                }
            }

            return (below.Count >= 3 ? below : new List<Corner>(), above.Count >= 3 ? above : new List<Corner>());
        }

        /// <summary>Marks a place as being on a face's own picture and not the shared sheet, until the two are parted.</summary>
        private const float OwnPicture = 10f;

        /// <summary>The skin of one person's head, on its own picture.</summary>
        private static Material Face(string name)
        {
            string number = name.Substring(name.LastIndexOf(' ') + 1), picture = $"{Folder}/Face_{number}.jpg", path = $"{Folder}/Face_{number}.mat";
            AssetDatabase.ImportAsset(picture, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
            if (importer.anisoLevel != 8)
            {
                importer.anisoLevel = 8;
                importer.wrapModeU = TextureWrapMode.Repeat;
                importer.wrapModeV = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.3f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Mesh Keep((string name, List<(Corner corner, Vector3 normal, Vector2 uv)> points) painted, Matrix4x4[] rest, string folder = Folder)
        {
            // Corners that are alike in every way are shared.
            var numbers = new Dictionary<(Vector3Int, Vector3Int, Vector2Int), int>();
            var kept = new List<(Corner corner, Vector3 normal, Vector2 uv)>();
            var order = new List<int>();
            foreach ((Corner corner, Vector3 normal, Vector2 uv) point in painted.points)
            {
                var key = (Vector3Int.RoundToInt(point.corner.At * 50000f), Vector3Int.RoundToInt(point.normal * 200f), Vector2Int.RoundToInt(point.uv * 20000f));
                if (!numbers.TryGetValue(key, out int at))
                {
                    numbers[key] = at = kept.Count;
                    kept.Add(point);
                }

                order.Add(at);
            }

            string path = $"{folder}/{painted.name.Replace(" ", "")}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            mesh = fresh ? new Mesh() : mesh;
            mesh.Clear();
            mesh.ClearBlendShapes();
            mesh.name = painted.name;
            mesh.indexFormat = kept.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(kept.Select(p => p.corner.At).ToList());
            mesh.SetNormals(kept.Select(p => p.normal).ToList());
            mesh.SetUVs(0, kept.Select(p => p.uv.y >= OwnPicture ? p.uv + Vector2.down * OwnPicture : p.uv).ToList());
            // What is on the shared sheet comes first, then a face's own skin.
            ILookup<bool, int> triangles = Enumerable.Range(0, order.Count / 3).ToLookup(t => kept[order[t * 3]].uv.y >= OwnPicture);
            List<int> Of(bool own) => triangles[own].SelectMany(t => new[] { order[t * 3], order[t * 3 + 1], order[t * 3 + 2] }).ToList();
            mesh.subMeshCount = triangles.Contains(true) ? 2 : 1;
            mesh.SetTriangles(Of(false), 0);
            if (mesh.subMeshCount > 1)
            {
                mesh.SetTriangles(Of(true), 1);
            }

            foreach (string move in kept.Where(p => p.corner.Moves != null).SelectMany(p => p.corner.Moves.Keys).Distinct().OrderBy(m => m).ToArray())
            {
                mesh.AddBlendShapeFrame(move, 100f, kept.Select(p => p.corner.Moves != null && p.corner.Moves.TryGetValue(move, out Vector3 by) ? by : Vector3.zero).ToArray(), null, null);
            }

            mesh.boneWeights = kept.Select(p => Four(p.corner.Weights)).ToArray();
            mesh.bindposes = rest;
            mesh.RecalculateBounds();
            if (fresh)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            Debug.Log($"DEEPFALL: own {painted.name}: {kept.Count} points, {order.Count / 3} faces.");
            return mesh;
        }

        private static BoneWeight Four((int bone, float share)[] weights)
        {
            (int bone, float share)[] most = weights.OrderByDescending(w => w.share).Take(4).ToArray();
            float total = most.Sum(w => w.share);
            (int bone, float share) At(int i) => i < most.Length ? (most[i].bone, most[i].share / total) : (0, 0f);
            return new BoneWeight
            {
                boneIndex0 = At(0).bone, weight0 = At(0).share, boneIndex1 = At(1).bone, weight1 = At(1).share,
                boneIndex2 = At(2).bone, weight2 = At(2).share, boneIndex3 = At(3).bone, weight3 = At(3).share,
            };
        }
    }
}
