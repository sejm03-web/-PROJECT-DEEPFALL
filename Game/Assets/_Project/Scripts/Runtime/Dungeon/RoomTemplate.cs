using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// A room designed on its own (GDD section 8), saved as a prefab. Its south-west corner is at
    /// its origin and it covers <see cref="Width"/> by <see cref="Depth"/> grid cells of
    /// <see cref="CellSize"/> metres. Each possible doorway has a plug: a piece of wall that closes
    /// it when no room is joined there, so one design works with any number of connections.
    /// </summary>
    public sealed class RoomTemplate : MonoBehaviour
    {
        public const float CellSize = 12f;

        [Serializable]
        public sealed class Doorway
        {
            public SocketInfo socket;
            [Tooltip("Wall that fills this doorway when it isn't used.")]
            public GameObject plug;
        }

        [SerializeField] private RoomCategory category = RoomCategory.Combat;
        [SerializeField, Min(1)] private int width = 1;
        [SerializeField, Min(1)] private int depth = 1;
        [Tooltip("How often the generator picks this room compared with others of its kind.")]
        [SerializeField, Min(0f)] private float weight = 1f;
        [Tooltip("Most doorways in use at once. 1 makes a dead end.")]
        [SerializeField, Min(1)] private int maxConnections = 4;
        [SerializeField] private Doorway[] doorways = new Doorway[0];

        [Tooltip("Which place this room belongs to. Any fits in everywhere.")]
        [SerializeField] private DungeonPlace place;

        public RoomCategory Category => category;

        /// <summary>Whether a spot is over this room's floor, whichever way the room is turned.</summary>
        public bool Contains(Vector3 position)
        {
            Vector3 local = transform.InverseTransformPoint(position);
            return local.x >= 0f && local.z >= 0f && local.x <= Width * CellSize && local.z <= Depth * CellSize;
        }
        public DungeonPlace Place => place;
        public int Width => width;
        public int Depth => depth;
        public IReadOnlyList<Doorway> Doorways => doorways;

        public void Configure(RoomCategory category, int width, int depth, float weight, int maxConnections, Doorway[] doorways, DungeonPlace place = DungeonPlace.Any)
        {
            this.category = category;
            this.width = width;
            this.depth = depth;
            this.weight = weight;
            this.maxConnections = maxConnections;
            this.doorways = doorways;
            this.place = place;
        }

        /// <summary>The room as the layout generator sees it. Socket indices match <see cref="Doorways"/>.</summary>
        public RoomBlueprint ToBlueprint()
        {
            var sockets = new List<SocketInfo>(doorways.Length);
            foreach (Doorway doorway in doorways)
            {
                sockets.Add(doorway.socket);
            }

            return new RoomBlueprint(name, category, width, depth, sockets, weight, maxConnections, this);
        }

        public void SetDoorwayOpen(int index, bool open)
        {
            GameObject plug = doorways[index].plug;
            if (plug != null)
            {
                plug.SetActive(!open);
            }
        }

        public List<RoomMarker> Markers(MarkerKind kind)
        {
            var result = new List<RoomMarker>();
            foreach (RoomMarker marker in GetComponentsInChildren<RoomMarker>(true))
            {
                if (marker.Kind == kind)
                {
                    result.Add(marker);
                }
            }

            return result;
        }

        /// <summary>Middle of a doorway at floor level, relative to the room's origin.</summary>
        public static Vector3 DoorwayCentre(SocketInfo socket)
        {
            float x = (socket.cell.x + 0.5f) * CellSize;
            float z = (socket.cell.y + 0.5f) * CellSize;
            switch (socket.side)
            {
                case Direction.North: return new Vector3(x, 0f, (socket.cell.y + 1) * CellSize);
                case Direction.South: return new Vector3(x, 0f, socket.cell.y * CellSize);
                case Direction.East: return new Vector3((socket.cell.x + 1) * CellSize, 0f, z);
                default: return new Vector3(socket.cell.x * CellSize, 0f, z);
            }
        }

        /// <summary>The direction along a doorway's width.</summary>
        public static Vector3 DoorwayAcross(Direction side) =>
            side == Direction.North || side == Direction.South ? Vector3.right : Vector3.forward;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
            Vector3 size = new Vector3(width * CellSize, 0.1f, depth * CellSize);
            Gizmos.DrawWireCube(transform.position + size * 0.5f, size);
        }
    }
}
