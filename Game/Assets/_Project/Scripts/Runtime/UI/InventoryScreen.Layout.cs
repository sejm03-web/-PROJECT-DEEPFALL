using System.Collections.Generic;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Layout (0.19.1)
        // One page of 1920 by 1080 units, scaled to the screen by the canvas: tabs along the top, a thorned board under them
        // split into columns, and what you need to survive along the foot.

        private const float BoardX = UiKit.BoardX;
        private const float BoardY = UiKit.BoardY;
        private const float BoardWide = UiKit.BoardWide;
        private const float BoardHigh = UiKit.BoardHigh;

        private void BuildLayout()
        {
            font = UiTheme.Font;
            UiKit.Fit(GetComponentInParent<Canvas>());
            _root = UiKit.Stretch(UiKit.Rect("Inventory", transform));
            _root.SetAsLastSibling();
            UiKit.Dim(_root, 0.93f);
            _page = UiKit.Page("Page", _root);

            _inventoryPage = UiKit.Stretch(UiKit.Rect("InventoryPage", _page));
            _board = UiKit.Hide(_inventoryPage, "Hide", BoardX, BoardY, BoardWide, BoardHigh);
            BuildColumns();
            RectTransform thorns = UiKit.Thorns(_inventoryPage, BoardX, BoardY, BoardWide, BoardHigh);
            for (int i = 0; i < _uprights.Length; i++)
            {
                _uprights[i] = UiKit.Upright(thorns, 100f, BoardHigh);
            }

            _mapPage = UiKit.Stretch(UiKit.Rect("MapPage", _page));
            _mapPage.gameObject.SetActive(false);
            _tabs = new UiTabs(_page);
            BuildFoot();
            foreach (RectTransform button in new[] { _actionButton, _stashAllButton, _stackButton, _itemsTab, _weaponsTab })
            {
                _faces.Add((button, button.GetComponentInChildren<Image>(), button.GetComponentInChildren<Text>()));
            }

            _ghost = UiKit.Rect("DragGhost", _root);
            _ghost.anchorMin = _ghost.anchorMax = new Vector2(0.5f, 0.5f);
            _ghost.pivot = new Vector2(0f, 1f);
            _ghostImage = _ghost.gameObject.AddComponent<Image>();
            _ghostImage.raycastTarget = false;
            _ghostIcon = UiKit.Fill(_ghost, "Icon", Color.white);
            _ghostLabel = UiKit.Shaded(UiKit.Words(_ghost, "Label", 18, TextAnchor.LowerRight, UiTheme.Parchment));
            UiKit.Stretch(_ghostLabel.rectTransform, 5f, 2f);
            _ghost.gameObject.SetActive(false);
            Arrange(null);
        }

        private RectTransform Column(string name, float wide) =>
            UiKit.At(UiKit.Rect(name, _inventoryPage), BoardX, BoardY, wide, BoardHigh);

        private void BuildColumns()
        {
            _statsColumn = Column("Condition", StatsWide);
            UiKit.Header(_statsColumn, StatsWide * 0.5f, 16f, 280f, "Condition");

            _gearColumn = Column("Equipment", GearWide);
            UiKit.Header(_gearColumn, GearWide * 0.5f, 16f, 360f, "Equipment");
            foreach (EquipSlot slot in Equipment.Slots)
            {
                _slots[slot] = new SlotView(_gearColumn, slot.ToString(), SlotName(slot), SlotPlace(slot));
            }

            UiKit.Rule(_gearColumn, GearWide * 0.5f, 556f, 400f);
            // Which healing item the 3 key uses (0.7.1).
            _healSlot = new SlotView(_gearColumn, "QuickHeal", string.Empty, SlotPlace(EquipSlot.None), "3");
            Caption(EquipSlot.None, "Healing");
            Caption(EquipSlot.Throwable, "Throwable");
            Caption(EquipSlot.Accessory, "Accessory");

            _packColumn = Column("Pack", PackWide);
            _backpackView = new GridView(_packColumn, "Backpack");
            _backpackView.SetGrid(inventory.Backpack);
            Heading(_packColumn, PackLeft, "Backpack");
            _pouchView = new GridView(_packColumn, "Pouch");
            _pouchView.SetGrid(inventory.Pouch);
            _pouchTitle = Heading(_packColumn, 0f, "Pouch");
            _pouchNote = UiKit.Words(_packColumn, "PouchNote", 18, TextAnchor.UpperCenter, UiKit.Quiet);
            _pouchNote.text = "Kept if you die";
            _details = new DetailsView(_packColumn);

            _figurePanel = Column("Figure", FigureWide);
            var picture = UiKit.At(UiKit.Rect("Picture", _figurePanel), 12f, 12f, FigureWide - 24f, BoardHigh - 24f).gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            _figure = picture;
            // It melts into the hide on every side rather than ending in an edge.
            Fade(picture.rectTransform, new Vector2(0f, 0.5f), 0f, 70f, BoardHigh - 24f);
            Fade(picture.rectTransform, new Vector2(1f, 0.5f), 180f, 70f, BoardHigh - 24f);
            Fade(picture.rectTransform, new Vector2(0.5f, 0f), 90f, 130f, FigureWide - 24f);
            Fade(picture.rectTransform, new Vector2(0.5f, 1f), -90f, 90f, FigureWide - 24f);
            _who = UiKit.Shaded(UiKit.Header(_figurePanel, FigureWide * 0.5f, 16f, 320f, string.Empty));
            Text note = UiKit.Shaded(UiKit.Words(_figurePanel, "Note", 18, TextAnchor.MiddleCenter, UiKit.Quiet));
            note.text = "Drag to turn";
            UiKit.At(note.rectTransform, 0f, BoardHigh - 50f, FigureWide, 24f);

            _containerColumn = Column("Container", ContainerWide);
            _containerTitle = UiKit.Header(_containerColumn, ContainerWide * 0.5f, 16f, 520f, string.Empty);
            _containerView = new GridView(_containerColumn, "Container");
            _actionButton = UiKit.Button(_containerColumn, "ActionButton", string.Empty);
            _actionLabel = _actionButton.GetComponentInChildren<Text>();
            _stashAllButton = UiKit.Button(_containerColumn, "StashAll", "Stash all");
            _stackButton = UiKit.Button(_containerColumn, "Stack", "Stack matching");
            _itemsTab = UiKit.Button(_containerColumn, "ItemsTab", "Items");
            _weaponsTab = UiKit.Button(_containerColumn, "WeaponsTab", "Weapons");
            _standing = UiKit.Words(_containerColumn, "Standing", 19, TextAnchor.MiddleCenter, UiKit.Soft);
            _purse = UiKit.Words(_containerColumn, "Purse", 22, TextAnchor.MiddleCenter, UiTheme.Gold);
            _takeAll = new KeySign(_containerColumn);
            // What a trader has to say to a sale stood behind this screen, unseen (0.19.2).
            _told = UiKit.Words(_containerColumn, "Told", 19, TextAnchor.MiddleCenter, UiTheme.Gold);
        }

        /// <summary>Darkens one side of a picture into the board behind it.</summary>
        private static void Fade(RectTransform picture, Vector2 side, float turn, float deep, float along)
        {
            Image shade = UiKit.Picture(picture, "Shade");
            Reading.Keep(shade, plain => shade.color = plain ? Reading.PlainBack : UiTheme.Hex(0x131215));
            RectTransform rect = shade.rectTransform;
            rect.anchorMin = rect.anchorMax = side;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(deep, along);
            rect.localRotation = Quaternion.Euler(0f, 0f, turn);
        }

        private static Text Heading(RectTransform column, float x, string words)
        {
            Text title = UiKit.Words(column, "Heading", 28, TextAnchor.MiddleLeft, UiTheme.Gold, true);
            title.text = words;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(title.rectTransform, x, 16f, 200f, 36f);
            return title;
        }

        /// <summary>What a small slot is for, under it.</summary>
        private void Caption(EquipSlot slot, string words)
        {
            Rect at = SlotPlace(slot);
            Text caption = UiKit.Words(_gearColumn, "Caption", 19, TextAnchor.UpperCenter, UiKit.Quiet);
            caption.text = words;
            UiKit.At(caption.rectTransform, at.x - 24f, at.yMax + 10f, at.width + 48f, 26f);
        }

        private static string SlotName(EquipSlot slot) => slot switch
        {
            EquipSlot.Weapon => "Primary",
            EquipSlot.Sidearm => "Secondary",
            // These two are named underneath.
            EquipSlot.Throwable => string.Empty,
            EquipSlot.Accessory => string.Empty,
            _ => slot.ToString(),
        };

        /// <summary>Your health, stamina and hotbar, and what you stand to lose: the same on every page.</summary>
        private void BuildFoot()
        {
            UiKit.Sign(_page, "Heart", 87f, 949f);
            UiKit.Sign(_page, "Bolt", 87f, 995f);
            _healthBar = new UiBar(_page, "Health", 330f, 26, UiKit.Health);
            UiKit.At(_healthBar.Rect, 126f, 936f, 330f, 26f);
            _staminaBar = new UiBar(_page, "Stamina", 330f, 26, UiKit.Stamina);
            UiKit.At(_staminaBar.Rect, 126f, 982f, 330f, 26f);
            inventory.TryGetComponent(out _health);
            inventory.TryGetComponent(out _stamina);
            _hotbar = new HotbarView(_page, 776f, 926f, 86f, 94f, true);
            _riskPlate = UiKit.Hide(_page, "Risk", 1500f, 936f, 360f, 68f);
            UiKit.Frame(_riskPlate, "Frame");
            _valueText = UiKit.Shrinks(UiKit.Words(_riskPlate, "Value", 21, TextAnchor.MiddleCenter, UiTheme.Parchment), 18);
            UiKit.Stretch(_valueText.rectTransform, 14f, 3f);
        }

        private void ShowFigure(bool shown)
        {
            shown &= preview != null;
            _figurePanel.gameObject.SetActive(shown);
            _turning = false;
            if (preview != null)
            {
                // The picture is taken in the shape it is shown in: one made for another shape drew you out thin.
                preview.Frame((FigureWide - 24f) / (BoardHigh - 24f));
                preview.Show(shown);
                _figure.texture = preview.Picture;
            }
        }

        /// <summary>Lays out your own grids again, for their current sizes.</summary>
        private void LayoutPlayerGrids() => ShowContainer(inventory.OpenContainerTarget);

        private static RectTransform NewRect(string name, Transform parent) => UiKit.Rect(name, parent);

        private static void Stretch(RectTransform rect, float inset = 0f) => UiKit.Stretch(rect, inset, inset);
    }
}
