using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The end of an expedition (0.17.8): what was brought home or lost, how it went, records, friends' feats, and what
    /// you are now closest to. Shown once in the hub. The haul counts up; everything else is there at once.
    /// </summary>
    public sealed class RunSummary
    {
        private const float CountSeconds = 1.3f;
        private const string Good = "#8fc46a";
        private const string Bad = "#d0604f";

        private readonly RunReport _report;
        private readonly ItemDefinition _best;
        private float _openedAt;
        private float _styledFor;
        private GUIStyle _left;
        private GUIStyle _right;
        private GUIStyle _centred;
        private GUIStyle _small;
        private GUIStyle _smallRight;
        private GUIStyle _haul;
        private GUIStyle _section;

        public RunSummary(RunReport report, ItemDefinition best)
        {
            _report = report;
            _best = best;
            _openedAt = Time.unscaledTime;
        }

        /// <summary>Counts from now: it may have waited behind the welcome.</summary>
        public void Restart() => _openedAt = Time.unscaledTime;

        /// <summary>How much of the haul has been counted, from 0 to 1.</summary>
        public static float Counted(float since) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since / CountSeconds));

        public static string Length(float seconds)
        {
            int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
            return $"{total / 60}m {total % 60:00}s";
        }

        /// <summary>The figures down the left, as label and value.</summary>
        public static List<KeyValuePair<string, string>> Rows(RunReport report)
        {
            var rows = new List<KeyValuePair<string, string>>();
            void Add(string label, string value) => rows.Add(new KeyValuePair<string, string>(label, value));
            Add("Foes slain", report.slain.ToString());
            Add("Perfect blocks", report.perfectBlocks.ToString());
            Add("Score", report.score.ToString());
            if (report.fortune > 0)
            {
                Add("Fortune", report.lost ? $"<color={Bad}>{report.fortune}, lost</color>" : $"<color={Good}>{report.fortune}</color>");
            }

            return rows;
        }

        /// <summary>Draws it over the whole screen. True once the player is done with it.</summary>
        public bool Draw(string news, IList<Goal> goals)
        {
            float U(float v) => UiTheme.U(v);
            if (_left == null || UiTheme.Rescaled(ref _styledFor))
            {
                _left = UiTheme.Variant(UiTheme.Body, 20, UiTheme.Hex(0xe0d6c7), TextAnchor.MiddleLeft);
                _right = UiTheme.Variant(UiTheme.Body, 20, UiTheme.Parchment, TextAnchor.MiddleRight);
                _centred = UiTheme.Variant(UiTheme.Body, 20, UiTheme.Parchment, TextAnchor.UpperCenter);
                _small = UiTheme.Variant(UiTheme.Small, 17, UiTheme.Hex(0xcfc5b6), TextAnchor.UpperLeft);
                _smallRight = UiTheme.Variant(UiTheme.Small, 17, UiTheme.Hex(0xcfc5b6), TextAnchor.UpperRight);
                _haul = UiTheme.Variant(UiTheme.Heading, 34, UiTheme.Parchment, TextAnchor.MiddleLeft);
                _section = UiTheme.Variant(UiTheme.Heading, 21, UiTheme.Gold, TextAnchor.MiddleLeft);
                _centred.wordWrap = _small.wordWrap = true;
                _left.wordWrap = _right.wordWrap = _smallRight.wordWrap = false;
                foreach (GUIStyle style in new[] { _left, _right, _centred, _small, _smallRight, _haul })
                {
                    style.richText = true;
                }
            }

            float w = U(1120f), pad = U(46f), column = U(484f);
            float newsHigh = string.IsNullOrEmpty(news) ? 0f : _centred.CalcHeight(new GUIContent(news), w - pad * 2f);
            float body = Mathf.Max(LeftHeight(column), RightHeight(goals));
            float h = U(166f) + body + U(24f) + newsHigh + U(92f);
            var rect = new Rect((Screen.width - w) * 0.5f, Mathf.Max(U(12f), (Screen.height - h) * 0.5f), w, h);
            UiTheme.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            UiTheme.Panel(rect);

            GUI.Label(new Rect(rect.x, rect.y + U(28f), w, U(52f)), _report.title.ToUpperInvariant(), UiTheme.Title);
            GUI.Label(new Rect(rect.x + pad, rect.y + U(84f), w - pad * 2f, U(28f)), _report.words, _centred);
            string where = $"{_report.expedition}   •   floor {_report.floor}   •   danger {_report.danger}   •   {Length(_report.seconds)}";
            Color old = _centred.normal.textColor;
            _centred.normal.textColor = UiTheme.Hex(0xcfc5b6);
            GUI.Label(new Rect(rect.x + pad, rect.y + U(112f), w - pad * 2f, U(28f)), where, _centred);
            _centred.normal.textColor = old;
            UiTheme.Divider(new Rect(rect.x + w * 0.2f, rect.y + U(146f), w * 0.6f, U(8f)));

            float top = rect.y + U(166f);
            DrawLeft(new Rect(rect.x + pad, top, column, body));
            DrawRight(new Rect(rect.xMax - pad - column, top, column, body), goals);

            float y = top + body + U(12f);
            if (newsHigh > 0f)
            {
                GUI.Label(new Rect(rect.x + pad, y, w - pad * 2f, newsHigh), news, _centred);
            }

            return GUI.Button(new Rect(rect.center.x - U(110f), rect.yMax - U(76f), U(220f), U(48f)), "Continue", UiTheme.Button);
        }

        private float FoesHeight(float wide) => string.IsNullOrEmpty(_report.foes) ? 0f : _small.CalcHeight(new GUIContent(_report.foes), wide) + UiTheme.U(6f);

        private string Blessings => _report.blessings.Count == 0 ? null : "Blessed with " + string.Join(", ", _report.blessings);

        private float LeftHeight(float wide)
        {
            float high = UiTheme.U(82f) + (_report.bestItem != null && _report.bestItem.Length > 0 ? UiTheme.U(96f) : 0f);
            high += Rows(_report).Count * UiTheme.U(30f) + FoesHeight(wide);
            return high + (Blessings != null ? _small.CalcHeight(new GUIContent(Blessings), wide) + UiTheme.U(6f) : 0f);
        }

        private void DrawLeft(Rect at)
        {
            float U(float v) => UiTheme.U(v);
            float y = at.y;
            GUI.Label(new Rect(at.x, y, at.width, U(28f)), _report.lost ? "Lost" : "Brought home", _section);
            int shown = Mathf.RoundToInt(_report.value * Counted(Time.unscaledTime - _openedAt));
            GUI.Label(new Rect(at.x, y + U(28f), at.width, U(46f)), Money.Rich(shown), _haul);
            y += U(82f);
            if (!string.IsNullOrEmpty(_report.bestItem))
            {
                var box = new Rect(at.x, y, U(80f), U(80f));
                Color colour = Rarity.Colour((ItemRarity)_report.bestRarity);
                UiTheme.Fill(box, new Color(colour.r, colour.g, colour.b, 0.9f));
                float rim = Mathf.Max(1f, U(2f));
                UiTheme.Fill(new Rect(box.x + rim, box.y + rim, box.width - rim * 2f, box.height - rim * 2f), new Color(colour.r * 0.2f, colour.g * 0.2f, colour.b * 0.2f, 1f));
                Picture(new Rect(box.x + U(5f), box.y + U(5f), box.width - U(10f), box.height - U(10f)));
                GUI.Label(new Rect(box.xMax + U(16f), y + U(6f), at.width, U(22f)), _report.lost ? "Finest thing lost" : "Finest find", _small);
                GUI.Label(new Rect(box.xMax + U(16f), y + U(26f), at.width - box.width - U(16f), U(28f)), $"<color=#{ColorUtility.ToHtmlStringRGB(colour)}>{_report.bestName}</color>", _left);
                GUI.Label(new Rect(box.xMax + U(16f), y + U(54f), at.width, U(22f)), Money.Rich(_report.bestWorth), _small);
                y += U(96f);
            }

            foreach (KeyValuePair<string, string> row in Rows(_report))
            {
                var line = new Rect(at.x, y, at.width, U(28f));
                GUI.Label(line, row.Key, _left);
                GUI.Label(line, row.Value, _right);
                y += U(30f);
                if (row.Key == "Foes slain" && !string.IsNullOrEmpty(_report.foes))
                {
                    float high = FoesHeight(at.width);
                    GUI.Label(new Rect(at.x, y - U(2f), at.width, high), _report.foes, _small);
                    y += high;
                }
            }

            if (Blessings != null)
            {
                GUI.Label(new Rect(at.x, y + U(2f), at.width, at.yMax - y), Blessings, _small);
            }
        }

        private void Picture(Rect at)
        {
            Sprite picture = ItemArt.For(_best);
            if (picture != null && Event.current.type == EventType.Repaint)
            {
                ItemArt.Draw(at, picture);
            }
        }

        private float RightHeight(IList<Goal> goals)
        {
            float U(float v) => UiTheme.U(v);
            float high = _report.records.Count > 0 ? U(40f) + _report.records.Count * U(28f) : 0f;
            high += _report.friends.Count > 0 ? U(40f) + _report.friends.Count * U(26f) : 0f;
            high += _report.mastery.Count > 0 ? U(40f) + _report.mastery.Count * U(26f) : 0f;
            return high + (goals != null && goals.Count > 0 ? U(34f) + goals.Count * U(72f) : 0f);
        }

        private void DrawRight(Rect at, IList<Goal> goals)
        {
            float U(float v) => UiTheme.U(v);
            float y = at.y;
            if (_report.records.Count > 0)
            {
                GUI.Label(new Rect(at.x, y, at.width, U(28f)), _report.records.Count == 1 ? "A new record" : "New records", _section);
                y += U(32f);
                foreach (string record in _report.records)
                {
                    UiTheme.Diamond(new Vector2(at.x + U(6f), y + U(14f)), U(8f), UiTheme.Gold);
                    GUI.Label(new Rect(at.x + U(22f), y, at.width, U(28f)), $"<color=#{ColorUtility.ToHtmlStringRGB(UiTheme.Parchment)}>{record}</color>", _left);
                    y += U(28f);
                }

                y += U(8f);
            }

            if (_report.friends.Count > 0)
            {
                GUI.Label(new Rect(at.x, y, at.width, U(28f)), "Your company", _section);
                y += U(32f);
                foreach (string friend in _report.friends)
                {
                    GUI.Label(new Rect(at.x, y, at.width, U(26f)), friend, _left);
                    y += U(26f);
                }

                y += U(8f);
            }

            if (_report.mastery.Count > 0)
            {
                GUI.Label(new Rect(at.x, y, at.width, U(28f)), "Weapon mastery", _section);
                y += U(32f);
                foreach (string learnt in _report.mastery)
                {
                    GUI.Label(new Rect(at.x, y, at.width, U(26f)), learnt, _left);
                    y += U(26f);
                }

                y += U(8f);
            }

            if (goals == null || goals.Count == 0)
            {
                return;
            }

            GUI.Label(new Rect(at.x, y, at.width, U(28f)), "Within reach", _section);
            y += U(34f);
            foreach (Goal goal in goals)
            {
                GUI.Label(new Rect(at.x, y, at.width, U(26f)), $"<color=#{ColorUtility.ToHtmlStringRGB(UiTheme.Parchment)}>{goal.Title}</color>", _left);
                if (!goal.Measured)
                {
                    GUI.Label(new Rect(at.x, y + U(27f), at.width, U(24f)), goal.Missing, _small);
                    y += U(72f);
                    continue;
                }

                GUI.Label(new Rect(at.x, y + U(3f), at.width, U(24f)), goal.Ready ? $"<color={Good}>Ready</color>" : $"{Mathf.FloorToInt(goal.Share * 100f)}%", _smallRight);
                UiTheme.Bar(new Rect(at.x, y + U(27f), at.width, U(12f)), goal.Share, goal.Ready ? UiTheme.Hex(0x6f9c50) : UiTheme.Hex(0xa8823c), null);
                GUI.Label(new Rect(at.x, y + U(42f), at.width, U(24f)), goal.Missing, _small);
                y += U(72f);
            }
        }
    }
}
