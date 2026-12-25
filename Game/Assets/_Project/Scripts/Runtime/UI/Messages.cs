using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// What the game has to say, stacked down the left edge with the newest on top (0.19.3), clear of the map, the crosshair
    /// and whoever you are fighting. They wait while a menu is open.
    /// </summary>
    public sealed class Messages : MonoBehaviour
    {
        private const float Left = 48f, Top = 482f, Room = 380f, Between = 8f, Wide = 680f;

        private readonly Text[] _rows = new Text[Notices.Most];
        private readonly CanvasGroup[] _levels = new CanvasGroup[Notices.Most];
        private Canvas _canvas;
        private RectTransform _shade;
        private CanvasGroup _shadeLevel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("Messages", typeof(Messages)));

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            _shade = UiKit.At(UiKit.Rect("Back", transform), 0f, Top - 14f, Wide, 60f);
            _shadeLevel = _shade.gameObject.AddComponent<CanvasGroup>();
            UiKit.Shade(_shade, Left + Room + 24f);
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i] = UiKit.Shaded(UiKit.Words(transform, "Message", 21, TextAnchor.UpperLeft, UiKit.Bright));
                _levels[i] = _rows[i].gameObject.AddComponent<CanvasGroup>();
            }

            SceneManager.sceneLoaded += OnPlace;
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnPlace;

        private static void OnPlace(Scene scene, LoadSceneMode mode) => Notices.ForgetOld();

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool playing = Screens.Playing;
            Notices.Step(dt, !playing);
            _canvas.enabled = playing && Notices.All.Count > 0;
            if (!_canvas.enabled)
            {
                return;
            }

            float y = 0f, strongest = 0f, foot = 0f;
            for (int i = 0; i < _rows.Length; i++)
            {
                Notices.Note note = i < Notices.All.Count ? Notices.All[i] : null;
                if (_rows[i].gameObject.activeSelf != (note != null))
                {
                    _rows[i].gameObject.SetActive(note != null);
                }

                if (note == null)
                {
                    continue;
                }

                _rows[i].text = note.Words;
                _rows[i].color = note.Weighty ? UiTheme.Gold : UiKit.Bright;
                _rows[i].rectTransform.sizeDelta = new Vector2(Room, 30f);
                float high = _rows[i].preferredHeight;
                note.Y = note.Y < 0f ? y : Mathf.Lerp(y, note.Y, Mathf.Exp(-14f * dt));
                UiKit.At(_rows[i].rectTransform, Left, Top + Mathf.Round(note.Y), Room, high);
                _levels[i].alpha = note.Level * (i == 0 ? 1f : 0.78f);
                strongest = Mathf.Max(strongest, note.Level);
                foot = Mathf.Max(foot, note.Y + high);
                y += high + Between;
            }

            _shade.sizeDelta = new Vector2(Wide, Mathf.Round(foot) + 28f);
            _shadeLevel.alpha = strongest;
        }
    }
}
