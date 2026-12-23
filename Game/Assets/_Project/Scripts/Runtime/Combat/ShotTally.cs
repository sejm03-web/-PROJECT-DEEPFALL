using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Adds up what one shot does to each thing it hits (0.7.3), so a dozen pellets land as one blow: one damage number,
    /// one flinch, and one message to the host in co-op.
    /// </summary>
    public sealed class ShotTally
    {
        private struct Landed
        {
            public float Damage;
            public int Pellets;
            public Vector3 Point;
            public Vector3 Way;
        }

        private readonly Dictionary<IDamageable, Landed> _landed = new Dictionary<IDamageable, Landed>();

        public void Add(IDamageable target, float damage, Vector3 point, Vector3 way)
        {
            if (!_landed.TryGetValue(target, out Landed landed))
            {
                landed.Point = point;
                landed.Way = new Vector3(way.x, 0f, way.z).normalized;
            }

            landed.Damage += damage;
            landed.Pellets++;
            _landed[target] = landed;
        }

        /// <summary>Lands every blow and starts afresh. Returns whether a living thing was hit, and whether one died.</summary>
        public (bool hurt, bool killed) Land(GameObject shooter, float impact, int pellets)
        {
            bool hurt = false, killed = false;
            foreach (KeyValuePair<IDamageable, Landed> struck in _landed)
            {
                Landed landed = struck.Value;
                bool wasAlive = struck.Key is Health health && !health.IsDead;
                struck.Key.ApplyDamage(new DamageInfo(landed.Damage, shooter, landed.Way, landed.Point, PelletRules.Impact(impact, landed.Pellets, pellets)) { Unblockable = true });
                hurt |= wasAlive;
                killed |= wasAlive && struck.Key.IsDead;
            }

            _landed.Clear();
            return (hurt, killed);
        }
    }
}
