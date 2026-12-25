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
        /// <summary>Puts the player next to something, as its menu closes on anyone who isn't.</summary>
        private static void StandBy(PlayerInteractor interactor, Component thing) =>
            interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(thing.transform.position - Vector3.ProjectOnPlane(thing.transform.position, Vector3.up).normalized * 1.6f, interactor.transform.rotation);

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

        /// <summary>The inventory's pages, geared and with what is in the hub open beside them (0.17.6).</summary>
        private IEnumerator Pages()
        {
            var screen = FindAnyObjectByType<InventoryScreen>();
            var bag = Players.Local.GetComponent<Deepfall.Items.PlayerInventory>();
            Deepfall.Items.ItemCatalogue known = Resources.FindObjectsOfTypeAll<Deepfall.Items.ItemCatalogue>()[0];
            bag.Backpack.TryAdd(new Deepfall.Items.ItemStack(known.Find("HealthPotion")));
            foreach (string name in new[] { "Musket", "GoldRing", "SilverChalice", "Whetstone", "WardedCutlass" })
            {
                bag.Backpack.TryAdd(new Deepfall.Items.ItemStack(known.Find(name)));
            }

            screen.Open();
            yield return Shot("5r_pages_empty");
            screen.Close();
            foreach (string name in new[] { "Cutlass", "IronHelm", "MailShirt", "PlatedGauntlets", "PowderGrenade", "GoldRing" })
            {
                Deepfall.Items.ItemDefinition item = known.Find(name);
                if (item != null && item.equipSlot != Deepfall.Items.EquipSlot.None)
                {
                    bag.Equipment.Equip(new Deepfall.Items.ItemStack(item) { Grade = item.weapon != null ? 2 : 0 }, item.equipSlot);
                }
            }

            bag.Equipment.Equip(new Deepfall.Items.ItemStack(known.Find("FlintlockPistol")), Deepfall.Items.EquipSlot.Sidearm);
            bag.ApplyGear();
            screen.Open();
            yield return Shot("5r_pages_worn");
            screen.PreviewTooltip();
            yield return Shot("5r_pages_card");
            screen.Close();
            foreach (Deepfall.Items.LootContainer container in FindObjectsByType<Deepfall.Items.LootContainer>())
            {
                bool merchant = container.GetComponent<Deepfall.Items.IMerchant>() != null;
                if (merchant || container.IsStash)
                {
                    bag.OpenContainer(container);
                    yield return Shot($"5r_pages_{(merchant ? container.DisplayName : "stash")}");
                    screen.Close();
                }
            }

            yield return RunEnds();
        }

        /// <summary>The end of a good run with a friend, and of a bad one (0.17.8).</summary>
        private IEnumerator RunEnds()
        {
            var hub = FindAnyObjectByType<Deepfall.Hub.HubController>();
            hub.CloseResult();
            var good = new Deepfall.Persistence.RunReport
            {
                title = Deepfall.Persistence.SaveData.TitleEscaped, words = "You escaped with everything you carried.", expedition = "The Deep", floor = 3, danger = 6, seconds = 1874f,
                score = 1460, perfectBlocks = 9, slain = 23, foes = "Hollow × 11, Tunnel Hound × 6, Brigand × 4, Grave Warden...", value = 28450, bestItem = "SilverChalice", bestName = "Silver Chalice", bestRarity = 2, bestWorth = 4200, fortune = 2,
            };
            good.blessings.AddRange(new[] { "Embers", "Stoneskin" });
            good.records.AddRange(new[] { "Highest score, past 1120", "Richest haul yet" });
            good.mastery.Add("Cutlass: now rank 3, 8% to rank 4");
            good.friends.Add("Tom: 19 slain, 4 perfect blocks, score 1180");
            hub.ShowRun(good, "Hild the Blacksmith got out too, and is waiting by the ruined Smithy. A chest of spoils waits beside your stash.");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("5s_run_escaped");
            hub.CloseResult();
            var bad = new Deepfall.Persistence.RunReport
            {
                title = Deepfall.Persistence.SaveData.TitleDied, words = "You were killed by a Barrow Knight on floor 2.", expedition = "The Shallows", floor = 2, danger = 2, seconds = 611f,
                score = 240, perfectBlocks = 1, slain = 5, foes = "Hollow × 4, Bloated Crawler", value = 6120, lost = true, bestItem = "Cutlass", bestName = "Fine Cutlass", bestRarity = 1, bestWorth = 390, fortune = 1,
            };
            hub.ShowRun(bad, "Everything you carried is lost, but your pouch was kept.");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("5s_run_died");
            hub.CloseResult();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("5s_hub_goals");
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

            if (hub != null && Wants("gear"))
            {
                yield return Deepfall.Combat.GearTrial.Run(Snap, "hub");
            }

            if (hub != null && Wants("pages"))
            {
                yield return Pages();
                if (!Wants("hub"))
                {
                    Application.Quit();
                    yield break;
                }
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
                    foreach (SettingsPanel.Tab tab in new[] { SettingsPanel.Tab.Sound, SettingsPanel.Tab.Display, SettingsPanel.Tab.Controls, SettingsPanel.Tab.Gameplay, SettingsPanel.Tab.Credits })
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
                        hub.Data.areas[(int)Deepfall.Progression.StationRules.AreaOf(bench.Station)] = bench.Station == Deepfall.Progression.Station.Alchemy ? 2 : 1;
                        // Moved as the game would, or the player is put back for having gone through a wall.
                        Vector3 back = Vector3.ProjectOnPlane(-bench.transform.position, Vector3.up).normalized;
                        Vector3 before = bench.transform.position + back * 1.7f;
                        interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(new Vector3(before.x, bench.GetComponent<Collider>().bounds.min.y + 0.05f, before.z), Quaternion.LookRotation(-back));
                        yield return null;
                        bench.Interact(interactor);
                        yield return Shot($"5g_bench_{bench.Station}");
                        bench.Close();
                    }
                }

                foreach (ExpeditionGate gate in FindObjectsByType<ExpeditionGate>())
                {
                    if (interactor != null && (gate.ExpeditionName == "Shallow" || gate.ExpeditionName == "Deep"))
                    {
                        Transform arch = gate.transform.parent;
                        Vector3 before = arch.position - arch.forward * 2f + Vector3.up * 0.05f;
                        interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(before, Quaternion.LookRotation(arch.forward));
                        yield return new WaitForSecondsRealtime(0.3f);
                        gate.Interact(interactor);
                        yield return Shot($"5g_portal_{gate.ExpeditionName}");
                        gate.Close();
                    }
                }

                foreach (AreaSign sign in FindObjectsByType<AreaSign>())
                {
                    if (interactor != null && (sign.Area == Deepfall.Progression.Area.Blacksmith || sign.Area == Deepfall.Progression.Area.Merchant))
                    {
                        hub.Data.areaFound[(int)sign.Area] = 1;
                        interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(sign.transform.position + sign.transform.forward * 1.6f - Vector3.up * 1.3f, Quaternion.LookRotation(-sign.transform.forward));
                        yield return new WaitForSecondsRealtime(0.3f);
                        yield return Shot($"5g_sign_{sign.Area}_outside");
                        sign.Interact(interactor);
                        yield return Shot($"5g_sign_{sign.Area}");
                        sign.Close();
                    }
                }

                // The plaza from several sides, then each area with a station at every level (0.11.1).
                var eye = new GameObject("StationCamera").AddComponent<Camera>();
                eye.CopyFrom(Camera.main);
                eye.depth = Camera.main.depth + 1f;
                interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(new Vector3(0f, interactor.transform.position.y, -10f), Quaternion.identity);
                foreach ((string name, Vector3 at, Vector3 to) in new[]
                {
                    ("start", new Vector3(0f, 1.7f, -10f), new Vector3(0f, 2.6f, 0f)),
                    ("north", new Vector3(0f, 7f, -14f), new Vector3(0f, 2.5f, 8f)),
                    ("south", new Vector3(0f, 4.9f, 15f), new Vector3(0f, 0.5f, -5f)),
                    ("east", new Vector3(-9f, 5f, 0f), new Vector3(10f, 2.5f, -1.5f)),
                    ("west", new Vector3(9f, 5f, 0f), new Vector3(-10f, 2.5f, 2f)),
                    ("above", new Vector3(0f, 17f, -5f), new Vector3(0f, 0f, 1f)),
                    ("ledge", new Vector3(-13.6f, 4.9f, 7.9f), new Vector3(6f, 2f, 0f)),
                    ("garden", new Vector3(16.6f, 6.9f, 1f), new Vector3(0f, 1f, -2f)),
                    ("bridge", new Vector3(-9f, 4.9f, 12.9f), new Vector3(6f, 4f, 15.2f)),
                    ("chasm", new Vector3(0f, 1.7f, 9.5f), new Vector3(0f, 3f, 30f)),
                    ("tunnel", new Vector3(-9.6f, 1.7f, 3.6f), new Vector3(-15f, 1.2f, 3.2f)),
                    ("portals", new Vector3(4f, 1.7f, -1f), new Vector3(13.6f, 3f, -2.8f)),
                })
                {
                    eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                    yield return null;
                    yield return Shot($"5h_plaza_{name}");
                }

                foreach (string area in new[] { "Merchant", "Training", "Library", "TrophyHall", "Garden", "Medical", "Crafting", "Smithy" })
                {
                    LookInto(eye.transform, area);
                    yield return null;
                    yield return Shot($"5j_{area}");
                }

                yield return FrameTime("the plaza");

                for (int level = 0; level <= Deepfall.Progression.AreaRules.MaxLevel; level++)
                {
                    for (int i = 0; i < hub.Data.areas.Length; i++)
                    {
                        for (int p = 1; p < hub.Data.portals.Length; p++)
                        {
                            hub.Data.portals[p] = level > 0 ? 1 : 0;
                        }

                        hub.Data.weaponRack[0].id = level > 1 ? "Cutlass" : string.Empty;
                        hub.Data.weaponRack[1].id = level > 1 ? "Musket" : string.Empty;
                        hub.Data.weaponRack[2].id = level > 2 ? "Reaver'sCutlass" : string.Empty;
                        for (int t = 0; t < hub.Data.trophyKills.Length; t++)
                        {
                            hub.Data.trophyKills[t] = level == 0 ? 0 : Deepfall.Progression.TrophyRules.Needed((Deepfall.Progression.Trophy)t, level);
                        }

                        hub.Data.deepestEndlessFloor = level * 5;
                        hub.Data.valueExtracted = level * 800000;
                        hub.Data.fullGroupEscapes = level * 5;
                        hub.Data.areas[i] = Mathf.Max(level, Deepfall.Progression.AreaRules.StartLevel((Deepfall.Progression.Area)i));
                    }

                    foreach (string area in new[] { "Medical", "Crafting", "Smithy", "Merchant", "Training", "Library", "TrophyHall" })
                    {
                        LookInto(eye.transform, area);
                        yield return null;
                        yield return null;
                        yield return Shot($"5i_{area}_{level}");
                    }

                    foreach ((string name, Vector3 at, Vector3 to) in new[]
                    {
                        ("over", new Vector3(0f, 9f, -13f), new Vector3(0f, 2f, 6f)),
                        ("house", new Vector3(3.5f, 1.8f, 3.5f), new Vector3(12f, 4f, 12f)),
                    })
                    {
                        eye.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                        yield return null;
                        yield return Shot($"5k_{name}_{level}");
                    }
                }

                yield return FrameTime("the plaza, all grand");
                foreach (TrophyMount mount in FindObjectsByType<TrophyMount>())
                {
                    Transform at = mount.transform;
                    Vector3 from = at.position + at.forward * 1.9f + Vector3.up * (mount.Trophy == Deepfall.Progression.Trophy.Abbot ? 1.5f : 0.1f);
                    eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at.position + Vector3.up * (mount.Trophy == Deepfall.Progression.Trophy.Abbot ? 1.4f : 0f) - from));
                    yield return null;
                    yield return Shot($"5m_{mount.Trophy}");
                }

                var table = FindAnyObjectByType<DecorTable>();
                StandBy(interactor, table);
                hub.Data.decorOwned.Add("everflame");
                table.Interact(interactor);
                yield return Shot("5q_decor_menu");
                table.Close();
                eye.transform.SetPositionAndRotation(table.transform.position - table.transform.position.normalized * 2.4f + Vector3.up * 1f, Quaternion.LookRotation(table.transform.position.normalized + Vector3.down * 0.25f));
                yield return null;
                yield return Shot("5q_decor_table");
                Transform hall = GameObject.Find("Area_TrophyHall").transform, yard = GameObject.Find("Area_Training").transform;
                for (int style = 1; style <= 4; style++)
                {
                    for (int place = 0; place < hub.Data.decor.Length; place++)
                    {
                        hub.Data.decor[place] = Mathf.Min(style, Deepfall.Progression.DecorRules.Of(Deepfall.Progression.DecorRules.Places[place].Kind).Length);
                    }

                    foreach ((string name, Transform of, Vector3 at, Vector3 to) in new[]
                    {
                        ("hall", hall, new Vector3(4.2f, 1.9f, 0f), new Vector3(11f, 1.5f, 0f)),
                        ("yard", yard, new Vector3(3.5f, 2f, 0f), new Vector3(16f, 2f, 0f)),
                        ("plaza", hub.transform.parent, new Vector3(0f, 7f, -12f), new Vector3(0f, 1.6f, 0f)),
                        ("well", hub.transform.parent, new Vector3(0f, 1.8f, -6f), new Vector3(0f, 3f, 0f)),
                    })
                    {
                        Vector3 stand = of.TransformPoint(at);
                        eye.transform.SetPositionAndRotation(stand, Quaternion.LookRotation(of.TransformPoint(to) - stand));
                        yield return null;
                        yield return null;
                        yield return Shot($"5q_{name}_{style}");
                    }
                }

                yield return FrameTime("the plaza, all decorated");
                System.Array.Clear(hub.Data.decor, 0, hub.Data.decor.Length);

                var ring = FindAnyObjectByType<SparringRing>();
                StandBy(interactor, ring);
                eye.transform.SetPositionAndRotation(ring.At(new Vector3(7.2f, 2.2f, 0f)), Quaternion.LookRotation(ring.At(new Vector3(14f, 0.6f, 0f)) - ring.At(new Vector3(7.2f, 2.2f, 0f))));
                yield return null;
                yield return Shot("5p_ring");
                hub.Data.foesBeaten = new System.Collections.Generic.List<string> { "Hollow", "Brigand", "GraveWarden" };
                ring.Interact(interactor);
                yield return Shot("5p_ring_menu");
                ring.Close();

                var desk = FindAnyObjectByType<StoryDesk>();
                StandBy(interactor, desk);
                desk.Interact(interactor);
                yield return Shot("5o_story_new");
                hub.Data.storyParts[1] = 2;
                Deepfall.Progression.StoryRules.Begin(hub.Data, Deepfall.Progression.StoryRules.All[1], 3);
                desk.Show(1);
                yield return Shot("5o_story_part");
                hub.Data.storyParts[2] = 3;
                desk.Show(2);
                yield return Shot("5o_story_told");
                desk.Close();
                hub.Data.quests.RemoveAll(quest => !string.IsNullOrEmpty(quest.story));

                var weaponRack = FindAnyObjectByType<WeaponRack>();
                StandBy(interactor, weaponRack);
                weaponRack.Interact(interactor);
                yield return Shot("5n_rack_menu");
                weaponRack.Close();
                Transform wall = weaponRack.transform.parent;
                eye.transform.SetPositionAndRotation(wall.position + wall.forward * 2.4f + Vector3.up * 1.2f, Quaternion.LookRotation(-wall.forward));
                yield return null;
                yield return Shot("5n_rack");
                for (int i = 0; i < 3; i++)
                {
                    hub.Data.weaponRack[i].id = string.Empty;
                }
                var spoils = FindAnyObjectByType<RewardChest>();
                var picks = new System.Random(4);
                Deepfall.Progression.Rewards.Add(hub.Data, Deepfall.Progression.Rewards.Roll(hub.Catalogue.Items, 9, () => (float)picks.NextDouble()));
                Vector3 front = spoils.transform.position - spoils.transform.position.normalized * 2.6f;
                eye.transform.SetPositionAndRotation(new Vector3(front.x, 1.7f, front.z), Quaternion.LookRotation(spoils.transform.position + Vector3.up * 0.5f - new Vector3(front.x, 1.7f, front.z)));
                yield return null;
                yield return null;
                yield return Shot("5l_spoils");
                spoils.Interact(interactor);
                yield return Shot("5l_spoils_open");
                spoils.Close();
                hub.Data.rewards.Clear();
                Destroy(eye.gameObject);

                // Capes (0.6.8): earn some, wear one, and look at the board.
                var records = System.Array.Find(FindObjectsByType<RecordsBoard>(), each => each.IsMirror);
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
                    Transform stand = FindAnyObjectByType<CapeStand>().transform;
                    Vector3 before = records.transform.position + stand.rotation * new Vector3(0f, 0f, -2.2f);
                    before.y = stand.position.y - 0.07f;
                    interactor.GetComponent<Deepfall.Player.PlayerMotor>().Teleport(before, stand.rotation);
                    walker.enabled = true;
                    yield return Shot("5e_cape_stand");
                    records.Interact(interactor);
                    records.ShowCapes(true);
                    yield return Shot("5f_capes");
                    var known = FindAnyObjectByType<Deepfall.Hub.HubController>().Data;
                    float[] learnt = (float[])known.mastery.Clone();
                    new[] { 5200f, 640f, 1800f, 90f, 2900f, 0f }.CopyTo(known.mastery, 0);
                    records.ShowMastery();
                    yield return Shot("5t_mastery");
                    learnt.CopyTo(known.mastery, 0);
                    records.ShowCharacters();
                    yield return null;
                    yield return Shot("5g_character");
                    hub.Play(5);
                    yield return null;
                    yield return Shot("5g_character_huntress");
                    records.Close();
                }

                yield return Deepfall.Player.MovementTrial.Run();
                hub.BeginExpedition("The Shallows", 1, 3);
                yield return new WaitForSecondsRealtime(6f);
            }

            if (SceneManager.GetActiveScene().name.Contains("Dungeon") || FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>() != null)
            {
                yield return Shot("6_dungeon_hud");
                yield return FrameTime("the first room");
                Listen("dungeon");
                if (Wants("hub"))
                {
                    yield return MapShots();
                    yield return CaptiveShots();
                }

                if (Wants("gear"))
                {
                    yield return Deepfall.Combat.GearTrial.Run(Snap, "dark");
                    yield return Deepfall.Combat.GearTrial.ByTorch(Snap);
                }

                if (Wants("smooth"))
                {
                    yield return Deepfall.Dungeon.SmoothTrial.Run();
                }

                if (Wants("hints"))
                {
                    foreach (FirstHint hint in System.Enum.GetValues(typeof(FirstHint)))
                    {
                        FirstHints.Show(hint);
                        yield return Shot("hint_" + hint);
                    }
                }

                if (Wants("music"))
                {
                    yield return Deepfall.Dungeon.MusicTrial.Run(_folder);
                }

                if (Wants("look"))
                {
                    yield return Deepfall.Dungeon.LookTour.Run();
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

                if (Wants("waiting"))
                {
                    yield return Deepfall.Dungeon.WaitingTrial.Run(Snap);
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

        /// <summary>Someone held in the dungeon, then freed (0.11.2).</summary>
        private IEnumerator CaptiveShots()
        {
            Deepfall.Dungeon.Captive cage = FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>()?.Prisoner;
            var motor = FindAnyObjectByType<Deepfall.Player.PlayerMotor>();
            if (cage == null || motor == null)
            {
                Debug.LogError("DEEPFALL: nobody is held here.");
                yield break;
            }

            motor.Teleport(cage.transform.position + cage.transform.forward * 3.6f, Quaternion.LookRotation(-cage.transform.forward));
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("6b_captive");
            cage.Break();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Shot("6c_captive_free");
            Deepfall.Dungeon.DangerShrine shrine = FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>().Shrine;
            if (shrine != null)
            {
                motor.Teleport(shrine.transform.position + shrine.transform.forward * 3.4f, Quaternion.LookRotation(-shrine.transform.forward));
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("6d_shrine");
                shrine.Touch();
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shot("6e_shrine_woken");
            }

            var runner = FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            if (runner.Altar != null)
            {
                Transform altar = runner.Altar.transform;
                motor.Teleport(altar.position + altar.forward * 3.2f, Quaternion.LookRotation(-altar.forward));
                yield return new WaitForSecondsRealtime(0.8f);
                yield return Shot("6f_altar");
                Deepfall.Progression.Blessed.Held = Deepfall.Progression.BlessingRules.With(Deepfall.Progression.BlessingRules.With(0, Deepfall.Progression.Blessing.Embers), Deepfall.Progression.Blessing.Stoneskin);
                runner.Altar.Open();
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Shot("6g_altar_choice");
                if (runner.TryGetComponent(out BlessingPanel panel))
                {
                    panel.Close();
                }
            }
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
            yield return ChestShots();
        }

        /// <summary>A good chest as its contents come to light, and once they all have (0.17.4).</summary>
        private IEnumerator ChestShots()
        {
            var carried = Players.Local != null ? Players.Local.GetComponent<Deepfall.Items.PlayerInventory>() : null;
            Deepfall.Items.LootContainer best = null;
            Deepfall.Items.LootDanger.Fortune = 5;
            foreach (Deepfall.Items.LootContainer chest in FindObjectsByType<Deepfall.Items.LootContainer>())
            {
                if (chest.Reveals && !chest.HasBeenOpened && chest.DisplayName.Contains("Chest"))
                {
                    chest.ExtraRolls += 4;
                    best = chest;
                    break;
                }
            }

            if (carried == null || best == null)
            {
                Debug.LogWarning("DEEPFALL: no chest to open for its picture.");
                yield break;
            }

            carried.OpenContainer(best);
            yield return new WaitForSecondsRealtime(4.2f);
            yield return Shot("6_chest_part");
            for (float waited = 0f; waited < 40f && !best.Revealed; waited += 0.25f)
            {
                yield return new WaitForSecondsRealtime(0.25f);
            }

            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shot("6_chest_whole");
            carried.CloseContainer();
        }

        /// <summary>-deepfallPart hub,height: only those parts, so two copies can share the work. Everything by default.</summary>
        /// <summary>Just outside an area of the hub, looking in.</summary>
        private static void LookInto(Transform eye, string area)
        {
            GameObject place = GameObject.Find($"Area_{area}");
            if (place == null)
            {
                Debug.LogWarning($"DEEPFALL: no area {area}.");
                return;
            }

            Bounds bounds = default;
            foreach (Renderer part in place.GetComponentsInChildren<Renderer>())
            {
                if (bounds.size == Vector3.zero)
                {
                    bounds = part.bounds;
                }
                else
                {
                    bounds.Encapsulate(part.bounds);
                }
            }

            Vector3 outward = Vector3.ProjectOnPlane(bounds.center, Vector3.up).normalized;
            float foot = place.transform.position.y;
            Vector3 at = outward * 13.6f + Vector3.up * (foot + 2.2f);
            eye.SetPositionAndRotation(at, Quaternion.LookRotation(outward * 19f + Vector3.up * (foot + 1.2f) - at));
        }

        /// <summary>Logs how long a frame takes here, unhindered by the screen.</summary>
        private static IEnumerator FrameTime(string where)
        {
            (int vsync, int target) = (QualitySettings.vSyncCount, Application.targetFrameRate);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(0.5f);
            int first = Time.frameCount;
            float began = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(2f);
            float each = (Time.realtimeSinceStartup - began) * 1000f / Mathf.Max(1, Time.frameCount - first);
            Debug.Log($"DEEPFALL: a frame of {where} takes {each:0.0} ms.");
            QualitySettings.vSyncCount = vsync;
            Application.targetFrameRate = target;
        }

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
