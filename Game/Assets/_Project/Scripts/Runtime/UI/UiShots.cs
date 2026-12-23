using System.Collections;
using System.IO;
using Deepfall.Hub;
using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.UI
{
    /// <summary>
    /// Testing (0.6.3): started with -deepfallUiShots, the game photographs its screens for review and quits. In the
    /// hub: the run-result popup, the quest board, the pause menu and the inventory with a tooltip; then it sets out and
    /// photographs the dungeon's HUD. Pictures go to a UiShots folder beside the game, named by screen height. It plays on
    /// a save of its own, so the player's save is never touched.
    /// </summary>
    public sealed class UiShots : MonoBehaviour
    {
        private string _folder;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallUiShots") < 0 || FindAnyObjectByType<UiShots>() != null)
            {
                return;
            }

            // Several copies can run side by side: only one has the focus, and the others mustn't stop.
            Application.runInBackground = true;
            var shots = new GameObject("UiShots").AddComponent<UiShots>();
            DontDestroyOnLoad(shots.gameObject);
        }

        private IEnumerator Start()
        {
            _folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "UiShots");
            Directory.CreateDirectory(_folder);

            // Start from a fresh save each time, so the starting kit is there to show (an earlier run that quit mid-expedition
            // lost it).
            if (File.Exists(Deepfall.Persistence.SaveSystem.DefaultPath))
            {
                File.Delete(Deepfall.Persistence.SaveSystem.DefaultPath);
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield return null;
            yield return new WaitForSecondsRealtime(3f);

            var hub = FindAnyObjectByType<HubController>();

            // -deepfallRooms Fortress,Cell: only pictures of the rooms with these in their names.
            string[] args = System.Environment.GetCommandLineArgs();
            int rooms = System.Array.IndexOf(args, "-deepfallRooms");
            if (hub != null && rooms >= 0 && rooms + 1 < args.Length)
            {
                hub.BeginExpedition("The Shallows", 1, 3);
                yield return new WaitForSecondsRealtime(5f);
                yield return Deepfall.Dungeon.HeightTrial.Cathedral(Snap, args[rooms + 1].Split(','));
                Application.Quit();
                yield break;
            }

            if (hub != null && !Wants("hub"))
            {
                hub.BeginExpedition("The Shallows", 1, 3);
                yield return new WaitForSecondsRealtime(6f);
                hub = null;
            }

            if (hub != null)
            {
                var offers = new System.Collections.Generic.List<Deepfall.Persistence.SavedQuest>(Deepfall.Progression.QuestRules.Offers(hub.Data));
                for (int i = 0; i < offers.Count && i < 2; i++)
                {
                    hub.AcceptQuest(offers[i]);
                }

                hub.ShowResult("Deepfall", HubController.WelcomeText(Application.version));
                yield return Shot("0_welcome");
                hub.CloseResult();
                hub.ShowResult("You've escaped", $"You escaped from floor 2 with {Deepfall.Items.Money.Rich(14015)} worth of goods. Score 1,250. You put {Deepfall.Items.Money.Rich(300)} in your purse.");
                yield return Shot("1_hub_result");
                hub.CloseResult();
                yield return Shot("2_hub");
                Listen("hub");

                PlayerInteractor interactor = Players.Local != null ? Players.Local.GetComponent<PlayerInteractor>() : null;
                var board = FindAnyObjectByType<QuestBoard>();
                if (board != null && interactor != null)
                {
                    var mover = interactor.GetComponent<CharacterController>();
                    if (mover != null)
                    {
                        mover.enabled = false;
                    }

                    interactor.transform.position = board.transform.position + board.transform.forward * 1.5f;
                    if (mover != null)
                    {
                        mover.enabled = true;
                    }

                    board.Interact(interactor);
                    yield return Shot("3_quest_board");
                    board.Close();
                }

                // The three saves (0.8.10): this one, one well along, and an empty one.
                Deepfall.Persistence.SaveSystem.Save(new Deepfall.Persistence.SaveData { copper = 52340, deepestFloor = 6, expeditions = 31 }, Deepfall.Persistence.SaveSystem.SlotPath(2));
                Deepfall.Persistence.SaveSystem.Delete(Deepfall.Persistence.SaveSystem.SlotPath(3));
                hub.OpenSlots();
                yield return Shot("4_slots");
                hub.Slots.Deleting = 2;
                yield return Shot("4_slots_delete");
                hub.ChooseSlot(Deepfall.Persistence.SaveSystem.Slot);

                var pause = FindAnyObjectByType<PauseMenu>();
                if (pause != null)
                {
                    pause.Pause();
                    yield return Shot("4_pause");
                    foreach (SettingsPanel.Tab tab in new[] { SettingsPanel.Tab.Sound, SettingsPanel.Tab.Display, SettingsPanel.Tab.Controls, SettingsPanel.Tab.Gameplay })
                    {
                        pause.ShowSettings(tab);
                        yield return Shot($"4_settings_{tab}");
                    }

                    pause.Resume();
                }

                var inventory = FindAnyObjectByType<InventoryScreen>();
                if (inventory != null)
                {
                    // A bag of all sorts, to see their pictures side by side (0.6.16). Test saves only.
                    var bag = Players.Local != null ? Players.Local.GetComponent<Deepfall.Items.PlayerInventory>() : null;
                    var known = Resources.FindObjectsOfTypeAll<Deepfall.Items.ItemCatalogue>();
                    if (bag != null && known.Length > 0)
                    {
                        foreach (string name in new[] { "Cutlass", "IronHelm", "PlatedGauntlets", "MailShirt", "Musket", "Blunderbuss", "SmokeBomb", "PowderGrenade", "HolyWater", "HealthPotion", "GoldRing", "SilverChalice", "GoldCoins", "WardedCutlass", "CleaningKit", "Whetstone" })
                        {
                            Deepfall.Items.ItemDefinition item = known[0].Find(name);
                            if (item == null || !bag.Backpack.TryAdd(new Deepfall.Items.ItemStack(item)))
                            {
                                Debug.Log($"DEEPFALL: no room, or no such item, for the picture: {name}.");
                            }
                        }
                    }

                    inventory.Open();
                    yield return Shot("5a_inventory_plain");
                    inventory.PreviewTooltip();
                    yield return Shot("5_inventory");
                    inventory.Close();
                    if (bag != null && known.Length > 0)
                    {
                        yield return Ground(bag.transform, known[0]);
                    }

                    // The stash's buttons, and a trader's standing (0.6.6).
                    var carried = Players.Local != null ? Players.Local.GetComponent<Deepfall.Items.PlayerInventory>() : null;
                    foreach (Deepfall.Items.LootContainer container in FindObjectsByType<Deepfall.Items.LootContainer>())
                    {
                        bool merchant = container.GetComponent<Deepfall.Items.IMerchant>() != null;
                        if (carried == null || (!container.IsStash && !merchant))
                        {
                            continue;
                        }

                        carried.OpenContainer(container);
                        yield return Shot(merchant ? $"5c_{container.DisplayName}" : "5b_stash");
                        if (container.IsStash)
                        {
                            foreach (string arm in new[] { "Musket", "Cutlass", "WarHammer", "FlintlockPistol", "Dagger" })
                            {
                                Deepfall.Items.ItemDefinition found = known.Length > 0 ? known[0].Find(arm) : null;
                                if (found != null)
                                {
                                    container.Stash.TryAdd(new Deepfall.Items.ItemStack(found));
                                }
                            }

                            inventory.ShowStashTab(true);
                            yield return Shot("5b_stash_weapons");
                        }

                        inventory.Close();
                    }
                }

                // A few materials to show at the benches (0.10.1): some enough, some too few.
                foreach ((string id, int count) in new[] { ("IronIngot", 5), ("IronIngot", 4), ("Blackwood", 5), ("TannedHide", 5), ("Bitterroot", 3), ("GraveDust", 6), ("Saltpetre", 2), ("EmptyBottle", 3), ("Cloth", 6) })
                {
                    Deepfall.Items.ItemDefinition material = hub.FindItem(id);
                    if (material != null)
                    {
                        interactor.GetComponent<Deepfall.Items.PlayerInventory>()?.Backpack.TryAdd(new Deepfall.Items.ItemStack(material, count));
                    }
                }

                foreach (StationMenu bench in FindObjectsByType<StationMenu>())
                {
                    if (interactor != null)
                    {
                        // One of each kind: some look broken, some look used (0.10.2).
                        hub.Data.stations[(int)bench.Station] = bench.Station == Deepfall.Progression.Station.Medical ? 0 : bench.Station == Deepfall.Progression.Station.Forge ? 1 : 2;
                        // Moved as the game would, or the player is put back for having gone through a wall.
                        interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(bench is Workbench
                            ? new Vector3(bench.transform.position.x, interactor.transform.position.y, bench.transform.position.z - 1.5f * Mathf.Sign(bench.transform.position.z))
                            : new Vector3(bench.transform.position.x + 1.7f, interactor.transform.position.y, bench.transform.position.z), interactor.transform.rotation);
                        yield return null;
                        bench.Interact(interactor);
                        yield return Shot($"5g_bench_{bench.Station}");
                        bench.Close();
                    }
                }

                // The hall, then each bay at every level (0.10.3).
                var eye = new GameObject("StationCamera").AddComponent<Camera>();
                eye.CopyFrom(Camera.main);
                eye.depth = Camera.main.depth + 1f;
                interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(new Vector3(0f, interactor.transform.position.y, -5f), interactor.transform.rotation);
                foreach ((string name, Vector3 at, Vector3 to) in new[] { ("east", new Vector3(-5f, 2.6f, 1f), new Vector3(8f, 1f, 0f)), ("west", new Vector3(5f, 2.6f, 1f), new Vector3(-8f, 1f, 0f)) })
                {
                    eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                    yield return null;
                    yield return Shot($"5h_hall_{name}");
                }

                for (int level = 0; level <= Deepfall.Progression.StationRules.MaxLevel; level++)
                {
                    for (int i = 0; i < hub.Data.stations.Length; i++)
                    {
                        hub.Data.stations[i] = Mathf.Max(level, Deepfall.Progression.StationRules.StartLevel((Deepfall.Progression.Station)i));
                    }

                    foreach (int side in new[] { -1, 1 })
                    {
                        eye.transform.SetPositionAndRotation(new Vector3(side * 8.3f, 2.3f, 0f), Quaternion.LookRotation(new Vector3(side, -0.22f, 0f)));
                        yield return null;
                        yield return null;
                        yield return Shot($"5i_{(side < 0 ? "stillroom" : "smithy")}_{level}");
                    }
                }

                Destroy(eye.gameObject);

                // Capes (0.6.8): earn some, wear one, and look at the board.
                var records = FindAnyObjectByType<RecordsBoard>();
                if (records != null && interactor != null)
                {
                    var health = interactor.GetComponent<Deepfall.Core.Health>();
                    float maximum = health.Model.Max;
                    hub.Data.bossesDefeated = 1;
                    hub.Data.extractions = 10;
                    hub.Data.wardensDefeated = 3;
                    hub.CheckCapes();
                    yield return Shot("5d_cape_earned");
                    hub.CloseResult();
                    hub.WearCape(Deepfall.Progression.CapeRules.Find("survivor"));
                    Debug.Log($"DEEPFALL: capes: {hub.Data.capes.Count} earned; health {maximum} to {health.Model.Max} with the {hub.WornCape.Name}.");
                    hub.WearCape(Deepfall.Progression.CapeRules.Find("abbot"));
                    var walker = interactor.GetComponent<CharacterController>();
                    walker.enabled = false;
                    interactor.transform.position = new Vector3(2.2f, 0.05f, -3.6f);
                    interactor.transform.rotation = Quaternion.Euler(0f, 220f, 0f);
                    walker.enabled = true;
                    yield return Shot("5e_cape_stand");
                    records.Interact(interactor);
                    records.ShowCapes(true);
                    yield return Shot("5f_capes");
                    records.Close();
                }

                yield return Deepfall.Player.MovementTrial.Run();
                hub.BeginExpedition("The Shallows", 1, 3);
                yield return new WaitForSecondsRealtime(6f);
            }

            if (SceneManager.GetActiveScene().name.Contains("Dungeon") || FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>() != null)
            {
                yield return Shot("6_dungeon_hud");
                Listen("dungeon");
                if (Wants("hub"))
                {
                    yield return MapShots();
                }

                if (Wants("crowd"))
                {
                    yield return Deepfall.Dungeon.CrowdTrial.Run(Snap);
                }

                if (Wants("height"))
                {
                    yield return Deepfall.Dungeon.HeightTrial.Run(Snap);
                }

                if (Wants("cathedral"))
                {
                    yield return Deepfall.Dungeon.HeightTrial.Cathedral(Snap);
                }

                if (Wants("variety"))
                {
                    yield return Deepfall.Dungeon.VarietyTrial.Run(Snap);
                }

                if (Wants("knight"))
                {
                    yield return Deepfall.Enemies.KnightTrial.Run(Snap);
                }

                if (Wants("mimic"))
                {
                    yield return Deepfall.Dungeon.MimicTrial.Run(Snap);
                }

                if (Wants("wraith"))
                {
                    yield return Deepfall.Dungeon.WraithTrial.Run(Snap);
                }

                if (Wants("motion"))
                {
                    yield return Deepfall.Enemies.EnemyMotionTrial.Run(Snap);
                }

                if (Wants("hands"))
                {
                    yield return Deepfall.Combat.HandsTrial.Run(Snap);
                }

            }

            Debug.Log($"DEEPFALL: UI shots saved in {_folder}.");
            Application.Quit();
        }

        /// <summary>The corner map as you set out, then both maps with half the floor found (0.8.11).</summary>
        private IEnumerator MapShots()
        {
            var runner = FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            var map = FindAnyObjectByType<Minimap>();
            if (runner == null || map == null)
            {
                yield break;
            }

            System.Collections.Generic.IReadOnlyList<Deepfall.Dungeon.PlacedRoom> rooms = runner.Layout.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                if (i < rooms.Count / 2 || rooms[i] == runner.Layout.Exit)
                {
                    runner.Map.Visit(rooms[i].Origin + new Vector2(0.5f, 0.5f));
                }
            }

            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("6_map_corner");
            map.Open(true);
            yield return Shot("6_map_whole");
            map.Open(false);
        }

        /// <summary>-deepfallPart hub,height: only those parts, so two copies can share the work. Everything by default.</summary>
        private static bool Wants(string part)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-deepfallPart");
            return at < 0 || at + 1 >= args.Length || System.Array.IndexOf(args[at + 1].Split(','), part) >= 0;
        }

        /// <summary>Tells which looping sounds are in the scene, and which can be heard from here.</summary>
        private static void Listen(string where)
        {
            var heard = new System.Text.StringBuilder();
            foreach (AudioSource source in FindObjectsByType<AudioSource>())
            {
                if (source.loop && source.clip != null)
                {
                    heard.Append($" {source.clip.name}{(source.isPlaying ? "*" : string.Empty)}");
                }
            }

            Debug.Log($"DEEPFALL: loops in the {where} (* playing):{heard}");
        }

        private IEnumerator Snap(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, $"{Screen.height}p_{name.Replace(' ', '_')}.png"));
            yield return null;
        }

        /// <summary>One of everything that can be told apart, dropped on the floor and seen from above (0.6.16).</summary>
        private IEnumerator Ground(Transform player, Deepfall.Items.ItemCatalogue known)
        {
            string[] names =
            {
                "Club", "WeightedClub", "Dagger", "WarHammer", "Cutlass", "FlintlockPistol", "Musket", "ThrowingAxe",
                "IronHelm", "PaddedJerkin", "MailShirt", "LeatherGloves", "LeatherTrousers", "WornBoots", "Firebomb", "GoldCoins",
                "Bandage", "HealthPotion", "IronIngot", "Whetstone", "SilverChalice", "ThrowingKnife", "Cloth", "PowderandShot",
            };
            Vector3 middle = player.position + player.forward * 2.5f;
            var made = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < names.Length; i++)
            {
                Deepfall.Items.ItemDefinition item = known.Find(names[i]);
                if (item == null)
                {
                    Debug.Log($"DEEPFALL: no such item for the picture: {names[i]}.");
                    continue;
                }

                Vector3 at = middle + player.right * ((i % 8 - 3.5f) * 0.62f) + player.forward * ((1 - i / 8) * 0.75f) + Vector3.up * 0.25f;
                made.Add(Deepfall.Items.WorldItem.Create(new Deepfall.Items.ItemStack(item), at, player.rotation, null).gameObject);
            }

            var eye = new GameObject("GroundCamera").AddComponent<Camera>();
            eye.depth = 50f;
            eye.fieldOfView = 55f;
            eye.transform.position = middle - player.forward * 1.5f + Vector3.up * 2.3f;
            eye.transform.LookAt(middle);
            var lamp = eye.gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 8f;
            lamp.intensity = 6f;
            yield return new WaitForSecondsRealtime(1f);
            yield return Shot("5g_ground");
            Destroy(eye.gameObject);
            foreach (GameObject item in made)
            {
                Destroy(item);
            }
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(_folder, $"{Screen.height}p_{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }
}
