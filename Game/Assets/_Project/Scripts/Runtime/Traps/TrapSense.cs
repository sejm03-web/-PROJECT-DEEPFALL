using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Net;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// Whose word counts when something meets a trap in co-op (0.8.4). Each player's game speaks for that player, and
    /// the host's for the enemies; the rest are told, so a trap goes off once, for everyone.
    /// </summary>
    public static class TrapSense
    {
        public static bool Speaks(IDamageable target)
        {
            if (target is RemoteBody)
            {
                return false;
            }

            var thing = target as Component;
            EnemyController enemy = thing != null ? thing.GetComponentInParent<EnemyController>() : null;
            return enemy == null || !enemy.Puppet;
        }
    }
}
