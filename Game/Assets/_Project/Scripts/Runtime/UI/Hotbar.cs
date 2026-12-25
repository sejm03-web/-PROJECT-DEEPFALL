using Deepfall.Combat;
using Deepfall.Core;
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

        private PlayerInventory _inventory;
        private PlayerCombat _combat;
        private PlayerInputHandler _input;
        private Health _health;
        private Canvas _canvas;
        private CanvasGroup _group;
        private HotbarView _view;
        private UiFade _fade;
        private int _shown;
        private float _healthWas = 1f;

        /// <summary>How strongly it shows when nothing is happening.</summary>
        private const float Rest = 0.45f;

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
                _health = _inventory != null ? _inventory.GetComponentInChildren<Health>() : null;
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

            // One press, one item, and none at all if you are called away before it works.
            if (_inventory.WouldHelp(item.Stack.Definition))
            {
                _inventory.Use(item, grid);
            }
        }

        private void LateUpdate()
        {
            bool shown = _inventory != null && Cursor.lockState == CursorLockMode.Locked && !Deepfall.Core.GameClock.IsPaused && !(_health != null && _health.IsDead);
            if (_canvas == null)
            {
                if (!shown)
                {
                    return;
                }

                Build();
            }

            _canvas.enabled = shown;
            if (!shown)
            {
                return;
            }

            _view.Show(_inventory);
            float health = _health != null ? _health.Model.Normalised : 1f;
            if (_view.Shows != _shown || health < _healthWas - 0.001f)
            {
                _shown = _view.Shows;
                _fade.Wake(5f);
            }

            _healthWas = health;
            // In full while you are hurt or on guard, and after anything in it changes; otherwise it stands back (0.19.1).
            _group.alpha = _fade.Step(health < 0.5f || (_combat != null && _combat.IsBlocking), Rest, Time.unscaledDeltaTime);
        }

        private void Build()
        {
            var made = new GameObject("HotbarCanvas", typeof(Canvas));
            made.transform.SetParent(transform, false);
            _canvas = made.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 9;
            UiKit.Fit(_canvas);
            _group = made.AddComponent<CanvasGroup>();
            RectTransform foot = UiKit.Rect("Foot", made.transform);
            foot.anchorMin = foot.anchorMax = foot.pivot = new Vector2(0.5f, 0f);
            foot.anchoredPosition = new Vector2(0f, 46f);
            foot.sizeDelta = new Vector2(320f, 74f);
            _view = new HotbarView(foot, 0f, 0f, 74f, 82f, false);
        }
    }
}
