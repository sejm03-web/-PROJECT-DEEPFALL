using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Pages (0.17.6)
        // Your figures on the left, your gear laid out as it is worn with the backpack under it, and you on the right.
        // With a chest, the stash or a trader open, that takes the place of the other two.

        private const float DollHeight = 380f;
        private const float StatsWide = 384f;

        private float _page = 20f;
        private float _containerLeft = 320f;
        private float _containerTop = PanelTop;
        private RectTransform _gearBoard;
        private RectTransform _statsBoard;
        private RectTransform _containerBoard;
        private Text _statsTitle;
        private Text _pouchNote;
        private Text _backpackTitle;
        private readonly List<StatBlock> _stats = new List<StatBlock>();
        private float _statsAge;

        private sealed class StatBlock
        {
            public Text Title;
            public Text Labels;
            public Text Values;
            public RectTransform Rule;
        }

        private void BuildPages()
        {
            _statsBoard = Board("StatsBoard");
            _statsTitle = Header(_statsBoard, StatsWide);
            _gearBoard = Board("GearBoard");
            Header(_gearBoard, 620f).text = "Equipment";
            // Behind whatever is open: part of the gear's board, as that is what lies under the grids.
            _containerBoard = Board("ContainerBoard");
            _containerBoard.SetParent(_gearBoard, false);
            // The grids are put straight after the first thing on the screen, so this must be it.
            _gearBoard.SetAsFirstSibling();
            for (int i = 0; i < 4; i++)
            {
                var block = new StatBlock
                {
                    Title = MakeText(_statsBoard, "Title", 18, TextAnchor.UpperLeft),
                    Labels = MakeText(_statsBoard, "Labels", 18, TextAnchor.UpperLeft),
                    Values = MakeText(_statsBoard, "Values", 18, TextAnchor.UpperRight),
                    Rule = Rule(_statsBoard),
                };
                block.Title.color = UiTheme.Gold;
                block.Title.horizontalOverflow = HorizontalWrapMode.Overflow;
                block.Labels.color = UiTheme.Hex(0xb8ae9f);
                block.Labels.lineSpacing = block.Values.lineSpacing = 1.2f;
                _stats.Add(block);
            }

            _pouchNote = MakeText(_root, "PouchNote", 14, TextAnchor.UpperCenter);
            _pouchNote.color = UiTheme.Hex(0xb8ae9f);
            _pouchNote.text = "Kept if you die";
        }

        private RectTransform Board(string name)
        {
            RectTransform board = NewRect(name, _root);
            Image frame = board.gameObject.AddComponent<Image>();
            frame.sprite = BoardArt.Board;
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            return board;
        }

        /// <summary>A page's name between two fading rules, each with a stud at its inner end.</summary>
        private Text Header(RectTransform board, float wide)
        {
            Text title = MakeText(board, "Header", 25, TextAnchor.MiddleCenter);
            title.font = UiTheme.TitleFont;
            title.color = UiTheme.Gold;
            FromTop(title.rectTransform, 0f, 14f, wide - 40f, 36f);
            foreach (float side in new[] { -1f, 1f })
            {
                RectTransform rule = Rule(board);
                FromTop(rule, side * (wide * 0.5f - 46f), 32f, 60f, 2f);
                RectTransform stud = NewRect("Stud", board);
                Image image = stud.gameObject.AddComponent<Image>();
                image.color = UiTheme.Gold;
                image.raycastTarget = false;
                FromTop(stud, side * (wide * 0.5f - 80f), 29.5f, 7f, 7f);
                stud.pivot = new Vector2(0.5f, 0.5f);
                stud.anchoredPosition += Vector2.down * 3.5f;
                stud.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            return title;
        }

        private RectTransform Rule(RectTransform parent)
        {
            RectTransform rule = NewRect("Rule", parent);
            Image image = rule.gameObject.AddComponent<Image>();
            image.sprite = BoardArt.Line;
            image.color = new Color(UiTheme.Silver.r, UiTheme.Silver.g, UiTheme.Silver.b, 0.6f);
            image.raycastTarget = false;
            return rule;
        }

        /// <summary>Places a child by its middle across and its distance down from a board's top.</summary>
        private static void FromTop(RectTransform rect, float across, float down, float wide, float high)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(across, -down);
            rect.sizeDelta = new Vector2(wide, high);
        }

        /// <summary>Where each slot lies, as its middle across from the page's and how far down, and its size.</summary>
        private static Rect SlotPlace(EquipSlot slot) => slot switch
        {
            EquipSlot.Head => new Rect(0f, 0f, 92f, 92f),
            EquipSlot.Chest => new Rect(0f, 100f, 112f, 136f),
            EquipSlot.Legs => new Rect(0f, 244f, 112f, 136f),
            EquipSlot.Weapon => new Rect(-128f, 30f, 112f, 210f),
            EquipSlot.Sidearm => new Rect(128f, 30f, 112f, 210f),
            EquipSlot.Hands => new Rect(-118f, 252f, 92f, 92f),
            EquipSlot.Boots => new Rect(118f, 252f, 92f, 92f),
            EquipSlot.Throwable => new Rect(-236f, 30f, 76f, 76f),
            EquipSlot.Accessory => new Rect(236f, 30f, 76f, 76f),
            // Which healing item 3 uses.
            _ => new Rect(-236f, 114f, 76f, 76f),
        };

        private void PlaceSlot(SlotView view, EquipSlot slot)
        {
            Rect at = SlotPlace(slot);
            view.Panel.anchoredPosition = new Vector2(_page + at.x - at.width * 0.5f, PanelTop - at.y);
        }

        /// <summary>Sets everything of yours in its place, for what is open and how large the backpack is.</summary>
        private void Arrange(LootContainer container)
        {
            bool withContainer = container != null;
            float bothGrids = (inventory.Backpack.Width + inventory.Pouch.Width) * Cell + 34f;
            float half = Mathf.Max(310f, bothGrids * 0.5f + 32f);
            InventoryGrid looked = withContainer ? container.Contents : null;
            float framed = withContainer ? FrameWide(looked) : 0f;
            // Your gear and what is open stand side by side about the middle of the screen (0.17.13).
            _page = withContainer ? -(half * 2f + BoardGap + framed) * 0.5f + half : 20f;
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                PlaceSlot(pair.Value, pair.Key);
            }

            PlaceSlot(_healSlot, EquipSlot.None);
            float pack = inventory.Backpack.Width * Cell, pouch = inventory.Pouch.Width * Cell;
            float both = pack + 34f + pouch;
            float left = _page - both * 0.5f, top = PanelTop - DollHeight - 62f;
            _backpackView.MoveAndRebuild(new Vector2(left, top));
            _pouchView.MoveAndRebuild(new Vector2(left + pack + 34f, top));
            Place(_backpackTitle.rectTransform, new Vector2(left + 150f, top + 30f), new Vector2(300f, 34f));
            Place(_pouchTitle.rectTransform, new Vector2(left + pack + 34f + pouch * 0.5f, top + 30f), new Vector2(pouch + 40f, 34f));
            Place(_pouchNote.rectTransform, new Vector2(left + pack + 34f + pouch * 0.5f, top - inventory.Pouch.Height * Cell - 24f), new Vector2(pouch + 26f, 20f));
            float bottom = top - inventory.Backpack.Height * Cell;
            Place(_valueText.rectTransform, new Vector2(_page, bottom - 30f), new Vector2(both, 30f));
            float high = PanelTop + 56f, low = bottom - 58f;
            Place(_gearBoard, new Vector2(_page, (high + low) * 0.5f), new Vector2(half * 2f, high - low));
            if (withContainer)
            {
                _containerLeft = _page + half + BoardGap + (framed - looked.Width * Cell) * 0.5f;
                // Level with the middle of your gear, or from the top if it is as tall as that.
                float tall = BoardHead + looked.Height * Cell + (HasButtons(container) ? 74f : 22f);
                _containerTop = Mathf.Min(PanelTop, (high + low + tall) * 0.5f - BoardHead);
            }
            Place(_statsBoard, new Vector2(_page - half - 10f - StatsWide * 0.5f, (high + low) * 0.5f), new Vector2(StatsWide, high - low));
            Place(_figurePanel, new Vector2(_page + half + 10f + 170f, (high + low) * 0.5f), new Vector2(340f, high - low));
            if (preview != null)
            {
                // The picture is taken in the shape it is shown in: one made for another shape drew you out thin.
                preview.Frame((340f - FigureInset * 2f) / (high - low - FigureInset * 2f));
                _figurePanel.GetComponentInChildren<RawImage>(true).texture = preview.Picture;
            }
            _statsBoard.gameObject.SetActive(!withContainer);
            _containerBoard.gameObject.SetActive(withContainer);
            _statsAge = 0f;
        }

        private const float BoardGap = 16f;
        private const float BoardHead = 74f;
        private const float FigureInset = 14f;

        private static float FrameWide(InventoryGrid grid) => Mathf.Max(grid.Width * Cell + 44f, 300f);

        private static bool HasButtons(LootContainer container) =>
            container.IsStash || container.GetComponent<IReputed>() != null || container.GetComponent<IContainerAction>() != null;

        /// <summary>The board behind an open chest, stash or trader: as large as its grid and what stands under that.</summary>
        private void FrameContainer(InventoryGrid grid, bool hasButtons)
        {
            float high = _containerTop + BoardHead, low = _containerTop - grid.Height * Cell - (hasButtons ? 74f : 22f);
            Vector2 middle = new Vector2(_containerLeft + grid.Width * Cell * 0.5f, (high + low) * 0.5f);
            Place(_containerBoard, middle - _gearBoard.anchoredPosition, new Vector2(FrameWide(grid), high - low));
        }

        /// <summary>Your figures, looked at again a few times a second.</summary>
        private void RefreshStats()
        {
            _statsAge -= Time.unscaledDeltaTime;
            if (!_statsBoard.gameObject.activeSelf || _statsAge > 0f)
            {
                return;
            }

            _statsAge = 0.25f;
            int who = CharacterRules.Face(inventory.Character, 0);
            _statsTitle.text = CharacterRules.All[who].Name;
            List<CharacterSheet.Group> groups = CharacterSheet.For(inventory);
            float y = 70f;
            for (int i = 0; i < _stats.Count; i++)
            {
                StatBlock block = _stats[i];
                CharacterSheet.Group group = i < groups.Count ? groups[i] : null;
                bool titled = group != null && !string.IsNullOrEmpty(group.Title);
                block.Title.gameObject.SetActive(titled);
                block.Labels.gameObject.SetActive(group != null);
                block.Values.gameObject.SetActive(group != null);
                block.Rule.gameObject.SetActive(group != null && i > 0);
                if (group == null)
                {
                    continue;
                }

                if (i > 0)
                {
                    FromTop(block.Rule, 0f, y + 6f, StatsWide - 40f, 2f);
                    y += 22f;
                }

                if (titled)
                {
                    block.Title.text = group.Title;
                    FromTop(block.Title.rectTransform, 0f, y, StatsWide - 56f, 26f);
                    y += 30f;
                }

                var labels = new List<string>();
                var values = new List<string>();
                foreach (KeyValuePair<string, string> row in group.Rows)
                {
                    labels.Add(row.Key);
                    values.Add(row.Value);
                }

                block.Labels.text = string.Join("\n", labels);
                block.Values.text = string.Join("\n", values);
                float inset = titled ? 14f : 0f;
                FromTop(block.Labels.rectTransform, inset * 0.5f, y, StatsWide - 56f - inset, 10f);
                FromTop(block.Values.rectTransform, 0f, y, StatsWide - 56f, 10f);
                y += block.Labels.preferredHeight + 4f;
            }
        }
    }
}
