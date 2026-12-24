using System.Collections;
using System.Text;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Player;
using Deepfall.Traps;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Testing (0.8.4): both players' games build the same two trap rooms far away, set things off in turn, and log
    /// what they see at the same moments of the shared clock, so the two logs can be laid side by side.
    /// </summary>
    public sealed class SyncTrial : MonoBehaviour
    {
        private DungeonRunner _runner;

        public static void Begin(DungeonRunner runner) => runner.gameObject.AddComponent<SyncTrial>()._runner = runner;

        private IEnumerator Start()
        {
            var traps = GetComponent<CoopTraps>();
            int firstPlate = traps.Plates.Count;
            int first = traps.Contraptions.Count;
            var blades = new System.Collections.Generic.List<SwingingBlade>();
            for (int i = 0; i < 2; i++)
            {
                RoomTemplate room = Instantiate(_runner.Template(i == 0 ? "Room_BladeWalk" : "Room_GateHouse"), new Vector3(900f + i * 60f, 0f, 900f), Quaternion.identity);
                traps.Watch(room.transform);
                blades.AddRange(room.GetComponentsInChildren<SwingingBlade>());
            }

            StartCoroutine(SetOff(traps, firstPlate, first));
            for (int tick = Mathf.CeilToInt((float)CoopClock.Now) + 1, end = tick + 40; tick < end; tick++)
            {
                while (CoopClock.Now < tick)
                {
                    yield return null;
                }

                var line = new StringBuilder($"DEEPFALL: sync {tick} | blades");
                foreach (SwingingBlade blade in blades)
                {
                    line.Append($" {blade.Angle:0.0}");
                }

                line.Append(" | traps ");
                for (int i = first; i < traps.Contraptions.Count; i++)
                {
                    line.Append(traps.Contraptions[i].Sprung ? '1' : '0');
                }

                line.Append(" | plates ");
                for (int i = firstPlate; i < traps.Plates.Count; i++)
                {
                    line.Append(traps.Plates[i].Presses);
                }

                line.Append(" | enemies");
                foreach (EnemyController enemy in _runner.EnemyOrder)
                {
                    line.Append(enemy == null ? " gone" : $" {enemy.Health.Model.Current:0}/{enemy.transform.position.x:0.0}/{enemy.transform.position.z:0.0}");
                }

                line.Append($" | captive {(_runner.Prisoner == null ? "none" : $"{_runner.Prisoner.Area} {_runner.Prisoner.transform.position.x:0.0} {_runner.Prisoner.transform.position.z:0.0} {(_runner.Prisoner.IsFree ? "free" : "held")}")}");
                line.Append($" | shrine {(_runner.Shrine == null ? "none" : _runner.Shrine.IsSpent ? "spent" : "lit")} danger {_runner.DangerLevel}");
                line.Append(_runner.Altar == null ? " | altar none" : $" | altar {_runner.Altar.transform.position.x:0.0} {_runner.Altar.transform.position.z:0.0}");
                line.Append($" | friends struck {CoopAvatar.BlowsSeen}");
                line.Append($" | steps heard {Deepfall.Audio.EnemySteps.Heard} enemies {Deepfall.Audio.FriendSteps.Heard} friends");
                line.Append($" | music {Deepfall.Audio.MusicDirector.Now} from {(Players.Local != null ? Players.Local.transform.position : Vector3.zero)}");
                Debug.Log(line.ToString());
            }
        }

        /// <summary>Half the things are set off by each player.</summary>
        private static IEnumerator SetOff(CoopTraps traps, int plate, int first)
        {
            yield return new WaitForSeconds(14f);
            for (int i = first; i < traps.Contraptions.Count; i++)
            {
                if ((i - first) % 2 == (CoopSession.IsHost ? 0 : 1) && !(traps.Contraptions[i] is FloorGrate))
                {
                    traps.Contraptions[i].Fire();
                }

                yield return new WaitForSeconds(0.5f);
            }

            if (!CoopSession.IsHost)
            {
                traps.Plates[plate].Press();
                for (int i = 0; i < 3 && Players.Local != null; i++)
                {
                    Players.Local.Health.ApplyDamage(new DamageInfo(1f, null, Vector3.forward, Players.Local.transform.position + Vector3.up, 0.2f));
                    yield return new WaitForSeconds(0.6f);
                }
            }
        }
    }
}
