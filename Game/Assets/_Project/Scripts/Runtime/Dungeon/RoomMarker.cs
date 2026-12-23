using UnityEngine;

namespace Deepfall.Dungeon
{
    public enum MarkerKind
    {
        PlayerStart,
        Enemy,
        Crate,
        Chest,
        LooseItem,
        /// <summary>Against a wall, facing in: furniture may stand here (0.8.5).</summary>
        Decor,
        /// <summary>Open floor where a fire vent or a spike plate may lie (0.8.5).</summary>
        Hazard,
    }

    /// <summary>
    /// A spot in a room template where the dungeon may put something: where the player starts, an
    /// enemy, a crate or chest, or an item on the floor. What actually appears depends on the room
    /// and the danger level.
    /// </summary>
    public sealed class RoomMarker : MonoBehaviour
    {
        [SerializeField] private MarkerKind kind;

        public MarkerKind Kind => kind;

        public void Configure(MarkerKind kind) => this.kind = kind;

        private void OnDrawGizmos()
        {
            switch (kind)
            {
                case MarkerKind.PlayerStart: Gizmos.color = Color.green; break;
                case MarkerKind.Enemy: Gizmos.color = Color.red; break;
                case MarkerKind.Chest: Gizmos.color = Color.yellow; break;
                case MarkerKind.Crate: Gizmos.color = new Color(0.8f, 0.5f, 0.2f); break;
                default: Gizmos.color = Color.cyan; break;
            }

            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.25f, 0.25f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.25f, transform.position + Vector3.up * 0.25f + transform.forward * 0.6f);
        }
    }
}
