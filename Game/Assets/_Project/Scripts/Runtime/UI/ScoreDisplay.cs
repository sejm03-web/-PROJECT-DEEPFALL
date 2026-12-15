using System.Collections.Generic;
using Deepfall.Dungeon;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The expedition's score in the top-right corner (0.4.6), with each award popping up beneath it for a moment:
    /// "+15 Perfect block". Shown only in the dungeon.
    /// </summary>
    public sealed class ScoreDisplay : MonoBehaviour
    {
        private const float PopupTime = 1.8f;

        private sealed class Popup
        {
            public string Text;
            public float Age;
        }

        private readonly List<Popup> _popups = new List<Popup>();
        private DungeonRunner _runner;
        private GUIStyle _total;
        private GUIStyle _award;
        private float _pulse = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var display = new GameObject("ScoreDisplay");
            display.AddComponent<ScoreDisplay>();
            DontDestroyOnLoad(display);
        }

        private void Update()
        {
            if (_runner == null)
            {
                _runner = FindAnyObjectByType<DungeonRunner>();
                if (_runner != null)
                {
                    _runner.Scored += OnScored;
                    _popups.Clear();
                }
            }

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Age += Time.unscaledDeltaTime;
                if (_popups[i].Age >= PopupTime)
                {
                    _popups.RemoveAt(i);
                }
            }

            _pulse = Mathf.Min(1f, _pulse + Time.unscaledDeltaTime * 3f);
        }

        private void OnScored(int points, string reason)
        {
            _popups.Insert(0, new Popup { Text = $"+{points}  {reason}" });
            if (_popups.Count > 5)
            {
                _popups.RemoveAt(_popups.Count - 1);
            }

            _pulse = 0f;
        }

        private void OnGUI()
        {
            if (_runner == null || Deepfall.Core.GameClock.IsPaused)
            {
                return;
            }

            float scale = Screen.height / 1080f;
            _total ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };
            _award ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight };
            _total.fontSize = Mathf.RoundToInt(26f * scale * (1f + 0.25f * (1f - _pulse)));
            _award.fontSize = Mathf.RoundToInt(19f * scale);

            // Well below the top edge, clear of a webcam sitting on the monitor.
            float right = Screen.width - 40f * scale;
            float y = 120f * scale;
            Shadowed(new Rect(right - 400f * scale, y, 400f * scale, 40f * scale), $"Score {_runner.Score}", _total, new Color(1f, 0.86f, 0.45f));
            y += 38f * scale;
            foreach (Popup popup in _popups)
            {
                float alpha = 1f - popup.Age / PopupTime;
                Shadowed(new Rect(right - 400f * scale, y, 400f * scale, 30f * scale), popup.Text, _award, new Color(0.95f, 0.92f, 0.82f, alpha));
                y += 26f * scale;
            }
        }

        private static void Shadowed(Rect rect, string text, GUIStyle style, Color colour)
        {
            style.normal.textColor = new Color(0f, 0f, 0f, colour.a * 0.8f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            style.normal.textColor = colour;
            GUI.Label(rect, text, style);
        }
    }
}
