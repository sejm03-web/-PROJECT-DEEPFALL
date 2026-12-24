using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Testing (part of -deepfallUiShots): staggers and then kills one enemy of each kind on the floor, pictures it,
    /// and logs how far it stumbled and how it came to rest (0.6.9).
    /// </summary>
    public static class EnemyMotionTrial
    {
        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var seen = new HashSet<string>();
            var camera = new GameObject("TrialCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.fieldOfView = 55f;
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 5f;
            GameObject striker = Players.Local != null ? Players.Local.gameObject : null;
            foreach (EnemyController enemy in Object.FindObjectsByType<EnemyController>())
            {
                if (enemy == null || enemy.State == EnemyState.Dead || enemy.State == EnemyState.Dormant || enemy.Untouchable ||
                    enemy.GetComponent<EnemyRig>() == null || !seen.Add(enemy.Definition.displayName))
                {
                    continue;
                }

                string name = enemy.Definition.displayName;
                Transform body = enemy.transform;
                Vector3 way = -body.forward;
                Vector3 chest = body.position + Vector3.up * (enemy.Eyes.position.y - body.position.y) * 0.75f;
                camera.transform.position = body.position + body.right * 2.6f + Vector3.up * 1.7f + body.forward * 0.8f;
                camera.transform.LookAt(body.position + way * 0.6f + Vector3.up * 0.7f);
                Vector3 from = body.position;
                bool slammed = false;
                enemy.HitWall += () => slammed = true;
                enemy.Health.ApplyDamage(new DamageInfo(1f, striker, way, chest, 50f));
                yield return new WaitForSeconds(0.2f);
                yield return picture($"7_{name}_stagger");
                yield return new WaitForSeconds(0.3f);
                Debug.Log($"DEEPFALL: enemy motion: {name} stumbled {Vector3.Distance(from, body.position):0.00} m of {enemy.Definition.staggerKnockback:0.00}{(slammed ? ", stopped by a wall" : "")}.");

                // Two cuts first, for the wounds to be seen (0.17.3).
                foreach (float share in new[] { 0.4f, 0.35f })
                {
                    var cut = new DamageInfo(enemy.Health.Model.Max * share, striker, way, chest + body.right * (share - 0.38f) * 4f, 0.5f) { ArmourPiercing = true, BleedChance = 0.01f, Swing = body.right * (share > 0.38f ? 1f : -1f) };
                    enemy.Health.ApplyDamage(cut);
                }

                yield return new WaitForSeconds(0.35f);
                Vector3 front = body.position + Vector3.up * (chest.y - from.y);
                camera.transform.position = front + body.right * 0.6f + Vector3.up * 0.2f + body.forward * 1.5f;
                camera.transform.LookAt(front);
                yield return picture($"7_{name}_wounds");
                camera.transform.position = body.position + body.right * 2.6f + Vector3.up * 1.7f + body.forward * 0.8f;
                camera.transform.LookAt(body.position + way * 0.6f + Vector3.up * 0.7f);
                enemy.Health.ApplyDamage(new DamageInfo(100000f, striker, way, chest + Vector3.up * 0.1f, 1f) { ArmourPiercing = true });
                float died = Time.time;
                var rig = enemy.GetComponent<EnemyRig>();
                yield return new WaitForSeconds(0.25f);
                yield return picture($"7_{name}_falling");
                while (rig != null && !rig.HasSettled && Time.time - died < 9f)
                {
                    yield return null;
                }

                float settled = Time.time - died;
                if (rig == null)
                {
                    continue;
                }

                camera.transform.LookAt(rig.Resting);
                yield return picture($"7_{name}_dead");
                EnemyWounds wounds = enemy.GetComponent<EnemyWounds>();
                Debug.Log($"DEEPFALL: enemy motion: {name} carries {(wounds != null ? wounds.Count : 0)} wounds, stage {(wounds != null ? wounds.Stage : 0)}; marks about: {BloodDrips.Shown(BloodKind.Wet)} wet, {BloodDrips.Shown(BloodKind.Dry)} dry, {BloodDrips.Shown(BloodKind.Dust)} dust.");
                Debug.Log($"DEEPFALL: enemy motion: {name} settled {rig.HasSettled} in {settled:0.0}s, {Vector3.Distance(from, rig.Resting):0.0} m from where it was struck, hips {rig.Resting.y - body.position.y:0.00} m up.");
            }

            Object.Destroy(camera.gameObject);
        }
    }
}
