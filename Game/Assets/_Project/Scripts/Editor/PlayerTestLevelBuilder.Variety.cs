using System;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Traps;
using Deepfall.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>What the seed can vary (0.8.5): furniture against the walls, loose dangers, and sorts of Hollow and Brigand.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>The most room an arrangement may take: along the wall, up, and out from it.</summary>
        internal static readonly Vector3 SetPieceRoom = new Vector3(1.9f, 2.4f, 1f);

        // ---------------------------------------------------------------- Where things may stand

        /// <summary>
        /// Finds the places in a finished room for furniture and loose dangers: clear of doorways, other markers, props and
        /// anything solid, on level ground, and with room to walk past.
        /// </summary>
        private static void MarkVariety(GameObject root, Transform interior, Dressing dressing, RoomCategory category, int width, int depth, IEnumerable<RoomTemplate.Doorway> doorways)
        {
            if (category == RoomCategory.Boss || category == RoomCategory.Elite)
            {
                return;
            }

            Physics.SyncTransforms();
            var taken = new List<Vector3>();
            foreach (RoomMarker marker in root.GetComponentsInChildren<RoomMarker>())
            {
                taken.Add(marker.transform.position);
            }

            foreach (Dressing.Placement placed in dressing.Placements)
            {
                // Walls, floors and what hangs on walls don't stand in the way.
                if ((placed.key.StartsWith("Furniture/") && !placed.key.Contains("Banner")) || placed.key.StartsWith("Clutter/") || placed.key.StartsWith("Lamps/Candlestick"))
                {
                    taken.Add(placed.position);
                }
            }

            var doors = new List<Vector3>();
            foreach (RoomTemplate.Doorway doorway in doorways)
            {
                doors.Add(RoomTemplate.DoorwayCentre(doorway.socket));
            }

            foreach (SocketInfo edge in RoomBlueprint.AllEdgeSockets(width, depth))
            {
                Vector3 middle = RoomTemplate.DoorwayCentre(edge);
                Vector3 across = RoomTemplate.DoorwayAcross(edge.side);
                Vector2Int outward = edge.side.Offset();
                Vector3 inward = -new Vector3(outward.x, 0f, outward.y);
                foreach (float along in new[] { -4.4f, 0f, 4.4f })
                {
                    Vector3 spot = middle + across * along + inward * 0.55f;
                    Quaternion facing = Quaternion.LookRotation(inward);
                    bool clear = Far(spot, taken, 1.9f) && Far(spot, doors, 2.7f) &&
                        // Where it stands, and two metres of floor to walk past.
                        Empty(root, spot + inward * 0.55f + Vector3.up * 1.25f, new Vector3(1f, 1.15f, 0.5f), facing) &&
                        Empty(root, spot + inward * 2.05f + Vector3.up * 1.1f, new Vector3(1f, 1f, 1f), facing) &&
                        Level(root, spot + inward * 0.5f, across, 0.9f) && Level(root, spot + inward * 2.8f, across, 0.9f);
                    if (clear)
                    {
                        Marker(interior, MarkerKind.Decor, spot, facing.eulerAngles.y);
                        taken.Add(spot);
                    }
                }
            }

            if (category != RoomCategory.Combat && category != RoomCategory.Corridor)
            {
                return;
            }

            // Everywhere a trap would fit, then a few of them as far from each other as they go (0.17.5).
            var fits = new List<Vector3>();
            for (float x = 3f; x <= width * Cell - 3f; x += 1.5f)
            {
                for (float z = 3f; z <= depth * Cell - 3f; z += 1.5f)
                {
                    var spot = new Vector3(x, 0f, z);
                    if (Far(spot, taken, 2.7f) && Far(spot, doors, 3.2f) &&
                        Empty(root, spot + Vector3.up * 1.2f, new Vector3(1.9f, 1.1f, 1.9f), Quaternion.identity) &&
                        Level(root, spot + Vector3.forward * 1.7f, Vector3.right, 1.7f) && Level(root, spot - Vector3.forward * 1.7f, Vector3.right, 1.7f))
                    {
                        fits.Add(spot);
                    }
                }
            }

            foreach (Vector3 spot in DungeonVariety.SpreadOut(fits, 6, 5f))
            {
                Marker(interior, MarkerKind.Hazard, spot, 0f);
                taken.Add(spot);
            }
        }

        private static bool Far(Vector3 spot, List<Vector3> from, float distance)
        {
            foreach (Vector3 other in from)
            {
                if (Mathf.Abs(other.y - spot.y) < 2f && new Vector2(other.x - spot.x, other.z - spot.z).magnitude < distance)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool Empty(GameObject root, Vector3 centre, Vector3 half, Quaternion turn)
        {
            foreach (Collider thing in Physics.OverlapBox(centre, half, turn, ~0, QueryTriggerInteraction.Collide))
            {
                if (thing.transform.IsChildOf(root.transform))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Solid floor at ground level here and to both sides.</summary>
        private static bool Level(GameObject root, Vector3 spot, Vector3 across, float half)
        {
            for (int side = -1; side <= 1; side++)
            {
                if (!Physics.Raycast(spot + across * (half * side) + Vector3.up, Vector3.down, out RaycastHit hit, 1.1f, ~0, QueryTriggerInteraction.Ignore) ||
                    !hit.collider.transform.IsChildOf(root.transform) || Mathf.Abs(hit.point.y) > 0.03f)
                {
                    return false;
                }
            }

            return true;
        }

        // ---------------------------------------------------------------- Furniture

        private static Object[] BuildSetPieces(LevelMaterials m)
        {
            EnsureFolder(Root + "/Prefabs", "SetPieces");
            return new Object[]
            {
                Arrange("Bookcase", RoomTheme.Library, m, new Vector3(1.5f, 1.9f, 0.5f), "Furniture/Shelf", s => s.Stock("Furniture/Shelf",
                    "Clutter/Book_Big_Brown", "Clutter/Book_Red", "Clutter/Scroll_Small", "Clutter/Book_Green", "Clutter/Book_Big_DeepRed", "Clutter/Book_Small_Brown", "Clutter/Book_Brown")),
                Arrange("WritingDesk", RoomTheme.Library, m, new Vector3(1.5f, 0.85f, 0.7f), "Furniture/Desk", s => s.On("Clutter/Book_Open", 0f).On("Clutter/Inkwell", 0.32f).On("Lamps/Candlestick_Small", -0.34f)),
                Arrange("WeaponRack", RoomTheme.Armoury, m, new Vector3(1.6f, 1.6f, 0.5f), "Furniture/WeaponRack_Big", s => s.Hang("Clutter/Shield", 0f).Hang("Clutter/Spear", -0.32f).Hang("Clutter/Sword", 0.32f)),
                Arrange("Whetting", RoomTheme.Armoury, m, new Vector3(1.4f, 0.5f, 0.45f), "Furniture/Bench", s => s.On("Clutter/Shield", -0.2f).On("Clutter/Mug", 0.3f)),
                Arrange("LaidTable", RoomTheme.Kitchen, m, new Vector3(1.4f, 0.8f, 0.8f), "Furniture/Table_Small", s => s.On("Clutter/Plate", 0.05f).On("Clutter/Bread_Half", -0.3f).On("Clutter/Mug", 0.36f)),
                Arrange("Cauldron", RoomTheme.Kitchen, m, new Vector3(0.9f, 1f, 0.9f), "Clutter/Cauldron_Empty", s => s.Beside("Clutter/Bucket")),
                Arrange("Jars", RoomTheme.Stores, m, new Vector3(0.6f, 0.8f, 0.6f), "Clutter/Amphora", s => s.Beside("Clutter/Jar_Big").Beside("Clutter/Bag")),
                Arrange("Firewood", RoomTheme.Stores, m, new Vector3(1.2f, 0.7f, 0.6f), "Clutter/FirewoodStack", s => s.Beside("Clutter/Bucket")),
                Arrange("SkullShrine", RoomTheme.Crypt, m, new Vector3(0.6f, 0.5f, 0.6f), "Furniture/Stool_square", s => s.On("Clutter/Skull", 0f).Beside("Lamps/Candlestick").Beside("Clutter/Bone")),
                Arrange("BoneHeap", RoomTheme.Crypt, m, new Vector3(0.4f, 0.3f, 0.4f), "Clutter/Skull", s => s.Beside("Clutter/Bone").Beside("Clutter/Skull").Beside("Clutter/Bone"), solid: false),
                Arrange("CampSeat", RoomTheme.Camp, m, new Vector3(1.4f, 0.5f, 0.45f), "Furniture/Bench", s => s.On("Clutter/Bottle", 0.35f).On("Clutter/Drinkinghorn", -0.2f)),
                Arrange("CampStool", RoomTheme.Camp, m, new Vector3(0.5f, 0.5f, 0.5f), "Furniture/Stool_round", s => s.On("Clutter/Goblet", 0f).Beside("Clutter/Firewood").Beside("Clutter/Bag")),
            };
        }

        /// <summary>One arrangement being put together: a main piece against the wall, with things on it or beside it.</summary>
        private sealed class Arrangement
        {
            public Dressing Dressing;
            public Vector3 Main;
            /// <summary>How high things stand on it: a seat or a table top, not the top of a backrest.</summary>
            public float Top;
            private float _left, _right;

            /// <summary>Stands a piece with its base at a height and its middle at a point, turned and shrunk to fit. Returns its size.</summary>
            public Vector3 Put(string key, float x, float bottom, float yaw, Vector3 most, Vector3 fallback, Func<Vector3, float> z)
            {
                Bounds bounds = TurnedBounds(key, yaw, fallback);
                float scale = Mathf.Min(1f, most.x / bounds.size.x, most.y / bounds.size.y, most.z / bounds.size.z);
                Vector3 size = bounds.size * scale;
                Piece(Dressing, key, new Vector3(x - bounds.center.x * scale, bottom - bounds.min.y * scale, z(size) - bounds.center.z * scale), yaw, Vector3.one * scale);
                return size;
            }

            public Arrangement On(string key, float along)
            {
                Put(key, along * Main.x, Top, along * 60f, new Vector3(Main.x, 0.7f, Main.z), Vector3.one * 0.2f, _ => 0.02f + Main.z * 0.5f);
                return this;
            }

            /// <summary>Fills its shelves with things, leaving gaps.</summary>
            public Arrangement Stock(string shelf, params string[] things)
            {
                List<float> boards = Boards(shelf);
                int next = 0;
                for (int b = 0; b < boards.Count; b++)
                {
                    float bottom = boards[b] * Main.y;
                    float headroom = ((b + 1 < boards.Count ? boards[b + 1] : 1f) * Main.y - bottom) * 0.8f;
                    float x = -Main.x * 0.4f;
                    for (int i = 0; i < 5 && headroom > 0.08f; i++)
                    {
                        string key = things[next++ % things.Length];
                        float width = TurnedBounds(key, 0f, Vector3.one * 0.15f).size.x;
                        width = Mathf.Min(width, 0.34f);
                        if (x + width > Main.x * 0.42f)
                        {
                            break;
                        }

                        Put(key, x + width * 0.5f, bottom, 0f, new Vector3(width, headroom, Main.z * 0.8f), Vector3.one * 0.15f, _ => 0.02f + Main.z * 0.5f);
                        x += width + (next % 3 == 0 ? 0.16f : 0.03f);
                    }
                }

                return this;
            }

            /// <summary>Stands or hangs something against its front, if it is made upright.</summary>
            public Arrangement Hang(string key, float along)
            {
                Vector3 size = TurnedBounds(key, 0f, new Vector3(0.1f, 1f, 0.1f)).size;
                if (size.y > size.z && size.y >= size.x * 0.8f)
                {
                    float bottom = size.y > Main.y * 0.7f ? 0f : Main.y * 0.4f;
                    Put(key, along * Main.x, bottom, 0f, new Vector3(0.7f, 1.8f, 0.3f), Vector3.one * 0.3f, s => 0.02f + Main.z * 0.68f + s.z * 0.5f);
                }

                return this;
            }

            /// <summary>On the floor next to it, taking turns to the right and the left, if there is space left.</summary>
            public Arrangement Beside(string key)
            {
                bool right = _right <= _left;
                float used = right ? _right : _left;
                float room = SetPieceRoom.x * 0.5f - Main.x * 0.5f - used - 0.04f;
                if (room < 0.12f)
                {
                    return this;
                }

                float yaw = right ? 25f : -40f;
                Bounds bounds = TurnedBounds(key, yaw, Vector3.one * 0.3f);
                float width = Mathf.Min(room, bounds.size.x);
                float x = (Main.x * 0.5f + used + 0.04f + width * 0.5f) * (right ? 1f : -1f);
                Vector3 size = Put(key, x, 0f, yaw, new Vector3(room, 1.8f, 0.8f), Vector3.one * 0.3f, s => 0.06f + s.z * 0.5f);
                if (right)
                {
                    _right += size.x + 0.04f;
                }
                else
                {
                    _left += size.x + 0.04f;
                }

                return this;
            }
        }

        private static SetPiece Arrange(string name, RoomTheme theme, LevelMaterials m, Vector3 fallback, string main, Action<Arrangement> more, bool solid = true)
        {
            var root = new GameObject(name);
            var arrangement = new Arrangement { Dressing = root.AddComponent<Dressing>() };
            arrangement.Main = arrangement.Put(main, 0f, 0f, 0f, SetPieceRoom, fallback, s => 0.02f + s.z * 0.5f);
            Vector3 size = arrangement.Main;
            List<float> boards = Boards(main, 1f);
            arrangement.Top = boards.Count > 0 ? boards[boards.Count - 1] * size.y : size.y;

            // The plain shape does the colliding, and is all there is without the art pack.
            GameObject box = Box("Block", root.transform, new Vector3(0f, size.y * 0.5f, 0.02f + size.z * 0.5f), size, Quaternion.identity, m.Wood);
            arrangement.Dressing.Hide(box.GetComponent<Renderer>());
            if (!solid)
            {
                NoCollider(box);
            }

            more?.Invoke(arrangement);
            root.AddComponent<SetPiece>().Configure(theme);
            GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/SetPieces/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<SetPiece>();
        }

        /// <summary>How high each board of a shelf is, from 0 at the floor to 1 at the top, read from the model's own faces.</summary>
        private static List<float> Boards(string key, float upTo = 0.93f)
        {
            var boards = new List<float>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath(key));
            if (prefab == null)
            {
                return boards;
            }

            Bounds whole = TurnedBounds(key, 0f, Vector3.one);
            const int Slices = 100;
            var area = new float[Slices + 1];
            GameObject piece = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            foreach (MeshFilter part in piece.GetComponentsInChildren<MeshFilter>())
            {
                Vector3[] points = part.sharedMesh.vertices;
                int[] corners = part.sharedMesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Vector3 a = part.transform.TransformPoint(points[corners[i]]);
                    Vector3 cross = Vector3.Cross(part.transform.TransformPoint(points[corners[i + 1]]) - a, part.transform.TransformPoint(points[corners[i + 2]]) - a);
                    if (cross.normalized.y > 0.95f)
                    {
                        area[Mathf.Clamp(Mathf.RoundToInt((a.y - whole.min.y) / whole.size.y * Slices), 0, Slices)] += cross.magnitude * 0.5f;
                    }
                }
            }

            Object.DestroyImmediate(piece);
            for (int i = 0; i <= Slices * upTo; i++)
            {
                if (area[i] > whole.size.x * whole.size.z * 0.3f && (boards.Count == 0 || i / (float)Slices - boards[boards.Count - 1] > 0.05f))
                {
                    boards.Add(i / (float)Slices);
                }
            }

            Debug.Log($"DEEPFALL: {key} has {boards.Count} boards, the highest at {(boards.Count > 0 ? boards[boards.Count - 1] : 0f):0.00} of its height.");
            return boards;
        }

        private static Bounds TurnedBounds(string key, float yaw, Vector3 fallback)
        {
            var bounds = new Bounds(Vector3.up * fallback.y * 0.5f, fallback);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath(key));
            if (prefab == null)
            {
                return bounds;
            }

            GameObject piece = Object.Instantiate(prefab, Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
            bool any = false;
            foreach (MeshRenderer part in piece.GetComponentsInChildren<MeshRenderer>())
            {
                if (any)
                {
                    bounds.Encapsulate(part.bounds);
                }
                else
                {
                    bounds = part.bounds;
                    any = true;
                }
            }

            Object.DestroyImmediate(piece);
            return bounds;
        }

        // ---------------------------------------------------------------- Loose dangers

        private static Object[] BuildHazards(LevelMaterials m)
        {
            var vent = new GameObject("FlameVent");
            NoCollider(Box("Rim", vent.transform, new Vector3(0f, 0.02f, 0f), new Vector3(1.7f, 0.04f, 1.7f), Quaternion.identity, m.Ash));
            for (int bar = -3; bar <= 3; bar++)
            {
                NoCollider(Box("Bar", vent.transform, new Vector3(bar * 0.22f, 0.05f, 0f), new Vector3(0.07f, 0.05f, 1.5f), Quaternion.identity, m.Metal));
            }

            Transform flames = Group("Flames", vent.transform);
            for (int i = 0; i < 9; i++)
            {
                float tall = 0.07f + 0.05f * ((i * 5) % 4) / 3f;
                var at = new Vector3((i % 3 - 1) * 0.46f, tall * 0.5f, (i / 3 - 1) * 0.46f);
                NoCollider(Box("Ember", flames, at, new Vector3(0.2f, tall, 0.2f), Quaternion.Euler(0f, i * 37f, 0f), m.VentFire));
            }

            m.VentFire.SetColor("_EmissionColor", new Color(2.6f, 0.85f, 0.12f));
            flames.gameObject.SetActive(false);
            Light glow = CreatePointLight("Glow", vent.transform, new Vector3(0f, 0.9f, 0f), 7f, 3f);
            glow.color = new Color(1f, 0.5f, 0.18f);
            vent.AddComponent<FlameVent>().Configure(flames, glow);

            var spikes = new GameObject("SpikePlate");
            SpikeArm(spikes.transform, "Floor", Vector3.zero, 0f, m);
            // Its bores are set into whichever wall is nearest, where it comes to lie.
            var darts = new GameObject("DartPlate");
            DartArm(darts.transform, "Floor", Vector3.zero, new Vector3(-3f, 1.1f, 0f), Vector3.right, m);
            return new Object[] { SaveHazard(vent), SaveHazard(spikes), SaveHazard(darts) };
        }

        private static GameObject SaveHazard(GameObject root)
        {
            GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------- Sorts of enemy

        /// <summary>In the order of <see cref="EnemyStrain"/>, after Plain.</summary>
        private static Object[] BuildStrains(LevelMaterials m)
        {
            EnemyDefinition hollow = LoadOrCreateEnemy("Hollow", ConfigureHollow);
            EnemyDefinition brigand = LoadOrCreateEnemy("Brigand", ConfigureBrigand);
            EnemyDefinition ravenous = Strain("RavenousHollow", hollow, d =>
            {
                d.displayName = "Ravenous Hollow";
                d.maxHealth = 55f;
                d.maxPoise = 0.7f;
                d.walkSpeed = 1.7f;
                d.chaseSpeed = 3.7f;        // faster than a walk, slower than a sprint
                d.noticeTime = 0.4f;
                d.attackCooldown = 0.5f;
                Attacks(d, 0.65f, 0.8f);
            });
            EnemyDefinition hulking = Strain("HulkingHollow", hollow, d =>
            {
                d.displayName = "Hulking Hollow";
                d.maxHealth = 180f;
                d.maxPoise = 2.3f;
                d.walkSpeed = 1.1f;
                d.chaseSpeed = 2.2f;
                d.staggerKnockback = 0.7f;
                Attacks(d, 1.35f, 1.15f);
            });
            EnemyDefinition drowned = Strain("DrownedHollow", hollow, d =>
            {
                d.displayName = "Drowned Hollow";
                d.maxHealth = 125f;
                d.maxPoise = 1.5f;
                d.chaseSpeed = 2.4f;
                d.sightRange = 9f;          // dull eyes, but it feels you come near
                d.closeAwarenessRange = 4.5f;
                d.loseInterestTime = 12f;
            });
            EnemyDefinition cutthroat = Strain("BrigandCutthroat", brigand, d =>
            {
                d.displayName = "Brigand Cutthroat";
                d.hasFirearm = false;
                d.idlePose = new Deepfall.Combat.WeaponPose(-12f, -30f, 0f, 0.2f, new Vector3(-0.024f, -0.4f, 0.211f), 0f);
                d.maxHealth = 70f;
                d.chaseSpeed = 3.9f;
                d.attackCooldown = 0.7f;
                Attacks(d, 1.1f, 0.85f);
                foreach (EnemyAttack attack in d.attacks)
                {
                    attack.bleedChance = 0.25f;
                }
            });
            return new Object[]
            {
                StrainPrefab(HollowPrefabPath, ravenous, Color.white, 1.66f, null),
                StrainPrefab(HollowPrefabPath, hulking, new Color(0.9f, 0.9f, 0.9f), 1.98f, null),
                StrainPrefab(HollowPrefabPath, drowned, new Color(0.62f, 0.98f, 1.24f), 1.8f, null),
                StrainPrefab(BrigandPrefabPath, cutthroat, Color.white, 1.8f, root =>
                {
                    // The long knife takes the pistol's place, and glints before a blow in place of the muzzle.
                    Transform hand = Find(root.transform, "Pistol").parent;
                    Find(root.transform, "Pistol").gameObject.SetActive(false);
                    Find(root.transform, "MuzzleGlint").gameObject.SetActive(false);
                    Transform blade = Find(hand, "Blade");
                    blade.GetComponent<MeshFilter>().sharedMesh = PaintedWeapons.Make()["LongKnife"];
                    var renderer = blade.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = PaintedSurfaces.Warning();
                    Assign(root.GetComponent<EnemyVisuals>(), "warningRenderers", new Object[] { renderer });
                }),
            };
        }

        /// <summary>A variation on another enemy. Made once; later tuning is never overwritten.</summary>
        private static EnemyDefinition Strain(string name, EnemyDefinition from, Action<EnemyDefinition> change)
        {
            string path = $"{EnemiesFolder}/{name}.asset";
            var strain = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (strain == null)
            {
                strain = Object.Instantiate(from);
                strain.countsAs = from.name;
                change(strain);
                AssetDatabase.CreateAsset(strain, path);
            }

            return strain;
        }

        private static void Attacks(EnemyDefinition d, float damage, float windup)
        {
            foreach (EnemyAttack attack in d.attacks)
            {
                attack.attack.damage = Mathf.Round(attack.attack.damage * damage);
                attack.attack.windup *= windup;
            }
        }

        private static EnemyController StrainPrefab(string from, EnemyDefinition definition, Color tint, float height, Action<GameObject> change)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(from);
            root.name = definition.name;
            Assign(root.GetComponent<EnemyController>(), "definition", definition);
            root.GetComponent<NavMeshAgent>().speed = definition.chaseSpeed;
            Set(root.GetComponent<Health>(), "maxHealth", p => p.floatValue = definition.maxHealth);
            Set(root.GetComponent<EnemyVisuals>(), "fleshColour", p => p.colorValue = tint * 0.6f);
            if (root.TryGetComponent(out EnemyBody body))
            {
                // Each sort has a body of its own (0.12.5).
                Set(body, "model", p => p.stringValue = OwnMonsters.Key(definition.name));
                Set(body, "tint", p => p.colorValue = tint);
                if (height > 0f)
                {
                    Set(body, "height", p => p.floatValue = height);
                }
            }

            change?.Invoke(root);
            GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/{definition.name}.prefab");
            PrefabUtility.UnloadPrefabContents(root);
            return prefab.GetComponent<EnemyController>();
        }

        private static void Set(Object target, string field, Action<SerializedProperty> change)
        {
            var serialized = new SerializedObject(target);
            change(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Find(Transform within, string name)
        {
            foreach (Transform child in within.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }

            throw new InvalidOperationException($"{within.name} has no {name}.");
        }
    }
}
