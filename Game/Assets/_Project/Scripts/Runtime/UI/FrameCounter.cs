using Deepfall.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>Frames a second in the top left corner (0.14.10), and in co-op each connection's delay (0.15.5), for players who turn it on in Settings. Off by default.</summary>
    public sealed class FrameCounter : MonoBehaviour
    {
        private const float Every = 0.5f;

        private float _time;
        private float _worst;
        private int _frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("FrameCounter").AddComponent<FrameCounter>().gameObject);

        private static bool Shown => GameSettings.ShowFrameRate || Deepfall.Net.LagTrial.Wanted;

        private Text _words;
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, 120);
            _words = UiKit.Shaded(UiKit.Words(transform, "Frames", 16, TextAnchor.UpperLeft, UiTheme.Parchment));
            _words.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(_words.rectTransform, 8f, 4f, 1100f, 26f);
            _canvas.enabled = false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _time += dt;
            _frames++;
            _worst = Mathf.Max(_worst, dt);
            if (_time < Every)
            {
                return;
            }

            _canvas.enabled = Shown;
            // Written only twice a second, so showing it costs next to nothing.
            if (Shown)
            {
                _words.text = Words(_frames, _time, _worst) + Deepfall.Net.CoopPing.Words();
            }

            _time = _worst = 0f;
            _frames = 0;
        }

        /// <summary>"60 fps", and the slowest frame, which is what a stutter feels like.</summary>
        public static string Words(int frames, float seconds, float worst) =>
            $"{Mathf.RoundToInt(frames / Mathf.Max(0.0001f, seconds))} fps   slowest {worst * 1000f:0} ms";
    }
}
