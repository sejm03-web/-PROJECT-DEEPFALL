using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>The pages of the character screen, in the order of their tabs (0.19.1).</summary>
    public enum MenuTab
    {
        Character,
        Inventory,
        Quests,
        Map,
        Settings,
    }

    /// <summary>The thorned bar along the top of the character screen, with a tab for each page (0.19.1).</summary>
    public sealed class UiTabs
    {
        private const float X = 250f;
        private const float Y = 34f;
        private const float Wide = 1420f;
        private const float High = 62f;

        private static readonly string[] Signs = { "Helm", "Bag", "Scroll", "Map", "Cog" };
        private static readonly Color Resting = UiTheme.Hex(0xa39a91);
        private static readonly Color Lit = UiTheme.Hex(0xf0cf7c);

        private sealed class Tab
        {
            public MenuTab Page;
            public RectTransform Rect;
            public Text Name;
            public Image Sign;
            public Image SignGold;
            public RectTransform Lamp;
            public Image Glow;
            public RectTransform Mark;
            public RectTransform Line;
        }

        private readonly RectTransform _bar;
        private readonly List<Tab> _tabs = new List<Tab>();
        private MenuTab _chosen;
        private Tab _over;

        public UiTabs(Transform page)
        {
            _bar = UiKit.At(UiKit.Rect("Tabs", page), X, Y, Wide, High);
            UiKit.Frame(_bar, "Tabs", false);
            for (int i = 0; i < Signs.Length; i++)
            {
                var tab = new Tab { Page = (MenuTab)i, Rect = UiKit.Rect(((MenuTab)i).ToString(), _bar) };
                tab.Lamp = UiKit.Rect("Lamp", tab.Rect);
                tab.Lamp.gameObject.AddComponent<RectMask2D>();
                tab.Glow = UiKit.Picture(tab.Lamp, "Glow");
                tab.Glow.color = new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.17f);
                tab.Sign = UiKit.Sign(tab.Rect, Signs[i], 45f, High * 0.5f);
                tab.SignGold = UiKit.Sign(tab.Rect, Signs[i] + "Gold", 45f, High * 0.5f);
                tab.Name = UiKit.Shaded(UiKit.Words(tab.Rect, "Name", 23, TextAnchor.MiddleCenter, Resting, true));
                tab.Name.text = tab.Page.ToString();
                tab.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                tab.Mark = UiKit.Rect("Mark", tab.Rect);
                tab.Line = UiKit.Rect("Line", _bar);
                UiKit.Frame(tab.Line, "Upright", false);
                _tabs.Add(tab);
            }
        }

        /// <summary>Lays the tabs out for what there is to show: a page that isn't here now has no tab.</summary>
        public void Lay(System.Predicate<MenuTab> here)
        {
            int count = 0;
            foreach (Tab tab in _tabs)
            {
                count += here(tab.Page) ? 1 : 0;
            }

            float wide = (Wide - 30f) / Mathf.Max(1, count);
            int at = 0;
            foreach (Tab tab in _tabs)
            {
                bool shown = here(tab.Page);
                tab.Rect.gameObject.SetActive(shown);
                tab.Line.gameObject.SetActive(shown && at > 0);
                if (!shown)
                {
                    continue;
                }

                float left = 15f + at * wide;
                UiKit.At(tab.Rect, left, 0f, wide, High);
                UiKit.At(tab.Line, left - 1f, 7f, 2f, High - 14f);
                UiKit.At(tab.Lamp, 5f, 3f, wide - 10f, High - 6f);
                UiKit.At(tab.Glow.rectTransform, 0f, 0f, wide - 10f, High * 2f - 12f);
                UiKit.At(tab.Name.rectTransform, 34f, 0f, wide - 34f, High);
                for (int i = tab.Mark.childCount - 1; i >= 0; i--)
                {
                    Object.Destroy(tab.Mark.GetChild(i).gameObject);
                }

                UiKit.At(tab.Mark, 0f, High, wide, 4f);
                UiKit.Rule(tab.Mark, wide * 0.5f, 0f, wide - 10f, true);
                at++;
            }

            Paint();
        }

        public void Choose(MenuTab page)
        {
            _chosen = page;
            Paint();
        }

        /// <summary>The tab under the pointer that can be turned to, if any; it lights up.</summary>
        public bool Over(Vector2 pointer, out MenuTab page)
        {
            Tab found = null;
            foreach (Tab tab in _tabs)
            {
                if (tab.Rect.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(tab.Rect, pointer))
                {
                    found = tab;
                }
            }

            if (found != _over)
            {
                _over = found;
                Paint();
            }

            if (found != null)
            {
                DaggerPointer.Lit();
            }

            page = found != null ? found.Page : _chosen;
            return found != null;
        }

        public bool Contains(Vector2 pointer) => RectTransformUtility.RectangleContainsScreenPoint(_bar, pointer);

        private void Paint()
        {
            foreach (Tab tab in _tabs)
            {
                bool on = tab.Page == _chosen;
                tab.Glow.enabled = on;
                tab.SignGold.enabled = on;
                tab.Sign.enabled = !on;
                tab.Mark.gameObject.SetActive(on);
                tab.Name.color = on ? Lit : tab == _over ? UiTheme.Parchment : Resting;
            }
        }
    }
}
