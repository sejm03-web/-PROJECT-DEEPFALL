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

                var pause = FindAnyObjectByType<PauseMenu>();
                if (pause != null)
                {
                    pause.Pause();
                    yield return Shot("4_pause");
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
                        foreach (string name in new[] { "Cutlass", "IronHelm", "PlatedGauntlets", "MailShirt", "Musket", "HealthPotion", "GoldRing", "SilverChalice", "GoldCoins", "WardedCutlass", "CleaningKit", "Whetstone" })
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
                        yield return Shot(merchant ? "5c_merchant" : "5b_stash");
                        inventory.Close();
                    }
                }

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
                yield return Deepfall.Enemies.EnemyMotionTrial.Run(Snap);
                yield return Deepfall.Combat.HandsTrial.Run(Snap);
            }

            Debug.Log($"DEEPFALL: UI shots saved in {_folder}.");
            Application.Quit();
        }

        /// <summary>A picture of this very moment.</summary>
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
