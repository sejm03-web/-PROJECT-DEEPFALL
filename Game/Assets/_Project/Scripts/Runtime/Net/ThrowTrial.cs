using System;
using System.Collections;
using System.IO;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Testing (0.7.2): with -deepfallThrowTrial on both copies, the joined player throws a firebomb, a knife, a rock,
    /// a smoke bomb, a grenade and holy water (0.7.3) at enemies and then dies. The host logs what each did to its enemies, pictures the body, and quits.
    /// </summary>
    public sealed class ThrowTrial : MonoBehaviour
    {
        public static bool Wanted => Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallThrowTrial") >= 0;

        private DungeonRunner _runner;
        private ItemCatalogue _catalogue;
        private Material _material;

        public static void Begin(DungeonRunner runner, ItemCatalogue catalogue, Material material)
        {
            ThrowTrial trial = runner.gameObject.AddComponent<ThrowTrial>();
            trial._runner = runner;
            trial._catalogue = catalogue;
            trial._material = material;
        }

        private IEnumerator Start()
        {
            yield return CoopSession.IsHost ? Watch() : Act();
        }

        private IEnumerator Act()
        {
            yield return new WaitForSeconds(4f);
            Transform player = Players.Local.transform;
            if (_runner.Prisoner != null)
            {
                _runner.Prisoner.Break();
            }

            if (_runner.Shrine != null)
            {
                _runner.Shrine.Touch();
            }

            // As running past each beast would: the host's must hear it (0.17.15).
            int beasts = 0;
            foreach (EnemyController beast in _runner.EnemyOrder)
            {
                if (beast != null && beast.Definition.hearsFootsteps && beast.State != EnemyState.Dead)
                {
                    beasts++;
                    CoopHooks.PlayerStep?.Invoke(beast.transform.position + Vector3.right * 3f, BeastRules.FootstepRadius(true, false, 1f));
                }
            }

            Debug.Log($"DEEPFALL: throw trial: ran past {beasts} beasts.");
            yield return new WaitForSeconds(0.5f);

            // As a musket would, from where this player stands: the host's enemies must hear it (0.17.14).
            CoopHooks.PlayerNoise?.Invoke(player.position, 55f);
            int next = 0;
            foreach (string name in new[] { "Firebomb", "ThrowingKnife", "Rock", "SmokeBomb", "HolyWater", "PowderGrenade" })
            {
                EnemyController target = null;
                bool wantsUndead = name == "HolyWater";
                int at = -1;
                for (int tried = 0; tried < _runner.EnemyOrder.Count * 2 && target == null; tried++)
                {
                    at = next++ % _runner.EnemyOrder.Count;
                    EnemyController enemy = _runner.EnemyOrder[at];
                    bool fit = enemy != null && enemy.State != EnemyState.Dormant && enemy.State != EnemyState.Dead && enemy.Definition.armour <= 0f;
                    target = fit && (!wantsUndead || enemy.Definition.undead || tried >= _runner.EnemyOrder.Count) ? enemy : null;
                }

                ItemDefinition item = _catalogue.Find(name);
                if (target == null || item == null)
                {
                    Debug.LogError($"DEEPFALL: throw trial: nothing to throw {name} at.");
                    continue;
                }

                Vector3 chest = target.transform.position + Vector3.up;
                PlayerThrowing.Launch(item.throwable, player.gameObject, chest + target.transform.forward * 1.2f, -target.transform.forward * 9f,
                    player.GetComponentsInChildren<Collider>(), _material);
                Debug.Log($"DEEPFALL: throw trial: threw {name} at {target.name}, enemy {at}, {(target.Definition.undead ? "undead" : "living")}, {target.Health.Model.Current:0} left.");
                yield return new WaitForSeconds(item.throwable.fuse + 1.5f);
            }

            // The host has brought a Barrow Knight: struck here, counted there (0.7.4).
            EnemyController knight = null;
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                knight = enemy != null && enemy.name == "TrialKnight" ? enemy : knight;
            }

            if (knight == null)
            {
                Debug.LogError("DEEPFALL: knight trial: the host's Knight never came.");
            }
            else
            {
                yield return KnightTrial.Strike(knight);
            }

            yield return new WaitForSeconds(3f);
            Health health = Players.Local.Health;
            health.ApplyDamage(DamageInfo.Environmental(10000f));
            yield return new WaitForSeconds(1.5f);
            if (PlayerDowned.Local != null)
            {
                PlayerDowned.Local.BleedOut();
            }

            yield return new WaitForSeconds(12f);
            Application.Quit();
        }

        /// <summary>Pictures a burst from the most open side: the blast at once, the rest a moment later.</summary>
        private IEnumerator PictureBurst(Vector3 at, int number)
        {
            Vector3 best = Vector3.back;
            float room = 0f;
            for (int i = 0; i < 12; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
                float clear = Physics.Raycast(at + Vector3.up, way, out RaycastHit hit, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 9f;
                if (clear > room)
                {
                    (best, room) = (way, clear);
                }
            }

            Camera usual = Camera.main;
            usual.enabled = false;
            var camera = new GameObject("BurstCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.tag = "MainCamera";
            camera.fieldOfView = 65f;
            camera.transform.position = at + Vector3.up * 1.7f + best * Mathf.Max(1f, room - 0.5f);
            camera.transform.LookAt(at + Vector3.up * 0.6f);
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 14f;
            lamp.intensity = 5f;
            yield return new WaitForSeconds(number == 1 ? 1.2f : 0.12f);
            yield return new WaitForEndOfFrame();
            string folder = Path.Combine(Application.dataPath, "..", "UiShots");
            Directory.CreateDirectory(folder);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"burst_{number}.png"));
            yield return null;
            Destroy(camera.gameObject);
            usual.enabled = true;
        }

        private IEnumerator Watch()
        {
            // Not before the other player's floor has loaded.
            yield return new WaitForSeconds(8f);
            float waited = 0f;
            Transform far = _runner.EnemyOrder[_runner.EnemyOrder.Count - 1].transform;
            EnemyController knight = _runner.SpawnKnight(far.position + far.forward, far.eulerAngles.y);
            Debug.Log($"DEEPFALL: knight trial: brought with {knight.Health.Model.Current:0} health.");
            FallenPlayer body = null;
            int pictured = 0;
            while (body == null && waited < 45f)
            {
                waited += Time.deltaTime;
                body = FindAnyObjectByType<FallenPlayer>();
                CoopThrows throws = GetComponent<CoopThrows>();
                if (throws.Bursts > pictured)
                {
                    pictured = throws.Bursts;
                    yield return PictureBurst(throws.LastBurst, pictured);
                }

                yield return null;
            }

            for (int i = 0; i < _runner.EnemyOrder.Count; i++)
            {
                EnemyController enemy = _runner.EnemyOrder[i];
                if (enemy == null || enemy.Health.Model.Normalised < 1f)
                {
                    Debug.Log($"DEEPFALL: throw trial: enemy {i} hurt, {(enemy == null ? 0f : enemy.Health.Model.Current):0} left.");
                }
            }

            Debug.Log($"DEEPFALL: throw trial: throws seen {GetComponent<CoopThrows>().Seen}, bursts {GetComponent<CoopThrows>().Bursts}, body {(body != null ? "found" : "missing")}.");
            if (body != null)
            {
                yield return new WaitForSeconds(3f);
                var camera = new GameObject("BodyCamera").AddComponent<Camera>();
                camera.depth = 50f;
                camera.fieldOfView = 45f;
                camera.transform.position = body.Figure.Hips + new Vector3(1.7f, 2f, 0.6f);
                camera.transform.LookAt(body.Figure.Hips);
                var lamp = camera.gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 8f;
                lamp.intensity = 6f;
                yield return null;
                yield return new WaitForEndOfFrame();
                string folder = Path.Combine(Application.dataPath, "..", "UiShots");
                Directory.CreateDirectory(folder);
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "fallen_friend.png"));
                Debug.Log($"DEEPFALL: throw trial: body limp {body.Figure.IsLimp}, a person {body.Figure.IsPerson}, hips {body.Figure.Hips.y - body.transform.position.y:0.00} m, searchable {body.GetComponent<LootContainer>() != null}.");
            }

            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
