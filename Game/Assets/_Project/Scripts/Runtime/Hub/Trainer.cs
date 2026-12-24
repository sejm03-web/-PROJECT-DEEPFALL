using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// The trainer: sells permanent upgrades, rank by rank, for gold and Ancient Relics. Using it
    /// opens a menu listing every track, what its next rank gives and what it costs. A placeholder
    /// drawn with Unity's immediate-mode GUI; the look comes later. Closes with Escape, E, or by
    /// walking away.
    /// </summary>
    public sealed class Trainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private UpgradeSettings settings;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _text;
        private Vector2 _scroll;
        private GUIStyle _button;

        public bool IsOpen { get; private set; }

        public string GetPrompt(PlayerInteractor interactor) => "Train with the Trainer (permanent upgrades)";

        public bool CanInteract(PlayerInteractor interactor) => !IsOpen && (SparringRing.Current == null || !SparringRing.Current.IsFighting);

        public void Interact(PlayerInteractor interactor)
        {
            _input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _input.MenuOpen = true;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _input.MenuOpen = false;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool far = _player == null || Vector3.Distance(_player.position, transform.position) > reach;
            if (escape || far || !_input.ControlsEnabled || !_input.MenuOpen || (_input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
            }
        }

        private void OnGUI()
        {
            if (!IsOpen || settings == null)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(30, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _text = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(17 + 2, UiTheme.Unit), richText = true, wordWrap = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(18 + 1, UiTheme.Unit) };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(900f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.1f, width, Screen.height * 0.85f));
            GUILayout.Label("TRAINER", _title, GUILayout.Height(UiTheme.U(50f)));
            UiTheme.LayoutDivider();

            int relics = hub.CountOwned(settings.relic);
            GUILayout.Label($"Purse: <b>{Money.Rich(hub.Purse)}</b>      Ancient Relics (backpack, pouch and stash): <b>{relics}</b>", _text);
            GUILayout.Label("<color=#a89f8c>Upgrades are permanent. Relics are found only deep in the dungeon, from danger 3, in chests and on Brigands.</color>", _text);
            GUILayout.Space(UiTheme.U(14f));

            int[] ranks = hub.UpgradeRanks;
            _scroll = GUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < UpgradeSettings.TrackCount; i++)
            {
                var track = (UpgradeTrack)i;
                int rank = UpgradeRules.Rank(ranks, track);
                bool maxed = UpgradeRules.IsMaxed(settings, ranks, track);

                GUILayout.BeginHorizontal(UiTheme.Box);
                GUILayout.BeginVertical();
                GUILayout.Label($"<b>{UpgradeRules.Name(track)}</b>   rank {rank} of {settings.MaxRank}", _text);
                GUILayout.Label($"Now: {UpgradeRules.Effect(settings, track, rank)}", _text);
                if (!maxed)
                {
                    (int copper, int needed) = UpgradeRules.NextCost(settings, ranks, track);
                    GUILayout.Label($"Next: {UpgradeRules.Effect(settings, track, rank + 1)}   <color=#f0d890>Cost: {Money.Rich(copper)} and {needed} relic{(needed == 1 ? string.Empty : "s")}</color>", _text);
                }

                GUILayout.EndVertical();

                string blocker = UpgradeRules.Blocker(settings, ranks, track, hub.Purse, relics);
                GUI.enabled = blocker == null;
                if (GUILayout.Button(blocker ?? "Train", _button, GUILayout.Width(UiTheme.U(250f)), GUILayout.Height(UiTheme.U(60f))))
                {
                    GameAudio.Play2D(Sound.Upgrade, 0.8f);
                    hub.TryTrain(settings, track);
                }

                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Space(UiTheme.U(6f));
            }

            GUILayout.EndScrollView();
            GUILayout.Space(UiTheme.U(10f));
            if (GUILayout.Button("Leave (Esc)", _button, GUILayout.Height(UiTheme.U(44f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }
    }
}
