using System.Linq;
using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The choice at an altar (0.17.7): three cards, by mouse or with 1, 2 and 3. The game goes on meanwhile, and nothing dims
    /// it. It closes with Escape or the use key, by walking away, or the moment you are hurt.
    /// </summary>
    public sealed class BlessingPanel : MonoBehaviour
    {
        private const float Reach = 3.5f, CardWide = 350f, Gap = 22f, Side = 44f, Top = 96f, High = 420f;

        private readonly UiControls _controls = new UiControls();
        private BlessingAltar _altar;
        private DungeonRunner _runner;
        private PlayerInputHandler _input;
        private Health _health;
        private GameObject _made;
        private int _openedFrame;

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
                panel.Lay();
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
                _controls.Clear();
                Destroy(_made);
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

            if (Time.frameCount != _openedFrame)
            {
                _controls.Step(GameClock.IsPaused);
            }
        }

        private void Choose(int index)
        {
            BlessingAltar altar = _altar;
            Blessing chosen = altar.Offer[index];
            Close();
            _runner.Bless(altar, chosen);
        }

        // ------------------------------------------------------------ How it looks

        private void Lay()
        {
            int count = _altar.Offer.Count;
            float wide = Mathf.Max(760f, count * CardWide + (count - 1) * Gap + Side * 2f);
            string held = Held();
            float under = held != null ? Popup.High(held, wide - Side * 2f, 20) + 14f : 0f, tall = Top + High + 92f + under;
            _made = new GameObject("Blessing choice");
            UiKit.Layer(_made, 20);
            RectTransform page = UiKit.Page("Page", _made.transform);
            float x = (UiKit.PageWide - wide) * 0.5f, y = Mathf.Max(60f, (UiKit.PageHigh - tall) * 0.42f);
            RectTransform board = UiKit.Hide(page, "Hide", x, y, wide, tall);
            UiKit.Thorns(page, x, y, wide, tall);
            UiKit.Header(board, wide * 0.5f, 18f, wide - 160f, "Choose a blessing", 32);
            float left = (wide - count * CardWide - (count - 1) * Gap) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Card(board, i, left + i * (CardWide + Gap));
            }

            float foot = Top + High + 14f;
            if (held != null)
            {
                UiParts.Lines(board, Side, foot, wide - Side * 2f, held, 20, UiKit.Soft, TextAnchor.UpperCenter);
            }

            foot += under;
            var leave = new KeySign(board, 20);
            leave.Say(_input.InteractBindingDisplay, "Not now");
            UiParts.Line(board, Side + 4f, foot + 12f, wide - Side * 2f - leave.Wide - 30f, 34f, "It lasts until you leave the dungeon or die.", 20, UiKit.Quiet);
            leave.At(wide - Side - leave.Wide - 4f, foot + 12f + (34f - leave.High) * 0.5f);
            _controls.Area(UiKit.At(UiKit.Rect("Leave", board), wide - Side - leave.Wide - 16f, foot + 4f, leave.Wide + 24f, 50f), Close);
        }

        private void Card(RectTransform board, int index, float x)
        {
            const float inside = 24f;
            BlessingRules.Entry entry = BlessingRules.Of(_altar.Offer[index]);
            Color colour = BlessingRules.Colour(entry.Kind), bright = Color.Lerp(colour, Color.white, 0.3f);
            RectTransform card = UiParts.Card(board, x, Top, CardWide, High);
            Image wash = UiKit.Fill(card, "Wash", Color.clear);
            UiKit.Stretch(wash.rectTransform);
            Image glow = UiKit.Sign(card, "Glow", CardWide * 0.5f, 78f, 1.5f), stud = UiKit.Sign(card, "Stud", CardWide * 0.5f, 78f, 3.4f);
            glow.color = new Color(colour.r, colour.g, colour.b, 0.55f);
            stud.color = bright;
            UiParts.Line(card, inside, 132f, CardWide - inside * 2f, 30f, BlessingRules.KindName(entry.Kind), 20, bright, TextAnchor.MiddleCenter);
            Text name = UiParts.Line(card, inside, 164f, CardWide - inside * 2f, 42f, entry.Name, 28, UiTheme.Parchment, TextAnchor.MiddleCenter, true);
            UiKit.Rule(card, CardWide * 0.5f, 218f, CardWide - 70f);
            UiParts.Line(card, inside, 236f, CardWide - inside * 2f, 122f, entry.Text, 22, UiKit.Bright, TextAnchor.UpperCenter);
            var key = new KeySign(card, 21);
            key.Say((index + 1).ToString(), "Take it");
            key.At((CardWide - key.Wide) * 0.5f, High - 46f);
            Image frame = UiKit.Frame(card, "Frame");
            void Light(bool on)
            {
                wash.color = new Color(colour.r, colour.g, colour.b, on ? 0.16f : 0.05f);
                frame.color = on ? new Color(1f, 0.86f, 0.52f) : Color.white;
                name.color = on ? UiTheme.Hex(0xf0d890) : UiTheme.Parchment;
            }

            Light(false);
            _controls.Area(card, () => Choose(index), Light);
        }

        /// <summary>The blessings held already, each in its colour, or null.</summary>
        private static string Held() => Blessed.Held == 0 ? null
            : "Blessed with  " + string.Join(",  ", BlessingRules.Each(Blessed.Held).Select(BlessingRules.Of).Select(entry => UiParts.In(Color.Lerp(BlessingRules.Colour(entry.Kind), Color.white, 0.2f), entry.Name)));
    }
}
