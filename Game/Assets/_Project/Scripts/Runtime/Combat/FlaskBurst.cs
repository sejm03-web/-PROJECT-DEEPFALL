using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// What a smoke bomb, powder grenade or flask of holy water does where it bursts (0.7.3). In co-op it runs in every
    /// game, but each harm is counted once: enemies, doors and walls by the thrower's game, and each player by their own.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FlaskBurst
    {
        private static readonly Collider[] Near = new Collider[128];

        public static void At(ThrowableDefinition kind, GameObject thrower, Vector3 point, Material material, bool copy = false)
        {
            switch (kind.kind)
            {
                case ThrowableKind.Smoke:
                    GameAudio.PlayAt(Sound.Smash, point, 0.6f);
                    GameAudio.PlayAt(Sound.SmokePuff, point, 1f, 30f);
                    SmokeCloud.Create(Ground(point), kind.burstRadius, kind.burstDuration);
                    break;
                case ThrowableKind.Grenade:
                    GameAudio.PlayAt(Sound.Explosion, point, 1f, 70f);
                    ShotEffects.Explosion(point, kind.burstRadius, material);
                    Shake(point, kind.burstRadius);
                    Harm(kind, thrower, point, copy);
                    break;
                case ThrowableKind.HolyWater:
                    GameAudio.PlayAt(Sound.Smash, point);
                    GameAudio.PlayAt(Sound.Chime, point, 0.8f, 30f);
                    ShotEffects.Splash(point, kind.burstRadius, kind.colour, material);
                    Harm(kind, thrower, point, copy);
                    break;
            }

            if (kind.noiseRadius > 0f)
            {
                EnemyHearing.MakeNoise(point, kind.noiseRadius);
            }
        }

        /// <summary>Hurts everything in reach that isn't behind a wall, and rings a bell as a gunshot does. Holy water does nothing to the living.</summary>
        public static void Harm(ThrowableDefinition kind, GameObject thrower, Vector3 point, bool copy)
        {
            bool holy = kind.kind == ThrowableKind.HolyWater;
            var nearest = new Dictionary<IDamageable, (float distance, Collider part)>();
            int count = Physics.OverlapSphereNonAlloc(point, kind.burstRadius, Near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = Near[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead)
                {
                    continue;
                }

                float distance = Vector3.Distance(point, Near[i].bounds.ClosestPoint(point));
                if (!nearest.TryGetValue(target, out (float distance, Collider part) known) || distance < known.distance)
                {
                    nearest[target] = (distance, Near[i]);
                }
            }

            foreach (KeyValuePair<IDamageable, (float distance, Collider part)> found in nearest)
            {
                Collider part = found.Value.part;
                EnemyController enemy = part.GetComponentInParent<EnemyController>();
                bool player = Players.IsPlayer(part.gameObject);
                if (holy && (enemy == null || !enemy.Definition.undead))
                {
                    continue;
                }

                if (!Reaches(point, part))
                {
                    continue;
                }

                if (player ? Players.IsLocalPlayer(part.gameObject) : !copy)
                {
                    Vector3 away = part.bounds.center - point;
                    away.y = 0f;
                    // A player is hurt by the blast itself, not by whoever threw it.
                    found.Key.ApplyDamage(new DamageInfo(BlastRules.DamageAt(found.Value.distance, kind.burstRadius, kind.burstDamage) * (player ? 1f : kind.Power), player ? null : thrower,
                        away.sqrMagnitude > 0.001f ? away.normalized : Vector3.forward, part.bounds.ClosestPoint(point), kind.impact)
                    {
                        Unblockable = true,
                        Cause = holy ? "holy water" : "a powder grenade",
                    });
                }

                // Every game asks; only the one running the enemy listens. Elites and the Abbot shrug it off.
                if (kind.stunDuration > 0f && enemy != null && !enemy.Definition.isElite && enemy.GetComponent<AbbotBoss>() == null)
                {
                    enemy.Stun(kind.stunDuration);
                }
            }
        }

        /// <summary>Whether nothing solid stands between the burst and a thing. Creatures don't shelter each other.</summary>
        private static bool Reaches(Vector3 point, Collider part)
        {
            Transform whole = ((Component)part.GetComponentInParent<IDamageable>()).transform;
            Vector3 way = part.bounds.center - point;
            foreach (RaycastHit hit in Physics.RaycastAll(point, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                bool creature = hit.collider.GetComponentInParent<EnemyController>() != null || Players.IsPlayer(hit.collider.gameObject);
                if (!creature && hit.rigidbody == null && !hit.collider.transform.IsChildOf(whole))
                {
                    return false;
                }
            }

            return true;
        }

        private static void Shake(Vector3 point, float radius)
        {
            PlayerPresence local = Players.Local;
            CameraKick kick = local != null ? local.GetComponentInChildren<CameraKick>() : null;
            if (kick != null)
            {
                float near = 1f - Mathf.Clamp01(Vector3.Distance(local.transform.position, point) / (radius * 4f));
                kick.Kick(new Vector3(-6f, Random.Range(-3f, 3f), Random.Range(-5f, 5f)) * near);
            }
        }

        private static Vector3 Ground(Vector3 point) =>
            Physics.Raycast(point + Vector3.up * 0.1f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point : point;
    }
}
