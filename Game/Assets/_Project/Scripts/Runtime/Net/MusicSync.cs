using System;
using System.Collections;
using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.Net
{
    /// <summary>
    /// Testing (-deepfallMusicSync on both players' games, 0.13.5): an elite, an ambush and the boss in turn, with each game
    /// logging what its music calls for four times a second of the shared clock, so the two can be laid side by side.
    /// </summary>
    public sealed class MusicSync : MonoBehaviour
    {
        private DungeonRunner _runner;
        private string _stage = "calm";

        public static bool Wanted => Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallMusicSync") >= 0;

        /// <summary>With "boss" after the switch, the floor has one.</summary>
        public static bool WithBoss => Wanted && Array.IndexOf(Environment.GetCommandLineArgs(), "boss") >= 0;

        public static void Begin(DungeonRunner runner) => runner.gameObject.AddComponent<MusicSync>()._runner = runner;

        private IEnumerator Start()
        {
            int from = Mathf.CeilToInt((float)CoopClock.Now / 5f + 1f) * 5;
            StartCoroutine(Play(from));
            for (int tick = from * 4, end = tick + 70 * 4; tick < end; tick++)
            {
                while (CoopClock.Now * 4 < tick)
                {
                    Players.Local?.Health.Heal(500f);
                    yield return null;
                }

                Debug.Log($"DEEPFALL: musicsync {tick} {_stage} {MusicDirector.Now} {MusicDirector.Track}");
            }

            Application.Quit();
        }

        private static IEnumerator Until(float when)
        {
            while (CoopClock.Now < when)
            {
                yield return null;
            }
        }

        private IEnumerator Play(int from)
        {
            PlayerMotor motor = Players.Local.GetComponent<PlayerMotor>();
            float side = CoopSession.IsHost ? -0.8f : 0.8f;
            yield return Until(from + 4);
            _stage = "elite";
            if (CoopSession.IsHost)
            {
                EnemyController knight = _runner.SpawnKnight(motor.transform.position + motor.transform.forward * 3f, 180f);
                yield return null;
                knight.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, Vector3.forward, knight.transform.position + Vector3.up, 0f));
                yield return Until(from + 14);
                knight.Health.ApplyDamage(new DamageInfo(99999f, motor.gameObject, -knight.transform.forward, knight.transform.position + Vector3.up, 9f));
            }

            yield return Until(from + 26);
            AmbushRoom ambush = Object.FindAnyObjectByType<AmbushRoom>();
            if (ambush != null)
            {
                _stage = "ambush";
                Bounds room = _runner.AreaAround(ambush);
                motor.Teleport(new Vector3(room.center.x + side, ambush.transform.position.y + 0.1f, room.center.z), Quaternion.identity);
            }

            yield return Until(from + 44);
            if (_runner.Boss != null)
            {
                _stage = "boss";
                Transform boss = _runner.Boss.transform;
                motor.Teleport(boss.position + boss.forward * 5f + boss.right * side + Vector3.up * 0.1f, boss.rotation * Quaternion.Euler(0f, 180f, 0f));
            }
        }
    }
}
