using System.Collections.Generic;
using Deepfall.Interaction;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// The board of records in the hub (0.5.4): expeditions, escapes, bosses beaten, coin and loot brought home and
    /// more, from your save. A placeholder drawn with Unity's immediate-mode GUI, like the trainer.
    /// </summary>
    public sealed class RecordsBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _label;
        private GUIStyle _value;
        private GUIStyle _button;

        public bool IsOpen { get; private set; }

        public void Configure(HubController hub) => this.hub = hub;

        public string GetPrompt(PlayerInteractor interactor) => "Read the board of records";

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
            if (!IsOpen || hub == null)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(30, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _label = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(19 + 2, UiTheme.Unit) };
                _value = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(19 + 2, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit) };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(640f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.08f, width, Screen.height * 0.86f));
            GUILayout.Label("RECORDS", _title, GUILayout.Height(UiTheme.U(48f)));
            UiTheme.LayoutDivider();
            GUILayout.Space(UiTheme.U(8f));
            List<(string label, string value)> lines = HubRecords.Lines(hub.Records);
            foreach ((string label, string value) in lines)
            {
                GUILayout.BeginHorizontal(UiTheme.Box);
                GUILayout.Label(label, _label);
                GUILayout.Label(value, _value, GUILayout.Width(UiTheme.U(220f)));
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(UiTheme.U(10f));
            if (GUILayout.Button("Leave (Esc)", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }
    }
}
