using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Net
{
    /// <summary>
    /// Testing (0.15.5): with -deepfallLagTrial on both copies on one PC, every player's figure and one enemy run round
    /// circles set by the PC's own clock. Where each is seen on the other copy tells exactly how late it is seen. The
    /// joined copy then opens chests and picks things up, and times how long each takes to respond.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LagTrial : MonoBehaviour
    {
        private const float Radius = 3f;
        private const float Speed = 5f;
        private const float Settle = 4f;
        private const float Measure = 14f;

        public static readonly bool Wanted = Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallLagTrial") >= 0;
        private static readonly Vector3 PlayerCentre = new Vector3(900f, 0f, 900f);
        private static readonly Vector3 EnemyCentre = new Vector3(940f, 0f, 900f);

        private DungeonRunner _runner;
        private EnemyController _enemy;
        private bool _measuring;
        private readonly List<float> _players = new List<float>();
        private readonly List<float> _enemies = new List<float>();

        /// <summary>True while this copy's own figure runs its circle rather than following the player.</summary>
        public static bool Running { get; private set; }

        public static void Begin(DungeonRunner runner) => runner.gameObject.AddComponent<LagTrial>()._runner = runner;

        private static double Clock => DateTime.UtcNow.TimeOfDay.TotalSeconds;

        public static Vector3 PlayerNow => On(PlayerCentre);

        private static Vector3 On(Vector3 centre)
        {
            double angle = Clock * Speed / Radius % (2.0 * Math.PI);
            return centre + new Vector3((float)Math.Cos(angle), 0f, (float)Math.Sin(angle)) * Radius;
        }

        /// <summary>How long ago the clock's circle passed through where something is seen now, in milliseconds.</summary>
        private static float Late(Vector3 seen, Vector3 centre)
        {
            double now = Clock * Speed / Radius;
            double at = Math.Atan2(seen.z - centre.z, seen.x - centre.x);
            double behind = Math.IEEERemainder(now - at, 2.0 * Math.PI);
            return (float)(behind * Radius / Speed * 1000.0);
        }

        private IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            foreach (EnemyController enemy in _runner.EnemyOrder)
            {
                if (enemy != null && enemy.State != EnemyState.Dormant && !enemy.Untouchable && enemy.GetComponent<AbbotBoss>() == null)
                {
                    _enemy = enemy;
                    break;
                }
            }

            if (CoopSession.IsHost && _enemy != null)
            {
                _enemy.enabled = false;
                if (_enemy.TryGetComponent(out NavMeshAgent agent))
                {
                    agent.enabled = false;
                }
            }

            Running = true;
            yield return new WaitForSecondsRealtime(Settle);
            _measuring = true;
            yield return new WaitForSecondsRealtime(Measure);
            _measuring = false;
            string who = CoopSession.IsHost ? "host" : "joined";
            Report($"{who} sees a friend", _players);
            Evenness($"{who} sees a friend", _playerSteps);
            if (!CoopSession.IsHost)
            {
                Report("joined sees an enemy", _enemies);
                Evenness("joined sees an enemy", _enemySteps);
                yield return Loot();
            }

            if (!Application.isBatchMode)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.dataPath, "..", "lag.png"));
            }

            yield return new WaitForSecondsRealtime(CoopSession.IsHost ? 9f : 0.5f);
            Debug.Log("DEEPFALL: lag done");
            Application.Quit();
        }

        private void Update()
        {
            if (Running && CoopSession.IsHost && _enemy != null)
            {
                _enemy.transform.position = On(EnemyCentre);
            }
        }

        private void LateUpdate()
        {
            if (!_measuring)
            {
                return;
            }

            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar != null && !avatar.IsOwner)
                {
                    _players.Add(Late(avatar.transform.position, PlayerCentre));
                    Stride(_playerSteps, avatar.transform.position, ref _playerWas);
                }
            }

            if (!CoopSession.IsHost && _enemy != null)
            {
                _enemies.Add(Late(_enemy.transform.position, EnemyCentre));
                Stride(_enemySteps, _enemy.transform.position, ref _enemyWas);
            }
        }

        private readonly List<float> _playerSteps = new List<float>();
        private readonly List<float> _enemySteps = new List<float>();
        private Vector3 _playerWas;
        private Vector3 _enemyWas;

        /// <summary>How far it moved this frame, as a share of what steady running would be: 1 is perfectly even.</summary>
        private static void Stride(List<float> steps, Vector3 now, ref Vector3 was)
        {
            if (was != Vector3.zero)
            {
                steps.Add(Vector3.Distance(now, was) / (Speed * Time.unscaledDeltaTime));
            }

            was = now;
        }

        private static void Evenness(string what, List<float> steps)
        {
            int stalls = steps.FindAll(step => step < 0.5f).Count;
            int leaps = steps.FindAll(step => step > 1.5f).Count;
            steps.Sort();
            if (steps.Count > 0)
            {
                Debug.Log($"DEEPFALL: lag {what} moves: {100f * stalls / steps.Count:0.0}% of frames stall, {100f * leaps / steps.Count:0.0}% leap, 5-95% {steps[(int)(steps.Count * 0.05f)]:0.00} to {steps[(int)(steps.Count * 0.95f)]:0.00}, furthest {steps[steps.Count - 1]:0.0} times a stride");
            }
        }

        private static void Report(string what, List<float> late)
        {
            if (late.Count == 0)
            {
                Debug.Log($"DEEPFALL: lag {what}: nothing seen");
                return;
            }

            late.Sort();
            float At(float share) => late[Mathf.Clamp(Mathf.RoundToInt(share * (late.Count - 1)), 0, late.Count - 1)];
            Debug.Log($"DEEPFALL: lag {what}: usually {At(0.5f):0} ms late, between {At(0.05f):0} and {At(0.95f):0}, worst {At(1f):0} ({late.Count} frames)");
        }

        private IEnumerator Loot()
        {
            PlayerInventory inventory = Players.Local.GetComponent<PlayerInventory>();
            var react = new List<float>();
            var ready = new List<float>();
            foreach (LootContainer container in FindObjectsByType<LootContainer>())
            {
                if (react.Count >= 8 || LootContainer.OpenShared == null)
                {
                    break;
                }

                if (container.WasSearched || container.Sealed || !container.IsAvailable || container.GetComponentInParent<EnemyController>() != null)
                {
                    continue;
                }

                float asked = Time.realtimeSinceStartup;
                if (!LootContainer.OpenShared(container, inventory))
                {
                    continue;
                }

                float reacted = -1f;
                while (inventory.OpenContainerTarget != container && Time.realtimeSinceStartup - asked < 2f)
                {
                    reacted = reacted < 0f && container.WasSearched ? Time.realtimeSinceStartup : reacted;
                    yield return null;
                }

                float opened = Time.realtimeSinceStartup;
                react.Add(((reacted < 0f ? opened : reacted) - asked) * 1000f);
                ready.Add((opened - asked) * 1000f);
                yield return new WaitForSecondsRealtime(0.1f);
            }

            Report("chest responds", react);
            Report("chest shows its contents", ready);

            var taken = new List<float>();
            foreach (WorldItem item in FindObjectsByType<WorldItem>())
            {
                if (taken.Count >= 5)
                {
                    break;
                }

                float asked = Time.realtimeSinceStartup;
                if (WorldItem.PickUpShared == null || !WorldItem.PickUpShared(item, inventory))
                {
                    continue;
                }

                while (item != null && item.GetComponent<Collider>().enabled && Time.realtimeSinceStartup - asked < 2f)
                {
                    yield return null;
                }

                taken.Add((Time.realtimeSinceStartup - asked) * 1000f);
                yield return new WaitForSecondsRealtime(0.1f);
            }

            Report("item leaves the floor", taken);
        }
    }
}
