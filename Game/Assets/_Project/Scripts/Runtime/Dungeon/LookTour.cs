using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (part "look" of -deepfallUiShots): photographs a floor as the game really draws it, at a player's height: every
    /// room, and barrels, chests, doorways and stairs from close by (0.12.13).
    /// </summary>
    public static class LookTour
    {
        private const int Wide = 640, High = 360, Across = 4;

        public static IEnumerator Run()
        {
            var runner = Object.FindAnyObjectByType<DungeonRunner>();
            Camera main = Camera.main;
            if (runner == null || main == null)
            {
                yield break;
            }

            foreach (EnemyController enemy in Object.FindObjectsByType<EnemyController>())
            {
                enemy.gameObject.SetActive(false);
            }

            foreach (UnityEngine.UIElements.UIDocument screen in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>())
            {
                screen.enabled = false;
            }

            var eye = new GameObject("TourEye").AddComponent<Camera>();
            // Fires go out far from the player's eyes, so for the tour these are the player's eyes.
            eye.tag = "MainCamera";
            main.tag = "Untagged";
            eye.CopyFrom(main);
            eye.depth = main.depth + 10f;
            eye.fieldOfView = 70f;
            UniversalAdditionalCameraData data = eye.GetUniversalAdditionalCameraData(), had = main.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = had.renderPostProcessing;
            data.antialiasing = had.antialiasing;
            data.volumeLayerMask = had.volumeLayerMask;
            string place = runner.Place.ToString();
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallFoes") >= 0)
            {
                yield return FoeTour.Run(runner, eye, place);
                yield break;
            }

            var views = new List<(Vector3 from, Vector3 to)>();
            foreach (RoomTemplate room in runner.BuiltRooms)
            {
                float across = room.Width * RoomTemplate.CellSize, deep = room.Depth * RoomTemplate.CellSize;
                Vector3 middle = room.transform.TransformPoint(new Vector3(across * 0.5f, 1.2f, deep * 0.5f));
                foreach (Vector3 corner in new[] { new Vector3(2f, 0f, 2f), new Vector3(across - 2f, 0f, deep - 2f) })
                {
                    if (NavMesh.SamplePosition(room.transform.TransformPoint(corner), out NavMeshHit near, 5f, NavMesh.AllAreas))
                    {
                        views.Add((near.position + Vector3.up * 1.6f, middle));
                    }
                }
            }

            foreach (Renderer each in Object.FindObjectsByType<Renderer>())
            {
                // Rooms are made of large pieces. Nothing in them is.
                if (each.enabled && each.bounds.size.magnitude > 5f && each.transform.root.name != "Player" && (each.transform.parent == null || each.transform.parent.name != "Structure"))
                {
                    string path = each.name;
                    for (Transform t = each.transform.parent; t != null; t = t.parent)
                    {
                        path = t.name + "/" + path;
                    }

                    Debug.Log($"DEEPFALL: look large: {each.bounds.size:0.0} at {each.bounds.center:0.0} scale {each.transform.lossyScale:0.00} {path}");
                }
            }

            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallNear") is int asked && asked >= 0)
            {
                Vector3 at = views[int.Parse(System.Environment.GetCommandLineArgs()[asked + 1])].from;
                foreach (Renderer each in Object.FindObjectsByType<Renderer>())
                {
                    if (each.enabled && each.bounds.SqrDistance(at) < 9f)
                    {
                        Mesh mesh = each is SkinnedMeshRenderer skin ? skin.sharedMesh : each.GetComponent<MeshFilter>()?.sharedMesh;
                        Debug.Log($"DEEPFALL: look near: {each.GetType().Name} {each.transform.root.name}/{each.transform.parent?.parent?.name}/{each.transform.parent?.name}/{each.name} bounds {each.bounds.size:0.00} at {each.bounds.center:0.00} scale {each.transform.lossyScale:0.00} mesh {mesh?.name} {mesh?.bounds.size:0.00} made of {each.sharedMaterial?.name}");
                    }
                }
            }

            yield return Sheet(eye, $"{place}_rooms", views);

            views.Clear();
            var sorts = new Dictionary<string, int>();
            foreach (LootContainer each in Object.FindObjectsByType<LootContainer>())
            {
                sorts.TryGetValue(each.name, out int count);
                sorts[each.name] = count + 1;
                if (count < 3)
                {
                    Near(views, each.transform.position + Vector3.up * 0.4f, 1.9f);
                }
            }

            foreach (Transform each in Object.FindObjectsByType<Transform>())
            {
                if (each.name.StartsWith("Dressing_Furniture/") || each.name.StartsWith("Dressing_Clutter/"))
                {
                    sorts.TryGetValue(each.name, out int count);
                    sorts[each.name] = count + 1;
                    if (count < 1)
                    {
                        Near(views, each.position + Vector3.up * 0.5f, 2.3f);
                    }
                }
            }

            yield return Sheet(eye, $"{place}_things", views);

            views.Clear();
            int doors = 0;
            foreach (Door door in Object.FindObjectsByType<Door>())
            {
                if (doors++ >= 6)
                {
                    break;
                }

                Vector3 middle = door.Centre;
                middle.y = 1.4f;
                foreach (Vector3 way in new[] { door.transform.forward, -door.transform.forward })
                {
                    views.Add((middle + way * 3f + door.transform.right * 0.6f + Vector3.up * 0.2f, middle));
                }
            }

            yield return Sheet(eye, $"{place}_doors_shut", views);
            foreach (Door door in Object.FindObjectsByType<Door>())
            {
                door.MatchOthers(true, 100f, 0f, false);
            }

            yield return new WaitForSeconds(1.5f);
            for (int i = 1; i < views.Count; i += 2)
            {
                // And close by, along the stones.
                Vector3 to = views[i].to;
                views[i] = (to + (views[i].from - to) * 0.45f, to + Vector3.Cross(Vector3.up, views[i].from - to).normalized * 0.9f);
            }

            yield return Sheet(eye, $"{place}_doors_open", views);

            views.Clear();
            foreach (Transform each in Object.FindObjectsByType<Transform>())
            {
                if (each.name.StartsWith("Stair") && each.childCount > 3)
                {
                    var bounds = new Bounds();
                    foreach (Renderer part in each.GetComponentsInChildren<Renderer>())
                    {
                        if (bounds.size == Vector3.zero)
                        {
                            bounds = part.bounds;
                        }

                        bounds.Encapsulate(part.bounds);
                    }

                    if (bounds.size != Vector3.zero && views.Count < 24)
                    {
                        Near(views, bounds.center, 4.5f);
                        Near(views, bounds.center, 3f, 3);
                    }
                }
            }

            yield return Sheet(eye, $"{place}_stairs", views);
            Object.Destroy(eye.gameObject);
            Debug.Log($"DEEPFALL: look: toured {place}, seed {runner.Seed}.");
        }

        /// <summary>A place to stand and look at something from, with nothing in between.</summary>
        private static void Near(List<(Vector3, Vector3)> views, Vector3 at, float away, int first = 0)
        {
            for (int i = 0; i < 8; i++)
            {
                Vector3 from = at + Quaternion.Euler(0f, (i + first) * 45f + 20f, 0f) * Vector3.forward * away;
                if (NavMesh.SamplePosition(from, out NavMeshHit near, 1.2f, NavMesh.AllAreas) && Vector3.Distance(near.position + Vector3.up * 0.5f, at) < away + 2f
                    && !Physics.Linecast(near.position + Vector3.up * 1.6f, Vector3.Lerp(at, near.position + Vector3.up * 1.6f, 0.4f), ~0, QueryTriggerInteraction.Ignore))
                {
                    views.Add((near.position + Vector3.up * 1.6f, at));
                    return;
                }
            }
        }

        /// <summary>What stands in the middle of the picture, and to its left and right.</summary>
        private static string Ahead(Camera eye)
        {
            string seen = "";
            foreach (float x in new[] { 0.5f, 0.15f, 0.85f })
            {
                if (Physics.Raycast(eye.ViewportPointToRay(new Vector3(x, 0.45f, 0f)), out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                {
                    var look = hit.collider.GetComponent<Renderer>();
                    seen += $" {hit.collider.transform.parent?.name}/{hit.collider.name} ({(look != null && look.sharedMaterial != null ? look.sharedMaterial.name : "bare")})";
                }
            }

            return seen;
        }

        private static IEnumerator Sheet(Camera eye, string name, List<(Vector3 from, Vector3 to)> views)
        {
            if (views.Count == 0)
            {
                yield break;
            }

            int rows = (views.Count + Across - 1) / Across;
            var page = new Texture2D(Wide * Across, High * rows, TextureFormat.RGB24, false);
            var small = new RenderTexture(Wide, High, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            for (int i = 0; i < views.Count; i++)
            {
                eye.transform.SetPositionAndRotation(views[i].from, Quaternion.LookRotation(views[i].to - views[i].from));
                yield return null;
                yield return new WaitForEndOfFrame();
                Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
                Graphics.Blit(shot, small);
                Object.Destroy(shot);
                RenderTexture.active = small;
                page.ReadPixels(new Rect(0, 0, Wide, High), i % Across * Wide, (rows - 1 - i / Across) * High);
                RenderTexture.active = null;
                Debug.Log($"DEEPFALL: look {name} {i}: from {views[i].from:0.00} to {views[i].to:0.00}, {Ahead(eye)}");
            }

            page.Apply();
            string folder = Path.Combine(Application.dataPath, "..", "UiShots");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"look_{name}.png"), page.EncodeToPNG());
            Object.Destroy(page);
            Object.Destroy(small);
        }
    }
}
