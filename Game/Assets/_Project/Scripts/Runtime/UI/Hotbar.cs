using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>
    /// Boxes along the bottom of the screen: 1 and 2 are your primary and secondary weapons (pressing a
    /// weapon's key brings it up, as Q does; the one in hand is outlined), 3 is a healing item from your
    /// pouch or backpack, pouch first, and set apart on the right is your throwable on G with how many are
    /// left. Binding a wound lowers your weapon for a moment, so healing mid-fight is a risk you choose.
    /// Created automatically; it finds the player in each scene.
    /// </summary>
    public sealed class Hotbar : MonoBehaviour
    {
        /// <summary>How long binding a wound from the hotbar keeps your weapon lowered.</summary>
        public const float HealTime = 0.9f;


        private PlayerInventory _inventory;
        private PlayerCombat _combat;
        private PlayerInputHandler _input;
        private GUIStyle _key;
        private GUIStyle _count;
        private float _styledFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var bar = new GameObject("Hotbar");
            bar.AddComponent<Hotbar>();
            DontDestroyOnLoad(bar);
        }

        private bool FindPlayer()
        {
            if (_inventory == null)
            {
                PlayerPresence local = Players.Local;
                _inventory = local != null ? local.GetComponentInChildren<PlayerInventory>() : null;
                _combat = _inventory != null ? _inventory.GetComponentInChildren<PlayerCombat>() : null;
                _input = _inventory != null ? _inventory.GetComponentInChildren<PlayerInputHandler>() : null;
            }

            return _inventory != null;
        }

        private bool CanAct => _input != null && _input.ControlsEnabled && Cursor.lockState == CursorLockMode.Locked && !Deepfall.Core.GameClock.IsPaused;

        private void Update()
        {
            if (!FindPlayer())
            {
                return;
            }

            Equipment equipment = _inventory.Equipment;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !CanAct)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                BringUp(equipment, EquipSlot.Weapon);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                BringUp(equipment, EquipSlot.Sidearm);
            }
            else if (keyboard.digit3Key.wasPressedThisFrame)
            {
                Heal();
            }
        }

        private void BringUp(Equipment equipment, EquipSlot slot)
        {
            ItemStack weapon = equipment.Get(slot);
            if (weapon != null && (weapon != equipment.Held || equipment.Paired) && _combat != null)
            {
                _combat.RequestSwap(() => equipment.BringUp(slot));
            }
        }

        private void Heal()
        {
            if (Deepfall.Core.SafeGround.Refuses("Save it for below."))
            {
                return;
            }
            if (!_inventory.TryFindHealing(out GridItem item, out InventoryGrid grid))
            {
                return;
            }

            // One press, one item: nothing is used unless the hands are free to use it.
            if (!_inventory.WouldHelp(item.Stack.Definition) || (_combat != null && !_combat.TryOccupy(HealTime)))
            {
                return;
            }

            _inventory.Use(item, grid);

        }

        private void OnGUI()
        {
            if (_inventory == null || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            float unit = UiTheme.Unit;
            if (_key == null || !Mathf.Approximately(unit, _styledFor))
            {
                _styledFor = unit;
                _key = UiTheme.Variant(UiTheme.Number, 15, UiTheme.Parchment, TextAnchor.UpperLeft);
                _count = UiTheme.Variant(UiTheme.Number, 18, Color.white, TextAnchor.LowerRight);
            }

            Equipment equipment = _inventory.Equipment;
            ItemStack inHand = equipment.Held;
            ItemStack primary = equipment.Get(EquipSlot.Weapon);
            ItemStack secondary = equipment.Get(EquipSlot.Sidearm);
            ItemStack throwable = equipment.Get(EquipSlot.Throwable);
            bool hasHealing = _inventory.TryFindHealing(out GridItem healing, out _);

            // Weapons and healing on 1 to 3, then the throwable on G, set a little apart.
            float size = 74f * unit, gap = 10f * unit, apart = 30f * unit;
            float x = (Screen.width - (size * 4f + gap * 2f + apart)) / 2f;
            float y = Screen.height - size - UiTheme.U(30f);

            DrawBox(new Rect(x, y, size, size), "1", primary, primary != null && (primary == inHand || equipment.Paired), 0);
            DrawBox(new Rect(x + (size + gap), y, size, size), "2", secondary, secondary != null && secondary == inHand, 0);
            DrawBox(new Rect(x + (size + gap) * 2f, y, size, size), "3", hasHealing ? healing.Stack : null, false, hasHealing ? _inventory.CountCarried(healing.Stack.Definition) : 0);
            DrawBox(new Rect(x + (size + gap) * 2f + size + apart, y, size, size), ControlKeys.Name("Throw"), throwable, false, throwable != null ? throwable.Count : 0);
            GUI.color = Color.white;
        }

        private void DrawBox(Rect rect, string key, ItemStack stack, bool active, int count)
        {
            // A rounded, see-through box (0.6.13); the item in hand is lit and underlined in gold.
            if (active)
            {
                UiTheme.SoftFill(rect, new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.22f));
            }

            UiTheme.SoftSlot(rect);
            if (active)
            {
                float t = Mathf.Max(2f, Mathf.Round(UiTheme.U(3f)));
                UiTheme.Fill(new Rect(rect.x + rect.width * 0.22f, rect.yMax - t * 2f, rect.width * 0.56f, t), UiTheme.Gold);
            }

            float edge = UiTheme.U(4f);
            Rect inner = new Rect(rect.x + edge, rect.y + edge, rect.width - edge * 2f, rect.height - edge * 2f);

            if (stack != null)
            {
                Sprite icon = ItemArt.For(stack.Definition);
                Rect art = new Rect(inner.x + inner.width * 0.08f, inner.y + inner.height * 0.08f, inner.width * 0.84f, inner.height * 0.84f);
                if (icon != null && icon.texture != null)
                {
                    GUI.color = Color.white;
                    ItemArt.Draw(art, icon);
                }
                else
                {
                    Color colour = stack.Definition.colour;
                    colour.a = 0.9f;
                    GUI.color = colour;
                    GUI.DrawTexture(new Rect(art.x + art.width * 0.15f, art.y + art.height * 0.15f, art.width * 0.7f, art.height * 0.7f), Texture2D.whiteTexture);
                }
            }

            GUI.color = stack != null ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            GUI.Label(new Rect(inner.x + 4f, inner.y + 2f, inner.width, inner.height), key, _key);
            if (count > 0)
            {
                GUI.color = Color.white;
                GUI.Label(new Rect(inner.x, inner.y, inner.width - 4f, inner.height - 2f), count.ToString(), _count);
            }
        }
    }
}
