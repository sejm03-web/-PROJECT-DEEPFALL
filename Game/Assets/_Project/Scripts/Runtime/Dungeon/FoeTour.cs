using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (-deepfallFoes with part "look" of -deepfallUiShots): sets every kind of enemy on the player in turn, in a
    /// real room, and photographs each as the player sees it: before it notices, then as it comes and strikes (0.20.1).
    /// </summary>
    public static class FoeTour
    {
        private const int Wide = 640, High = 400, Across = 4;

        public static IEnumerator Run(DungeonRunner runner, Camera eye, string place)
        {
            var motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (motor == null || !Clear(runner, out Vector3 stand, out Vector3 start))
            {
                yield break;
            }

            // Added before the first blow, as a body looks for its filters only once.
            motor.gameObject.AddComponent<Unhurt>();

            // The kinds are the prefabs that the dungeon has to hand, which belong to no scene.
            var kinds = new List<EnemyController>();
            foreach (EnemyController each in Resources.FindObjectsOfTypeAll<EnemyController>())
            {
                if (!each.gameObject.scene.IsValid())
                {
                    kinds.Add(each);
                }
            }

            kinds.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            foreach (Renderer own in motor.GetComponentsInChildren<Renderer>())
            {
                own.forceRenderingOff = true;
            }

            var page = new Texture2D(Wide * Across, High * kinds.Count, TextureFormat.RGB24, false);
            var small = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            for (int row = 0; row < kinds.Count; row++)
            {
                motor.Teleport(stand, Quaternion.LookRotation(start - stand));
                EnemyController foe = Object.Instantiate(kinds[row], start, Quaternion.LookRotation(stand - start));
                foe.name = kinds[row].name;
                for (int shot = 0; shot < Across; shot++)
                {
                    float until = Time.time + (shot == 0 ? 0.25f : shot == 1 ? 0.9f : 0.75f);
                    while (Time.time < until && foe != null)
                    {
                        Players.Local.Health.Heal(1000f);
                        Watch(eye, motor.transform.position, foe);
                        yield return null;
                    }

                    if (foe == null)
                    {
                        break;
                    }

                    yield return new WaitForEndOfFrame();
                    Texture2D seen = ScreenCapture.CaptureScreenshotAsTexture();
                    Graphics.Blit(seen, small);
                    Object.Destroy(seen);
                    RenderTexture.active = small;
                    page.ReadPixels(new Rect(0, 0, Wide, High), shot * Wide, (kinds.Count - 1 - row) * High);
                    RenderTexture.active = null;
                    Debug.Log($"DEEPFALL: foes {row} {foe.name} {shot}: {foe.State}, {Vector3.Distance(foe.transform.position, motor.transform.position):0.0} m away.");
                    if (shot == 0)
                    {
                        foe.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, (start - stand).normalized, foe.transform.position + Vector3.up, 0f));
                    }
                }

                if (foe != null)
                {
                    Object.Destroy(foe.gameObject);
                }

                yield return null;
            }

            page.Apply();
            string folder = Path.Combine(Application.dataPath, "..", "UiShots");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"look_{place}_foes.png"), page.EncodeToPNG());
            Object.Destroy(page);
            Object.Destroy(small);
            Debug.Log($"DEEPFALL: foes: {kinds.Count} kinds photographed in {place}.");
            yield return Cost(eye, motor, kinds, stand, start);
        }

        /// <summary>What ten enemies fighting in view cost a frame, and how much of that is their cloth, with no limit on the frame rate.</summary>
        private static IEnumerator Cost(Camera eye, PlayerMotor motor, List<EnemyController> kinds, Vector3 stand, Vector3 start)
        {
            (int vsync, int target) = (QualitySettings.vSyncCount, Application.targetFrameRate);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            motor.Teleport(stand, Quaternion.LookRotation(start - stand));
            Vector3 back = (stand - start).normalized;
            eye.transform.SetPositionAndRotation(stand + back * 1.2f + Vector3.up * 2.3f, Quaternion.LookRotation((start - stand).normalized + Vector3.down * 0.45f));
            var crowd = new List<EnemyController>();
            foreach (string part in new[] { "empty", "ten", "ten, cloth still", "ten again" })
            {
                if (part == "ten")
                {
                    for (int i = 0; i < 10; i++)
                    {
                        EnemyController kind = kinds.Find(each => each.name == (i % 5 == 0 ? "Brigand" : i % 5 == 1 ? "DrownedHollow" : i % 5 == 2 ? "RavenousHollow" : i % 5 == 3 ? "HulkingHollow" : "Hollow"));
                        Vector3 spot = On(start + Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward * (i % 2 == 0 ? 0.7f : 1.5f));
                        crowd.Add(Object.Instantiate(kind, spot, Quaternion.LookRotation(back)));
                    }
                }

                foreach (EnemyController foe in crowd.FindAll(each => each != null))
                {
                    foreach (LooseParts loose in foe.GetComponentsInChildren<LooseParts>())
                    {
                        loose.enabled = part != "ten, cloth still";
                    }
                }

                yield return new WaitForSeconds(1f);
                var frames = new List<float>();
                float until = Time.time + 4f;
                while (Time.time < until)
                {
                    Players.Local.Health.Heal(1000f);
                    frames.Add(Time.unscaledDeltaTime * 1000f);
                    yield return null;
                }

                frames.Sort();
                Debug.Log($"DEEPFALL: foes cost, {part}: half under {frames[frames.Count / 2]:0.00} ms, 95% {frames[frames.Count * 95 / 100]:0.00}, 99% {frames[frames.Count * 99 / 100]:0.00}, {frames.Count} frames, {crowd.FindAll(each => each != null && !each.Health.IsDead).Count} standing.");
            }

            (QualitySettings.vSyncCount, Application.targetFrameRate) = (vsync, target);
        }

        /// <summary>Lets every blow land without hurting, so that the tour always reaches its end.</summary>
        private sealed class Unhurt : MonoBehaviour, IDamageFilter
        {
            public void Filter(ref DamageInfo info) => info.Amount = 0f;
        }

        /// <summary>The largest room with open floor for the two of them to stand facing one another.</summary>
        private static bool Clear(DungeonRunner runner, out Vector3 stand, out Vector3 start)
        {
            var rooms = new List<RoomTemplate>(runner.BuiltRooms);
            rooms.Sort((a, b) => (b.Width * b.Depth).CompareTo(a.Width * a.Depth));
            foreach (RoomTemplate room in rooms)
            {
                Vector3 middle = room.transform.TransformPoint(new Vector3(room.Width * RoomTemplate.CellSize * 0.5f, 0f, room.Depth * RoomTemplate.CellSize * 0.5f));
                for (int turn = 0; turn < 8; turn++)
                {
                    Vector3 way = Quaternion.Euler(0f, turn * 45f, 0f) * Vector3.forward;
                    stand = On(middle - way * 2f);
                    start = On(middle + way * 1.8f);
                    if (Vector3.Distance(stand, start) > 3.4f && Mathf.Abs(stand.y - start.y) < 0.2f
                        && !Physics.CheckCapsule(stand + Vector3.up * 0.8f, start + Vector3.up * 0.8f, 0.6f, ~(1 << Players.Local.gameObject.layer), QueryTriggerInteraction.Ignore))
                    {
                        return true;
                    }
                }
            }

            stand = start = Vector3.zero;
            Debug.LogWarning("DEEPFALL: foes: no room with a clear floor.");
            return false;
        }

        private static Vector3 On(Vector3 at) => NavMesh.SamplePosition(at, out NavMeshHit near, 4f, NavMesh.AllAreas) ? near.position : at;

        /// <summary>The player's own eyes, turned to the enemy's middle.</summary>
        private static void Watch(Camera eye, Vector3 stand, EnemyController foe)
        {
            Vector3 from = stand + Vector3.up * 1.62f, to = foe.transform.position + Vector3.up * 0.95f;
            eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            eye.fieldOfView = 60f;
        }
    }
}
