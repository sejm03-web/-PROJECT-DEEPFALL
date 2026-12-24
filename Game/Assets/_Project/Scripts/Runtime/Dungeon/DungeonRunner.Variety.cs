using System;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Traps;
using UnityEngine;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    /// <summary>Furniture, loose dangers and sorts of enemy (0.8.5), all from the floor's seed.</summary>
    public sealed partial class DungeonRunner
    {
        [Header("Variety")]
        [Tooltip("Arrangements that may stand against a wall.")]
        [SerializeField] private SetPiece[] setPieces = new SetPiece[0];
        [Tooltip("Rubble, roots and rags for the walls of the Forgotten Fortress, which has few furnishings left.")]
        [SerializeField] private SetPiece[] ruinPieces = new SetPiece[0];
        [Tooltip("What is seen above the Fortress's open yards.")]
        [SerializeField] private Deepfall.World.CavernSky cavernSky;
        [Tooltip("Dangers that may lie in an ordinary room: a fire vent, a spike plate, a dart plate.")]
        [SerializeField] private GameObject[] hazards = new GameObject[0];
        [Tooltip("Sorts of Hollow and Brigand, in the order of EnemyStrain after Plain.")]
        [SerializeField] private EnemyController[] strains = new EnemyController[0];

        private DungeonPlace _place;

        /// <summary>The place this floor is in.</summary>
        public DungeonPlace Place => _place;


        /// <summary>
        /// Furnishes every room. It has its own rolls, so it never shifts the ones that place enemies and loot. Before the
        /// navigation is built, so enemies walk round what stands here.
        /// </summary>
        private void PlaceVariety(List<RoomTemplate> rooms)
        {
            var random = new Random(Seed * 6151 + dangerLevel * 7 + 17);
            var themes = new List<RoomTheme>();
            // The Fortress is in ruins: mostly rubble, and now and then something that was left behind.
            bool ruined = _place == DungeonPlace.Fortress;
            var pieces = new List<SetPiece>(setPieces);
            if (ruined)
            {
                pieces.RemoveAll(piece => piece.Theme != RoomTheme.Stores && piece.Theme != RoomTheme.Armoury);
                pieces.AddRange(ruinPieces);
            }

            foreach (SetPiece piece in pieces)
            {
                themes.Add(piece.Theme);
            }

            _hazardsPlaced = 0;
            foreach (RoomTemplate room in rooms)
            {
                var theme = (RoomTheme)random.Next((int)RoomTheme.Ruin);
                theme = ruined ? RoomTheme.Ruin : theme;
                int last = -1;
                foreach (RoomMarker spot in room.Markers(MarkerKind.Decor))
                {
                    bool here = random.NextDouble() < DungeonVariety.SetPieceChance;
                    int pick = DungeonVariety.PickSetPiece(themes, theme, last, random);
                    if (here && pick >= 0)
                    {
                        last = pick;
                        if (spot.transform == _captiveSpot || spot.transform == _shrineSpot || spot.transform == _altarSpot)
                        {
                            continue;
                        }

                        Instantiate(pieces[pick], spot.transform.position, spot.transform.rotation, _root);
                    }
                }

                List<RoomMarker> places = room.Markers(MarkerKind.Hazard);
                bool dangerous = random.NextDouble() < DungeonVariety.HazardChance(room.Category, dangerLevel);
                int where = random.Next(Math.Max(1, places.Count));
                int which = random.Next(Math.Max(1, hazards.Length));
                float offset = (float)random.NextDouble() * 5f;
                if (dangerous && places.Count > 0 && hazards.Length > 0)
                {
                    Transform spot = places[where].transform;
                    PlaceHazard(which, spot, offset);
                    // From its own numbers, so that everything else falls as it did.
                    var second = new Random(unchecked(Seed * 9091 + _hazardsPlaced * 577));
                    if (places.Count >= 3 && second.NextDouble() < DungeonVariety.SecondHazardShare)
                    {
                        int there = (where + 1 + second.Next(places.Count - 1)) % places.Count;
                        PlaceHazard(second.Next(hazards.Length), places[there].transform, (float)second.NextDouble() * 5f);
                    }
                }
            }
        }

        private int _hazardsPlaced;

        private void PlaceHazard(int which, Transform spot, float offset)
        {
            _hazardsPlaced++;
            GameObject hazard = Instantiate(hazards[which], spot.position, spot.rotation, _root);
            var darts = hazard.GetComponentInChildren<DartLauncher>();
            if (darts != null && !SetInWall(darts.transform, spot.position))
            {
                // No wall to hide them in: spikes instead.
                DestroyImmediate(hazard);
                hazard = Instantiate(hazards[1], spot.position, spot.rotation, _root);
            }

            if (hazard.TryGetComponent(out FlameVent vent))
            {
                vent.Offset = offset;
            }


        }

        /// <summary>Moves a dart trap's bores to the nearest solid wall with a clear line over its plate.</summary>
        private static bool SetInWall(Transform bores, Vector3 plate)
        {
            Physics.SyncTransforms();
            Vector3 from = plate + Vector3.up * 1.1f;
            float nearest = 9f;
            RaycastHit found = default;
            foreach (Vector3 way in new[] { Vector3.left, Vector3.right, Vector3.back, Vector3.forward })
            {
                if (Physics.Raycast(from, way, out RaycastHit hit, nearest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.distance > 1.6f && Vector3.Dot(hit.normal, way) < -0.98f && IsWall(hit, way))
                {
                    nearest = hit.distance;
                    found = hit;
                }
            }

            if (found.collider == null)
            {
                return false;
            }

            bores.SetPositionAndRotation(found.point + found.normal * 0.05f, Quaternion.LookRotation(found.normal));
            return true;
        }

        /// <summary>Solid stone wide and tall enough for the bores, and nothing that breaks or moves.</summary>
        private static bool IsWall(RaycastHit hit, Vector3 way)
        {
            if (hit.collider.GetComponentInParent<IDamageable>() != null || hit.collider.GetComponentInParent<IMoves>() != null)
            {
                return false;
            }

            Vector3 across = Vector3.Cross(Vector3.up, way) * 0.4f;
            foreach (Vector3 corner in new[] { across + Vector3.up * 0.75f, across - Vector3.up * 0.75f, -across + Vector3.up * 0.75f, -across - Vector3.up * 0.75f })
            {
                if (!hit.collider.Raycast(new Ray(hit.point + corner - way * 0.5f, way), out RaycastHit there, 0.6f) || Mathf.Abs(there.distance - 0.5f) > 0.03f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The prefab for a sort of enemy, or null for the plain one.</summary>
        private EnemyController PrefabOf(EnemyStrain strain)
        {
            int index = (int)strain - 1;
            return index >= 0 && index < strains.Length ? strains[index] : null;
        }

        /// <summary>A room's area in the world, however it is turned.</summary>
        private static Bounds AreaOf(RoomTemplate room)
        {
            Vector3 size = new Vector3(room.Width, 0f, room.Depth) * RoomTemplate.CellSize;
            Vector3 centre = room.transform.TransformPoint(size * 0.5f);
            Vector3 across = room.transform.TransformVector(size);
            return new Bounds(centre + Vector3.up * 2f, new Vector3(Mathf.Abs(across.x), 4f, Mathf.Abs(across.z)));
        }

        /// <summary>For testing: the area of the room something belongs to.</summary>
        public Bounds AreaAround(Component thing) => AreaOf(thing.GetComponentInParent<RoomTemplate>());

        /// <summary>The size of the room round a point, in metres, for how it echoes; zero outside them all.</summary>
        public Vector3 RoomAround(Vector3 point)
        {
            foreach (RoomTemplate room in _rooms)
            {
                if (room == null)
                {
                    continue;
                }

                Bounds area = AreaOf(room);
                if (point.x >= area.min.x && point.x <= area.max.x && point.z >= area.min.z && point.z <= area.max.z)
                {
                    float up = Physics.Raycast(point, Vector3.up, out RaycastHit hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance + 1.6f : 20f;
                    return new Vector3(area.size.x, up, area.size.z);
                }
            }

            return Vector3.zero;
        }

        /// <summary>For testing: every sort of enemy and every danger there is.</summary>
        public IReadOnlyList<EnemyController> Strains => strains;
        public IReadOnlyList<GameObject> Hazards => hazards;
        public Deepfall.World.CavernSky Sky => cavernSky;
        public IReadOnlyList<RoomTemplate> BuiltRooms => _rooms;
    }
}
