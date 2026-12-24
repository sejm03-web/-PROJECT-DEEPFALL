using System.Collections;
using System.Text;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Testing (0.8.9): started with -deepfallStairsTrial in two copies, the group shares a log fire, sees the danger
    /// rise, takes the stairs as players do, and logs what each screen shows on both floors so they can be compared.
    /// </summary>
    public sealed class StairsTrial : MonoBehaviour
    {
        private static readonly Vector3 Apart = new Vector3(900f, 0f, 1100f);

        private DungeonRunner _runner;
        private CoopFires _fires;
        private LogPile _pile;

        public static void BeginIfWanted(DungeonRunner runner, CoopFires fires)
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallStairsTrial") < 0)
            {
                return;
            }

            StairsTrial trial = runner.gameObject.AddComponent<StairsTrial>();
            trial._runner = runner;
            trial._fires = fires;
        }

        private void Update()
        {
            // Nobody is to fall while the stairs are being tried; the fire is what is watched for healing.
            if (Players.Local != null && Players.Local.Health.Model.Current < 40f)
            {
                Players.Local.Health.Model.SetCurrent(40f);
            }
        }

        private IEnumerator Start()
        {
            if (_runner.Floor > 1)
            {
                Say($"fortune after the stairs: {_runner.Fortune}{_runner.FortuneAtExit}");
                yield return Watch(8);
                Say("done");
                yield return new WaitForSeconds(CoopSession.IsHost ? 3f : 1f);
                Application.Quit();
                yield break;
            }

            RoomTemplate room = Instantiate(_runner.Template("Room_GateHouse"), Apart, Quaternion.identity);
            _pile = _runner.LayLogPile(room.transform, Apart + new Vector3(4f, 0f, 4f));
            _fires.Watch(room.transform);
            yield return new WaitForSeconds(4f);
            PlayerMotor motor = Players.Local.GetComponent<PlayerMotor>();
            Say($"far from the stairs:{_runner.GatheredText(true)}");
            motor.Teleport(Apart + new Vector3(CoopSession.IsHost ? 3f : 5f, 0.1f, 4f), Quaternion.identity);
            Players.Local.Health.Model.SetCurrent(50f);
            yield return new WaitForSeconds(1.5f);
            if (!CoopSession.IsHost)
            {
                _pile.Interact(null);
            }

            if (CoopSession.IsHost)
            {
                // The host has seen the whole floor, so the stairs raise the group's Fortune (0.17.4).
                foreach (PlacedRoom seen in _runner.Layout.Rooms)
                {
                    _runner.Map.Find(seen);
                }
            }

            StartCoroutine(Watch(12));
            yield return new WaitForSeconds(4f);
            if (CoopSession.IsHost)
            {
                _runner.RaiseDangerNow();
            }

            // A Mimic the host brings, opened by the joined player: both screens must show it wake, and only they are held.
            if (CoopSession.IsHost)
            {
                _runner.SpawnMimic(Apart + new Vector3(8f, 0f, 4f), 0f);
            }

            yield return new WaitForSeconds(2f);
            var mimic = FindAnyObjectByType<Mimic>();
            Say($"mimic before: disguised {mimic != null && mimic.Disguised}");
            if (!CoopSession.IsHost && mimic != null)
            {
                Players.Local.Health.Model.SetCurrent(100f);
                // Out of the log fire's warmth, or its healing blurs what the bite cost.
                motor.Teleport(Apart + new Vector3(8f, 0.1f, 5.6f), Quaternion.Euler(0f, 180f, 0f));
                yield return new WaitForSeconds(1f);
                float before = Players.Local.Health.Model.Current;
                mimic.Interact(null);
                yield return new WaitUntil(() => !mimic.Disguised);
                Say($"mimic bite: {before - Players.Local.Health.Model.Current:0} of {Players.Local.Health.Model.Max:0}");
            }
            else
            {
                yield return new WaitForSeconds(1f);
            }

            yield return new WaitForSeconds(0.8f);
            MimicGrip grip = Players.Local.GetComponent<MimicGrip>();
            Say($"mimic after: disguised {mimic != null && mimic.Disguised}, holding me {grip != null && grip.Holding}, my health {Players.Local.Health.Model.Current:0}");
            if (CoopSession.IsHost && mimic != null)
            {
                // The host strikes it, which should free the joined player.
                mimic.Controller.Health.ApplyDamage(new DamageInfo(10f, Players.Local.gameObject, Vector3.forward, mimic.transform.position + Vector3.up * 0.5f, 0.1f));
            }

            yield return new WaitForSeconds(0.5f);
            Say($"mimic struck: holding me {grip != null && grip.Holding}, held {(grip != null ? grip.Lasted : 0f):0.0} s, its health {(mimic != null ? mimic.Controller.Health.Model.Current : 0f):0}");
            if (CoopSession.IsHost && mimic != null)
            {
                mimic.Controller.Health.ApplyDamage(new DamageInfo(9999f, Players.Local.gameObject, Vector3.forward, mimic.transform.position + Vector3.up * 0.5f, 0.1f));
            }

            // A Wraith (0.9.2): the joined player's blow goes through it, and holy water does not.
            if (CoopSession.IsHost)
            {
                _runner.SpawnWraith(Apart + new Vector3(12f, 0f, 9f), 0f);
            }

            yield return new WaitForSeconds(1.5f);
            var wraith = FindAnyObjectByType<Wraith>();
            EnemyController ghost = wraith != null ? wraith.GetComponent<EnemyController>() : null;
            float whole = ghost != null ? ghost.Health.Model.Max : 0f;
            if (!CoopSession.IsHost && ghost != null)
            {
                // Out of reach, so that it is not striking.
                Say($"wraith before: solid {ghost.IsSolid}, {ghost.State}");
                ghost.Health.ApplyDamage(new DamageInfo(20f, Players.Local.gameObject, Vector3.forward, ghost.transform.position + Vector3.up, 0.1f));
            }

            yield return new WaitForSeconds(0.6f);
            Say($"wraith struck: lost {(ghost != null ? whole - ghost.Health.Model.Current : -1f):0}");
            if (!CoopSession.IsHost && ghost != null)
            {
                ghost.Health.ApplyDamage(new DamageInfo(20f, Players.Local.gameObject, Vector3.forward, ghost.transform.position + Vector3.up, 0.1f) { Cause = "holy water" });
            }

            yield return new WaitForSeconds(0.6f);
            Say($"wraith doused: lost {(ghost != null ? whole - ghost.Health.Model.Current : -1f):0}");
            if (CoopSession.IsHost && ghost != null)
            {
                ghost.Health.ApplyDamage(new DamageInfo(9999f, Players.Local.gameObject, Vector3.forward, ghost.transform.position + Vector3.up, 0.1f) { Cause = "holy water" });
            }

            yield return new WaitForSeconds(3f);
            Say($"wraith at the end: {(ghost != null ? ghost.State.ToString() : "gone")}");
            Say($"mimic at the end: {(mimic != null ? mimic.Controller.State.ToString() : "gone")}, wounds {(mimic != null && mimic.Controller.TryGetComponent(out EnemyWounds marked) ? marked.Count : 0)}");
            motor.Teleport(_runner.StairsPosition + Vector3.right * (CoopSession.IsHost ? 1.9f : -1.9f) + Vector3.up * 0.4f, Quaternion.identity);
            yield return new WaitForSeconds(2f);
            Say($"at the stairs:{_runner.GatheredText(true)}; may go down {_runner.CanDescend}");

            // The joined player takes them, so the asking is tried too.
            if (!CoopSession.IsHost)
            {
                _runner.Descend();
            }

            yield return new WaitForSeconds(8f);
            Say("STILL HERE: the stairs did nothing");
            Application.Quit();
        }

        private IEnumerator Watch(int seconds)
        {
            for (int tick = Mathf.CeilToInt((float)CoopClock.Now) + 1, end = tick + seconds; tick < end; tick++)
            {
                while (CoopClock.Now < tick)
                {
                    yield return null;
                }

                var line = new StringBuilder($"{tick} | floor {_runner.Floor} seed {_runner.Seed} {PlaceLook.Name(_runner.Place)} | danger {_runner.DangerLevel} of {_runner.DangerCeiling}");
                if (_pile != null)
                {
                    line.Append($" | fire {(_pile.IsBurning ? "burning" : _pile.IsSpent ? "ash" : "unlit")} gave {_pile.Healed:0}");
                }

                line.Append($" | map {_runner.Map.FoundCount} rooms");
                line.Append(" | enemies");
                foreach (EnemyController enemy in _runner.EnemyOrder)
                {
                    line.Append(enemy == null ? " gone" : $" {enemy.Health.Model.Current:0}/{enemy.transform.position.x:0.0}/{enemy.transform.position.z:0.0}");
                }

                line.Append($" || mine: health {Players.Local.Health.Model.Current:0}");
                Say(line.ToString());
            }
        }

        private static void Say(string what) => Debug.Log($"DEEPFALL: stairs {what}");
    }
}
