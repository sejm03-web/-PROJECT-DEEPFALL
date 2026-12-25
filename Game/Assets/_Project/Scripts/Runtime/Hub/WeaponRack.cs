using System.Collections.Generic;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>Three places to show off weapons of your own (0.11.6). A weapon on the rack is out of the stash until taken down.</summary>
    public sealed class WeaponRack : HubMenu
    {
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private Transform[] places = new Transform[0];

        private readonly string[] _shown = new string[TrophyRules.RackPlaces];
        private readonly GameObject[] _models = new GameObject[TrophyRules.RackPlaces];

        public Transform[] Places => places;

        protected override string Title => "Weapon Rack";
        protected override Vector2 Board => hideout.IsOwn ? new Vector2(1330f, 860f) : new Vector2(760f, 330f);
        protected override string Shows => $"{hideout.IsOwn} {Hub.AreaLevel(Area.TrophyHall)}";

        public override string GetPrompt(PlayerInteractor interactor) => "Weapon rack: show off your weapons";

        protected override void EachFrame()
        {
            if (Hub.Data == null)
            {
                return;
            }

            IReadOnlyList<SavedItem> rack = hideout.ShownRack;
            for (int i = 0; i < places.Length; i++)
            {
                string id = i < rack.Count && !TrophyRules.IsFree(rack[i]) ? rack[i].id + rack[i].grade : null;
                if (id != _shown[i])
                {
                    _shown[i] = id;
                    Hang(i, id != null ? Hub.FindItem(rack[i].id) : null, id != null ? rack[i].grade : 0);
                }
            }
        }

        private void Hang(int place, ItemDefinition item, int grade)
        {
            if (_models[place] != null)
            {
                Destroy(_models[place]);
                _models[place] = null;
            }

            if (item == null)
            {
                return;
            }

            // The plain shape is for when the model is missing.
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(shape.GetComponent<Collider>());
            shape.name = $"Shown_{item.name}";
            shape.transform.SetParent(places[place], false);
            shape.transform.localScale = new Vector3(0.9f, 0.12f, 0.05f);
            ItemModel.Put(shape, item.worldModel, Quaternion.Euler(90f, 0f, 0f), out _);
            Deepfall.Combat.HeldModel.ShowGrade(shape, grade);
            _models[place] = shape;
        }

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 56f, top = 126f, gap = 20f, tall = 150f;
            if (!hideout.IsOwn)
            {
                UiParts.Lines(body, side, top + 14f, page.Wide - side * 2f, "This is your friend's rack. Yours is in your own hub.", 22, UiTheme.Parchment, TextAnchor.UpperCenter);
                return;
            }

            List<SavedItem> rack = Hub.Data.weaponRack;
            int open = Hub.AreaLevel(Area.TrophyHall);
            float wide = page.Wide - side * 2f, each = (wide - gap * (rack.Count - 1)) / rack.Count, line = Reading.Of(22) + 8f;
            for (int i = 0; i < rack.Count; i++)
            {
                int place = i;
                float x = side + i * (each + gap);
                ItemStack stack = TrophyRules.IsFree(rack[i]) ? null : InventorySaver.Restore(rack[i], Hub.FindItem(rack[i].id));
                UiParts.Tile(body, x, top, each, tall, stack, true);
                if (stack != null)
                {
                    UiParts.Line(body, x, top + tall + 8f, each, line, stack.Name, 22, Color.Lerp(Rarity.Colour(stack.Definition.rarity), Color.white, 0.35f), TextAnchor.MiddleCenter);
                    page.Button(body, "Take down", x + (each - 190f) * 0.5f, top + tall + line + 14f, 190f, 42f, () =>
                    {
                        Hub.TakeFromRack(place);
                        Refill();
                    });
                    continue;
                }

                if (i >= open)
                {
                    UiKit.Sign(body, "Lock", x + each * 0.5f, top + tall * 0.5f, 1.4f);
                }
                else
                {
                    UiParts.Line(body, x, top, each, tall, "Free", 22, UiKit.Quiet, TextAnchor.MiddleCenter);
                }

                UiParts.Line(body, x, top + tall + 8f, each, line, i < open ? $"Place {i + 1}" : $"Opens when the hall is level {i + 1}", 21, UiKit.Quiet, TextAnchor.MiddleCenter);
            }

            float down = top + tall + line + 76f;
            UiParts.Head(body, side, down, wide, "Hang one from your stash or backpack", "A weapon on show is out of your stash");
            down += UiParts.HeadHigh + 8f;
            List<(InventoryGrid grid, GridItem item)> weapons = Hub.SpareWeapons();
            if (weapons.Count == 0)
            {
                UiParts.Lines(body, side, down + 20f, wide, "You have no spare weapons.", 22, UiKit.Soft, TextAnchor.UpperCenter);
                return;
            }

            const int across = 5;
            const float space = 14f, picture = 96f;
            float cell = (wide - 24f - space * (across - 1)) / across, row = picture + Reading.Of(20) + 26f;
            RectTransform list = page.Controls.Scroll(body, side, down, wide - 20f, page.High - 104f - down);
            for (int i = 0; i < weapons.Count; i++)
            {
                (InventoryGrid grid, GridItem item) = weapons[i];
                float x = 2f + i % across * (cell + space), y = 2f + i / across * row;
                RectTransform spot = UiKit.At(UiKit.Rect("Weapon", list), x, y, cell, row - 12f);
                UiTile tile = UiParts.Tile(spot, 0f, 0f, cell, picture, item.Stack, true);
                UnityEngine.UI.Text name = UiParts.Line(spot, 0f, picture + 4f, cell, row - picture - 16f, item.Stack.Name, 20, UiKit.Soft, TextAnchor.MiddleCenter);
                page.Controls.Area(spot, () =>
                {
                    Hub.HangOnRack(grid, item);
                    Refill();
                }, on =>
                {
                    tile.Chosen = on;
                    name.color = on ? UiTheme.Gold : UiKit.Soft;
                });
            }

            page.Controls.Reach((weapons.Count + across - 1) / across * row, Scrolled);
        }
    }
}
