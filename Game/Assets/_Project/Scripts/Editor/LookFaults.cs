using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Looks round whole floors for what an eye would catch (0.12.13): surfaces lying on one another, which flicker; holes that
    /// show the inside of things; and gaps through to nothing.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class LookFaults
    {
        private const int Layer = 31;
        private const string DungeonScene = "Assets/_Project/Scenes/Dungeon.unity";

        public sealed class Tally
        {
            public int Rays;
            public readonly Dictionary<string, (int count, string first)> Found = new Dictionary<string, (int, string)>();

            public void Add(string what, string where)
            {
                Found.TryGetValue(what, out (int count, string first) had);
                Found[what] = (had.count + 1, had.first ?? where);
            }
        }

        private static readonly Dictionary<Mesh, (Vector3[] points, int[] order)> s_shapes = new Dictionary<Mesh, (Vector3[], int[])>();

        /// <summary>Several floors of every place, listed worst first.</summary>
        public static void Floors()
        {
            foreach (DungeonPlace place in new[] { DungeonPlace.Dungeon, DungeonPlace.Cathedral, DungeonPlace.Fortress })
            {
                var all = new Tally();
                foreach (int seed in new[] { 11, 222, 3333 })
                {
                    Floor(place, seed, all);
                }

                Tell(place.ToString(), all);
            }
        }

        public static void Tell(string name, Tally all)
        {
            System.IO.File.WriteAllLines($"F:/Unity/deepfall-faults-{name}.txt", all.Found.OrderByDescending(f => f.Value.count).Select(f => $"{f.Value.count} {f.Key} | {f.Value.first}"));
            Debug.Log($"PROBE == {name}: {all.Rays} looks, {all.Found.Sum(f => f.Value.count)} faults of {all.Found.Count} sorts");
            foreach (KeyValuePair<string, (int count, string first)> each in all.Found.OrderByDescending(f => f.Value.count).Take(3))
            {
                Debug.Log($"PROBE {name} {each.Value.count} {each.Key} | {each.Value.first}");
            }
        }

        public static void Floor(DungeonPlace place, int seed, Tally all, int danger = 3)
        {
            EditorSceneManager.OpenScene(DungeonScene, OpenSceneMode.Single);
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            var serialized = new SerializedObject(runner);
            serialized.FindProperty("dangerLevel").intValue = danger;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            typeof(DungeonRunner).GetField("_forcePlace", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(runner, place);
            runner.Generate(seed);
            Physics.SyncTransforms();
            var eyes = new List<Vector3>();
            foreach (RoomTemplate room in runner.BuiltRooms)
            {
                for (float x = 1f; x < room.Width * RoomTemplate.CellSize; x += 2f)
                {
                    for (float z = 1f; z < room.Depth * RoomTemplate.CellSize; z += 2f)
                    {
                        foreach (float y in new[] { 0f, 3.6f, -3.6f })
                        {
                            if (NavMesh.SamplePosition(room.transform.TransformPoint(new Vector3(x, y, z)), out NavMeshHit near, 0.6f, NavMesh.AllAreas)
                                && !Physics.CheckSphere(near.position + Vector3.up * 1.6f, 0.2f, ~0, QueryTriggerInteraction.Ignore)
                                && !Physics.CheckSphere(near.position + Vector3.up * 0.9f, 0.2f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                eyes.Add(near.position + Vector3.up * 1.6f);
                            }
                        }
                    }
                }
            }

            Transform root = runner.BuiltRooms[0].transform.parent;
            Look(root, eyes, place == DungeonPlace.Fortress, all);
        }

        /// <summary>Dresses everything under a root, then looks all round from each eye.</summary>
        public static void Look(Transform root, List<Vector3> eyes, bool open, Tally all, int rays = 500, float far = 40f)
        {
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            foreach (Dressing dressing in root.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(catalogue);
            }

            PlaceLook.Paint(root);
            var holder = new GameObject("LookFaults").transform;
            var seen = new Dictionary<Collider, MeshRenderer>();
            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                Mesh mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (!renderer.enabled || mesh == null || renderer.sharedMaterial == null || renderer.GetComponentInParent<Enemies.EnemyController>() != null)
                {
                    if (renderer.enabled && mesh != null && renderer.sharedMaterial == null)
                    {
                        all.Add($"no material: {Name(renderer)}", renderer.transform.position.ToString());
                    }

                    continue;
                }

                if (renderer.sharedMaterial.renderQueue >= 2900 || renderer.name == "Flame" || renderer.name == "Fire" || renderer.name.StartsWith("Glow"))
                {
                    continue;
                }

                string made = renderer.sharedMaterial.name;
                if (made.StartsWith("Greybox") || made.StartsWith("Ruin_") || made.StartsWith("Default"))
                {
                    all.Add($"plain: {Name(renderer)} in {made}", renderer.transform.position.ToString());
                }

                var twin = new GameObject("Twin") { layer = Layer };
                twin.transform.SetParent(holder, false);
                twin.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                twin.transform.localScale = renderer.transform.lossyScale;
                var collider = twin.AddComponent<MeshCollider>();
                collider.cookingOptions = MeshColliderCookingOptions.None;
                collider.sharedMesh = mesh;
                seen[collider] = renderer;
            }

            bool backs = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            Physics.SyncTransforms();
            const int mask = 1 << Layer;
            foreach (Vector3 eye in eyes)
            {
                for (int i = 0; i < rays; i++)
                {
                    float up = 1f - 2f * (i + 0.5f) / rays, a = i * 2.39996323f + eye.x, flat = Mathf.Sqrt(1f - up * up);
                    var way = new Vector3(Mathf.Cos(a) * flat, up, Mathf.Sin(a) * flat);
                    all.Rays++;
                    if (!Physics.Raycast(eye, way, out RaycastHit hit, far, mask))
                    {
                        if (!open || up < -0.05f)
                        {
                            all.Add("nothing there", $"from {eye:0.00} towards {way:0.00}");
                        }

                        continue;
                    }

                    if (hit.distance < 0.25f)
                    {
                        continue;
                    }

                    Vector3 face = Facing(hit);
                    MeshRenderer of = seen[hit.collider];
                    if (Vector3.Dot(face, way) > 0.02f)
                    {
                        all.Add($"inside of: {Name(of)}", $"at {hit.point:0.00} from {eye:0.00}");
                        continue;
                    }

                    foreach (RaycastHit other in Physics.RaycastAll(eye, way, hit.distance + 0.04f, mask))
                    {
                        if (other.collider == hit.collider || other.distance < hit.distance)
                        {
                            continue;
                        }

                        Vector3 second = Facing(other);
                        if (Vector3.Dot(second, way) < -0.02f && Vector3.Angle(face, second) < 3f)
                        {
                            string one = Name(of), two = Name(seen[other.collider]);
                            float apart = Mathf.Abs(Vector3.Dot(other.point - hit.point, face));
                            if (apart > 0.03f)
                            {
                                continue;
                            }

                            all.Add((apart < 0.0012f ? "fights: " : "pokes: ") + (string.CompareOrdinal(one, two) < 0 ? one + " + " + two : two + " + " + one), $"at {hit.point:0.00} from {eye:0.00}");
                            break;
                        }
                    }
                }
            }

            Physics.queriesHitBackfaces = backs;
            Object.DestroyImmediate(holder.gameObject);
        }

        private static Vector3 Facing(RaycastHit hit)
        {
            Mesh mesh = ((MeshCollider)hit.collider).sharedMesh;
            if (!s_shapes.TryGetValue(mesh, out (Vector3[] points, int[] order) shape))
            {
                s_shapes[mesh] = shape = (mesh.vertices, mesh.triangles);
            }

            Transform t = hit.collider.transform;
            Vector3 P(int i) => t.TransformPoint(shape.points[shape.order[hit.triangleIndex * 3 + i]]);
            Vector3 a = P(0);
            Vector3 face = Vector3.Cross((P(1) - a) * 100f, (P(2) - a) * 100f).normalized;
            Vector3 s = t.lossyScale;
            return s.x * s.y * s.z < 0f ? -face : face;
        }

        private static string Name(Renderer renderer)
        {
            Transform t = renderer.transform;
            string own = System.Text.RegularExpressions.Regex.Replace(t.name, "[0-9]+", "#");
            Dressing dressing = t.GetComponentInParent<Dressing>();
            string within = t.parent != null ? t.parent.name : string.Empty;
            string of = dressing != null ? dressing.name : string.Empty;
            return System.Text.RegularExpressions.Regex.Replace($"{of}/{within}/", "^[0-9]+_|[0-9]+", string.Empty) + own;
        }

        /// <summary>Faces of one shape that lie on another of its own faces.</summary>
        public static void Shapes()
        {
            var meshes = new HashSet<Mesh>();
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Project/Models/Places" }))
            {
                foreach (Object each in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                {
                    if (each is Mesh mesh)
                    {
                        meshes.Add(mesh);
                    }
                }
            }

            var worst = new List<(float area, string name)>();
            foreach (Mesh mesh in meshes)
            {
                float area = Doubled(mesh);
                if (area > 0.002f)
                {
                    worst.Add((area, mesh.name));
                }
            }

            Debug.Log($"PROBE == shapes: {meshes.Count}, {worst.Count} lie on themselves");
            foreach ((float area, string name) in worst.OrderByDescending(w => w.area).Take(50))
            {
                Debug.Log($"PROBE shape {area:0.0000} {name}");
            }
        }

        public static float Doubled(Mesh mesh)
        {
            Vector3[] points = mesh.vertices;
            var size = System.Text.RegularExpressions.Regex.Match(mesh.name, "_([0-9]+)x([0-9]+)x([0-9]+)_");
            if (size.Success)
            {
                // Carved blocks are kept one across, and stretched to their size.
                var by = new Vector3(int.Parse(size.Groups[1].Value), int.Parse(size.Groups[2].Value), int.Parse(size.Groups[3].Value)) * 0.01f;
                points = System.Array.ConvertAll(points, p => Vector3.Scale(p, by));
            }

            int[] order = mesh.triangles;
            var flat = new Dictionary<(int, int, int, int), List<(Vector3 a, Vector3 b, Vector3 c, Vector3 n)>>();
            float sum = 0f;
            for (int i = 0; i < order.Length; i += 3)
            {
                Vector3 a = points[order[i]], b = points[order[i + 1]], c = points[order[i + 2]], cross = Vector3.Cross((b - a) * 100f, (c - a) * 100f);
                if (cross.magnitude < 0.01f)
                {
                    continue;
                }

                Vector3 n = cross.normalized, m = (a + b + c) / 3f;
                int Q(float v, float by) => Mathf.RoundToInt(v * by);
                var key = (Q(n.x, 50f), Q(n.y, 50f), Q(n.z, 50f), Q(Vector3.Dot(n, a), 1000f));
                if (!flat.TryGetValue(key, out var others))
                {
                    flat[key] = others = new List<(Vector3, Vector3, Vector3, Vector3)>();
                }

                foreach ((Vector3 a, Vector3 b, Vector3 c, Vector3 n) o in others)
                {
                    if (Within(m, o) || Within((o.a + o.b + o.c) / 3f, (a, b, c, n)))
                    {
                        sum += Mathf.Min(cross.magnitude, Vector3.Cross((o.b - o.a) * 100f, (o.c - o.a) * 100f).magnitude) * 0.5e-4f;
                        break;
                    }
                }

                others.Add((a, b, c, n));
            }

            return sum;
        }

        private static bool Within(Vector3 p, (Vector3 a, Vector3 b, Vector3 c, Vector3 n) t)
        {
            float Side(Vector3 from, Vector3 to) => Vector3.Dot(Vector3.Cross(to - from, p - from), t.n) / Mathf.Max((to - from).magnitude, 1e-5f);
            return Side(t.a, t.b) > 0.002f && Side(t.b, t.c) > 0.002f && Side(t.c, t.a) > 0.002f;
        }

        /// <summary>Models that say they are a different size from what they are: they vanish while still in view.</summary>
        public static void Sizes()
        {
            int seen = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh t:Stonework t:Prefab", new[] { "Assets/_Project" }).Distinct())
            {
                foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Mesh>())
                {
                    seen++;
                    if (mesh.vertexCount == 0 || !mesh.isReadable)
                    {
                        Debug.Log($"PROBE unread {mesh.name}");
                        continue;
                    }

                    Vector3[] points = mesh.vertices;
                    var real = new Bounds(points[0], Vector3.zero);
                    foreach (Vector3 point in points)
                    {
                        real.Encapsulate(point);
                    }

                    int broken = points.Count(p => !(p.sqrMagnitude < 1e8f)), flat = mesh.normals.Count(n => !(n.sqrMagnitude > 0.5f)), unpainted = mesh.uv.Count(u => !(u.sqrMagnitude < 1e8f));
                    if (broken + unpainted > 0 || flat > points.Length / 50)
                    {
                        Debug.Log($"PROBE broken {mesh.name}: {broken} points, {unpainted} colours, {flat} directions of {points.Length} in {AssetDatabase.GetAssetPath(mesh)}");
                    }

                    if ((real.size - mesh.bounds.size).magnitude > 0.02f || (real.center - mesh.bounds.center).magnitude > 0.02f)
                    {
                        Debug.Log($"PROBE size {mesh.name}: says {mesh.bounds.size:0.00}, is {real.size:0.00}, parts {mesh.subMeshCount}");
                    }
                }
            }

            Debug.Log($"PROBE == {seen} models");
        }

        /// <summary>What stands about one spot of one floor.</summary>
        public static void Probe()
        {
            Floor(DungeonPlace.Dungeon, 311405, new Tally(), 1);
            foreach (Vector3 at in new[] { new Vector3(22.5f, 0.05f, 10.5f), new Vector3(23f, 1.2f, 14.2f) })
            {
                foreach (Renderer renderer in Object.FindObjectsByType<Renderer>())
                {
                    if (renderer.enabled && renderer.bounds.SqrDistance(at) < 0.1f)
                    {
                        Debug.Log($"PROBE at {at}: {Name(renderer)} {renderer.name} size {renderer.bounds.size:0.00} scale {renderer.transform.lossyScale:0.00} {renderer.sharedMaterial?.name} root {renderer.GetComponentInParent<Dressing>()?.name}");
                    }
                }
            }
        }

        public static void Both()
        {
            Sizes();
            Floors();
        }

        public static void Everything()
        {
            Shapes();
            Floors();
        }
    }
}
