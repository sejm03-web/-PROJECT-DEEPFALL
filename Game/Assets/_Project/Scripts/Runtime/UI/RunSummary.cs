using System;
using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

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

        private const float Wide = 1260f, Side = 58f, Gap = 60f, Column = (Wide - Side * 2f - Gap) * 0.5f, Most = 990f;

        /// <summary>
        /// Lays it out on a board as high as it needs, over the hub. Where there is more to tell than the screen is high, it scrolls.
        /// </summary>
        public MenuPage Open(string news, IList<Goal> goals, Action close)
        {
            var first = new MenuPage(_report.title, Wide, Most, close, "Continue", Popup.Above);
            float needs = Lay(first, news, goals);
            float high = Mathf.Clamp(needs, 480f, Most);
            if (high >= Most - 6f)
            {
                first.Show(true);
                return first;
            }

            first.Destroy();
            var page = new MenuPage(_report.title, Wide, high, close, "Continue", Popup.Above);
            Lay(page, news, goals);
            page.Show(true);
            return page;
        }

        /// <summary>Returns how high a board it would fill.</summary>
        private float Lay(MenuPage page, string news, IList<Goal> goals)
        {
            const float foot = 92f;
            RectTransform body = page.Fresh();
            float wide = Wide - Side * 2f, y = 82f;
            y += UiParts.Lines(body, Side, y, wide, _report.words, 23, _report.lost ? UiTheme.Parchment : UiKit.Bright, TextAnchor.UpperCenter) + 4f;
            y += UiParts.Lines(body, Side, y, wide, $"{_report.expedition}   •   floor {_report.floor}   •   danger {_report.danger}   •   {Length(_report.seconds)}", 20, UiKit.Quiet, TextAnchor.UpperCenter) + 20f;
            RectTransform list = page.Controls.Scroll(body, Side, y, wide, page.High - foot - y);
            float down = Mathf.Max(LayLeft(page, list), LayRight(list, Column + Gap, goals));
            if (!string.IsNullOrEmpty(news))
            {
                UiKit.Rule(list, wide * 0.5f, down + 14f, wide * 0.6f);
                down += 30f;
                down += UiParts.Lines(list, 20f, down, wide - 40f, news, 21, UiTheme.Parchment, TextAnchor.UpperCenter);
            }

            page.Controls.Reach(down);
            return y + down + foot + 6f;
        }

        private float LayLeft(MenuPage page, RectTransform list)
        {
            UiParts.Head(list, 0f, 0f, Column, _report.lost ? "Lost" : "Brought home");
            float y = UiParts.HeadHigh - 4f;
            Text haul = UiParts.Line(list, 0f, y, Column, 48f, string.Empty, 36, _report.lost ? UiParts.Short : UiKit.Bright);
            int shown = -1;
            page.Controls.Look(() =>
            {
                int now = Mathf.RoundToInt(_report.value * Counted(Time.unscaledTime - _openedAt));
                if (now != shown)
                {
                    shown = now;
                    haul.text = Money.Rich(now);
                }
            });
            y += 58f;
            if (!string.IsNullOrEmpty(_report.bestItem))
            {
                const float size = 88f, left = size + 18f;
                UiParts.Tile(list, 0f, y, size, size, _best != null ? new ItemStack(_best, 1) : null);
                UiParts.Line(list, left, y, Column - left, 28f, _report.lost ? "Finest thing lost" : "Finest find", 20, UiKit.Quiet);
                UiParts.Line(list, left, y + 28f, Column - left, 32f, _report.bestName, 23, Color.Lerp(Rarity.Colour((ItemRarity)_report.bestRarity), Color.white, 0.2f));
                UiParts.Line(list, left, y + 60f, Column - left, 28f, Money.Rich(_report.bestWorth), 20, UiKit.Soft);
                y += size + 14f;
            }

            float high = Reading.Of(21) + 13f;
            foreach (KeyValuePair<string, string> row in Rows(_report))
            {
                UiParts.Line(list, 2f, y, Column * 0.6f, high, row.Key, 21, UiKit.Soft);
                UiParts.Line(list, Column * 0.5f, y, Column * 0.5f - 2f, high, row.Value, 21, UiKit.Bright, TextAnchor.MiddleRight);
                y += high;
                if (row.Key == "Foes slain" && !string.IsNullOrEmpty(_report.foes))
                {
                    y += UiParts.Lines(list, 2f, y - 2f, Column - 4f, _report.foes, 19, UiKit.Quiet) + 6f;
                }

                UiKit.At(UiKit.Fill(list, "Line", new Color(1f, 0.95f, 0.85f, 0.07f)).rectTransform, 0f, y - 1f, Column, 1f);
            }

            if (_report.blessings.Count > 0)
            {
                y += 10f + UiParts.Lines(list, 2f, y + 10f, Column - 4f, "Blessed with " + string.Join(", ", _report.blessings), 20, UiKit.Soft);
            }

            return y;
        }

        private float LayRight(RectTransform list, float x, IList<Goal> goals)
        {
            float y = 0f;
            void Told(string title, List<string> lines, bool gold)
            {
                if (lines.Count == 0)
                {
                    return;
                }

                UiParts.Head(list, x, y, Column, title);
                y += UiParts.HeadHigh - 4f;
                foreach (string line in lines)
                {
                    UiKit.Sign(list, gold ? "StudGold" : "Stud", x + 12f, y + Reading.Of(21) * 0.62f, 1.05f);
                    y += UiParts.Lines(list, x + 34f, y, Column - 34f, line, 21, gold ? UiKit.Bright : UiKit.Soft) + 6f;
                }

                y += 12f;
            }

            Told(_report.records.Count == 1 ? "A new record" : "New records", _report.records, true);
            Told("Your company", _report.friends, false);
            Told("Weapon mastery", _report.mastery, false);
            if (goals == null || goals.Count == 0)
            {
                return y;
            }

            UiParts.Head(list, x, y, Column, "Within reach");
            y += UiParts.HeadHigh - 4f;
            float first = Reading.Of(21) + 6f, second = Reading.Of(19) + 5f;
            foreach (Goal goal in goals)
            {
                UiParts.Line(list, x, y, Column - (goal.Measured ? 90f : 0f), first, goal.Title, 21, UiKit.Bright);
                if (goal.Measured)
                {
                    UiParts.Line(list, x + Column - 90f, y, 90f, first, goal.Ready ? $"<color={Good}>Ready</color>" : $"{Mathf.FloorToInt(goal.Share * 100f)}%", 20, UiKit.Soft, TextAnchor.MiddleRight);
                    var bar = new UiBar(list, "Near", Column, 14, goal.Ready ? UiKit.Stamina : UiTheme.Hex(0xe3b957));
                    UiKit.At(bar.Rect, x, y + first + 2f, Column, 14f);
                    bar.Share(goal.Share);
                    y += 18f;
                }

                y += first + UiParts.Lines(list, x, y + first + 2f, Column, goal.Missing, 19, UiKit.Quiet) + 14f;
            }

            return y;
        }
    }
}
