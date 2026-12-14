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
