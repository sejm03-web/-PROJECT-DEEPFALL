using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>Somewhere enemies are shared by a group: a dungeon floor, or the sparring ring (0.11.7).</summary>
    public interface ISharedFloor
    {
        GameObject gameObject { get; }

        /// <summary>Makes an enemy the host made after the floor was built.</summary>
        EnemyController SpawnAsHostDid(byte kind, Vector3 position, float yaw, bool roaming, string name);

        void FollowDanger(int level, string shrineBy);
    }
}
