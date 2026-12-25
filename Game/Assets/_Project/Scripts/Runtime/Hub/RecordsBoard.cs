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
    /// more, from your save; the capes your achievements have earned (0.6.8), and who you play (0.12.3). A placeholder drawn with Unity's immediate-mode GUI, like the trainer.
    /// </summary>
    public sealed class RecordsBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [Tooltip("Only the mirror has one.")]
        [SerializeField, Deepfall.Core.Optional] private CapeStand stand;
        [SerializeField, Min(1f)] private float reach = 3.5f;
        [Tooltip("The mirror (0.18.3): who you are, your cape and your weapons' finish. Otherwise, the records.")]
        [SerializeField] private bool looks;

        private enum Page
        {
            Records,
            Capes,
            Character,
            Mastery,
        }

        private Page _page;
        private Cape _looking;
        private FigurePreview _figure;
        private GUIStyle _feat;
        private GUIStyle _wrapped;

        private PlayerInputHandler _input;
        private Transform _player;
        private int _openedFrame;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _label;
        private GUIStyle _value;
        private GUIStyle _button;

        public bool IsOpen { get; private set; }

        public bool IsMirror => looks;

        public bool HasStand => stand != null;

        public void Configure(HubController hub, CapeStand stand, bool mirror)
        {
            this.hub = hub;
            this.stand = stand;
            looks = mirror;
        }

        private void Start()
        {
            _page = looks ? Page.Character : Page.Records;
            if (looks)
            {
                stand.Show(hub.WornCape);
            }
        }

        /// <summary>Turns to the records or the capes.</summary>
        public void ShowCapes(bool capes) => Turn(capes ? Page.Capes : Page.Records);

        /// <summary>Turns to who you play (0.12.3).</summary>
        public void ShowCharacters() => Turn(Page.Character);

        /// <summary>Turns to weapon mastery (0.17.9).</summary>
        public void ShowMastery() => Turn(Page.Mastery);

        private void Turn(Page page)
        {
            _page = page;
            _looking = null;
            if (looks)
            {
                stand.Preview(page == Page.Capes);
                stand.Show(hub.WornCape);
            }

            ShowFigure(page == Page.Character);
        }

        private void ShowFigure(bool shown)
        {
            if (_figure != null)
            {
                _figure.Trying = 0;
                _figure.Show(shown);
            }
        }

        public string GetPrompt(PlayerInteractor interactor) => looks ? "Mirror: your character, cape and weapons" : "Records";

        public bool CanInteract(PlayerInteractor interactor) => !IsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            _input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            InventoryScreen screen = interactor.GetComponentInChildren<InventoryScreen>(true);
            _figure = screen != null ? screen.Preview : null;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _input.MenuOpen = true;
            Turn(_page);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _input.MenuOpen = false;
            ShowFigure(false);
            if (looks)
            {
                stand.Preview(false);
                stand.Show(hub.WornCape);
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                // The figure beside the mirror wears what you wear.
                if (looks)
                {
                    stand.Show(hub.WornCape);
                }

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
                _wrapped = new GUIStyle(_feat) { wordWrap = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit) };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(_page == Page.Records ? 640f : _page == Page.Character ? 1020f : 900f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.08f, width, Screen.height * 0.86f));
            GUILayout.Label(_page == Page.Capes ? "CAPES" : _page == Page.Mastery ? "WEAPON MASTERY" : _page == Page.Character ? "WHO YOU ARE" : "RECORDS", _title, GUILayout.Height(UiTheme.U(48f)));
            UiTheme.LayoutDivider();
            GUILayout.Space(UiTheme.U(8f));
            GUILayout.BeginHorizontal();
            if (looks && Tab("Character", _page == Page.Character))
            {
                ShowCharacters();
            }

            if (!looks && Tab("Records", _page == Page.Records))
            {
                ShowCapes(false);
            }

            if (looks && Tab("Mastery", _page == Page.Mastery))
            {
                ShowMastery();
            }

            if (looks && Tab("Capes", _page == Page.Capes))
            {
                ShowCapes(true);
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(8f));
            if (_page == Page.Capes)
            {
                DrawCapes();
            }
            else if (_page == Page.Character)
            {
                DrawCharacters();
            }
            else if (_page == Page.Mastery)
            {
                DrawMastery();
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

        private void DrawCharacters()
        {
            int under = 0;
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            for (int i = 1; i <= CharacterRules.All.Count; i++)
            {
                Character person = CharacterRules.All[i - 1];
                bool playing = Deepfall.Net.CoopAvatar.OwnFace(hub.Character) == i - 1;
                GUILayout.BeginHorizontal(UiTheme.Box);
                GUILayout.BeginVertical();
                GUILayout.Label(playing ? $"<color=#d9b45a>{person.Name}</color>" : person.Name, _label);
                GUILayout.Label($"<color=#9a9188>{person.About}</color>", _wrapped);
                GUILayout.EndVertical();
                GUI.enabled = hub.Character != i;
                if (GUILayout.Button(hub.Character == i ? "Chosen" : "Choose", _button, GUILayout.Width(UiTheme.U(110f)), GUILayout.Height(UiTheme.U(40f))))
                {
                    hub.Play(i);
                }

                GUI.enabled = true;
                GUILayout.EndHorizontal();
                if (Event.current.type == EventType.Repaint && GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                {
                    under = i;
                }
            }

            GUILayout.Label("<color=#9a9188>Everyone fights equally well: this changes your looks alone. Friends see your choice. A closed helm hides your face.</color>", _wrapped);
            GUILayout.EndVertical();
            GUILayout.Space(UiTheme.U(16f));
            GUILayout.BeginVertical(GUILayout.Width(UiTheme.U(400f)));
            Rect picture = GUILayoutUtility.GetRect(UiTheme.U(400f), UiTheme.U(692f), GUILayout.ExpandWidth(false));
            if (_figure != null && _figure.Picture != null)
            {
                GUI.DrawTexture(picture, _figure.Picture, ScaleMode.ScaleToFit, true);
            }

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (Event.current.type == EventType.Repaint && _figure != null)
            {
                _figure.Trying = under;
            }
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

        private void DrawMastery()
        {
            GUILayout.Label("<color=#9a9188>Fight with a weapon to learn it. Harder foes and higher danger teach more, and what you learn is kept even if you die.</color>", _wrapped);
            for (int i = 0; i < MasteryRules.Kinds; i += 2)
            {
                GUILayout.BeginHorizontal();
                DrawMastery((MasteryKind)i);
                DrawMastery((MasteryKind)(i + 1));
                GUILayout.EndHorizontal();
            }
        }

        private void DrawMastery(MasteryKind kind)
        {
            int rank = Mastered.Rank(kind);
            float points = Mastered.Points(kind);
            GUILayout.BeginVertical(UiTheme.Box, GUILayout.Width(UiTheme.U(415f)), GUILayout.Height(UiTheme.U(212f)));
            GUILayout.Label($"<color=#d9b45a>{MasteryRules.Name(kind)}</color>   rank {rank} of {MasteryRules.MaxRank}", _label);
            Rect bar = GUILayoutUtility.GetRect(UiTheme.U(380f), UiTheme.U(14f));
            UiTheme.Bar(bar, MasteryRules.Share(points), UiTheme.Hex(0xa8823c), null);
            GUILayout.Label(rank >= MasteryRules.MaxRank ? "<color=#b8aea2>Mastered</color>" : $"<color=#9a9188>{(int)points} of {MasteryRules.For(rank + 1)} towards rank {rank + 1}</color>", _wrapped);
            for (int r = 2; r <= MasteryRules.MaxRank; r++)
            {
                GUILayout.Label($"<color={(rank >= r ? "#f0e6d4" : "#a89f94")}>{r}  {MasteryRules.Perk(kind, r)}</color>", _wrapped);
            }

            if (rank >= MasteryRules.MaxRank && GUILayout.Button(Mastered.Shows(kind) ? "Finish shown" : "Finish hidden", _button, GUILayout.Height(UiTheme.U(32f))))
            {
                hub.ShowMastery(kind, !Mastered.Shows(kind));
            }

            GUILayout.EndVertical();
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
