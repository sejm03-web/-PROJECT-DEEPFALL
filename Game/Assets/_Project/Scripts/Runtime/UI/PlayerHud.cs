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

        [Header("Elements")]
        [SerializeField] private RectTransform healthFill;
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

        [Header("Colours")]
        [SerializeField] private Color staminaColour = new Color(0.78f, 0.66f, 0.3f);
        [SerializeField] private Color staminaExhaustedColour = new Color(0.38f, 0.3f, 0.14f);
        [SerializeField] private Color guardColour = new Color(0.55f, 0.65f, 0.75f);
        [SerializeField] private Color guardExhaustedColour = new Color(0.28f, 0.32f, 0.38f);
        [SerializeField, Range(0f, 1f)] private float maxFlashAlpha = 0.45f;

        private float _flash;
        private int _shownHealth = -1;
        private int _shownMaxHealth = -1;
        private int _shownStamina = -1;
        private int _shownMaxStamina = -1;
        private bool _shownExhausted;
        private int _shownGuard = -1;
        private bool _shownGuardExhausted;

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
        }

        private void Update()
        {
            SetFill(healthFill, health.Model.Normalised);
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
            promptText.text = string.IsNullOrEmpty(prompt) ? string.Empty : $"{prompt}  [{input.InteractBindingDisplay}]";

            string weaponName = combat.CurrentWeapon.displayName;
            if (combat.IsGuardBroken)
            {
                weaponName += "  (guard broken)";
            }

            weaponText.text = weaponName;

            _flash = Mathf.MoveTowards(_flash, 0f, Time.unscaledDeltaTime * 1.5f);
            Color flashColour = damageFlash.color;
            flashColour.a = _flash;
            damageFlash.color = flashColour;

            if (deathMessage.activeSelf != health.IsDead)
            {
                deathMessage.SetActive(health.IsDead);
            }
        }

        // Text is only rebuilt when a shown number changes, to avoid making garbage every frame.
        private void UpdateNumbers()
        {
            // Rounded up, so any health left never reads as 0.
            int current = Mathf.CeilToInt(health.Model.Current);
            int max = Mathf.RoundToInt(health.Model.Max);
            if (current != _shownHealth || max != _shownMaxHealth)
            {
                _shownHealth = current;
                _shownMaxHealth = max;
                healthText.text = $"Health  {current} / {max}";
            }

            int energy = Mathf.FloorToInt(stamina.Model.Current);
            int maxEnergy = Mathf.RoundToInt(stamina.Model.Max);
            bool exhausted = stamina.Model.IsExhausted;
            if (energy != _shownStamina || maxEnergy != _shownMaxStamina || exhausted != _shownExhausted)
            {
                _shownStamina = energy;
                _shownMaxStamina = maxEnergy;
                _shownExhausted = exhausted;
                staminaText.text = exhausted ? $"Stamina  {energy} / {maxEnergy}  (exhausted)" : $"Stamina  {energy} / {maxEnergy}";
            }

            int guard = Mathf.FloorToInt(combat.GuardMeter.Normalised * 100f);
            bool guardExhausted = combat.GuardMeter.IsExhausted;
            if (guard != _shownGuard || guardExhausted != _shownGuardExhausted)
            {
                _shownGuard = guard;
                _shownGuardExhausted = guardExhausted;
                guardText.text = guardExhausted ? $"Guard  {guard}%  (recovering)" : $"Guard  {guard}%";
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Amount > 0f)
            {
                _flash = Mathf.Min(maxFlashAlpha, Mathf.Max(_flash, 0.12f + info.Amount / 60f));
            }
        }

        private static void SetFill(RectTransform fill, float amount)
        {
            Vector2 max = fill.anchorMax;
            max.x = Mathf.Clamp01(amount);
            fill.anchorMax = max;
        }
    }
}
