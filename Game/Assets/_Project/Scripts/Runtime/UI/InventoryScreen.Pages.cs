using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Columns
        // Your condition, what you wear, what you carry, and you. With a chest, the stash or a trader open, that takes the
        // place of the first and the last.

        private const float StatsWide = 330f;
        private const float GearWide = 470f;
        private const float PackWide = 620f;
        private const float FigureWide = 380f;
        private const float ContainerWide = 710f;
        private const float PackLeft = 24f;
        private const float GridTop = 80f;
        private const float PouchGap = 18f;
        /// <summary>How far down the item details reach; the keys lie under them.</summary>
        private const float DetailsEnd = 706f;

        private RectTransform _page;
        private RectTransform _inventoryPage;
        private RectTransform _mapPage;
        private RectTransform _board;
        private RectTransform _statsColumn;
        private RectTransform _gearColumn;
        private RectTransform _packColumn;
        private RectTransform _containerColumn;
        private readonly RectTransform[] _uprights = new RectTransform[3];
        private UiTabs _tabs;
        private DetailsView _details;
        private RawImage _figure;
        private Text _who;
        private Text _pouchNote;
        private KeySign _takeAll;
        private Text _told;
        private float _lookedAt;
        private readonly List<(RectTransform Rect, Image Face, Text Words)> _faces = new List<(RectTransform, Image, Text)>();
        private RectTransform _riskPlate;
        private UiBar _healthBar;
        private UiBar _staminaBar;
        private HotbarView _hotbar;
        private Health _health;
        private Stamina _stamina;

        /// <summary>Where each slot lies in its column, and its size. None is the healing item that 3 uses.</summary>
        private static Rect SlotPlace(EquipSlot slot) => slot switch
        {
            EquipSlot.Head => new Rect(175f, 86f, 120f, 118f),
            EquipSlot.Chest => new Rect(171f, 218f, 128f, 150f),
            EquipSlot.Legs => new Rect(171f, 382f, 128f, 150f),
            EquipSlot.Weapon => new Rect(29f, 86f, 126f, 282f),
            EquipSlot.Sidearm => new Rect(315f, 86f, 126f, 282f),
            EquipSlot.Hands => new Rect(29f, 382f, 126f, 150f),
            EquipSlot.Boots => new Rect(315f, 382f, 126f, 150f),
            EquipSlot.Throwable => new Rect(186f, 580f, 98f, 98f),
            EquipSlot.Accessory => new Rect(343f, 580f, 98f, 98f),
            _ => new Rect(29f, 580f, 98f, 98f),
        };

        /// <summary>How small the squares of the backpack and pouch must be drawn for both to fit, 1 being their usual size.</summary>
        public static float PackScale(int backpackWide, int backpackHigh, int pouchWide)
        {
            // Every row bought at the trainer's takes a little more of the column, and makes the squares a little smaller.
            // Larger words need more room under them.
            float high = 336f + 26f * Mathf.Max(0, backpackHigh - 6) - 22f * Reading.TextSize;
            float wide = PackWide - PackLeft - 16f - PouchGap;
            return Mathf.Min(1f, wide / ((backpackWide + pouchWide) * Cell), high / (backpackHigh * Cell));
        }

        /// <summary>How small a chest's, the stash's or a trader's squares must be drawn, between a top and a foot.</summary>
        public static float ContainerScale(int wide, int high, float room) =>
            Mathf.Min(1f, (ContainerWide - 60f) / (wide * Cell), room / (high * Cell));

        private static void Shift(RectTransform rect, float x) => rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);

        /// <summary>Sets everything of yours in its place, for what is open and how large the backpack is.</summary>
        private void Arrange(LootContainer container)
        {
            bool open = container != null;
            float gear = open ? 0f : StatsWide, pack = gear + GearWide, last = pack + PackWide;
            _statsColumn.gameObject.SetActive(!open);
            _containerColumn.gameObject.SetActive(open);
            Shift(_gearColumn, BoardX + gear);
            Shift(_packColumn, BoardX + pack);
            Shift(_containerColumn, BoardX + last);
            Shift(_figurePanel, BoardX + last);
            _uprights[0].gameObject.SetActive(!open);
            Shift(_uprights[0], gear - 1.5f);
            Shift(_uprights[1], pack - 1.5f);
            Shift(_uprights[2], last - 1.5f);

            float scale = PackScale(inventory.Backpack.Width, inventory.Backpack.Height, inventory.Pouch.Width);
            float square = Cell * scale, foot = GridTop + inventory.Backpack.Height * square;
            _backpackView.Lay(new Vector2(PackLeft, GridTop), scale);
            float pouch = PackLeft + inventory.Backpack.Width * square + PouchGap, wide = inventory.Pouch.Width * square;
            _pouchView.Lay(new Vector2(pouch, GridTop), scale);
            Shift(_pouchTitle.rectTransform, pouch);
            UiKit.At(_pouchNote.rectTransform, pouch - 10f, GridTop + inventory.Pouch.Height * square + 9f, wide + 20f, 44f);
            _details.Lay(foot + 18f, DetailsEnd);
            _statsAge = 0f;
        }

        // ------------------------------------------------------------ Your condition

        private static readonly Dictionary<string, string> StatSigns = new Dictionary<string, string>
        {
            { "Health", "Heart" }, { "Stamina", "Bolt" }, { "Protection", "Shield" }, { "Move speed", "Boot" },
            { "Stamina recovery", "Wind" }, { "Loading speed", "Glass" }, { "Footstep noise", "Ear" },
        };

        private readonly List<Text> _statTitles = new List<Text>();
        private readonly List<Text> _statValues = new List<Text>();
        private RectTransform _statRows;
        private string _statShape;
        private float _statsAge;

        /// <summary>Your figures, looked at again a few times a second.</summary>
        private void RefreshStats()
        {
            _statsAge -= Time.unscaledDeltaTime;
            if (!_statsColumn.gameObject.activeSelf || _statsAge > 0f)
            {
                return;
            }

            _statsAge = 0.25f;
            _who.text = CharacterRules.All[CharacterRules.Face(inventory.Character, 0)].Name;
            List<CharacterSheet.Group> groups = CharacterSheet.For(inventory);
            string shape = string.Empty;
            foreach (CharacterSheet.Group group in groups)
            {
                shape += "\n#";
                foreach (KeyValuePair<string, string> row in group.Rows)
                {
                    shape += row.Key + ",";
                }
            }

            if (shape != _statShape)
            {
                _statShape = shape;
                BuildStats(groups);
            }

            int titles = 0, values = 0;
            foreach (CharacterSheet.Group group in groups)
            {
                if (!string.IsNullOrEmpty(group.Title))
                {
                    _statTitles[titles++].text = group.Title;
                }

                foreach (KeyValuePair<string, string> row in group.Rows)
                {
                    _statValues[values++].text = row.Value;
                }
            }
        }

        private void BuildStats(List<CharacterSheet.Group> groups)
        {
            if (_statRows != null)
            {
                Destroy(_statRows.gameObject);
            }

            _statTitles.Clear();
            _statValues.Clear();
            _statRows = UiKit.Stretch(UiKit.Rect("Rows", _statsColumn));
            const float left = 28f, right = StatsWide - 28f;
            float y = 80f;
            for (int i = 0; i < groups.Count; i++)
            {
                if (i > 0)
                {
                    UiKit.Rule(_statRows, StatsWide * 0.5f, y + 10f, 270f);
                    y += 26f;
                }

                bool titled = !string.IsNullOrEmpty(groups[i].Title);
                if (titled)
                {
                    Text title = UiKit.Shrinks(UiKit.Words(_statRows, "Title", 21, TextAnchor.MiddleLeft, UiTheme.Gold), 17);
                    UiKit.At(title.rectTransform, left, y, right - left, 32f);
                    _statTitles.Add(title);
                    y += 36f;
                }

                foreach (KeyValuePair<string, string> row in groups[i].Rows)
                {
                    float x = left + 16f;
                    if (StatSigns.TryGetValue(row.Key, out string sign))
                    {
                        UiKit.Sign(_statRows, sign, left + 11f, y + 16f, 0.76f);
                        x = left + 36f;
                    }

                    Text label = UiKit.Words(_statRows, "Label", 21, TextAnchor.MiddleLeft, UiKit.Soft);
                    label.text = row.Key;
                    UiKit.At(label.rectTransform, x, y, right - x, 32f);
                    Text value = UiKit.Words(_statRows, "Value", 21, TextAnchor.MiddleRight, UiKit.Bright);
                    UiKit.At(value.rectTransform, x, y, right - x, 32f);
                    _statValues.Add(value);
                    y += 38f;
                }
            }
        }
    }
}
