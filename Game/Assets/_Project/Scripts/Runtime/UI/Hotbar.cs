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
            if (weapon != null && weapon != equipment.Held && _combat != null)
            {
                _combat.RequestSwap();
            }
        }

        private void Heal()
        {
            if (!_inventory.TryFindHealing(out GridItem item, out InventoryGrid grid))
            {
                return;
            }

            if (_combat != null && (_combat.IsAttacking || _combat.IsBlocking || _combat.IsSwitching))
            {
                return;
            }

            if (_inventory.Use(item, grid) && _combat != null)
            {
                _combat.TryOccupy(HealTime);
            }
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

            DrawBox(new Rect(x, y, size, size), "1", primary, primary != null && primary == inHand, 0);
            DrawBox(new Rect(x + (size + gap), y, size, size), "2", secondary, secondary != null && secondary == inHand, 0);
            DrawBox(new Rect(x + (size + gap) * 2f, y, size, size), "3", hasHealing ? healing.Stack : null, false, hasHealing ? _inventory.HealingCount() : 0);
            DrawBox(new Rect(x + (size + gap) * 2f + size + apart, y, size, size), "G", throwable, false, throwable != null ? throwable.Count : 0);
            GUI.color = Color.white;
        }

        private void DrawBox(Rect rect, string key, ItemStack stack, bool active, int count)
        {
            // A framed slot (0.6.3); the item in hand is edged in gold.
            UiTheme.Slot(rect);
            if (active)
            {
                float t = Mathf.Max(2f, Mathf.Round(UiTheme.U(2f)));
                Color gold = UiTheme.Gold;
                UiTheme.Fill(new Rect(rect.x, rect.y, rect.width, t), gold);
                UiTheme.Fill(new Rect(rect.x, rect.yMax - t, rect.width, t), gold);
                UiTheme.Fill(new Rect(rect.x, rect.y, t, rect.height), gold);
                UiTheme.Fill(new Rect(rect.xMax - t, rect.y, t, rect.height), gold);
            }

            float edge = UiTheme.U(4f);
            Rect inner = new Rect(rect.x + edge, rect.y + edge, rect.width - edge * 2f, rect.height - edge * 2f);

            if (stack != null)
            {
                DressingCatalogue catalogue = DressingCatalogue.Active;
                Sprite icon = catalogue != null ? catalogue.FindSprite(stack.Definition.iconKey) : null;
                Rect art = new Rect(inner.x + inner.width * 0.12f, inner.y + inner.height * 0.12f, inner.width * 0.76f, inner.height * 0.76f);
                if (icon != null && icon.texture != null)
                {
                    Rect r = icon.textureRect;
                    var uv = new Rect(r.x / icon.texture.width, r.y / icon.texture.height, r.width / icon.texture.width, r.height / icon.texture.height);
                    GUI.color = Color.white;
                    GUI.DrawTextureWithTexCoords(art, icon.texture, uv);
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
