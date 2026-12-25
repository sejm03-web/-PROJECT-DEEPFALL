using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Deepfall.UI
{
    /// <summary>Testing: photographs the main menu, the save slots and the loading screen, and takes the pictures they show (0.19.8).</summary>
    public sealed partial class UiShots
    {
        /// <summary>The start-up scene as it plays, then the menu it opens on (0.20.2).</summary>
        private IEnumerator OpeningShots()
        {
            for (float waited = 0f; Opening.At <= 0f && waited < 10f; waited += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            foreach (float at in new[] { 0.5f, 1.4f, 2.0f, 2.3f, 2.6f, 2.9f, 3.2f, 4.1f, 5.4f, 8.0f })
            {
                yield return new WaitUntil(() => Opening.At >= at || !Opening.Playing);
                Debug.Log($"DEEPFALL opening: {Opening.At:0.00} s, playing {Opening.Playing}, music waits {Deepfall.Audio.MusicDirector.Waiting}");
                yield return Snap($"10f_opening_{at:0.0}");
            }

            yield return new WaitWhile(() => Opening.Playing);
            yield return new WaitForSecondsRealtime(0.35f);
            yield return Snap("10f_opening_lifts");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("10f_opening_menu");
        }

        private IEnumerator MainShots(HubController hub)
        {
            (int size, bool plain) = (Reading.TextSize, Reading.Plain);
            MainMenu menu = hub.Menu;
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot("10a_menu_new");
            SaveSystem.Save(new SaveData { character = 1, copper = 28400, deepestFloor = 4, expeditions = 12 }, SaveSystem.SlotPath(1));
            SaveSystem.Save(new SaveData { character = 4, copper = 52340, deepestFloor = 11, expeditions = 31 }, SaveSystem.SlotPath(2));
            SaveSystem.Delete(SaveSystem.SlotPath(3));
            menu.LayList();
            yield return Shot("10a_menu");
            foreach (bool large in new[] { false, true })
            {
                string end = large ? "_largest" : string.Empty;
                if (large)
                {
                    Reading.Use(2, true);
                    menu.LayList();
                    yield return Shot("10a_menu" + end);
                }

                menu.ShowSlots();
                yield return Shot("10b_slots" + end);
                menu.Slots.Deleting = 2;
                yield return Shot("10b_slots_delete" + end);
                menu.Slots.Back();
                menu.Slots.Back();
                LoadingScreen.Preview(LoadingArt.Place(DungeonPlace.Cathedral), "The Sunken Cathedral", "Floor 2 of 3  ·  Danger 2");
                yield return Shot("10d_loading_cathedral" + end);
                LoadingScreen.Lift();
                yield return new WaitForSecondsRealtime(1f);
            }

            Reading.Use(size, plain);
            menu.LayList();
            menu.ShowSettings(SettingsPanel.Section.Credits);
            yield return Shot("10c_credits");
            menu.ShowSettings(SettingsPanel.Section.Sound);
            yield return Shot("10c_settings");
            menu.CloseSettings();
            foreach ((string picture, string title, string facts) in new[]
            {
                (LoadingArt.Hub, "The hub", string.Empty),
                (LoadingArt.Place(DungeonPlace.Dungeon), "The Shallows", "Floor 1 of 3  ·  Danger 1"),
                (LoadingArt.Place(DungeonPlace.Fortress), "The Forgotten Fortress", "Floor 3 of 3  ·  Danger 4"),
            })
            {
                LoadingScreen.Preview(picture, title, facts);
                yield return Shot("10d_loading_" + picture.ToLowerInvariant());
                LoadingScreen.Lift();
                yield return new WaitForSecondsRealtime(1f);
            }

            menu.Play(SaveSystem.Slot);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("10e_hub");
            FindAnyObjectByType<PauseMenu>().Pause();
            yield return Shot("10e_pause");
        }

        // ------------------------------------------------------------ The pictures themselves

        /// <summary>Everyone's face, the hub from a few sides, and the rooms of a floor: the best go into Resources/UI/Loading.</summary>
        private IEnumerator Views(HubController hub)
        {
            var preview = FindAnyObjectByType<FigurePreview>();
            preview.Frame(1f);
            for (int who = 1; who <= CharacterRules.All.Count; who++)
            {
                preview.Trying = who;
                preview.Show(true);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return new WaitForEndOfFrame();
                Keep((RenderTexture)preview.Picture, LoadingArt.Face(who));
            }

            preview.Trying = 0;
            preview.Show(false);

            for (int i = 0; i < hub.Data.areas.Length; i++)
            {
                hub.Data.areas[i] = 2;
            }

            yield return new WaitForSecondsRealtime(6f);
            var sights = new List<(Vector3 From, Vector3 To)>
            {
                (new Vector3(0f, 5.4f, -13f), new Vector3(0f, 2.2f, 6f)),
                (new Vector3(-13.6f, 4.9f, 7.9f), new Vector3(6f, 1.4f, -2f)),
                (new Vector3(16.6f, 6.9f, 1f), new Vector3(0f, 1f, -2f)),
                (new Vector3(-9f, 4.9f, 12.9f), new Vector3(5f, 1.5f, -3f)),
                (new Vector3(0f, 4.9f, 15f), new Vector3(0f, 0.5f, -5f)),
                (new Vector3(-9f, 3.2f, -6f), new Vector3(6f, 1.8f, 5f)),
            };
            yield return Look("Hub", sights);

            hub.BeginExpedition(ExpeditionRules.Shallows, 1, 3);
            yield return new WaitForSecondsRealtime(7f);
            var runner = FindAnyObjectByType<DungeonRunner>();
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                enemy.gameObject.SetActive(false);
            }

            sights.Clear();
            foreach (RoomTemplate room in runner.BuiltRooms)
            {
                float across = room.Width * RoomTemplate.CellSize, deep = room.Depth * RoomTemplate.CellSize;
                if (across * deep < 90f)
                {
                    continue;
                }

                Vector3 middle = room.transform.TransformPoint(new Vector3(across * 0.5f, 1.7f, deep * 0.5f));
                foreach (Vector3 corner in new[] { new Vector3(1.6f, 0f, 1.6f), new Vector3(across - 1.6f, 0f, deep - 1.6f) })
                {
                    if (NavMesh.SamplePosition(room.transform.TransformPoint(corner), out NavMeshHit near, 4f, NavMesh.AllAreas))
                    {
                        sights.Add((near.position + Vector3.up * 1.9f, middle));
                    }
                }
            }

            yield return Look(runner.Place.ToString(), sights);
        }

        private IEnumerator Look(string name, List<(Vector3 From, Vector3 To)> sights)
        {
            Camera own = Camera.main;
            var eye = new GameObject("View eye").AddComponent<Camera>();
            eye.CopyFrom(own);
            eye.fieldOfView = 58f;
            UniversalAdditionalCameraData data = eye.GetUniversalAdditionalCameraData(), had = own.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = had.renderPostProcessing;
            data.antialiasing = had.antialiasing;
            data.volumeLayerMask = had.volumeLayerMask;
            // Fires far from the player's eyes go out, so for now these are the player's eyes.
            eye.tag = "MainCamera";
            own.tag = "Untagged";
            foreach (Renderer part in Players.Local.transform.root.GetComponentsInChildren<Renderer>(true))
            {
                part.forceRenderingOff = true;
            }

            var picture = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 };
            eye.targetTexture = picture;
            int number = 0;
            foreach ((Vector3 from, Vector3 to) in sights)
            {
                eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                yield return new WaitForSecondsRealtime(0.7f);
                yield return new WaitForEndOfFrame();
                Keep(picture, $"{name}_{number++:00}");
            }

            own.tag = "MainCamera";
            eye.targetTexture = null;
            Destroy(eye.gameObject);
            picture.Release();
        }

        private void Keep(RenderTexture picture, string name)
        {
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = picture;
            var copy = new Texture2D(picture.width, picture.height, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0f, 0f, picture.width, picture.height), 0, 0);
            RenderTexture.active = before;
            string folder = Path.Combine(_folder, "Views");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), copy.EncodeToPNG());
            Destroy(copy);
        }
    }
}
