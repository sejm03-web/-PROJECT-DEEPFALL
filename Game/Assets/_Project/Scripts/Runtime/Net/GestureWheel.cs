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
                if (IsGame(_drag))
                {
                    if (TryGetComponent(out HandGame game))
                    {
                        game.Challenge(HandGame.Facing());
                    }
                }
                else if (mine != null)
                {
                    mine.Gesture(Choice(_drag));
                }

                Close();
                return;
            }

            CoopAvatar friend = HandGame.Facing();
            Moments.Wheel(friend != null ? $"Rock, paper, scissors\nwith {friend.PlayerName}" : "Rock, paper, scissors\n(look at a friend)", Chosen(_drag));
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

        /// <summary>Down and to the right is rock, paper, scissors with whoever is being looked at (0.14.10).</summary>
        public static bool IsGame(Vector2 drag) => drag.magnitude >= DeadZone && drag.x > 0f && drag.y < 0f && Mathf.Abs(Vector2.Angle(Vector2.right, drag) - 45f) < 21f;

        /// <summary>Which of the choices is lit, counted as the wheel lays them out.</summary>
        private static int Chosen(Vector2 drag) => IsGame(drag) ? 4 : Choice(drag) switch
        {
            FigureAct.Point => 1,
            FigureAct.Beckon => 2,
            FigureAct.Cheer => 3,
            _ => 0,
        };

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
    }
}
