using Deepfall.Interaction;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// A menu opened by using something in the hub (0.11.2): it holds the mouse while open, and closes with Esc, the use
    /// key or by walking off. A placeholder drawn with Unity's immediate-mode GUI.
    /// </summary>
    public abstract class HubMenu : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private Transform _player;
        private int _openedFrame;
        private GUIStyle _title;
        private float _styledFor;

        protected PlayerInputHandler Input { get; private set; }
        protected HubController Hub => hub;
        protected GUIStyle Text { get; private set; }
        protected GUIStyle Button { get; private set; }

        public bool IsOpen { get; private set; }

        protected abstract string Title { get; }
        protected virtual float Width => 1000f;
        protected virtual float Height => 0.9f;

        public abstract string GetPrompt(PlayerInteractor interactor);

        /// <summary>Everything between the title and the way out.</summary>
        protected abstract void DrawBody();

        /// <summary>Anything to do each frame while it is open.</summary>
        protected virtual void WhileOpen()
        {
        }

        public virtual bool CanInteract(PlayerInteractor interactor) => !IsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            Input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            Input.MenuOpen = true;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Input.MenuOpen = false;
        }

        protected virtual void OnDisable() => Close();

        /// <summary>Anything to do each frame, open or not.</summary>
        protected virtual void EachFrame()
        {
        }

        private void Update()
        {
            EachFrame();
            if (!IsOpen)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool far = _player == null || Vector3.Distance(_player.position, transform.position) > reach;
            if (escape || far || !Input.ControlsEnabled || !Input.MenuOpen || (Input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
                return;
            }

            WhileOpen();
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
                Text = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(17 + 2, UiTheme.Unit), richText = true, wordWrap = true };
                Button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(16 + 1, UiTheme.Unit), wordWrap = true, richText = true };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(Width);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * (0.96f - Height), width, Screen.height * Height));
            GUILayout.Label(Title, _title, GUILayout.Height(UiTheme.U(48f)));
            UiTheme.LayoutDivider();
            DrawBody();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Leave (Esc)", Button, GUILayout.Height(UiTheme.U(40f))))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        /// <summary>An amount needed and how many the player has, red while it is too few.</summary>
        protected string Needed(Deepfall.Items.ItemDefinition item, int count)
        {
            int owned = hub.CountOwned(item);
            return $"{count} {(item != null ? item.displayName : "?")} <color={(owned >= count ? "#a89f8c" : "#e06050")}>(you have {owned})</color>";
        }

        /// <summary>A price in coin and materials.</summary>
        protected string Price(int copper, (string Item, int Count)[] materials)
        {
            string takes = Deepfall.Items.Money.Rich(copper);
            if (hub.Purse < copper)
            {
                takes += " <color=#e06050>(more than you have)</color>";
            }

            foreach ((string id, int count) in materials ?? new (string, int)[0])
            {
                takes += ", " + Needed(hub.FindItem(id), count);
            }

            return takes;
        }
    }
}
