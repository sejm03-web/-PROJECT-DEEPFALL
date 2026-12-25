using System;
using Deepfall.Dungeon;
using Deepfall.Persistence;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Covers the way between the hub and the floors (0.19.8): where you are going, a picture of it, and something worth
    /// knowing. The game stands still while a place is made, so nothing on it moves. It lifts once the new place is drawn.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LoadingScreen : MonoBehaviour
    {
        private const float Lifts = 0.45f;
        // Drawn this often before the game stands still, so it is sure to be on the screen.
        private const int Before = 2;

        private enum Stage
        {
            Away,
            Covering,
            Making,
            Settling,
            Lifting,
        }

        public static readonly string[] Tips =
        {
            "Block just before a blow lands, then strike at once: a perfect block sets up a fast counter.",
            "Time never raises the danger. Explore as slowly as you like.",
            "What is in your pouch stays yours, even if you die.",
            "A dark shrine brings more enemies, but it improves every chest on the floor you haven't opened.",
            "Not every chest is a chest. If one looks wrong, hit it first.",
            "A ghost can only be hit as it strikes. Fire and holy water always work.",
            "Against a shield, get behind it, strike as it swings, shoot, or break its guard with heavy blows.",
            "A swollen crawler bursts into poison gas. A bandage or a potion cures it.",
            "Escape from floor 2 or deeper, and the chest of spoils beside your stash offers a choice of three rewards.",
            "Reloading goes step by step. If you are hit, you lose only the step you were on.",
            "People are held in cages below. Break the lock and get home alive, and they will join your hub.",
            "Smoke hides you from enemies. Grenades hurt you and your friends as well.",
            "Crouch as you run to slide. It costs stamina.",
            "Heavier weapons take longer to draw, and you can't fight until they are up.",
        };

        private static LoadingScreen _made;
        private static int _tip = -1;

        private Canvas _canvas;
        private CanvasGroup _group;
        private RawImage _picture;
        private Text _title;
        private Text _facts;
        private Text _words;
        private Stage _stage;
        private Action _load;
        private int _frames;

        /// <summary>True while it covers the screen, until it begins to lift: the player's keys do nothing.</summary>
        public static bool Up => _made != null && (_made._stage == Stage.Covering || _made._stage == Stage.Making || _made._stage == Stage.Settling);

        /// <summary>True until it has gone altogether.</summary>
        public static bool Showing => _made != null && _made._stage != Stage.Away;

        /// <summary>Home, or into the hub of another save.</summary>
        public static void ToHub(string scene) => Go(() => SceneManager.LoadScene(scene), LoadingArt.Hub, "The hub", string.Empty);

        /// <summary>To the floor a save says comes next.</summary>
        public static void ToFloor(string scene, ExpeditionState run)
        {
            DungeonPlace place = Descent.PlaceFor(run.floor, run.maxFloors, run.route);
            Go(() => SceneManager.LoadScene(scene), LoadingArt.Place(place), DungeonRunner.TitleOf(place, run.expeditionName),
                $"{Descent.FloorLabel(run.floor, run.maxFloors)}  ·  Danger {run.expeditionDanger}");
        }

        /// <summary>Testing: shows it without going anywhere, until <see cref="Lift"/>.</summary>
        public static void Preview(string picture, string title, string facts) => Go(null, picture, title, facts);

        public static void Lift()
        {
            if (_made != null && _made._stage == Stage.Covering)
            {
                _made._stage = Stage.Lifting;
            }
        }

        private static void Go(Action load, string picture, string title, string facts)
        {
            if (_made == null)
            {
                var on = new GameObject("Loading screen");
                DontDestroyOnLoad(on);
                _made = on.AddComponent<LoadingScreen>();
            }

            _made.Cover(load, picture, title, facts);
        }

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, 100);
            _group = gameObject.AddComponent<CanvasGroup>();
            UiKit.Stretch(UiKit.Fill(transform, "Black", Color.black).rectTransform);
            _picture = UiKit.Rect("Picture", transform).gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            _picture.color = new Color(0.82f, 0.82f, 0.82f);
            UiKit.Stretch(_picture.rectTransform);
            Image foot = UiKit.Picture(transform, "Shade");
            foot.color = new Color(0.008f, 0.007f, 0.009f, 1f);
            // Turned to thin out upwards.
            foot.rectTransform.anchorMin = foot.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            foot.rectTransform.pivot = new Vector2(0f, 0.5f);
            foot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            foot.rectTransform.sizeDelta = new Vector2(640f, 6000f);

            RectTransform page = UiKit.Page("Page", transform);
            _title = UiKit.Shaded(UiKit.Words(page, "Title", 60, TextAnchor.MiddleCenter, UiTheme.Parchment, true));
            UiKit.At(_title.rectTransform, 160f, 742f, 1600f, 74f);
            UiKit.Rule(page, 960f, 830f, 620f);
            _facts = UiKit.Shaded(UiKit.Words(page, "Facts", 25, TextAnchor.MiddleCenter, UiTheme.Parchment));
            UiKit.At(_facts.rectTransform, 260f, 850f, 1400f, 36f);
            _words = UiKit.Shaded(UiKit.Words(page, "Tip", 24, TextAnchor.UpperCenter, UiKit.Soft));
            UiKit.At(_words.rectTransform, 260f, 924f, 1400f, 72f);
            _canvas.enabled = false;
            SceneManager.sceneLoaded += Made;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= Made;

        private void Cover(Action load, string picture, string title, string facts)
        {
            _load = load;
            Texture2D art = LoadingArt.Get(picture);
            _picture.texture = art;
            _picture.enabled = art != null;
            Fill();
            _title.text = title;
            _facts.text = facts;
            // A clock of its own, so that nothing the game draws by chance is changed.
            _tip = _tip < 0 ? (Environment.TickCount & 0x7fffffff) % Tips.Length : (_tip + 1) % Tips.Length;
            _words.text = Tips[_tip];
            _group.alpha = 1f;
            _canvas.enabled = true;
            _frames = 0;
            _stage = Stage.Covering;
        }

        /// <summary>The whole screen, whatever its shape, without stretching the picture.</summary>
        private void Fill()
        {
            if (_picture.texture == null)
            {
                return;
            }

            float screen = (float)Screen.width / Mathf.Max(1, Screen.height), shape = (float)_picture.texture.width / _picture.texture.height;
            float wide = Mathf.Min(1f, screen / shape), high = Mathf.Min(1f, shape / screen);
            _picture.uvRect = new Rect((1f - wide) * 0.5f, (1f - high) * 0.5f, wide, high);
        }

        private void Made(Scene scene, LoadSceneMode mode)
        {
            if (_stage == Stage.Making)
            {
                _stage = Stage.Settling;
                _frames = 0;
            }
        }

        private void Update()
        {
            switch (_stage)
            {
                case Stage.Covering when _load != null && ++_frames > Before:
                    _stage = Stage.Making;
                    _load();
                    break;
                case Stage.Settling when ++_frames > 3 && (Time.unscaledDeltaTime < 0.06f || _frames > 40):
                    _stage = Stage.Lifting;
                    break;
                case Stage.Lifting:
                    _group.alpha -= Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Lifts;
                    if (_group.alpha <= 0f)
                    {
                        _stage = Stage.Away;
                        _canvas.enabled = false;
                    }

                    break;
            }
        }
    }
}
