using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Functional prototype HUD: health and stamina bars, the interaction prompt, the held weapon,
    /// a red flash when hurt and a death message. Bars are drawn by stretching a fill rectangle,
    /// so no sprites are needed.
    /// </summary>
    public sealed class PlayerHud : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private Health health;
        [SerializeField] private Stamina stamina;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Bleeding bleeding;
        [Optional]
        [SerializeField] private PlayerFirearm firearm;
        [Optional]
        [SerializeField] private PlayerThrowing throwing;
        [Tooltip("Optional: shows the held weapon's condition and when gear breaks.")]
        [SerializeField] private Deepfall.Items.PlayerInventory inventory;

        [Header("Elements")]
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private Graphic healthFillGraphic;
        [SerializeField] private RectTransform staminaFill;
        [SerializeField] private Graphic staminaFillGraphic;
        [Tooltip("Shown only while blocking or refilling.")]
        [SerializeField] private GameObject guardBar;
        [SerializeField] private RectTransform guardFill;
        [SerializeField] private Graphic guardFillGraphic;
        [Tooltip("Numbers written over each bar.")]
        [SerializeField] private Text healthText;
        [SerializeField] private Text staminaText;
        [SerializeField] private Text guardText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text weaponText;
        [SerializeField] private Graphic damageFlash;
        [SerializeField] private GameObject deathMessage;
        [Tooltip("Shown briefly in the middle of the screen when an attack is blocked.")]
        [SerializeField] private Text blockText;
        [Tooltip("The weapon panel's second text: loaded or empty, ammunition, throwables, notices (0.6.3).")]
        [SerializeField, Optional] private Text weaponStatus;
        [Tooltip("The weapon panel's picture of the weapon in hand.")]
        [SerializeField, Optional] private Image weaponIcon;
        [Tooltip("The framed plate behind the interact prompt, shown only while there is one.")]
        [SerializeField, Optional] private GameObject promptPlate;

        [Header("Colours")]
        [SerializeField] private Color staminaColour = new Color(0.25f, 0.54f, 0.33f);
        [SerializeField] private Color staminaExhaustedColour = new Color(0.16f, 0.28f, 0.2f);
        [SerializeField] private Color guardColour = new Color(0.55f, 0.65f, 0.75f);
        [SerializeField] private Color guardExhaustedColour = new Color(0.28f, 0.32f, 0.38f);
        [SerializeField] private Color healthColour = new Color(0.62f, 0.1f, 0.08f);
        [SerializeField] private Color bleedingColour = new Color(0.9f, 0.05f, 0.05f);
        [SerializeField] private Color perfectBlockColour = new Color(1f, 0.86f, 0.45f);
        [SerializeField] private Color blockedColour = new Color(0.75f, 0.78f, 0.82f);
        [SerializeField] private Color guardBrokenColour = new Color(0.85f, 0.25f, 0.2f);
        [SerializeField, Range(0f, 1f)] private float maxFlashAlpha = 0.45f;

        private float _flash;
        private float _blockTextTime = -10f;
        private bool _shownBleeding;
        private int _shownHealth = -1;
        private int _shownMaxHealth = -1;
        private int _shownStamina = -1;
        private int _shownMaxStamina = -1;
        private bool _shownExhausted;
        private int _shownGuard = -1;
        private bool _shownGuardExhausted;
        private float _brokeUntil;
        private string _brokeName;

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
            combat.BlockResolved += OnBlockResolved;
            if (inventory != null)
            {
                inventory.GearBroke += OnGearBroke;
            }
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
            combat.BlockResolved -= OnBlockResolved;
            if (inventory != null)
            {
                inventory.GearBroke -= OnGearBroke;
            }
        }

        private void OnGearBroke(Deepfall.Items.ItemStack stack)
        {
            _brokeName = stack.Definition.displayName;
            _brokeUntil = Time.time + 4f;
        }

        private void Update()
        {
            SetFill(healthFill, health.Model.Normalised);
            // A bleeding health bar pulses brighter red.
            healthFillGraphic.color = bleeding.IsBleeding
                ? Color.Lerp(healthColour, bleedingColour, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f))
                : healthColour;
            SetFill(staminaFill, stamina.Model.Normalised);
            staminaFillGraphic.color = stamina.Model.IsExhausted ? staminaExhaustedColour : staminaColour;

            float guard = combat.GuardMeter.Normalised;
            bool showGuard = combat.IsBlocking || guard < 0.999f;
            if (guardBar.activeSelf != showGuard)
            {
                guardBar.SetActive(showGuard);
            }

            SetFill(guardFill, guard);
            guardFillGraphic.color = combat.GuardMeter.IsExhausted ? guardExhaustedColour : guardColour;

            UpdateNumbers();

            string prompt = interactor.CurrentPrompt;
            promptText.text = string.IsNullOrEmpty(prompt) ? string.Empty : $"<color=#d9b45a>[{input.InteractBindingDisplay}]</color>  {prompt}";
            if (promptPlate != null && promptPlate.activeSelf == string.IsNullOrEmpty(prompt))
            {
                promptPlate.SetActive(!string.IsNullOrEmpty(prompt));
            }

            string weaponName = combat.CurrentWeapon.displayName;
            if (combat.IsGuardBroken)
            {
                weaponName += "  (guard broken)";
            }

            Deepfall.Items.ItemStack held = inventory != null ? inventory.HeldWeapon : null;
            if (held != null && held.Broken)
            {
                weaponName += "  <color=#e06050>(broken)</color>";
            }
            else if (held != null && held.Condition < 0.995f)
            {
                weaponName += $"  <size=17><color=#9a9188>{Mathf.RoundToInt(held.Condition * 100f)}%</color></size>";
            }

            string broke = inventory != null && Time.time < _brokeUntil ? $"\n<color=#e06050>{_brokeName} broke: have it repaired in the hub</color>" : string.Empty;
            string status = (FirearmStatus() + ThrowableStatus() + broke).TrimStart('\n');
            if (weaponStatus != null)
            {
                weaponText.text = weaponName;
                weaponStatus.text = status;
            }
            else
            {
                weaponText.text = status.Length > 0 ? weaponName + "\n<size=18>" + status + "</size>" : weaponName;
            }

            ShowWeaponIcon(held);

            _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 1.5f);
            Color flashColour = damageFlash.color;
            flashColour.a = _flash;
            damageFlash.color = flashColour;

            // Block message: holds, then fades.
            float blockAge = Time.unscaledTime - _blockTextTime;
            Color blockColour = blockText.color;
            blockColour.a = Mathf.Clamp01(1f - (blockAge - 0.5f) / 0.4f);
            blockText.color = blockColour;

            if (deathMessage.activeSelf != health.IsDead)
            {
                deathMessage.SetActive(health.IsDead);
            }
        }

        // Text is only rebuilt when a shown number changes, to avoid making garbage every frame.
        private string FirearmStatus()
        {
            if (firearm == null || !firearm.Active)
            {
                return string.Empty;
            }

            string state;
            if (firearm.IsLoaded)
            {
                state = firearm.Rounds > 1 ? $"<color=#b8e08a>Loaded ({firearm.Rounds} shots)</color>" : "<color=#b8e08a>Loaded</color>";
            }
            else if (firearm.CurrentStageName != null && (firearm.IsReloading || firearm.Reload.InProgress))
            {
                int stage = firearm.Reload.Stage + 1;
                state = $"<color=#e0c88a>{firearm.CurrentStageName} ({stage}/{firearm.Reload.StageCount})</color>";
            }
            else
            {
                state = "<color=#e08a7a>Empty: hold R to reload</color>";
            }

            string line = $"\n{state}    <color=#9a9188>Powder and shot</color> {firearm.AmmunitionCarried}";
            string notice = firearm.Notice;
            return notice != null ? line + $"\n{notice}" : line;
        }

        private string ThrowableStatus()
        {
            Deepfall.Items.ItemStack equipped = throwing != null ? throwing.Equipped : null;
            return equipped != null ? $"\n<color=#9a9188>[G]</color> {equipped.Definition.displayName} x{equipped.Count}" : string.Empty;
        }

        private void UpdateNumbers()
        {
            // Rounded up, so any health left never reads as 0.
            int current = Mathf.CeilToInt(health.Model.Current);
            int max = Mathf.RoundToInt(health.Model.Max);
            bool bleedingNow = bleeding.IsBleeding;
            if (current != _shownHealth || max != _shownMaxHealth || bleedingNow != _shownBleeding)
            {
                _shownHealth = current;
                _shownMaxHealth = max;
                _shownBleeding = bleedingNow;
                healthText.text = bleedingNow ? $"{current} / {max}   bleeding: use a bandage" : $"{current} / {max}";
            }

            int energy = Mathf.FloorToInt(stamina.Model.Current);
            int maxEnergy = Mathf.RoundToInt(stamina.Model.Max);
            bool exhausted = stamina.Model.IsExhausted;
            if (energy != _shownStamina || maxEnergy != _shownMaxStamina || exhausted != _shownExhausted)
            {
                _shownStamina = energy;
                _shownMaxStamina = maxEnergy;
                _shownExhausted = exhausted;
                staminaText.text = exhausted ? $"{energy} / {maxEnergy}   exhausted" : $"{energy} / {maxEnergy}";
            }

            int guard = Mathf.FloorToInt(combat.GuardMeter.Normalised * 100f);
            bool guardExhausted = combat.GuardMeter.IsExhausted;
            if (guard != _shownGuard || guardExhausted != _shownGuardExhausted)
            {
                _shownGuard = guard;
                _shownGuardExhausted = guardExhausted;
                guardText.text = guardExhausted ? $"Guard {guard}%  recovering" : $"Guard {guard}%";
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Amount > 0f)
            {
                _flash = Mathf.Min(maxFlashAlpha, Mathf.Max(_flash, 0.12f + info.Amount / 60f));
            }
        }

        private void OnBlockResolved(BlockOutcome outcome)
        {
            switch (outcome)
            {
                case BlockOutcome.PerfectBlock:
                    ShowBlockText("PERFECT BLOCK", perfectBlockColour, 34);
                    break;
                case BlockOutcome.Blocked:
                    ShowBlockText("Blocked", blockedColour, 24);
                    break;
                case BlockOutcome.GuardBroken:
                    ShowBlockText("Guard broken", guardBrokenColour, 26);
                    break;
            }
        }

        private void ShowBlockText(string text, Color colour, int size)
        {
            blockText.text = text;
            blockText.fontSize = size;
            blockText.color = colour;
            _blockTextTime = Time.unscaledTime;
        }

        private Deepfall.Items.ItemStack _iconFor;

        /// <summary>The weapon panel's picture: the icon of the weapon in hand, if it has one.</summary>
        private void ShowWeaponIcon(Deepfall.Items.ItemStack held)
        {
            if (weaponIcon == null || held == _iconFor && weaponIcon.enabled == (held != null))
            {
                return;
            }

            _iconFor = held;
            Deepfall.World.DressingCatalogue catalogue = Deepfall.World.DressingCatalogue.Active;
            Sprite icon = held != null && catalogue != null ? catalogue.FindSprite(held.Definition.iconKey) : null;
            weaponIcon.sprite = icon;
            weaponIcon.enabled = icon != null;
        }

        private static void SetFill(RectTransform fill, float amount)
        {
            Vector2 max = fill.anchorMax;
            max.x = Mathf.Clamp01(amount);
            fill.anchorMax = max;
        }
    }
}
