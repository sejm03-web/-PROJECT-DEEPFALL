using System.Collections;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Testing (0.7.4): strikes a Barrow Knight from the front, from behind and through its shield, breaks its guard,
    /// enrages it and kills it, logging what each blow did. Pictured alone; in co-op a joined player strikes the
    /// host's.
    /// </summary>
    public static class KnightTrial
    {
        private static float Hit(EnemyController knight, GameObject striker, Vector3 way, float amount, bool unblockable = false)
        {
            float before = knight.Health.Model.Current;
            Vector3 chest = knight.transform.position + Vector3.up * 1.3f - way * 0.3f;
            knight.Health.ApplyDamage(new DamageInfo(amount, striker, way, chest, 0.4f) { Unblockable = unblockable });
            return before - knight.Health.Model.Current;
        }

        /// <summary>A blow of 20 to the front, to the back, and a shot from the front.</summary>
        public static IEnumerator Strike(EnemyController knight)
        {
            GameObject striker = Players.Local.gameObject;
            bool raised = knight.Shield.Raised;
            float front = Hit(knight, striker, -knight.transform.forward, 20f);
            float back = Hit(knight, striker, knight.transform.forward, 20f);
            float shot = Hit(knight, striker, -knight.transform.forward, 20f, true);
            Debug.Log($"DEEPFALL: knight trial: shield raised {raised}; blows of 20: front {front:0.0}, back {back:0.0}, shot {shot:0.0}.");
            yield return new WaitForSeconds(1f);
            Debug.Log($"DEEPFALL: knight trial: {knight.Health.Model.Current:0} left once the host has counted.");
        }

        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            Transform player = Players.Local != null ? Players.Local.transform : null;
            if (runner == null || player == null)
            {
                yield break;
            }

            // The most open way from where the player stands.
            Vector3 way = player.forward;
            float room = 0f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 look = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                float clear = Physics.Raycast(player.position + Vector3.up, look, out RaycastHit hit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 8f;
                if (clear > room)
                {
                    (way, room) = (look, clear);
                }
            }

            Vector3 at = player.position + way * Mathf.Min(5f, room - 1.5f);
            if (NavMesh.SamplePosition(at, out NavMeshHit spot, 2f, NavMesh.AllAreas))
            {
                at = spot.position;
            }

            EnemyController knight = runner.SpawnKnight(at, Quaternion.LookRotation(-way).eulerAngles.y);
            var camera = new GameObject("TrialCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.fieldOfView = 55f;
            camera.tag = "MainCamera";
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 4f;
            void Look()
            {
                Transform body = knight.transform;
                Vector3 from = body.position + body.forward * 2.6f - body.right * 1.3f + Vector3.up * 1.6f;
                float nearest = -1f;
                foreach (float turn in new[] { -30f, 30f, -70f, 70f, -110f, 110f })
                {
                    Vector3 side = Quaternion.Euler(0f, turn, 0f) * body.forward;
                    Vector3 middle = body.position + Vector3.up * 1.4f;
                    float clear = Physics.Raycast(middle + side * 0.6f, side, out RaycastHit hit, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 2.6f;
                    if (clear > nearest + 0.1f)
                    {
                        nearest = clear;
                        from = middle + side * (0.4f + clear);
                    }
                }

                camera.transform.position = from;
                camera.transform.LookAt(body.position + Vector3.up * 1f);
            }

            yield return new WaitForSeconds(0.45f);
            Look();
            yield return picture("8_knight_raised");
            bool raised = knight.Shield.Raised;
            GameObject striker = player.gameObject;
            float front = Hit(knight, striker, -knight.transform.forward, 20f);
            Look();
            yield return null;
            yield return picture("8_knight_struck");
            float back = Hit(knight, striker, knight.transform.forward, 20f);
            float shot = Hit(knight, striker, -knight.transform.forward, 20f, true);
            int blows = 1;
            while (knight.State != EnemyState.Staggered && blows < 40)
            {
                Hit(knight, striker, -knight.transform.forward, 1f);
                blows++;
            }

            Debug.Log($"DEEPFALL: knight trial: shield raised {raised}; blows of 20: front {front:0.0}, back {back:0.0}, shot {shot:0.0}; guard broken after {blows} light blows, down for {knight.StaggerLength:0.0} s.");
            yield return new WaitForSeconds(0.6f);
            Look();
            yield return picture("8_knight_broken");

            // Watched for a while: which moves it makes, and how each looks as it lands.
            float until = Time.time + 50f;
            var shown = new System.Collections.Generic.HashSet<string>();
            void Hurt(DamageInfo info) => Debug.Log($"DEEPFALL: knight trial: the player took {info.Amount:0} from its {knight.ShownMove?.name}.");
            Players.Local.Health.DamageTaken += Hurt;
            while (Time.time < until && shown.Count < 4)
            {
                if (Players.Local.Health != null)
                {
                    Players.Local.Health.Heal(100f);
                }

                EnemyAttack move = knight.ShownMove;
                if (move != null && knight.ShownAttackPhase == Combat.AttackPhase.Active && shown.Add(move.name))
                {
                    Look();
                    yield return picture($"8_knight_{move.name.Replace(' ', '_')}");
                    Debug.Log($"DEEPFALL: knight trial: made its {move.name}.");
                }

                yield return null;
            }

            Players.Local.Health.DamageTaken -= Hurt;
            knight.Health.ApplyDamage(new DamageInfo(knight.Health.Model.Current - knight.Health.Model.Max * 0.3f, null, Vector3.zero, Vector3.zero, 0f) { ArmourPiercing = true });
            yield return new WaitForSeconds(0.5f);
            Look();
            yield return picture("8_knight_throws_shield");
            yield return new WaitForSeconds(1.5f);
            Look();
            yield return picture("8_knight_enraged");
            Debug.Log($"DEEPFALL: knight trial: enraged {knight.Enraged}, shield held {knight.Shield.Held}, front blow of 20 now {Hit(knight, striker, -knight.transform.forward, 20f):0.0}.");
            knight.Health.ApplyDamage(new DamageInfo(10000f, striker, -knight.transform.forward, knight.transform.position + Vector3.up, 1f));
            yield return new WaitForSeconds(3f);
            Look();
            yield return picture("8_knight_dead");
            Object.Destroy(camera.gameObject);
            Players.Local.Health.Heal(1000f);
            if (Players.Local.TryGetComponent(out Bleeding wound))
            {
                wound.Stop();
            }
        }
    }
}
