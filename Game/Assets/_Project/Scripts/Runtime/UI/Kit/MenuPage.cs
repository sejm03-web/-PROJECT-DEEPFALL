using System;
using Deepfall.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// A menu on a thorned board of its own in the middle of the screen (0.19.2), with its title at the top and the way out at
    /// the foot. Whoever opens it lays out what stands on it, and steps it each frame to see to the buttons.
    /// </summary>
    public sealed class MenuPage
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static MenuPage _open;

        /// <summary>True while one of these is up: what else is drawn on the screen stands aside.</summary>
        public static bool AnyOpen => _open != null;

        private readonly GameObject _made;
        private readonly RectTransform _leave;
        private readonly Text _told;
        private readonly Action _close;
        private RectTransform _body;
        private float _opened;

        public MenuPage(string title, float wide, float high, Action close, string leaving = "Leave", int order = 20)
        {
            Wide = wide;
            High = high;
            _close = close;
            _made = new GameObject(title + " menu", typeof(Canvas));
            var canvas = _made.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            UiKit.Fit(canvas);
            UiKit.Dim(_made.transform, 0.9f);
            RectTransform page = UiKit.Page("Page", _made.transform);
            float x = (UiKit.PageWide - wide) * 0.5f, y = (UiKit.PageHigh - high) * 0.5f;
            Board = UiKit.Hide(page, "Hide", x, y, wide, high);
            UiKit.Thorns(page, x, y, wide, high);
            UiKit.Header(Board, wide * 0.5f, 18f, Mathf.Min(620f, wide - 160f), title, 32);
            _told = UiKit.Words(Board, "Told", 20, TextAnchor.MiddleCenter, UiTheme.Gold);
            UiKit.At(_told.rectTransform, 60f, high - 92f, wide - 120f, 30f);
            var leave = new KeySign(Board, 19);
            leave.Say("Esc", leaving);
            leave.At((wide - leave.Wide) * 0.5f, high - 52f);
            _leave = UiKit.At(UiKit.Rect("Leave", Board), (wide - leave.Wide) * 0.5f - 14f, high - 60f, leave.Wide + 28f, leave.High + 16f);
            Show(false);
        }

        /// <summary>What everything is laid on, measured from its top left corner.</summary>
        public RectTransform Board { get; }
        public float Wide { get; }

        /// <summary>What on it answers to the mouse, for sliders, switches and lists as well as buttons.</summary>
        public UiControls Controls { get; } = new UiControls();
        public float High { get; }

        public void Show(bool shown)
        {
            if (_made != null && _made.activeSelf != shown)
            {
                _made.SetActive(shown);
            }

            if (shown)
            {
                _open = this;
                _opened = Time.unscaledTime;
            }
            else
            {
                Controls.Rest();
                if (_open == this)
                {
                    _open = null;
                }
            }
        }

        public void Destroy()
        {
            Show(false);
            if (_made != null)
            {
                UnityEngine.Object.Destroy(_made);
            }
        }

        /// <summary>Clears the board, and gives a fresh rect to lay things out on.</summary>
        public RectTransform Fresh()
        {
            if (_body != null)
            {
                _body.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_body.gameObject);
            }

            Controls.Clear();
            _body = UiKit.Stretch(UiKit.Rect("Body", Board));
            _body.SetSiblingIndex(0);
            return _body;
        }

        /// <summary>A button that does something, or stands dim while it can't.</summary>
        public RectTransform Button(Transform parent, string words, float x, float y, float wide, float high, Action act, bool can = true) =>
            Controls.Button(parent, words, x, y, wide, high, act, can ? (Func<bool>)null : () => false);

        /// <summary>Lights the button under the pointer and presses it on a click. False once that has closed the menu.</summary>
        public bool Step()
        {
            // News may have come up over it.
            if (_open != this)
            {
                return false;
            }

            string told = Notices.Since(_opened);
            if (_told.text != told)
            {
                _told.text = told;
            }

            Controls.Step();
            Mouse mouse = Mouse.current;
            if (_open == this && mouse != null && RectTransformUtility.RectangleContainsScreenPoint(_leave, mouse.position.ReadValue()))
            {
                DaggerPointer.Lit();
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    GameAudio.Play2D(Sound.UiClick, 0.6f, ignorePause: true);
                    _close();
                }
            }

            return _open == this;
        }
    }
}
