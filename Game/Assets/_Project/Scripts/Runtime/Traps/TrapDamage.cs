using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// Shared helper for traps: hurts everything living inside a box, once each. Traps hurt
    /// enemies as well as the player, so enemies can be led into them. The trap counts as the
    /// attacker, so its hits can cause bleeding like any other.
    /// </summary>
    public static class TrapDamage
    {
        public static int HurtInBox(GameObject trap, Vector3 centre, Vector3 halfExtents, Quaternion rotation, float damage, float impact, Collider[] buffer)
        {
            int count = Physics.OverlapBoxNonAlloc(centre, halfExtents, buffer, rotation, ~0, QueryTriggerInteraction.Ignore);
            var struck = new HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = buffer[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is IIgnoredByTraps || !TrapSense.Speaks(target) || !struck.Add(target))
                {
                    continue;
                }

                Vector3 point = buffer[i].ClosestPoint(centre);
                Vector3 push = point - centre;
                push.y = 0f;
                target.ApplyDamage(new DamageInfo(damage, trap, push.sqrMagnitude > 0.0001f ? push.normalized : Vector3.zero, point, impact) { Unblockable = true });
            }

            return struck.Count;
        }
    }

    /// <summary>Damageable things traps leave alone and that don't set off plates, such as breakable walls.</summary>
    public interface IIgnoredByTraps
    {
    }
}
