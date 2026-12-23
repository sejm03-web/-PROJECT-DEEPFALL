using System.Collections;
using System.Collections.Generic;
using Deepfall.Enemies;
using Deepfall.Traps;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>For testing builds: pictures of this floor's furnished rooms, each sort of enemy and a fire vent burning (0.8.5).</summary>
    public static class VarietyTrial
    {
        public static IEnumerator Run(System.Func<string, IEnumerator> picture)
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            if (runner == null)
            {
                yield break;
            }

            var camera = new GameObject("VarietyCamera").AddComponent<Camera>();
            camera.depth = 50f;
            camera.fieldOfView = 78f;
            var lamp = camera.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 14f;
            lamp.intensity = 3f;

            // The rooms with the most furniture, from in front of it.
            SetPiece[] pieces = Object.FindObjectsByType<SetPiece>();
            Debug.Log($"DEEPFALL: variety trial: {pieces.Length} arrangements in {runner.BuiltRooms.Count} rooms, {Object.FindObjectsByType<FlameVent>().Length} fire vents.");
            var shown = new HashSet<string>();
            foreach (SetPiece piece in pieces)
            {
                if (shown.Count >= 8 || !shown.Add(piece.name))
                {
                    continue;
                }

                foreach (float aside in new[] { 1.1f, -1.1f, 0f })
                {
                    camera.transform.position = piece.transform.position + piece.transform.forward * 3.2f + piece.transform.right * aside + Vector3.up * 1.7f;
                    if (!Physics.CheckSphere(camera.transform.position, 0.45f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        break;
                    }
                }

                camera.transform.LookAt(piece.transform.position + Vector3.up * 0.7f);
                yield return new WaitForSeconds(0.2f);
                yield return picture($"11_{piece.name.Replace("(Clone)", string.Empty)}");
            }

            Vector3 middle = runner.StartPosition;
            var line = new List<GameObject>();
            for (int i = 0; i < runner.Strains.Count; i++)
            {
                EnemyController enemy = Object.Instantiate(runner.Strains[i], middle + new Vector3((i - 1.5f) * 1.1f, 0f, 3.6f), Quaternion.Euler(0f, 180f, 0f));
                enemy.MakeDormant(lying: false);
                line.Add(enemy.gameObject);
            }

            camera.transform.position = middle + new Vector3(0f, 1.5f, 0.7f);
            camera.transform.LookAt(middle + new Vector3(0f, 1f, 3.6f));
            yield return new WaitForSeconds(0.6f);
            yield return picture("11_strains");
            foreach (GameObject thing in line)
            {
                Object.Destroy(thing);
            }

            FlameVent vent = Object.Instantiate(runner.Hazards[0], middle + Vector3.forward * 3.6f, Quaternion.identity).GetComponent<FlameVent>();
            float limit = Time.time + 12f;
            while (vent.Current != FlameVent.Stage.Burning && Time.time < limit)
            {
                yield return null;
            }

            yield return new WaitForSeconds(0.3f);
            yield return picture("11_vent");
            Object.Destroy(vent.gameObject);
            Object.Destroy(camera.gameObject);
            yield return null;
        }
    }
}
