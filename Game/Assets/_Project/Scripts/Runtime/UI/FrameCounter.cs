using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>Frames a second in the top left corner (0.14.10), and in co-op each connection's delay (0.15.5), for players who turn it on in Settings. Off by default.</summary>
    public sealed class FrameCounter : MonoBehaviour
    {
        private const float Every = 0.5f;

        private readonly GUIContent _text = new GUIContent();
        private GUIStyle _style;
        private float _styledFor;
        private float _time;
        private float _worst;
        private int _frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("FrameCounter").AddComponent<FrameCounter>().gameObject);

        private static bool Shown => GameSettings.ShowFrameRate || Deepfall.Net.LagTrial.Wanted;

        private void Awake() => useGUILayout = false;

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

            // Written only twice a second, so showing it costs next to nothing.
            if (Shown)
            {
                _text.text = Words(_frames, _time, _worst) + Deepfall.Net.CoopPing.Words();
            }

            _time = _worst = 0f;
            _frames = 0;
        }

        /// <summary>"60 fps", and the slowest frame, which is what a stutter feels like.</summary>
        public static string Words(int frames, float seconds, float worst) =>
            $"{Mathf.RoundToInt(frames / Mathf.Max(0.0001f, seconds))} fps   slowest {worst * 1000f:0} ms";

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !Shown)
            {
                return;
            }

            if (_style == null || UiTheme.Rescaled(ref _styledFor))
            {
                _style = UiTheme.Variant(UiTheme.Small, 15, UiTheme.Parchment, TextAnchor.UpperLeft);
            }

            GUI.Label(new Rect(UiTheme.U(8f), UiTheme.U(4f), UiTheme.U(1100f), UiTheme.U(26f)), _text, _style);
        }
    }
}
