using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (part of -deepfallUiShots, 0.8.9): crowds the player into a corner with Hollows and a Barrow Knight, as it
    /// was before and as it is now, and tells whether they were ever squeezed through the wall.
    /// </summary>
    public static class CrowdTrial
    {
        private static readonly Vector3 Apart = new Vector3(600f, 0f, 1100f);

        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            var motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (runner == null || motor == null)
            {
                yield break;
            }

            Vector3 home = motor.transform.position;
            Quaternion facing = motor.transform.rotation;
            RoomTemplate room = Object.Instantiate(runner.Template("Room_GalleryHall"), Apart, Quaternion.identity);
            for (int i = 0; i < room.Doorways.Count; i++)
            {
                room.SetDoorwayOpen(i, false);
            }

            var surface = room.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            // Standing still, then shoved hard at the wall and into the corner while the game stutters.
            for (int round = 0; round < 6; round++)
            {
                bool rough = round >= 3;
                EnemyController.KeepsOffPlayers = round % 3 >= 1;
                PlayerMotor.StaysInside = round % 3 >= 2;
                string label = round % 3 == 0 ? "as before" : round % 3 == 1 ? "enemies give way" : "enemies give way, walls hold";
                Application.targetFrameRate = rough ? 15 : Deepfall.Audio.GameSettings.FrameLimit;
                yield return Round(runner, motor, rough ? label + ", shoved at 15 frames a second" : label, round == 2 ? picture : null, rough);
            }

            Application.targetFrameRate = Deepfall.Audio.GameSettings.FrameLimit <= 0 ? -1 : Deepfall.Audio.GameSettings.FrameLimit;
            yield return Net(motor);

            EnemyController.KeepsOffPlayers = true;
            PlayerMotor.StaysInside = true;
            motor.Teleport(home, facing);
            Mend();
            Object.Destroy(room.gameObject);
            yield return null;
        }

        /// <summary>Forced past the wall outright, as a check on the last safeguard.</summary>
        private static IEnumerator Net(PlayerMotor motor)
        {
            Vector3 stood = Apart + new Vector3(0.9f, 0.05f, 6f);
            motor.Teleport(stood, Quaternion.identity);
            yield return new WaitForSeconds(0.3f);
            int before = motor.PutBack;
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false;
            motor.transform.position = Apart + new Vector3(-1.2f, 0.05f, 6f);
            body.enabled = true;
            yield return new WaitForSeconds(0.3f);
            Debug.Log($"DEEPFALL: height trial: crowd: forced through the wall, put back {motor.PutBack - before} times; now {(motor.transform.position - Apart).x:0.0} m inside it.");
        }

        private static IEnumerator Round(DungeonRunner runner, PlayerMotor motor, string label, System.Func<string, IEnumerator> picture, bool rough)
        {
            motor.Teleport(Apart + new Vector3(0.9f, 0.05f, 6f), Quaternion.Euler(0f, 90f, 0f));
            yield return null;
            var crowd = new List<EnemyController>();
            for (int i = 0; i < 8; i++)
            {
                crowd.Add(runner.SpawnAsHostDid(0, Apart + new Vector3(2.6f + i / 4 * 1.2f, 0.05f, 4.2f + i % 4 * 1.2f), -90f, false, "TrialCrowd"));
            }

            crowd.Add(runner.SpawnKnight(Apart + new Vector3(5.5f, 0.05f, 6f), -90f));
            yield return new WaitForSeconds(0.2f);
            foreach (EnemyController enemy in crowd)
            {
                enemy.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, Vector3.right, enemy.transform.position + Vector3.up, 0f));
            }

            float outside = 0f, furthest = 0f, pressed = 0f, moved = 0f;
            int before = motor.PutBack;
            float until = Time.time + 9f;
            bool pictured = picture == null;
            Vector3 last = motor.transform.position;
            float shove = Time.time + 1f;
            int shoves = 0;
            while (Time.time < until)
            {
                Mend();
                if (rough && Time.time > shove)
                {
                    shove = Time.time + 0.4f;
                    motor.Push(Quaternion.Euler(0f, shoves++ % 3 * 45f - 45f, 0f) * Vector3.left * 11f, 0.3f);
                }

                Vector3 at = motor.transform.position - Apart;
                float past = Mathf.Max(-at.x, -at.z, -at.y - 0.5f);
                furthest = Mathf.Max(furthest, past);
                outside += past > 0f ? Time.deltaTime : 0f;
                Vector3 step = motor.transform.position - last;
                step.y = 0f;
                moved = Mathf.Max(moved, step.magnitude);
                last = motor.transform.position;
                foreach (EnemyController enemy in crowd)
                {
                    if (enemy != null && EnemyController.StepOff(enemy.transform.position, motor.transform.position, 0.35f).magnitude > 0.08f)
                    {
                        pressed += Time.deltaTime;
                        break;
                    }
                }

                if (!pictured && Time.time > until - 4f)
                {
                    pictured = true;
                    yield return picture("9_Crowd");
                }

                yield return null;
            }

            Debug.Log($"DEEPFALL: height trial: crowd ({label}): outside the room {outside:0.0} s, {furthest:0.0} m past the wall at most; an enemy inside the player {pressed:0.0} s; largest jump {moved:0.00} m; put back {motor.PutBack - before} times.");
            foreach (EnemyController enemy in crowd)
            {
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(false);
                    Object.Destroy(enemy.gameObject);
                }
            }

            yield return null;
        }

        private static void Mend()
        {
            Players.Local.Health.Heal(1000f);
            if (Players.Local.TryGetComponent(out Bleeding wound))
            {
                wound.Stop();
            }
        }
    }
}
