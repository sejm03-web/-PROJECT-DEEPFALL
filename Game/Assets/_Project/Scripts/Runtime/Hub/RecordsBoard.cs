using System.Collections.Generic;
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
    /// The board of records in the hub (0.5.4): expeditions, escapes, bosses beaten, coin and loot brought home and
    /// more, from your save; and the capes your achievements have earned (0.6.8). A placeholder drawn with Unity's immediate-mode GUI, like the trainer.
    /// </summary>
    public sealed class RecordsBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private CapeStand stand;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private bool _capes;
        private Cape _looking;
        private GUIStyle _feat;

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _label;
        private GUIStyle _value;
        private GUIStyle _button;

        public bool IsOpen { get; private set; }

        public void Configure(HubController hub, CapeStand stand)
        {
            this.hub = hub;
            this.stand = stand;
        }

        private void Start() => stand.Show(hub.WornCape);

        /// <summary>Turns to the records or the capes.</summary>
        public void ShowCapes(bool capes)
        {
            _capes = capes;
            _looking = null;
            stand.Preview(capes);
            stand.Show(hub.WornCape);
        }

        public string GetPrompt(PlayerInteractor interactor) => "Records and capes";

        public bool CanInteract(PlayerInteractor interactor) => !IsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            _input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _input.MenuOpen = true;
            ShowCapes(_capes);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _input.MenuOpen = false;
            stand.Preview(false);
            stand.Show(hub.WornCape);
        }

        private void Update()
        {
            if (!IsOpen)
            {
                // The figure beside the board wears what you wear.
                stand.Show(hub.WornCape);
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
                _feat = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(17, UiTheme.Unit), richText = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit) };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(_capes ? 900f : 640f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.08f, width, Screen.height * 0.86f));
            GUILayout.Label(_capes ? "CAPES" : "RECORDS", _title, GUILayout.Height(UiTheme.U(48f)));
            UiTheme.LayoutDivider();
            GUILayout.Space(UiTheme.U(8f));
            GUILayout.BeginHorizontal();
            if (Tab("Records", !_capes))
            {
                ShowCapes(false);
            }

            if (Tab("Capes", _capes))
            {
                ShowCapes(true);
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(8f));
            if (_capes)
            {
                DrawCapes();
            }
            else
            {
                DrawRecords();
            }

            GUILayout.Space(UiTheme.U(10f));
            if (GUILayout.Button("Leave (Esc)", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        private bool Tab(string name, bool open)
        {
            GUI.enabled = !open;
            bool pressed = GUILayout.Button(name, _button, GUILayout.Height(UiTheme.U(36f)));
            GUI.enabled = true;
            return pressed;
        }

        private void DrawCapes()
        {
            Cape worn = hub.WornCape;
            Cape under = null;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            foreach (Cape cape in CapeRules.All)
            {
                bool earned = CapeRules.Earned(hub.Data, cape);
                GUILayout.BeginHorizontal(UiTheme.Box);
                GUILayout.BeginVertical();
                string name = earned ? $"<color=#d9b45a>{cape.Name}</color>" : cape.Name;
                GUILayout.Label($"{name}   <size={_feat.fontSize}>{cape.Bonus}</size>", _label);
                GUILayout.Label($"<color=#9a9188>{FeatText(cape, earned)}</color>", _feat);
                GUILayout.EndVertical();
                GUI.enabled = earned;
                string act = !earned ? "Locked" : cape == worn ? "Take off" : "Wear";
                if (GUILayout.Button(act, _button, GUILayout.Width(UiTheme.U(110f)), GUILayout.Height(UiTheme.U(40f))))
                {
                    hub.WearCape(cape == worn ? null : cape);
                }

                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                {
                    under = cape;
                }
            }

            GUILayout.EndVertical();
            GUILayout.Space(UiTheme.U(16f));
            GUILayout.BeginVertical(GUILayout.Width(UiTheme.U(300f)));
            Rect picture = GUILayoutUtility.GetRect(UiTheme.U(300f), UiTheme.U(428f), GUILayout.ExpandWidth(false));
            if (stand.Picture != null)
            {
                GUI.DrawTexture(picture, stand.Picture, ScaleMode.ScaleToFit, false);
            }

            Cape shown = _looking ?? worn;
            GUILayout.Label(shown != null ? shown.Name : "Point at a cape to see it", new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint)
            {
                _looking = under;
                stand.Show(_looking ?? hub.WornCape);
            }
        }

        private string FeatText(Cape cape, bool earned)
        {
            if (earned)
            {
                return cape.Feat + ": done";
            }

            (int done, int needed) = CapeRules.Progress(hub.Data, cape);
            return needed <= 1 ? cape.Feat
                : cape.SellBonus > 0f ? $"{cape.Feat}: {Money.Rich(done)}"
                : $"{cape.Feat}: {done} of {needed}";
        }

        private void DrawRecords()
        {
            List<(string label, string value)> lines = HubRecords.Lines(hub.Records);
            foreach ((string label, string value) in lines)
            {
                GUILayout.BeginHorizontal(UiTheme.Box);
                GUILayout.Label(label, _label);
                GUILayout.Label(value, _value, GUILayout.Width(UiTheme.U(220f)));
                GUILayout.EndHorizontal();
            }
        }
    }
}
