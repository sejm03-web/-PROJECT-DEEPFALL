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
        private Vector2 _scroll;

        public Transform[] Places => places;

        protected override string Title => "Weapon Rack";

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

        protected override void DrawBody()
        {
            if (!hideout.IsOwn)
            {
                GUILayout.Label("This is your friend's rack. Yours is in your own hub.", Text);
                return;
            }

            List<SavedItem> rack = Hub.Data.weaponRack;
            int open = Hub.AreaLevel(Area.TrophyHall);
            for (int i = 0; i < rack.Count; i++)
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                if (TrophyRules.IsFree(rack[i]))
                {
                    GUILayout.Label(i < open ? $"Place {i + 1}: free" : $"Place {i + 1}: opens when the hall is level {i + 1}", Text);
                }
                else
                {
                    ItemStack stack = InventorySaver.Restore(rack[i], Hub.FindItem(rack[i].id));
                    GUILayout.Label($"Place {i + 1}: <b>{(stack != null ? stack.Name : rack[i].id)}</b>", Text);
                    if (GUILayout.Button("Take down", Button, GUILayout.Width(UiTheme.U(180f)), GUILayout.Height(UiTheme.U(36f))))
                    {
                        Hub.TakeFromRack(i);
                    }
                }

                GUILayout.EndHorizontal();
            }

            GUILayout.Label("Hang one from your stash or backpack:", Text);
            _scroll = GUILayout.BeginScrollView(_scroll);
            List<(InventoryGrid grid, GridItem item)> weapons = Hub.SpareWeapons();
            if (weapons.Count == 0)
            {
                GUILayout.Label("You have no spare weapons.", Text);
            }

            foreach ((InventoryGrid grid, GridItem item) in weapons)
            {
                if (GUILayout.Button(item.Stack.Name, Button, GUILayout.Height(UiTheme.U(34f))))
                {
                    Hub.HangOnRack(grid, item);
                }
            }

            GUILayout.EndScrollView();
        }
    }
}
