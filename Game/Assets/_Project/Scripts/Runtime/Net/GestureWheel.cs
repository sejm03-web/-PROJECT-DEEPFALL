using Deepfall.Core;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Net
{
    /// <summary>
    /// Gestures (0.6.10): in co-op, hold V and move the mouse to choose a wave, a point, a beckon or a cheer, and let
    /// go to make it. A quick tap waves. The view stays still while the wheel is open.
    /// </summary>
    public sealed class GestureWheel : MonoBehaviour
    {
        private const float DeadZone = 28f;

        private PlayerInputHandler _input;
        private Vector2 _drag;
        private bool _open;
        private GUIStyle _label;
        private float _styledFor;

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            PlayerPresence local = Players.Local;
            bool can = CoopSession.Active && keys != null && local != null && local.IsAlive && Cursor.lockState == CursorLockMode.Locked &&
                       (PlayerDowned.Local == null || !PlayerDowned.Local.IsDown);
            if (!can)
            {
                Close();
                return;
            }

            if (keys.vKey.wasPressedThisFrame && !_open)
            {
                _open = true;
                _drag = Vector2.zero;
                _input = local.GetComponent<PlayerInputHandler>();
                if (_input != null)
                {
                    _input.LookHeld = true;
                }
            }

            if (!_open)
            {
                return;
            }

            if (Mouse.current != null)
            {
                _drag = Vector2.ClampMagnitude(_drag + Mouse.current.delta.ReadValue(), 120f);
            }

            if (!keys.vKey.isPressed)
            {
                CoopAvatar mine = CoopAvatar.Of(CoopLink.LocalId);
                if (mine != null)
                {
                    mine.Gesture(Choice(_drag));
                }

                Close();
            }
        }

        private void OnDisable() => Close();

        private void Close()
        {
            if (!_open)
            {
                return;
            }

            _open = false;
            if (_input != null)
            {
                _input.LookHeld = false;
            }
        }

        /// <summary>The gesture the mouse has been moved towards: up waves (as does not moving), right points, down beckons, left cheers.</summary>
        public static FigureAct Choice(Vector2 drag)
        {
            if (drag.magnitude < DeadZone)
            {
                return FigureAct.Wave;
            }

            if (Mathf.Abs(drag.x) > Mathf.Abs(drag.y))
            {
                return drag.x > 0f ? FigureAct.Point : FigureAct.Cheer;
            }

            return drag.y > 0f ? FigureAct.Wave : FigureAct.Beckon;
        }

        private void OnGUI()
        {
            if (!_open)
            {
                return;
            }

            if (_label == null || UiTheme.Rescaled(ref _styledFor))
            {
                _label = UiTheme.Variant(UiTheme.Body, 20, UiTheme.Parchment, TextAnchor.MiddleCenter);
            }

            FigureAct choice = Choice(_drag);
            Option(new Vector2(0f, -110f), "Wave", choice == FigureAct.Wave);
            Option(new Vector2(170f, 0f), "Point", choice == FigureAct.Point);
            Option(new Vector2(0f, 110f), "Beckon", choice == FigureAct.Beckon);
            Option(new Vector2(-170f, 0f), "Cheer", choice == FigureAct.Cheer);
        }

        private void Option(Vector2 from, string text, bool chosen)
        {
            var size = new Vector2(UiTheme.U(140f), UiTheme.U(46f));
            var centre = new Vector2(Screen.width * 0.5f + UiTheme.U(from.x), Screen.height * 0.5f + UiTheme.U(from.y));
            var rect = new Rect(centre - size * 0.5f, size);
            UiTheme.Plate(rect);
            GUI.color = chosen ? UiTheme.Gold : Color.white;
            GUI.Label(rect, text, _label);
            GUI.color = Color.white;
        }
    }
}
