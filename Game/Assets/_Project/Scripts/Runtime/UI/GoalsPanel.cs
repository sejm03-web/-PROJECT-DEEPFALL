using System.Collections.Generic;
using System.Text;
using Deepfall.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// What to do next and the quests taken on, at the top left (0.19.3). It shows for a few seconds when something on it
    /// changes, or once the inventory is shut, and then goes. The wording is <see cref="ObjectiveTracker"/>'s.
    /// </summary>
    public sealed class GoalsPanel : MonoBehaviour
    {
        private const float ReadEvery = 0.25f, Wide = 700f, Room = 460f;

        private Canvas _canvas;
        private CanvasGroup _group;
        private RectTransform _panel;
        private Text _lines;
        private UiFade _fade;
        private string _shown;
        private float _next;
        private bool _looked;
        private bool _leaving;
        private int _sizedFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("GoalsPanel", typeof(GoalsPanel)));

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            _panel = UiKit.At(UiKit.Rect("Goals", transform), 0f, UiTheme.EdgeMargin, Wide, 160f);
            _group = _panel.gameObject.AddComponent<CanvasGroup>();
            UiKit.Shade(_panel, 48f + Room + 24f);
            Text title = UiKit.Shaded(UiKit.Words(_panel, "Title", 23, TextAnchor.MiddleLeft, UiTheme.Gold, true));
            title.text = "Goals";
            UiKit.At(title.rectTransform, 48f, 12f, 300f, 32f);
            _lines = UiKit.Shaded(UiKit.Words(_panel, "Lines", 21, TextAnchor.UpperLeft, UiKit.Soft));
            _lines.lineSpacing = 1.12f;
            UiKit.At(_lines.rectTransform, 48f, 48f, Room, 100f);
        }

        private void Update()
        {
            bool playing = Screens.Playing;
            if (InventoryScreen.AnyOpen)
            {
                _looked = true;
            }
            else if (playing && _looked)
            {
                _looked = false;
                _fade.Wake(ObjectiveTracker.ShowTime);
            }

            if (playing && Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + ReadEvery;
                Read();
            }

            // The countdown in the middle says all there is to say on the way out.
            float level = playing && _shown != null ? _fade.Step(false, 0f, Mathf.Min(Time.unscaledDeltaTime, 0.1f)) : 0f;
            _canvas.enabled = level > 0f && !_leaving;
            _group.alpha = level;
        }

        private void Read()
        {
            Deepfall.Dungeon.DungeonRunner runner = Screens.Runner;
            Deepfall.Hub.HubController hub = Screens.Hub;
            _leaving = runner != null && runner.IsExtracting;
            List<string> goals = runner != null ? runner.GoalsNow() : hub != null ? hub.GoalsNow() : null;
            if (goals == null)
            {
                _shown = null;
                return;
            }

            List<string> quests = runner != null ? runner.QuestsNow() : hub.QuestsNow();
            string says = ObjectiveTracker.Signature(goals, quests);
            if (says == _shown && _sizedFor == Reading.Version)
            {
                return;
            }

            _shown = says;
            _sizedFor = Reading.Version;
            _fade.Wake(ObjectiveTracker.ShowTime);
            string keys = Debug.isDebugBuild && !CoopSession.Active ? runner != null ? runner.TestingKeys : hub.TestingKeys : null;
            _lines.text = Lines(goals, quests, keys);
            _panel.sizeDelta = new Vector2(Wide, 48f + _lines.preferredHeight + 16f);
        }

        /// <summary>The goals first and brightest, then the quests, and for testers the keys that only they have.</summary>
        public static string Lines(IList<string> goals, IList<string> quests, string keys)
        {
            var all = new StringBuilder();
            foreach (string goal in goals)
            {
                all.Append("<color=#f6efe2>").Append(goal).Append("</color>\n");
            }

            if (quests != null)
            {
                foreach (string quest in quests)
                {
                    all.Append(quest).Append('\n');
                }
            }

            if (!string.IsNullOrEmpty(keys))
            {
                all.Append("<size=15><color=#9a9188>").Append(keys).Append("</color></size>");
            }

            return all.ToString().TrimEnd('\n');
        }
    }
}
