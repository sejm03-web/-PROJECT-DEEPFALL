using System.Collections;
using System.Linq;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (0.17.13): whether a boss walks its room until its doors seal, an ambush room looks empty until its gates
    /// fall, and a gunshot rouses nobody more than two rooms away.
    /// </summary>
    public static class WaitingTrial
    {
        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            var motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (runner == null || motor == null)
            {
                yield break;
            }

            var camera = new GameObject("WaitingCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.fieldOfView = 80f;
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 22f;
            lamp.intensity = 5f;

            runner.TestFloor(4242, true);
            yield return new WaitForSeconds(1.5f);
            AmbushRoom nave = Object.FindObjectsByType<AmbushRoom>().FirstOrDefault(room => room.Ambushers.Any(foe => foe != null && foe.GetComponent<AbbotBoss>() != null));
            if (nave != null)
            {
                EnemyController boss = nave.Ambushers[0];
                Bounds area = runner.AreaAround(nave);
                yield return Walks(boss, area, "boss");
                Look(camera, boss.transform.position + boss.transform.forward * 5f + Vector3.up * 1.6f, boss.transform.position + Vector3.up * 1.2f);
                yield return new WaitForSeconds(0.3f);
                yield return picture("13_boss_pacing");
                Look(camera, area.center + Vector3.up * 0.5f, boss.transform.position + Vector3.up);
                yield return Enter(motor, nave, area);
                yield return new WaitForSeconds(0.6f);
                Debug.Log($"DEEPFALL: waiting trial: nave {nave.Current}, boss {boss.State}, pacing {boss.Pacing}, untouchable {boss.Untouchable}");
            }

            bool ambushed = false, elite = false, heard = false;
            for (int seed = 1; seed <= 14 && !(ambushed && elite && heard); seed++)
            {
                runner.TestFloor(seed, false, 6);
                yield return new WaitForSeconds(1f);
                if (!heard && runner.Foes.Count(foe => foe != null) > 8)
                {
                    heard = true;
                    Listen(runner);
                    runner.TestFloor(seed, false);
                    yield return new WaitForSeconds(1f);
                }

                EnemyController lord = runner.Foes.FirstOrDefault(foe => foe != null && foe.Definition.isElite && foe.GetComponent<AbbotBoss>() == null);
                if (!elite && lord != null)
                {
                    elite = true;
                    yield return Walks(lord, new Bounds(lord.transform.position, Vector3.one * 60f), lord.Definition.displayName);
                }

                AmbushRoom room = Object.FindObjectsByType<AmbushRoom>().FirstOrDefault(each => each.Ambushers.Count > 0 && each.Current == AmbushRoom.Stage.Waiting);
                if (ambushed || room == null)
                {
                    continue;
                }

                ambushed = true;
                Bounds place = runner.AreaAround(room);
                Look(camera, place.center + new Vector3(place.extents.x * 0.62f, 1.2f, -place.extents.z * 0.62f), place.center - Vector3.up);
                yield return new WaitForSeconds(0.4f);
                Tell(room);
                yield return picture("13_ambush_before");
                yield return Enter(motor, room, place);
                float sprung = Time.time;
                yield return new WaitForSeconds(0.25f);
                yield return picture("13_ambush_slam");
                while (Time.time < sprung + 6f && !room.Ambushers.Any(foe => foe != null && foe.State == EnemyState.Attacking))
                {
                    yield return null;
                }

                Debug.Log($"DEEPFALL: waiting trial: the first blow began {Time.time - sprung:0.0} s after the slam");
                yield return new WaitForSeconds(0.9f);
                Tell(room);
                yield return picture("13_ambush_after");
            }

            Debug.Log($"DEEPFALL: waiting trial done: ambush {ambushed}, elite {elite}, noise {heard}");
            Object.Destroy(camera.gameObject);
        }

        private static void Look(Camera camera, Vector3 from, Vector3 at)
        {
            camera.transform.position = from;
            camera.transform.LookAt(at);
        }

        private static IEnumerator Walks(EnemyController enemy, Bounds area, string name)
        {
            float walked = 0f, nearest = float.MaxValue;
            bool left = false, pacing = enemy.Pacing;
            Vector3 last = enemy.transform.position;
            for (float until = Time.time + 16f; Time.time < until;)
            {
                yield return null;
                walked += Vector3.Distance(last, enemy.transform.position);
                last = enemy.transform.position;
                nearest = Mathf.Min(nearest, Vector3.Distance(last, Players.Local.transform.position));
                left |= !area.Contains(last + Vector3.up);
            }

            Debug.Log($"DEEPFALL: waiting trial: {name} pacing {pacing}, walked {walked:0.0} m in 16 s, left its room {left}, state {enemy.State}");
        }

        private static IEnumerator Enter(PlayerMotor motor, AmbushRoom room, Bounds area)
        {
            Players.Local.Health.Heal(1000f);
            Vector3 inside = area.center;
            if (UnityEngine.AI.NavMesh.SamplePosition(area.center - Vector3.up * 2f, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
            {
                inside = hit.position;
            }

            motor.Teleport(inside + Vector3.up * 0.1f, motor.transform.rotation);
            for (float until = Time.time + 3f; Time.time < until && room.Current == AmbushRoom.Stage.Waiting;)
            {
                yield return null;
            }
        }

        private static void Tell(AmbushRoom room)
        {
            foreach (EnemyController foe in room.Ambushers.Where(each => each != null))
            {
                int seen = foe.GetComponentsInChildren<Renderer>().Count(part => part.enabled && !part.forceRenderingOff);
                int solid = foe.GetComponentsInChildren<Collider>().Count(part => part.enabled);
                Debug.Log($"DEEPFALL: waiting trial: ambush {room.Current}: {foe.Definition.displayName} {foe.State}, concealed {foe.Concealed}, parts drawn {seen}, solid {solid}");
            }
        }

        private static void Listen(DungeonRunner runner)
        {
            Vector3 from = runner.StartPosition;
            PlacedRoom here = runner.Map.RoomAt(runner.ToMap(from));
            EnemyHearing.MakeNoise(from, 55f);
            string near = string.Empty, far = string.Empty;
            foreach (EnemyController foe in runner.Foes.Where(each => each != null))
            {
                PlacedRoom there = runner.Map.RoomAt(runner.ToMap(foe.transform.position));
                int apart = here != null && there != null ? runner.Layout.RoomsApart(here, there) : -1;
                string line = $" {apart}";
                if (foe.State == EnemyState.Chasing)
                {
                    near += line;
                }
                else
                {
                    far += line;
                }
            }

            Debug.Log($"DEEPFALL: waiting trial: a 55 m shot at the start. Roused, by rooms away:{near}. Not:{far}");
        }
    }
}
