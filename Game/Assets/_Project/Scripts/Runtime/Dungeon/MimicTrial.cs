using System.Collections;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (0.9.1): a Mimic beside a real chest, opened, struggled with, struck by a friend, struck first, and killed,
    /// with pictures and what each cost the player.
    /// </summary>
    public static class MimicTrial
    {
        private static readonly Vector3 Apart = new Vector3(1300f, 0f, 700f);

        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            PlayerPresence player = Players.Local;
            if (runner == null || player == null)
            {
                yield break;
            }

            var motor = player.GetComponent<PlayerMotor>();
            Vector3 home = player.transform.position;
            RoomTemplate room = Object.Instantiate(runner.Template("Room_Guardroom"), Apart, Quaternion.identity);
            var surface = room.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            Vector3 spot = Apart + new Vector3(4.6f, 0f, 1f);
            runner.LayChest(room.transform, spot + Vector3.right * 2.2f, Quaternion.identity);

            var camera = new GameObject("TrialCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.fieldOfView = 50f;
            camera.tag = "MainCamera";
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 4f;
            void Look(Vector3 at, Vector3 from)
            {
                camera.transform.position = at + from;
                camera.transform.LookAt(at + Vector3.up * 0.45f);
            }

            foreach (string how in new[] { "opened", "opened and pulled against", "opened, then struck by a friend", "struck first" })
            {
                player.Health.Model.SetCurrent(player.Health.Model.Max);
                EnemyController body = runner.SpawnMimic(spot, 0f);
                var mimic = body.GetComponent<Mimic>();
                motor.Teleport(spot + new Vector3(0f, 0.05f, 1.7f), Quaternion.Euler(0f, 180f, 0f));
                yield return new WaitForSeconds(0.4f);
                bool disguised = mimic.Disguised;
                float strayed = Vector3.Distance(body.transform.position, spot);
                if (how == "opened")
                {
                    Look(spot + Vector3.right * 1.1f, new Vector3(0f, 1.2f, 2.9f));
                    yield return new WaitUntil(() => MimicRules.Breath(Time.time) > 4.6f);
                    yield return picture("11_Mimic_beside_a_chest");
                }

                float before = player.Health.Model.Current;
                if (how == "struck first")
                {
                    body.Health.ApplyDamage(new DamageInfo(20f, player.gameObject, Vector3.back, spot + Vector3.up * 0.4f, 0.2f));
                }
                else
                {
                    mimic.Interact(null);
                }

                yield return new WaitForSeconds(0.25f);
                float lost = before - player.Health.Model.Current;
                MimicGrip grip = player.GetComponent<MimicGrip>();
                bool held = grip != null && grip.Holding;
                if (how == "opened")
                {
                    Look(body.transform.position, new Vector3(2.2f, 1.1f, 1.5f));
                    yield return picture("11_Mimic_bite");
                }

                for (int pull = 0; how == "opened and pulled against" && pull < 5; pull++)
                {
                    grip.Pull();
                    yield return new WaitForSeconds(0.12f);
                }

                if (how == "opened, then struck by a friend")
                {
                    body.Health.ApplyDamage(new DamageInfo(10f, null, Vector3.back, spot + Vector3.up * 0.4f, 0.1f));
                }

                float waited = 0f;
                while (grip != null && grip.Holding && waited < 4f)
                {
                    waited += Time.deltaTime;
                    yield return null;
                }

                Debug.Log($"DEEPFALL: mimic trial: {how}: disguised {disguised}, {strayed:0.00} m from where a chest would be; lost {lost:0}, held {held}{(held ? $" for {grip.Lasted:0.0} s" : string.Empty)}; then {body.State}.");
                if (how == "struck first")
                {
                    // Left to fight: does it come, and does its lunge land?
                    motor.Teleport(spot + new Vector3(3f, 0.05f, 6f), Quaternion.Euler(0f, 200f, 0f));
                    before = player.Health.Model.Current;
                    bool snapped = false;
                    for (float t = 0f; t < 8f; t += Time.deltaTime)
                    {
                        if (!snapped && body.ShownAttackPhase == Deepfall.Combat.AttackPhase.Windup && body.ShownAttackProgress > 0.7f)
                        {
                            snapped = true;
                            Look(body.transform.position, body.transform.forward * 2.1f + body.transform.right * 1.2f + Vector3.up * 0.9f);
                            yield return picture("11_Mimic_windup");
                        }

                        yield return null;
                    }

                    Debug.Log($"DEEPFALL: mimic trial: in eight seconds it moved {Vector3.Distance(body.transform.position, spot):0.0} m, wound up {snapped}, and took {before - player.Health.Model.Current:0} from someone standing still.");
                }

                body.Health.ApplyDamage(new DamageInfo(9999f, player.gameObject, Vector3.back, body.transform.position + Vector3.up * 0.4f, 0.2f));
                yield return new WaitForSeconds(1.2f);
                if (how == "struck first")
                {
                    motor.Teleport(body.transform.position - body.transform.forward * 4f + Vector3.up * 0.05f, Quaternion.identity);
                    yield return null;
                    Look(body.transform.position, body.transform.forward * 2f + body.transform.right * 1.2f + Vector3.up * 1.4f);
                    yield return picture("11_Mimic_dead");
                    var inside = body.GetComponentInChildren<Deepfall.Items.LootContainer>();
                    Debug.Log($"DEEPFALL: mimic trial: dead, it can be searched {inside.IsAvailable} and held {inside.Contents.Items.Count} things.");
                }

                Object.Destroy(body.gameObject);
                yield return null;
            }

            Object.Destroy(camera.gameObject);
            Object.Destroy(room.gameObject);
            player.Health.Model.SetCurrent(player.Health.Model.Max);
            motor.Teleport(home, Quaternion.identity);
            yield return null;
        }
    }
}
