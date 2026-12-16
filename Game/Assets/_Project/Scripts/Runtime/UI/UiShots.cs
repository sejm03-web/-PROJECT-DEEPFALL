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
                    inventory.Open();
                    yield return null;
                    inventory.PreviewTooltip();
                    yield return Shot("5_inventory");
                    inventory.Close();
                }

                hub.BeginExpedition("The Shallows", 1, 3);
                yield return new WaitForSecondsRealtime(6f);
            }

            if (SceneManager.GetActiveScene().name.Contains("Dungeon") || FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>() != null)
            {
                yield return Shot("6_dungeon_hud");
            }

            Debug.Log($"DEEPFALL: UI shots saved in {_folder}.");
            Application.Quit();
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
