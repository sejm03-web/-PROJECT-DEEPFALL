using System.Linq;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// The quest board: requests from the three traders. Shows reputation with each, the quests
    /// accepted (with progress, and a button to hand them in) and the requests on offer. A
    /// placeholder drawn with Unity's immediate-mode GUI, like the trainer. Closes with Escape, E,
    /// or by walking away.
    /// </summary>
    public sealed class QuestBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private Vector2 _scroll;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _text;
        private GUIStyle _button;

        public bool IsOpen { get; private set; }

        public string GetPrompt(PlayerInteractor interactor)
        {
            int ready = QuestRules.Requests(hub.Data).Count(q => QuestRules.IsReady(q, hub.OwnedFor(q)));
            return ready > 0 ? $"Read the quest board ({ready} ready to hand in)" : "Read the quest board";
        }

        public bool CanInteract(PlayerInteractor interactor) => !IsOpen;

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
            if (!IsOpen)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(30, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _text = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(16 + 2, UiTheme.Unit), richText = true, wordWrap = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit), wordWrap = true };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(980f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.06f, width, Screen.height * 0.9f));
            GUILayout.Label("QUEST BOARD", _title, GUILayout.Height(UiTheme.U(46f)));
            UiTheme.LayoutDivider();

            int met = Mathf.Max(1, Enumerable.Range(0, ReputationRules.TraderCount).Count(t => AreaRules.Level(hub.Data.areas, AreaRules.Of((Trader)t)) > 0));
            GUILayout.BeginHorizontal();
            for (int i = 0; i < ReputationRules.TraderCount; i++)
            {
                var trader = (Trader)i;
                if (AreaRules.Level(hub.Data.areas, AreaRules.Of(trader)) == 0)
                {
                    continue;
                }

                int level = hub.ReputationLevel(trader);
                int toNext = ReputationRules.ToNext(hub.ReputationPoints(trader));
                string next = level < ReputationRules.MaxLevel
                    ? $"{toNext} to level {level + 1}: {ReputationRules.Unlock(trader, level + 1)}"
                    : "Highest level";
                GUILayout.Label($"<b>{ReputationRules.Name(trader)}</b>  level {level}\n<color=#a89f8c>{next}</color>", _text, GUILayout.Width(width / met - 8f));
            }

            GUILayout.EndHorizontal();
            GUILayout.Label($"<color=#a89f8c>Take on up to {QuestRules.MaxAccepted} at once. New requests are posted after each expedition. Purse: {Money.Rich(hub.Purse)}.</color>", _text);
            GUILayout.Space(UiTheme.U(8f));

            _scroll = GUILayout.BeginScrollView(_scroll);
            SavedQuest[] accepted = QuestRules.Requests(hub.Data).ToArray();
            GUILayout.Label($"<b>Accepted ({accepted.Length} of {QuestRules.MaxAccepted})</b>", _text);
            if (accepted.Length == 0)
            {
                GUILayout.Label("<color=#a89f8c>None yet.</color>", _text);
            }

            foreach (SavedQuest quest in accepted)
            {
                int owned = hub.OwnedFor(quest);
                bool ready = QuestRules.IsReady(quest, owned);
                DrawQuest(quest, QuestRules.ProgressText(quest, owned), ready ? "Hand in" : null, () => hub.TryHandIn(quest), "Give up", () => hub.AbandonQuest(quest));
            }

            GUILayout.Space(UiTheme.U(10f));
            GUILayout.Label("<b>Requests</b>", _text);
            SavedQuest[] offers = QuestRules.Offers(hub.Data).ToArray();
            if (offers.Length == 0)
            {
                GUILayout.Label("<color=#a89f8c>Nothing new: come back after your next expedition.</color>", _text);
            }

            foreach (SavedQuest quest in offers)
            {
                string blocker = QuestRules.AcceptBlocker(hub.Data, quest);
                DrawQuest(quest, null, blocker == null ? "Accept" : null, () => hub.AcceptQuest(quest), null, null, blocker);
            }

            GUILayout.EndScrollView();

            GUILayout.Space(UiTheme.U(6f));
            if (GUILayout.Button("Leave (Esc)", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        private void DrawQuest(SavedQuest quest, string progress, string action, System.Action onAction, string second, System.Action onSecond, string blocker = null)
        {
            GUILayout.BeginHorizontal(UiTheme.Box);
            GUILayout.BeginVertical();
            string reward = quest.rewardCopper > 0 ? $"{Money.Rich(quest.rewardCopper)} and " : string.Empty;
            ItemDefinition material = string.IsNullOrEmpty(quest.rewardMaterial) ? null : hub.FindItem(quest.rewardMaterial);
            if (material != null)
            {
                reward += $"{quest.rewardMaterialCount} {material.displayName} and ";
            }

            GUILayout.Label($"<b>{quest.title}</b>   <color=#a89f8c>for the {ReputationRules.Name((Trader)quest.trader)}</color>", _text);
            GUILayout.Label(quest.description, _text);
            GUILayout.Label($"<color=#f0d890>Reward: {reward}{quest.rewardReputation} reputation</color>{(progress != null ? $"     {progress}" : string.Empty)}", _text);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(GUILayout.Width(UiTheme.U(200f)));
            GUI.enabled = action != null;
            if (GUILayout.Button(action ?? blocker ?? "In progress", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                GameAudio.Play2D(Sound.ItemPaper, 0.8f);
                onAction?.Invoke();
            }

            GUI.enabled = true;
            if (second != null && GUILayout.Button(second, _button, GUILayout.Height(UiTheme.U(28f))))
            {
                GameAudio.Play2D(Sound.UiClick, 0.6f);
                onSecond?.Invoke();
            }

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(4f));
        }
    }
}
