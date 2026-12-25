using System.Collections.Generic;
using System.IO;
using Deepfall.Dungeon;
using UnityEditor;
using UnityEngine;
using Sides = Deepfall.EditorTools.PlaceShape.Sides;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The game's own stonework, timber and iron (0.12.8). The plain blocks rooms are built from are carved, each at its real
    /// size, into courses of cut stone, flagstones, planks and bars. They keep their colliders, so nothing about how a room
    /// plays changes.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class PaintedPlaces
    {
        private const string Folder = "Assets/_Project/Models/Places";
        private const string Edition = "10";
        /// <summary>The carved shapes are shared out between this many files: GitHub refuses any over 100 MB.</summary>
        private const int StoneworkFiles = 4;

        private enum Way { Masonry, Paving, Timber, Solid, Vault, Pillar }

        private static readonly Dictionary<string, (Way way, PlaceSurface surface)> Made = new Dictionary<string, (Way, PlaceSurface)>
        {
            { "Greybox_Wall", (Way.Masonry, PlaceSurface.Stone) }, { "Greybox_Cracked", (Way.Masonry, PlaceSurface.DarkStone) }, { "Ruin_DampStone", (Way.Masonry, PlaceSurface.DarkStone) },
            { "Greybox_Feature", (Way.Masonry, PlaceSurface.Trim) }, { "Cathedral_Statue", (Way.Solid, PlaceSurface.Trim) }, { "Greybox_Floor", (Way.Paving, PlaceSurface.Flag) },
            { "Greybox_Wood", (Way.Timber, PlaceSurface.Timber) }, { "Ruin_Timber", (Way.Timber, PlaceSurface.DarkTimber) }, { "Ruin_Root", (Way.Solid, PlaceSurface.DarkTimber) },
            { "Greybox_Metal", (Way.Solid, PlaceSurface.Iron) }, { "Ruin_Rust", (Way.Solid, PlaceSurface.Iron) }, { "Greybox_Brass", (Way.Solid, PlaceSurface.Brass) },
            { "Greybox_Cloth", (Way.Solid, PlaceSurface.Linen) }, { "Greybox_Leather", (Way.Solid, PlaceSurface.Leather) }, { "Greybox_Paper", (Way.Solid, PlaceSurface.Paper) },
            { "Cathedral_Banner", (Way.Solid, PlaceSurface.Banner) }, { "Ruin_Rag", (Way.Solid, PlaceSurface.Banner) }, { "Ruin_Mud", (Way.Solid, PlaceSurface.Mortar) },
            { "Ruin_Moss", (Way.Solid, PlaceSurface.Moss) }, { "Greybox_Ash", (Way.Solid, PlaceSurface.Ash) },
            { "Greybox_Dummy", (Way.Solid, PlaceSurface.Bread) }, { "Gilt", (Way.Solid, PlaceSurface.Brass) },
        };

        private static Material[] _materials;
        private static Dictionary<string, Mesh> _kept;
        private static readonly HashSet<string> _used = new HashSet<string>();
        private static Object[] _stores;

        public static Material Of(DungeonPlace place) => Materials[place == DungeonPlace.Cathedral ? 1 : place == DungeonPlace.Fortress ? 2 : 0];

        public static Material[] Materials => _materials != null && _materials[0] != null ? _materials : _materials = PlaceSurfaces.Materials();

        /// <summary>
        /// Carves every plain block under <paramref name="root"/>. Faces against the outside of <paramref name="room"/>
        /// (its size on the floor) are never seen, and are left out.
        /// </summary>
        public static void Carve(GameObject root, Material material, int style, Vector2? room = null)
        {
            var covered = new HashSet<Renderer>();
            foreach (Deepfall.World.Dressing dressing in root.GetComponentsInChildren<Deepfall.World.Dressing>(true))
            {
                covered.UnionWith(dressing.Hidden);
            }

            // Where an arch stands, its stones line the doorway.
            var arches = new List<Vector3>();
            foreach (Deepfall.World.Dressing dressing in root.GetComponentsInChildren<Deepfall.World.Dressing>(true))
            {
                foreach (Deepfall.World.Dressing.Placement placement in dressing.Placements)
                {
                    if (placement.key == "Tiles/Arch")
                    {
                        arches.Add(root.transform.InverseTransformPoint(dressing.Anchor.TransformPoint(placement.position)));
                    }
                }
            }

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Blocks with a model standing in for them are not seen, and a prefab placed in a scene has been carved already.
                if (covered.Contains(renderer) || !renderer.enabled || PrefabUtility.IsPartOfPrefabInstance(renderer))
                {
                    continue;
                }

                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || renderer.sharedMaterial == null
                    || !Made.TryGetValue(renderer.sharedMaterial.name, out (Way way, PlaceSurface surface) made))
                {
                    continue;
                }

                if (filter.sharedMesh.name != "Cube")
                {
                    filter.sharedMesh = Repainted(filter.sharedMesh, made.surface);
                    renderer.sharedMaterial = material;
                    continue;
                }

                Transform t = renderer.transform;
                Vector3 size = Size(t, root.transform);
                if (Mathf.Min(size.x, Mathf.Min(size.y, size.z)) < 0.001f)
                {
                    continue;
                }

                Vector3 at = root.transform.InverseTransformPoint(t.position);
                Quaternion turn = Quaternion.Inverse(root.transform.rotation) * t.rotation;
                Way way = made.way;
                bool square = Quaternion.Angle(turn, Quaternion.identity) < 0.5f, upright = Vector3.Angle(turn * Vector3.up, Vector3.up) < 0.5f;
                if (t.name == "Ceiling" && square)
                {
                    way = Way.Vault;
                }
                else if (way == Way.Masonry && upright && size.y > 1.6f && Mathf.Max(size.x, size.z) < 1.5f && Mathf.Abs(size.x - size.z) < 0.25f && (t.name.Contains("Pillar") || t.name.Contains("Column") || t.name.Contains("Buttress")))
                {
                    way = Way.Pillar;
                }

                if (t.name.StartsWith("Step_") && way == Way.Paving)
                {
                    // Every step of a stair is cut from the same stone.
                    made = (Way.Masonry, PlaceSurface.Stone);
                    way = Way.Masonry;
                }

                Sides seen = Sides.All;
                float bottom = at.y - size.y * 0.5f;
                if (upright && (Mathf.Abs(bottom) < 0.01f || bottom < 0f && t.parent != null && t.parent.name == "Structure"))
                {
                    // It stands on the floor, or is the ground itself. A bridge over a drop is seen from below.
                    seen &= ~Sides.Down;
                }

                if (room.HasValue && square)
                {
                    seen &= at.x - size.x * 0.5f < 0.01f ? ~Sides.Left : Sides.All;
                    seen &= at.z - size.z * 0.5f < 0.01f ? ~Sides.Back : Sides.All;
                    seen &= at.x + size.x * 0.5f > room.Value.x - 0.01f ? ~Sides.Right : Sides.All;
                    seen &= at.z + size.z * 0.5f > room.Value.y - 0.01f ? ~Sides.Front : Sides.All;
                }

                if (square && t.name.StartsWith("Wall_"))
                {
                    foreach (Vector3 arch in arches)
                    {
                        // The end of a wall that is the side of the doorway.
                        bool Lines(Vector3 way, float half) => new Vector2(at.x + way.x * half - arch.x, at.z + way.z * half - arch.z).magnitude < 1.05f;
                        seen &= size.x > size.z && Lines(Vector3.left, size.x * 0.5f) ? ~Sides.Left : Sides.All;
                        seen &= size.x > size.z && Lines(Vector3.right, size.x * 0.5f) ? ~Sides.Right : Sides.All;
                        seen &= size.z > size.x && Lines(Vector3.back, size.z * 0.5f) ? ~Sides.Back : Sides.All;
                        seen &= size.z > size.x && Lines(Vector3.forward, size.z * 0.5f) ? ~Sides.Front : Sides.All;
                    }
                }

                if (way == Way.Paving && t.name.StartsWith("Floor_") && t.parent != null && t.parent.name == "Structure")
                {
                    // Round a pit, the pit has walls of its own.
                    seen = Sides.Up;
                }

                int variant = (Mathf.RoundToInt(at.x * 7f + at.z * 13f) & 0x7fffffff) % 2;
                filter.sharedMesh = Carved(way, made.surface, size, upright ? bottom : 0f, seen, style, variant);
                renderer.sharedMaterial = material;
            }
        }

        /// <summary>A plain shape that is not a block, painted as it stands.</summary>
        private static Mesh Repainted(Mesh plain, PlaceSurface surface)
        {
            Vector3[] points = plain.vertices;
            int[] triangles = plain.triangles;
            float sum = 0f;
            for (int i = 0; i < points.Length; i++)
            {
                sum += Vector3.Dot(points[i], new Vector3(1f, 2.3f, 3.7f)) * (i % 17 + 1);
            }

            string name = $"Repaint_{plain.name}_{surface}_{points.Length}_{Mathf.RoundToInt(sum * 10f)}";
            return Keep(name, () =>
            {
                var shape = new PlaceShape(StableHash(name));
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = points[triangles[i]], b = points[triangles[i + 1]], c = points[triangles[i + 2]];
                    shape.Face(surface, Vector3.Cross(b - a, c - a), Vector3.up, a, b, c);
                }

                return shape.Finish(name);
            });
        }

        /// <summary>Overlapping slates for one slope of a roof, running down along +z from the middle.</summary>
        internal static Mesh Slates(float wide, float slope)
        {
            string name = $"Slates_{Mathf.RoundToInt(wide * 100f)}x{Mathf.RoundToInt(slope * 100f)}";
            return Model(name, s =>
            {
                const float deep = 0.44f;
                int rows = Mathf.CeilToInt(slope / deep);
                for (int row = 0; row < rows; row++)
                {
                    float z = slope * 0.5f - row * deep, x = -wide * 0.5f - (row % 2 == 0 ? 0f : 0.2f);
                    while (x < wide * 0.5f - 0.05f)
                    {
                        float from = Mathf.Max(x, -wide * 0.5f), to = Mathf.Min(x + s.Between(0.36f, 0.5f), wide * 0.5f);
                        x = to;
                        if (to - from < 0.06f || row > 0 && s.Chance(0.025f))
                        {
                            continue;
                        }

                        s.Another();
                        s.Block(s.Chance(0.3f) ? PlaceSurface.Stone : PlaceSurface.DarkStone, V((from + to) * 0.5f, 0.045f + s.Between(0f, 0.02f), z - deep * 0.5f + s.Between(-0.03f, 0.03f)), V(to - from - 0.012f, 0.04f, deep + 0.09f), 0.008f, 0.004f,
                            Turn(5f, 0f, s.Between(-1.2f, 1.2f)), PlaceShape.Sides.Up | PlaceShape.Sides.Front | PlaceShape.Sides.Left | PlaceShape.Sides.Right);
                    }
                }
            });
        }

        /// <summary>A flame like those on the torches, without a light of its own.</summary>
        internal static GameObject Fire(Transform parent, Vector3 at, float size)
        {
            if (size > 0.7f)
            {
                // A large fire is several tongues, not one big one.
                foreach ((float x, float z, float part) in new[] { (0.17f, 0.05f, 0.62f), (-0.14f, 0.12f, 0.68f), (-0.03f, -0.17f, 0.55f) })
                {
                    Fire(parent, at + new Vector3(x, 0f, z) * size, size * part > 0.7f ? 0.69f : size * part);
                }
            }

            Transform torch = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf("Lamps/Torch")).transform.Find("Flame");
            GameObject flame = Object.Instantiate(torch.gameObject, parent, false);
            flame.name = "Fire";
            flame.transform.localPosition = at;
            flame.transform.localScale = new Vector3(size * 0.8f, size, size * 0.8f);
            return flame;
        }

        private static Vector3 Size(Transform t, Transform root)
        {
            Vector3 size = Vector3.one;
            for (; t != null && t != root; t = t.parent)
            {
                size = Vector3.Scale(size, t.localScale);
            }

            return new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        // ------------------------------------------------------------ Keeping meshes

        private static Mesh Carved(Way way, PlaceSurface surface, Vector3 size, float bottom, Sides seen, int style, int variant)
        {
            // Courses run at the same heights all through a room, so where a wall starts matters to it.
            if (way != Way.Masonry || size.y < 0.9f)
            {
                bottom = 0f;
            }

            if (size.x < 1.3f && size.y < 1.3f && size.z < 1.3f)
            {
                style = 0;
            }

            int C(float v) => Mathf.RoundToInt(v * 100f);
            string name = $"{way}_{surface}_{C(size.x)}x{C(size.y)}x{C(size.z)}_{C(bottom)}_{(int)seen}_{style}{variant}";
            return Keep(name, () =>
            {
                var shape = new PlaceShape(StableHash(name)) { Space = Matrix4x4.Scale(new Vector3(1f / size.x, 1f / size.y, 1f / size.z)) };
                switch (way)
                {
                    case Way.Masonry: Masonry(shape, surface, size, bottom, seen, style); break;
                    case Way.Paving: Paving(shape, surface, size, seen, style); break;
                    case Way.Timber: Planks(shape, surface, size, seen); break;
                    case Way.Vault: Vault(shape, size, style); break;
                    case Way.Pillar: Pillar(shape, size, style); break;
                    default:
                        float least = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
                        shape.Block(surface, Vector3.zero, size, Mathf.Min(0.012f, least * 0.2f), Mathf.Min(0.004f, least * 0.06f), sides: seen);
                        break;
                }

                return shape.Finish(name);
            });
        }

        private static int StableHash(string text)
        {
            unchecked
            {
                int hash = 17;
                foreach (char c in text)
                {
                    hash = hash * 31 + c;
                }

                return hash & 0x7fffffff;
            }
        }

        private static Mesh Keep(string name, System.Func<Mesh> make)
        {
            if (_kept == null || _stores == null)
            {
                Directory.CreateDirectory(Folder);
                // One file until 0.18.8, when it outgrew what GitHub accepts.
                AssetDatabase.DeleteAsset(Folder + "/Stonework.asset");
                _kept = new Dictionary<string, Mesh>();
                _stores = new Object[StoneworkFiles];
                for (int i = 0; i < StoneworkFiles; i++)
                {
                    _stores[i] = OpenStore($"{Folder}/Stonework_{i}.asset");
                }
            }

            _used.Add(name);
            if (_kept.TryGetValue(name, out Mesh kept) && kept != null)
            {
                return kept;
            }

            Mesh mesh = make();
            AssetDatabase.AddObjectToAsset(mesh, _stores[StableHash(name) % StoneworkFiles]);
            _kept[name] = mesh;
            return mesh;
        }

        /// <summary>Opens one of the files of carved shapes and notes what is in it, starting it afresh if it is out of date.</summary>
        private static Object OpenStore(string path)
        {
            Object store = AssetDatabase.LoadMainAssetAtPath(path);
            AssetImporter importer = AssetImporter.GetAtPath(path);
            if (store != null && (importer == null || importer.userData != Mark))
            {
                AssetDatabase.DeleteAsset(path);
                store = null;
            }

            if (store == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<Stonework>(), path);
                store = AssetDatabase.LoadMainAssetAtPath(path);
                importer = AssetImporter.GetAtPath(path);
                importer.userData = Mark;
                EditorUtility.SetDirty(importer);
            }

            foreach (Object each in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (each is Mesh had && had != store)
                {
                    _kept[had.name] = had;
                }
            }

            return store;
        }

        /// <summary>Changes when the stonework is started afresh: anything keeping one of its shapes must then be made again.</summary>
        internal static string Mark => StoneworkFiles + "/" + Edition + "/" + PlaceSurfaces.Sheet;

        /// <summary>Before a build: nothing has been asked for yet.</summary>
        public static void Begin()
        {
            _used.Clear();
            _kept = null;
            _stores = null;
            _materials = null;
        }

        /// <summary>
        /// Counts the shapes held by something made in an earlier build as still used, so that <see cref="End"/> doesn't drop
        /// them (0.19.7: six people of the hub lost their tools that way). False if any are already gone.
        /// </summary>
        public static bool Still(GameObject made)
        {
            bool whole = true;
            foreach (MeshFilter each in made.GetComponentsInChildren<MeshFilter>(true))
            {
                if (each.sharedMesh == null)
                {
                    whole = false;
                }
                else
                {
                    _used.Add(each.sharedMesh.name);
                }
            }

            return whole;
        }

        /// <summary>After a build: drops stonework no room uses any more.</summary>
        public static void End()
        {
            long triangles = 0;
            int dropped = 0;
            foreach (KeyValuePair<string, Mesh> each in new Dictionary<string, Mesh>(_kept ?? new Dictionary<string, Mesh>()))
            {
                if (!_used.Contains(each.Key))
                {
                    Object.DestroyImmediate(each.Value, true);
                    _kept.Remove(each.Key);
                    dropped++;
                    continue;
                }

                triangles += each.Value.triangles.Length / 3;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"DEEPFALL: stonework: {_kept?.Count ?? 0} carved shapes, {triangles} triangles, {dropped} dropped.");
        }

        // ------------------------------------------------------------ Stone

        private static readonly float[] Rows = { 0.46f, 0.36f, 0.42f, 0.33f, 0.45f, 0.38f, 0.41f, 0.35f };

        /// <summary>Where courses start, from the floor up, the same for every wall of a place.</summary>
        private static IEnumerable<(float from, float to, int row)> Courses(float bottom, float top, int style)
        {
            // Below the floor the same courses go on down.
            float round = 0f;
            for (int i = 0; i < Rows.Length; i++)
            {
                round += style == 1 ? 0.5f : Rows[i] * (style == 2 ? 1.15f : 1f);
            }

            int down = bottom < 0f ? Mathf.CeilToInt(-bottom / round) : 0;
            float y = -down * round;
            for (int row = -down * Rows.Length; y < top - 0.001f; row++)
            {
                float next = y + (style == 1 ? 0.5f : Rows[row & 7] * (style == 2 ? 1.15f : 1f));
                float from = Mathf.Max(y, bottom), to = Mathf.Min(next, top);
                if (top - to < 0.14f)
                {
                    to = top;
                }

                if (to - from > 0.001f && next > bottom + 0.001f)
                {
                    yield return (from, to, row);
                }

                y = to >= top ? top : next;
            }
        }

        private static void Masonry(PlaceShape shape, PlaceSurface surface, Vector3 size, float bottom, Sides seen, int style)
        {
            Vector3 h = size * 0.5f;
            if (size.y < 0.9f || size.y < 1.3f && Mathf.Max(size.x, size.z) < 1.3f)
            {
                Slabs(shape, surface, size, seen, style);
                return;
            }

            Matrix4x4 space = shape.Space;
            foreach ((Sides side, Vector3 way, float wide, float deep) in new[]
            {
                (Sides.Left, Vector3.left, size.z, h.x), (Sides.Right, Vector3.right, size.z, h.x), (Sides.Back, Vector3.back, size.x, h.z), (Sides.Front, Vector3.forward, size.x, h.z),
            })
            {
                if ((seen & side) == 0)
                {
                    continue;
                }

                shape.Space = space * Matrix4x4.TRS(way * deep - Vector3.up * (h.y + bottom), Quaternion.LookRotation(way), Vector3.one);
                // Where two faces meet at a corner, one stands a hair behind the other: never two surfaces in one place.
                Courses(shape, surface, wide, bottom, bottom + size.y, style, side == Sides.Left || side == Sides.Right ? -0.004f : 0.004f);
            }

            shape.Space = space;
            foreach (Sides flat in new[] { Sides.Up, Sides.Down })
            {
                if ((seen & flat) != 0)
                {
                    shape.Space = space * Matrix4x4.TRS(Vector3.up * (flat == Sides.Up ? h.y : -h.y), Quaternion.Euler(flat == Sides.Up ? 0f : 180f, 0f, 0f), Vector3.one);
                    Flags(shape, surface, size.x, size.z, 0.55f, 0.9f, 0f);
                }
            }

            shape.Space = space;
        }

        /// <summary>One face of a wall, from <paramref name="bottom"/> to <paramref name="top"/>, looking along +z.</summary>
        private static void Courses(PlaceShape shape, PlaceSurface surface, float wide, float bottom, float top, int style, float ends)
        {
            const float groove = 0.034f;
            float half = wide * 0.5f;
            if (wide < 0.5f)
            {
                // The side of a stair: its courses run on from one step to the next, with no joint between.
                foreach ((float from, float to, int row) in Courses(bottom, top, style))
                {
                    PlaceSurface of = (row & 7) == 2 ? PlaceSurface.DarkStone : surface;
                    float worn = Mathf.Min(groove, (to - from) * 0.3f);
                    shape.Another();
                    shape.Face(of, Vector3.forward, Vector3.right, new Vector3(-half, from + worn, 0f), new Vector3(half, from + worn, 0f), new Vector3(half, to - worn, 0f), new Vector3(-half, to - worn, 0f));
                    shape.Face(of, new Vector3(0f, -1f, 1f), Vector3.right, new Vector3(-half, from, -worn), new Vector3(half, from, -worn), new Vector3(half, from + worn, 0f), new Vector3(-half, from + worn, 0f));
                    shape.Face(of, new Vector3(0f, 1f, 1f), Vector3.right, new Vector3(-half, to - worn, 0f), new Vector3(half, to - worn, 0f), new Vector3(half, to, -worn), new Vector3(-half, to, -worn));
                }

                return;
            }

            shape.Another();
            // The mortar stops short of the ends and the top, or it would show past their worn edges.
            const float shy = 0.02f;
            shape.Face(PlaceSurface.Mortar, Vector3.forward, Vector3.right, new Vector3(-half + shy, bottom, -0.02f), new Vector3(half - shy, bottom, -0.02f), new Vector3(half - shy, top - shy, -0.02f), new Vector3(-half + shy, top - shy, -0.02f));
            bool plain = surface == PlaceSurface.Stone;
            foreach ((float from, float to, int row) in Courses(bottom, top, style))
            {
                // A footing of larger dressed stone, and a band of it at head height.
                bool band = plain && (row == 0 || style != 2 && row == 7 || style == 1 && row == 5);
                float x = -half, least = style == 1 ? 0.8f : style == 2 ? 0.34f : 0.42f, most = style == 1 ? 1.25f : style == 2 ? 1.05f : 0.98f;
                if (band)
                {
                    least = 0.85f;
                    most = 1.35f;
                }

                bool first = true;
                while (x < half - 0.001f)
                {
                    float step = shape.Between(least, most) * (first && (row & 1) == 1 ? 0.6f : 1f), next = x + step;
                    if (half - next < least * 0.6f)
                    {
                        next = half;
                    }

                    bool edge = first || next >= half;
                    float roll = shape.Between(0f, 1f), rough = style == 1 ? 0.006f : style == 2 ? 0.03f : 0.016f;
                    float stands = band ? 0.03f + (edge ? ends : 0f) : edge ? ends : roll < 0.06f ? -0.045f : shape.Between(-0.004f, style == 1 ? 0.004f : style == 2 ? 0.03f : 0.016f);
                    PlaceSurface of = band ? PlaceSurface.Trim : plain && roll > 0.84f ? PlaceSurface.DarkStone : surface;
                    // Now and then one has fallen out, and the mortar behind shows.
                    if (stands > -0.02f)
                    {
                        var stone = new Vector3(next - x, to - from, 0.2f);
                        // At the ends and the top, stones keep to the line, so that walls meet.
                        shape.Block(of, new Vector3((x + next) * 0.5f, (from + to) * 0.5f, stands - 0.1f), stone, groove, edge || band ? 0f : rough * 0.5f, sides: Sides.Front);
                    }

                    x = next;
                    first = false;
                }
            }
        }

        /// <summary>Low, long stone: kerbs, steps, ledges and altars, cut in pieces along their length.</summary>
        private static void Slabs(PlaceShape shape, PlaceSurface surface, Vector3 size, Sides seen, int style, float raised = 0f)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(size.x / 1.15f)), nz = Mathf.Max(1, Mathf.RoundToInt(size.z / 1.15f));
            float x = -size.x * 0.5f;
            for (int i = 0; i < nx; i++)
            {
                float nextX = i == nx - 1 ? size.x * 0.5f : -size.x * 0.5f + size.x * (i + 1 + shape.Between(-0.14f, 0.14f)) / nx, z = -size.z * 0.5f;
                for (int k = 0; k < nz; k++)
                {
                    float nextZ = k == nz - 1 ? size.z * 0.5f : -size.z * 0.5f + size.z * (k + 1 + shape.Between(-0.14f, 0.14f)) / nz;
                    Sides cut = seen;
                    cut &= i > 0 ? ~Sides.Left : Sides.All;
                    cut &= i < nx - 1 ? ~Sides.Right : Sides.All;
                    cut &= k > 0 ? ~Sides.Back : Sides.All;
                    cut &= k < nz - 1 ? ~Sides.Front : Sides.All;
                    PlaceSurface of = surface == PlaceSurface.Stone && size.y < 0.6f ? PlaceSurface.Trim : surface;
                    shape.Block(of, new Vector3((x + nextX) * 0.5f, raised, (z + nextZ) * 0.5f), new Vector3(nextX - x, size.y, nextZ - z), Mathf.Min(0.024f, size.y * 0.25f), 0f, sides: cut);
                    z = nextZ;
                }

                x = nextX;
            }
        }

        /// <summary>A floor: flagstones on top, a cut edge where its sides can be seen.</summary>
        private static void Paving(PlaceShape shape, PlaceSurface surface, Vector3 size, Sides seen, int style)
        {
            Vector3 h = size * 0.5f;
            Matrix4x4 space = shape.Space;
            shape.Space = space * Matrix4x4.Translate(Vector3.up * h.y);
            Flags(shape, surface, size.x, size.z, style == 1 ? 0.95f : 0.72f, style == 1 ? 1.05f : 1.35f, style == 1 ? 0.002f : 0.007f);
            shape.Space = space;
            // Up to the worn edges of the flagstones, so that nobody sees in under them.
            Slabs(shape, PlaceSurface.Trim, new Vector3(size.x, size.y - 0.016f, size.z), seen & ~Sides.Up, style, -0.008f);
        }

        /// <summary>Flagstones over a rectangle, looking up, their tops at zero.</summary>
        private static void Flags(PlaceShape shape, PlaceSurface surface, float wide, float deep, float least, float most, float uneven)
        {
            float hx = wide * 0.5f, hz = deep * 0.5f, z = -hz;
            shape.Another();
            shape.Face(PlaceSurface.Mortar, Vector3.up, Vector3.right, new Vector3(-hx + 0.02f, -0.016f, -hz + 0.02f), new Vector3(hx - 0.02f, -0.016f, -hz + 0.02f), new Vector3(hx - 0.02f, -0.016f, hz - 0.02f), new Vector3(-hx + 0.02f, -0.016f, hz - 0.02f));
            while (z < hz - 0.001f)
            {
                float nextZ = z + shape.Between(least, (least + most) * 0.5f), x = -hx;
                if (hz - nextZ < least * 0.6f)
                {
                    nextZ = hz;
                }

                bool first = true;
                while (x < hx - 0.001f)
                {
                    float nextX = x + shape.Between(least, most) * (first ? shape.Between(0.5f, 1f) : 1f);
                    if (hx - nextX < least * 0.6f)
                    {
                        nextX = hx;
                    }

                    float sunk = shape.Between(0f, uneven);
                    var middle = new Vector3((x + nextX) * 0.5f, -sunk - 0.05f, (z + nextZ) * 0.5f);
                    PlaceSurface of = surface == PlaceSurface.Flag && shape.Chance(0.12f) ? PlaceSurface.DarkStone : surface;
                    shape.Block(of, middle, new Vector3(nextX - x, 0.1f, nextZ - z), 0.022f, 0f, Quaternion.identity, Sides.Up);
                    x = nextX;
                    first = false;
                }

                z = nextZ;
            }
        }

        /// <summary>
        /// Flagstones that have been walked on for centuries (0.14.8): light, dark and pale ones side by side, some split, some
        /// with a corner gone, a few sunk, and here and there one missing. For the hideout only: below, broken floor is a warning.
        /// </summary>
        private static void WornFlags(PlaceShape shape, float size)
        {
            float half = size * 0.5f, z = -half;
            const float bed = -0.02f;
            shape.Another();
            shape.Face(PlaceSurface.Mortar, Vector3.up, Vector3.right, new Vector3(-half, bed, -half), new Vector3(half, bed, -half), new Vector3(half, bed, half), new Vector3(-half, bed, half));
            while (z < half - 0.001f)
            {
                float nextZ = z + shape.Between(0.62f, 1.02f), x = -half;
                nextZ = half - nextZ < 0.5f ? half : nextZ;
                while (x < half - 0.001f)
                {
                    float nextX = x + shape.Between(0.55f, 1.35f);
                    nextX = half - nextX < 0.45f ? half : nextX;
                    float roll = shape.Between(0f, 1f), top = -shape.Between(0f, 0.007f) - (shape.Chance(0.12f) ? 0.005f : 0f);
                    PlaceSurface of = roll < 0.36f ? PlaceSurface.Flag : roll < 0.62f ? PlaceSurface.DarkStone : roll < 0.89f ? PlaceSurface.Stone : PlaceSurface.Trim;
                    var ring = new[] { new Vector2(x, z), new Vector2(x, nextZ), new Vector2(nextX, nextZ), new Vector2(nextX, z) };
                    var middle = new Vector2((x + nextX) * 0.5f, (z + nextZ) * 0.5f);
                    float fate = shape.Between(0f, 1f);
                    void Bits(Vector2 at, float spread, int count)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            float big = shape.Between(0.02f, 0.055f);
                            var where = new Vector2(Mathf.Clamp(at.x + shape.Between(-spread, spread), x + 0.06f, nextX - 0.06f), Mathf.Clamp(at.y + shape.Between(-spread, spread), z + 0.06f, nextZ - 0.06f));
                            shape.Lump(shape.Chance(0.3f) ? PlaceSurface.Moss : of, new Vector3(where.x, bed + 0.002f, where.y), new Vector3(big, big * 0.4f, big * 0.8f), 0.25f, null, 5, 3);
                        }
                    }

                    if (fate < 0.04f)
                    {
                        // Gone, but for a corner.
                        Bits(middle, 0.3f, 9);
                        Flagstone(shape, of, Half(ring, middle + new Vector2(0.12f, 0.1f), new Vector2(1f, 0.8f), 0f), top);
                    }
                    else if (fate < 0.17f)
                    {
                        // A corner gone.
                        Vector2 corner = ring[(int)shape.Between(0f, 3.99f)], way = (middle - corner).normalized;
                        way = new Vector2(way.x + shape.Between(-0.3f, 0.3f), way.y + shape.Between(-0.3f, 0.3f));
                        Vector2 from = Vector2.Lerp(corner, middle, shape.Between(0.28f, 0.5f));
                        Flagstone(shape, of, Half(ring, from, way, 0f), top);
                        Bits(Vector2.Lerp(corner, from, 0.6f), 0.08f, 3);
                    }
                    else if (fate < 0.37f)
                    {
                        // Split, and perhaps split again.
                        float turn = shape.Between(0f, Mathf.PI);
                        var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                        Vector2 at = middle + new Vector2(shape.Between(-0.1f, 0.1f), shape.Between(-0.1f, 0.1f));
                        Vector2[] one = Half(ring, at, way, 0.004f), two = Half(ring, at, -way, 0.004f);
                        Flagstone(shape, of, one, top);
                        if (shape.Chance(0.5f))
                        {
                            Vector2 mid = Vector2.zero;
                            foreach (Vector2 p in two)
                            {
                                mid += p / two.Length;
                            }

                            var across = new Vector2(-way.y + shape.Between(-0.4f, 0.4f), way.x + shape.Between(-0.4f, 0.4f));
                            Flagstone(shape, of, Half(two, mid, across, 0.004f), top - 0.003f);
                            Flagstone(shape, of, Half(two, mid, -across, 0.004f), top - 0.006f);
                        }
                        else
                        {
                            Flagstone(shape, of, two, top - 0.004f);
                        }
                    }
                    else
                    {
                        Flagstone(shape, of, ring, top);
                    }

                    if (shape.Chance(0.16f))
                    {
                        // Moss in the joint.
                        shape.Lump(PlaceSurface.Moss, new Vector3(Mathf.Min(nextX, half - 0.12f), -0.008f, Mathf.Lerp(z, nextZ, shape.Between(0.25f, 0.75f))), new Vector3(shape.Between(0.02f, 0.045f), 0.011f, shape.Between(0.07f, 0.16f)), 0.3f, null, 6, 3);
                    }

                    x = nextX;
                }

                z = nextZ;
            }
        }

        /// <summary>What is left of a flat shape on the side of a line that a way points to, less a gap.</summary>
        private static Vector2[] Half(Vector2[] ring, Vector2 at, Vector2 way, float gap)
        {
            way /= Mathf.Max(way.magnitude, 1e-4f);
            var kept = new List<Vector2>();
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                float da = Vector2.Dot(a - at, way) - gap, db = Vector2.Dot(b - at, way) - gap;
                if (da >= 0f)
                {
                    kept.Add(a);
                }

                if (da >= 0f != db >= 0f)
                {
                    kept.Add(Vector2.Lerp(a, b, da / (da - db)));
                }
            }

            return kept.ToArray();
        }

        /// <summary>One slab of any outline, its rim worn round.</summary>
        private static void Flagstone(PlaceShape shape, PlaceSurface of, Vector2[] ring, float top)
        {
            if (ring.Length < 3)
            {
                return;
            }

            const float worn = 0.024f;
            Vector2 middle = Vector2.zero;
            foreach (Vector2 p in ring)
            {
                middle += p / ring.Length;
            }

            Vector3 In(Vector2 p)
            {
                Vector2 q = p + (middle - p) * Mathf.Min(0.45f, worn * 1.3f / Mathf.Max(0.02f, (middle - p).magnitude));
                return new Vector3(q.x, top, q.y);
            }

            shape.Another();
            shape.Face(of, Vector3.up, shape.Chance(0.5f) ? Vector3.right : Vector3.forward, System.Array.ConvertAll(ring, In));
            for (int i = 0; i < ring.Length; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Length];
                shape.Edge(of, Vector3.up, new Vector3(b.x - a.x, 0f, b.y - a.y), new Vector3(a.x, top - 0.02f, a.y), new Vector3(b.x, top - 0.02f, b.y), In(b), In(a));
            }
        }

        /// <summary>A pillar on a square foot, with a cut shaft and a spreading head.</summary>
        private static void Pillar(PlaceShape shape, Vector3 size, int style)
        {
            float half = Mathf.Min(size.x, size.z) * 0.5f, low = -size.y * 0.5f, high = size.y * 0.5f, foot = Mathf.Min(0.5f, size.y * 0.12f), head = Mathf.Min(0.7f, size.y * 0.16f);
            shape.Block(PlaceSurface.Trim, new Vector3(0f, low + foot * 0.3f, 0f), new Vector3(half * 2.2f, foot * 0.6f, half * 2.2f), 0.03f, 0.004f, sides: Sides.Standing);
            shape.Block(PlaceSurface.Trim, new Vector3(0f, low + foot * 0.8f, 0f), new Vector3(half * 2f, foot * 0.4f, half * 2f), 0.03f, 0f, sides: Sides.Standing);
            float shaft = half * 0.84f, y = low + foot, end = high - head;
            int drums = Mathf.Max(1, Mathf.RoundToInt((end - y) / 0.72f));
            for (int i = 0; i < drums; i++)
            {
                float a = Mathf.Lerp(y, end, i / (float)drums), b = Mathf.Lerp(y, end, (i + 1f) / drums), r = shaft / Mathf.Cos(Mathf.PI / 8f);
                r *= shape.Between(0.985f, 1.01f);
                shape.Turned(i % 3 == 1 ? PlaceSurface.Stone : PlaceSurface.Trim, 8, Vector3.zero, Quaternion.Euler(0f, 22.5f, 0f), (r - 0.025f, a), (r, a + 0.022f), (r, b - 0.022f), (r - 0.025f, b));
            }

            if (style != 2)
            {
                shape.Turned(PlaceSurface.Iron, 8, Vector3.zero, Quaternion.Euler(0f, 22.5f, 0f), (shaft * 1.08f, end - 0.16f), (shaft * 1.13f, end - 0.15f), (shaft * 1.13f, end - 0.07f), (shaft * 1.08f, end - 0.06f));
            }

            shape.Block(PlaceSurface.Trim, new Vector3(0f, end + head * 0.25f, 0f), new Vector3(half * 1.75f, head * 0.5f, half * 1.75f), 0.03f, 0f, top: new Vector3(1.28f, 1f, 1.28f));
            shape.Block(PlaceSurface.Stone, new Vector3(0f, end + head * 0.75f, 0f), new Vector3(half * 2.4f, head * 0.5f, half * 2.4f), 0.03f, 0.004f);
        }

        /// <summary>
        /// Vaults under a ceiling, one to each twelve-metre square: cut ribs from the corners to a boss in the middle, and
        /// courses of stone between. At the walls and the middle they are as high as the room; they drop only in the corners.
        /// </summary>
        private static void Vault(PlaceShape shape, Vector3 size, int style)
        {
            const float cell = RoomTemplate.CellSize, half = cell * 0.5f;
            float drop = style == 1 ? 1.35f : 1.05f, under = -size.y * 0.5f;
            Matrix4x4 space = shape.Space;
            int wide = Mathf.Max(1, Mathf.RoundToInt(size.x / cell)), deep = Mathf.Max(1, Mathf.RoundToInt(size.z / cell));

            // How far below the ceiling the vault is, at a distance from its middle line.
            float Down(float d)
            {
                float s = Mathf.Clamp01(Mathf.Abs(d) / half);
                return style == 1 ? drop * s * s * 0.35f + drop * 0.65f * Mathf.Pow(s, 1.25f) : drop * (1f - Mathf.Sqrt(1f - s * s * 0.96f)) / 0.8f;
            }

            for (int cx = 0; cx < wide; cx++)
            {
                for (int cz = 0; cz < deep; cz++)
                {
                    var middle = new Vector3((cx + 0.5f) * cell - size.x * 0.5f, under, (cz + 0.5f) * cell - size.z * 0.5f);
                    // Behind the stones, so that no gap between two courses shows the dark outside.
                    shape.Space = space * Matrix4x4.Translate(middle);
                    shape.Face(PlaceSurface.Mortar, Vector3.down, Vector3.right, new Vector3(-half, 0.03f, -half), new Vector3(half, 0.03f, -half), new Vector3(half, 0.03f, half), new Vector3(-half, 0.03f, half));
                    for (int web = 0; web < 4; web++)
                    {
                        shape.Space = space * Matrix4x4.TRS(middle, Quaternion.Euler(0f, web * 90f, 0f), Vector3.one);
                        const int strips = 9;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            for (int i = 0; i < strips; i++)
                            {
                                // A course runs out from the diagonal to the wall, at one height all along.
                                float a = half * i / strips, b = half * (i + 1) / strips, z = a;
                                while (z < half - 0.01f)
                                {
                                    float next = z + shape.Between(0.9f, 1.7f);
                                    next = half - next < 0.6f ? half : next;
                                    float ya = -Down(a), yb = -Down(b), lift = shape.Between(0f, 0.022f);
                                    shape.Another();
                                    bool start = z <= a + 0.001f;
                                    shape.Face(shape.Chance(0.2f) ? PlaceSurface.DarkStone : PlaceSurface.Stone, Vector3.down, Vector3.forward,
                                        new Vector3(side * a, ya + lift, z), new Vector3(side * b, yb + lift, start ? Mathf.Max(z, b) : z), new Vector3(side * b, yb + lift, Mathf.Max(next, start ? b : 0f)), new Vector3(side * a, ya + lift, next));
                                    z = next;
                                }
                            }
                        }

                        // The rib up the diagonal.
                        const int stones = 9;
                        for (int i = 0; i < stones; i++)
                        {
                            float a = Mathf.Lerp(half - 0.02f, 0.25f, i / (float)stones), b = Mathf.Lerp(half - 0.02f, 0.25f, (i + 1f) / stones);
                            shape.Beam(PlaceSurface.Trim, new Vector3(a, -Down(a) - 0.06f, a), new Vector3(b, -Down(b) - 0.06f, b), 0.3f, 0.26f, 0.03f);
                        }
                    }

                    shape.Space = space * Matrix4x4.Translate(middle);
                    shape.Turned(PlaceSurface.Trim, 8, Vector3.zero, (0.02f, -0.34f), (0.2f, -0.32f), (0.42f, -0.2f), (0.44f, -0.02f));
                }
            }

            shape.Space = space;
        }

        // ------------------------------------------------------------ Timber

        /// <summary>A beam, or a panel made of planks.</summary>
        private static void Planks(PlaceShape shape, PlaceSurface surface, Vector3 size, Sides seen)
        {
            int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2, a = (thin + 1) % 3, b = (thin + 2) % 3;
            int along = size[a] >= size[b] ? a : b, across = along == a ? b : a;
            float worn = Mathf.Min(0.012f, size[thin] * 0.2f);
            int count = size[across] < 0.34f ? 1 : Mathf.Max(2, Mathf.RoundToInt(size[across] / 0.24f));
            for (int i = 0; i < count; i++)
            {
                Vector3 middle = Vector3.zero, plank = size;
                plank[across] = size[across] / count;
                middle[across] = (i + 0.5f) * plank[across] - size[across] * 0.5f;
                Sides cut = seen;
                cut &= i > 0 ? ~(Sides)(1 << across * 2) : Sides.All;
                cut &= i < count - 1 ? ~(Sides)(2 << across * 2) : Sides.All;
                // Each plank a hair thicker or thinner than the next.
                plank[thin] *= count > 1 ? shape.Between(0.93f, 1f) : 1f;
                // One in a few comes from a darker tree, and their ends were never sawn level.
                PlaceSurface of = count > 2 && surface == PlaceSurface.Timber && shape.Chance(0.28f) ? PlaceSurface.DarkTimber : surface;
                if (count > 2 && along == 1 && (seen & Sides.Up) != 0)
                {
                    float shy = shape.Between(0f, Mathf.Min(0.035f, size.y * 0.04f));
                    plank.y -= shy;
                    middle.y -= shy * 0.5f;
                }

                shape.Block(of, middle, plank, worn, 0f, sides: cut);
                if (count > 1 && size[along] > 0.7f && plank[across] > 0.1f)
                {
                    // Nailed down near each end, where it can be seen.
                    foreach (bool front in new[] { false, true })
                    {
                        if ((seen & (Sides)((front ? 2 : 1) << thin * 2)) == 0)
                        {
                            continue;
                        }

                        Vector3 way = Vector3.zero;
                        way[thin] = front ? 1f : -1f;
                        foreach (float end in new[] { -1f, 1f })
                        {
                            Vector3 at = middle + way * plank[thin] * 0.5f;
                            at[along] += end * (plank[along] * 0.5f - 0.09f);
                            at[across] += shape.Between(-0.03f, 0.03f);
                            shape.Turned(PlaceSurface.Iron, 4, at, Quaternion.FromToRotation(Vector3.up, way), (0.013f, 0f), (0f, 0.008f));
                        }
                    }
                }
            }
        }
    }
}
