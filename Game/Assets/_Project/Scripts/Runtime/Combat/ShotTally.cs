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

        /// <summary>The blessing of Thunder: lesser foes beside whatever was hit are staggered, though hardly hurt.</summary>
        private void Thunder(GameObject shooter)
        {
            var near = new HashSet<Deepfall.Enemies.EnemyController>();
            foreach (KeyValuePair<IDamageable, Landed> struck in _landed)
            {
                if (!(struck.Key is Health health) || health.GetComponent<Deepfall.Enemies.EnemyController>() == null)
                {
                    continue;
                }

                foreach (Collider found in Physics.OverlapSphere(struck.Value.Point, Deepfall.Progression.BlessingRules.ThunderReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var foe = found.GetComponentInParent<Deepfall.Enemies.EnemyController>();
                    if (foe != null && foe.gameObject != health.gameObject && !foe.Health.IsDead && !foe.Definition.isElite && foe.State != Deepfall.Enemies.EnemyState.Dormant)
                    {
                        near.Add(foe);
                    }
                }
            }

            foreach (Deepfall.Enemies.EnemyController foe in near)
            {
                Vector3 way = Vector3.ProjectOnPlane(foe.transform.position - shooter.transform.position, Vector3.up).normalized;
                foe.Health.ApplyDamage(new DamageInfo(1f, shooter, way, foe.transform.position + Vector3.up, 50f) { Unblockable = true });
            }
        }

        /// <summary>Lands every blow and starts afresh. Returns whether a living thing was hit, and whether one died.</summary>
        public (bool hurt, bool killed) Land(GameObject shooter, float impact, int pellets, WeaponVisual with = WeaponVisual.Fists)
        {
            bool hurt = false, killed = false;
            foreach (KeyValuePair<IDamageable, Landed> struck in _landed)
            {
                Landed landed = struck.Value;
                bool wasAlive = struck.Key is Health health && !health.IsDead;
                Deepfall.Enemies.EnemyController foe = wasAlive ? ((Component)struck.Key).GetComponentInParent<Deepfall.Enemies.EnemyController>() : null;
                float had = foe != null ? foe.Health.Model.Current : 0f;
                struck.Key.ApplyDamage(new DamageInfo(landed.Damage, shooter, landed.Way, landed.Point, PelletRules.Impact(impact, landed.Pellets, pellets)) { Unblockable = true });
                if (foe != null)
                {
                    Deepfall.Progression.Mastered.Learn(with, Mathf.Min(had, landed.Damage), foe.Definition != null && foe.Definition.isElite);
                }

                hurt |= wasAlive;
                killed |= wasAlive && struck.Key.IsDead;
            }

            if (hurt && Deepfall.Progression.Blessed.With(Deepfall.Progression.Blessing.Thunder))
            {
                Thunder(shooter);
            }

            _landed.Clear();
            return (hurt, killed);
        }
    }
}
