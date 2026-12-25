using System;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// What is only on the screen while it goes on (0.19.9): work that takes a few seconds, a banner, being down, watching
    /// friends, the wheel of gestures and the words over your death. Whoever it belongs to asks for it again every frame,
    /// and it is gone the moment nobody does.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Moments : MonoBehaviour
    {
        private const float Middle = UiKit.PageWide * 0.5f;

        /// <summary>A part of the page, with the frame it was last asked for in.</summary>
        private sealed class Piece
        {
            public RectTransform Rect;
            public int Asked = -10;

            public bool Show(bool may)
            {
                // Some ask after this has run, and are seen a frame later.
                bool shown = may && Time.frameCount - Asked <= 1;
                if (Rect.gameObject.activeSelf != shown)
                {
                    Rect.gameObject.SetActive(shown);
                }

                return shown;
            }
        }

        private sealed class BannerPiece
        {
            public readonly Piece Piece = new Piece();
            public Text Title;
            public Text Line;
        }

        private static Moments _here;

        /// <summary>After everything has moved, for whatever hangs over something in the world.</summary>
        public static event Action Late;

        private readonly Piece _work = new Piece();
        private readonly Piece _down = new Piece();
        private readonly Piece _watch = new Piece();
        private readonly Piece _death = new Piece();
        private readonly Piece _wheel = new Piece();
        private readonly BannerPiece[] _banners = { new BannerPiece(), new BannerPiece() };
        private readonly Image[] _faces = new Image[5];
        private readonly Text[] _choices = new Text[5];
        private readonly Image[] _chosen = new Image[5];
        private Canvas _canvas;
        private Text _workWords;
        private UiBar _workBar;
        private Image _red;
        private Text _downHelp;
        private UiBar _downBar;
        private Text _watched;
        private KeySign _next;
        private KeySign _home;
        private Text _deathWords;
        private CanvasGroup _deathLevel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("Moments", typeof(Moments)));

        private void Awake()
        {
            _here = this;
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            _red = UiKit.Fill(transform, "Red", new Color(0.34f, 0f, 0f, 0.34f));
            UiKit.Stretch(_red.rectTransform);
            RectTransform page = UiKit.Page("Page", transform);

            // Under the crosshair, clear of what is being worked at.
            _work.Rect = Slip(page, "Work", 660f, 420f, 72f);
            _workWords = Line(_work.Rect, 8f, 420f, 21, UiKit.Bright);
            _workBar = new UiBar(_work.Rect, "Bar", 340f, 14, UiKit.Stamina);
            UiKit.At(_workBar.Rect, 40f, 46f, 340f, 14f);

            for (int i = 0; i < _banners.Length; i++)
            {
                BannerPiece banner = _banners[i];
                banner.Piece.Rect = Slip(page, "Banner", i == 0 ? 196f : 316f, 700f, 104f);
                banner.Title = Line(banner.Piece.Rect, 12f, 700f, 32, UiTheme.Gold, true);
                banner.Line = Line(banner.Piece.Rect, 58f, 700f, 22, UiTheme.Parchment);
            }

            _down.Rect = Slip(page, "Down", 612f, 660f, 176f);
            Line(_down.Rect, 14f, 660f, 42, UiParts.Short, true).text = "You are down";
            _downHelp = Line(_down.Rect, 72f, 660f, 22, UiTheme.Parchment);
            _downBar = new UiBar(_down.Rect, "Bar", 420f, 26, UiKit.Health);
            UiKit.At(_downBar.Rect, 120f, 122f, 420f, 26f);

            _watch.Rect = Slip(page, "Watch", 944f, 760f, 96f);
            _watched = Line(_watch.Rect, 8f, 760f, 28, UiTheme.Gold, true);
            _next = new KeySign(_watch.Rect, 20);
            _home = new KeySign(_watch.Rect, 20);

            _death.Rect = UiKit.At(UiKit.Rect("Death", page), Middle - 700f, 404f, 1400f, 172f);
            _deathLevel = _death.Rect.gameObject.AddComponent<CanvasGroup>();
            UiKit.Plate(_death.Rect);
            UiKit.Stretch(_death.Rect.GetChild(0) as RectTransform, 240f, 0f);
            Line(_death.Rect, 12f, 1400f, 68, UiTheme.Hex(0xcf3a2e), true).text = "You died";
            UiKit.Rule(_death.Rect, 700f, 106f, 620f);
            _deathWords = Line(_death.Rect, 118f, 1400f, 26, UiKit.Bright);

            _wheel.Rect = UiKit.At(UiKit.Rect("Wheel", page), Middle, UiKit.PageHigh * 0.5f, 0f, 0f);
            (float X, float Y, float Wide, float High)[] places = { (0f, -112f, 160f, 50f), (184f, 0f, 160f, 50f), (0f, 112f, 160f, 50f), (-184f, 0f, 160f, 50f), (272f, 118f, 300f, 76f) };
            for (int i = 0; i < places.Length; i++)
            {
                (float x, float y, float wide, float high) = places[i];
                RectTransform choice = UiKit.At(UiKit.Button(_wheel.Rect, "Choice", string.Empty), x - wide * 0.5f, y - high * 0.5f, wide, high);
                _faces[i] = choice.GetComponentInChildren<Image>();
                _choices[i] = choice.GetComponentInChildren<Text>();
                _chosen[i] = UiKit.Frame(choice, "SlotGold");
            }

            LateUpdate();
        }

        private static RectTransform Slip(Transform page, string name, float y, float wide, float high) =>
            UiKit.At(UiKit.Slip(page, name, 0.8f), Middle - wide * 0.5f, y, wide, high);

        private static Text Line(RectTransform on, float y, float wide, int size, Color colour, bool title = false)
        {
            Text words = UiKit.Shaded(UiKit.Words(on, "Words", size, TextAnchor.MiddleCenter, colour, title));
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(words.rectTransform, 0f, y, wide, size + 14f);
            return words;
        }

        /// <summary>A banner is up, so a hint waits for its place.</summary>
        public static bool Bannered => _here != null && (_here._banners[0].Piece.Rect.gameObject.activeSelf || _here._banners[1].Piece.Rect.gameObject.activeSelf);

        // ------------------------------------------------------------ Asking

        /// <summary>Something that takes a few seconds, and how far along it is.</summary>
        public static void Work(string words, float share, Color colour)
        {
            if (_here != null)
            {
                _here._work.Asked = Time.frameCount;
                Say(_here._workWords, words);
                _here._workBar.Tint(colour);
                _here._workBar.Share(share);
            }
        }

        /// <summary>A title over a line, near the top; the second place is under the first, so that both can show.</summary>
        public static void Banner(string title, string line, bool second = false)
        {
            if (_here != null)
            {
                BannerPiece banner = _here._banners[second ? 1 : 0];
                banner.Piece.Asked = Time.frameCount;
                Say(banner.Title, title);
                Say(banner.Line, line);
            }
        }

        /// <summary>Being down: how long is left, or how far along whoever is helping you up is.</summary>
        public static void Down(string help, string bar, float share, bool helped)
        {
            if (_here != null)
            {
                _here._down.Asked = Time.frameCount;
                Say(_here._downHelp, help);
                Say(_here._downBar.Words, bar);
                _here._downBar.Tint(helped ? UiKit.Stamina : UiKit.Health);
                _here._downBar.Share(share);
            }
        }

        /// <summary>Watching a friend once you are dead.</summary>
        public static void Watch(string whom, string home)
        {
            if (_here == null)
            {
                return;
            }

            _here._watch.Asked = Time.frameCount;
            Say(_here._watched, whom);
            _here._next.Say("Click", "next player");
            _here._home.Say("Enter", home);
            float wide = _here._next.Wide + 36f + _here._home.Wide, x = (760f - wide) * 0.5f;
            _here._next.At(x, 54f);
            _here._home.At(x + _here._next.Wide + 36f, 54f);
        }

        /// <summary>That you died and of what, coming up as you fall.</summary>
        public static void Death(string words, float strength)
        {
            if (_here != null)
            {
                _here._death.Asked = Time.frameCount;
                Say(_here._deathWords, words);
                _here._deathLevel.alpha = strength;
            }
        }

        /// <summary>The gestures round the crosshair: up, right, down, left, and down to the right.</summary>
        public static void Wheel(string game, int chosen)
        {
            if (_here == null)
            {
                return;
            }

            _here._wheel.Asked = Time.frameCount;
            string[] words = { "Wave", "Point", "Beckon", "Cheer", game };
            for (int i = 0; i < words.Length; i++)
            {
                Say(_here._choices[i], words[i]);
                UiKit.Light(_here._faces[i], _here._choices[i], i == chosen);
                _here._chosen[i].enabled = i == chosen;
            }
        }

        private static void Say(Text on, string words)
        {
            if (on.text != words)
            {
                on.text = words;
            }
        }

        private void LateUpdate()
        {
            bool may = !Screens.Full;
            bool any = _work.Show(may) | _watch.Show(may) | _death.Show(may) | _wheel.Show(may) | _banners[0].Piece.Show(may) | _banners[1].Piece.Show(may);
            bool down = _down.Show(may);
            _red.enabled = down;
            _canvas.enabled = any || down;
            Late?.Invoke();
        }
    }
}
