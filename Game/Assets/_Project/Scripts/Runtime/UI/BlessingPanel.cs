using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>
    /// The choice at an altar (0.17.7): three cards, by mouse or with 1, 2 and 3. The game goes on meanwhile, and it
    /// closes with Escape or E, by walking away, or the moment you are hurt.
    /// </summary>
    public sealed class BlessingPanel : MonoBehaviour
    {
        private const float Reach = 3.5f;

        private BlessingAltar _altar;
        private DungeonRunner _runner;
        private PlayerInputHandler _input;
        private Health _health;
        private int _openedFrame;
        private float _styledFor;
        private GUIStyle _title;
        private GUIStyle _name;
        private GUIStyle _text;
        private GUIStyle _small;

        public bool IsOpen => _altar != null;

        public static BlessingPanel Open(BlessingAltar altar, DungeonRunner runner)
        {
            PlayerPresence player = Players.Local;
            if (player == null || altar.Offer.Count == 0)
            {
                return null;
            }

            if (!runner.TryGetComponent(out BlessingPanel panel))
            {
                panel = runner.gameObject.AddComponent<BlessingPanel>();
            }

            if (!panel.IsOpen)
            {
                panel._altar = altar;
                panel._runner = runner;
                panel._input = player.GetComponent<PlayerInputHandler>();
                panel._health = player.Health;
                panel._health.DamageTaken += panel.OnHurt;
                panel._openedFrame = Time.frameCount;
                panel._input.MenuOpen = true;
                GameAudio.Play2D(Sound.UiClick, 0.6f);
            }

            return panel;
        }

        public void Close()
        {
            if (IsOpen)
            {
                _altar = null;
                _health.DamageTaken -= OnHurt;
                _input.MenuOpen = false;
            }
        }

        private void OnDestroy() => Close();

        private void OnHurt(DamageInfo info) => Close();

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool far = Vector3.Distance(_health.transform.position, _altar.transform.position) > Reach;
            if (escape || far || _health.IsDead || !_input.ControlsEnabled || !_input.MenuOpen || (_input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
                return;
            }

            for (int i = 0; keyboard != null && i < _altar.Offer.Count; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                {
                    Choose(i);
                    return;
                }
            }
        }

        private void Choose(int index)
        {
            BlessingAltar altar = _altar;
            Close();
            _runner.Bless(altar, altar.Offer[index]);
        }

        private void OnGUI()
        {
            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = UiTheme.Variant(UiTheme.Heading, 30, UiTheme.Parchment, TextAnchor.MiddleCenter);
                _name = UiTheme.Variant(UiTheme.Heading, 26, UiTheme.Parchment, TextAnchor.MiddleCenter);
                _text = UiTheme.Variant(UiTheme.Body, 19, UiTheme.Parchment, TextAnchor.UpperCenter);
                _text.wordWrap = true;
                _small = UiTheme.Variant(UiTheme.Small, 17, UiTheme.Hex(0xd6ccbd), TextAnchor.MiddleCenter);
            }

            if (!IsOpen)
            {
                // At the top, clear of the hints along the bottom; the work of mending takes its place.
                if (InventoryScreen.AnyOpen && Blessed.Held != 0 && !Mending())
                {
                    DrawHeld(UiTheme.U(14f));
                }

                return;
            }

            int count = _altar.Offer.Count;
            float card = UiTheme.U(330f), gap = UiTheme.U(24f), high = UiTheme.U(250f);
            float left = (Screen.width - count * card - (count - 1) * gap) * 0.5f;
            float top = Screen.height * 0.32f;
            UiTheme.Panel(new Rect(left - gap, top - UiTheme.U(76f), count * card + (count - 1) * gap + gap * 2f, high + UiTheme.U(150f)));
            GUI.Label(new Rect(0f, top - UiTheme.U(64f), Screen.width, UiTheme.U(40f)), "Choose a blessing", _title);
            for (int i = 0; i < count; i++)
            {
                BlessingRules.Entry entry = BlessingRules.Of(_altar.Offer[i]);
                Color colour = BlessingRules.Colour(entry.Kind);
                var rect = new Rect(left + i * (card + gap), top, card, high);
                bool over = rect.Contains(Event.current.mousePosition);
                UiTheme.Plate(rect);
                GUI.color = new Color(colour.r, colour.g, colour.b, over ? 0.2f : 0.07f);
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
                GUI.color = colour;
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, UiTheme.U(over ? 5f : 3f)), Texture2D.whiteTexture);
                GUI.color = Color.white;
                float inset = UiTheme.U(18f);
                GUI.Label(new Rect(rect.x, rect.y + UiTheme.U(20f), card, UiTheme.U(26f)), BlessingRules.KindName(entry.Kind), _small);
                GUI.Label(new Rect(rect.x, rect.y + UiTheme.U(50f), card, UiTheme.U(40f)), entry.Name, _name);
                GUI.Label(new Rect(rect.x + inset, rect.y + UiTheme.U(104f), card - inset * 2f, UiTheme.U(100f)), entry.Text, _text);
                GUI.Label(new Rect(rect.x, rect.yMax - UiTheme.U(38f), card, UiTheme.U(26f)), $"[{i + 1}]", _small);
                if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0)
                {
                    Event.current.Use();
                    Choose(i);
                    return;
                }
            }

            GUI.Label(new Rect(0f, top + high + UiTheme.U(8f), Screen.width, UiTheme.U(26f)), "It lasts until you leave the dungeon or die.  [E] Not now", _small);
            DrawHeld(top + high + UiTheme.U(36f));
        }

        private static bool Mending()
        {
            Deepfall.Player.PlayerPresence me = Deepfall.Player.Players.Local;
            return me != null && me.TryGetComponent(out Deepfall.Items.PlayerInventory carried) && carried.IsMending;
        }

        private void DrawHeld(float y)
        {
            if (Blessed.Held == 0)
            {
                return;
            }

            var line = new System.Text.StringBuilder("Blessed with: ");
            bool first = true;
            foreach (Blessing held in BlessingRules.Each(Blessed.Held))
            {
                BlessingRules.Entry entry = BlessingRules.Of(held);
                line.Append(first ? string.Empty : ", ").Append($"<color=#{ColorUtility.ToHtmlStringRGB(BlessingRules.Colour(entry.Kind))}>{entry.Name}</color>");
                first = false;
            }

            _small.richText = true;
            GUI.Label(new Rect(0f, y, Screen.width, UiTheme.U(26f)), line.ToString(), _small);
        }
    }
}
