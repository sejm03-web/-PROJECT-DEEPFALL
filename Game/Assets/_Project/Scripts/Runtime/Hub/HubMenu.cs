using Deepfall.Interaction;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// A menu opened by using something in the hub (0.11.2): it holds the mouse while open, and closes with Esc, the use
    /// key or by walking off. Each lays its own things out on a board of the interface's shared parts (0.19.5).
    /// </summary>
    public abstract class HubMenu : MonoBehaviour, IInteractable
    {
        private const float LookAgain = 0.25f;

        [SerializeField] private HubController hub;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private Transform _player;
        private int _openedFrame;
        private MenuPage _page;
        private int _pageFor;
        private string _shown;
        private float _nextLook;

        protected PlayerInputHandler Input { get; private set; }
        protected HubController Hub { get => hub; set => hub = value; }

        /// <summary>Whether the use key closes it. Not where that may be a letter someone means to type.</summary>
        protected virtual bool UseCloses => true;

        /// <summary>Anything to see to as it opens, before it is laid out, and once it has closed.</summary>
        protected virtual void Opened(PlayerInteractor interactor)
        {
        }

        protected virtual void Closed()
        {
        }

        public bool IsOpen { get; private set; }

        protected abstract string Title { get; }

        public abstract string GetPrompt(PlayerInteractor interactor);

        /// <summary>The size of its board. It may change with what there is to show.</summary>
        protected abstract Vector2 Board { get; }

        /// <summary>Lays out what stands on the board: on opening, and after anything on it changes.</summary>
        protected abstract void Fill(MenuPage page, RectTransform body);

        /// <summary>
        /// What the board depends on that can change while it is open, as words to compare: the purse, or what a friend does.
        /// It is laid out again whenever they do.
        /// </summary>
        protected virtual string Shows => string.Empty;

        /// <summary>How far down its list had been scrolled, for laying it out again at the same place.</summary>
        protected float Scrolled { get; private set; }

        /// <summary>Lays the board out again, once what it shows has changed.</summary>
        protected void Refill(bool fromTop = false)
        {
            if (!IsOpen)
            {
                return;
            }

            // A board of another size, where there is suddenly much less to show, or more.
            if (_page != null && (_page.Wide != Board.x || _page.High != Board.y || _pageFor != Reading.Version))
            {
                _page.Destroy();
                _page = null;
            }

            Scrolled = fromTop || _page == null ? 0f : _page.Controls.Down;
            if (_page == null)
            {
                _pageFor = Reading.Version;
                _page = new MenuPage(Title, Board.x, Board.y, Close);
                _page.Show(true);
            }

            _shown = Shows;
            Fill(_page, _page.Fresh());
        }

        public virtual bool CanInteract(PlayerInteractor interactor) => !IsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            Input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            IsOpen = true;
            _openedFrame = Time.frameCount;
            Input.MenuOpen = true;
            Opened(interactor);
            _page?.Show(true);
            Refill(true);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Input.MenuOpen = false;
            _page?.Show(false);
            Closed();
        }

        protected virtual void OnDisable()
        {
            Close();
            _page?.Destroy();
            _page = null;
        }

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
            if (escape || far || !Input.ControlsEnabled || !Input.MenuOpen || (UseCloses && Input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
                return;
            }

            // The press that opened it is not also a press on it.
            if (Time.frameCount == _openedFrame || !_page.Step() || Time.unscaledTime < _nextLook)
            {
                return;
            }

            _nextLook = Time.unscaledTime + LookAgain;
            if (_shown != Shows || _pageFor != Reading.Version)
            {
                Refill();
            }
        }
    }
}
