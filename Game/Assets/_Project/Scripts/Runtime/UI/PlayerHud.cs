using Deepfall.Core;
using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Functional prototype HUD: health and stamina bars, the interaction prompt and a death
    /// message. Bars are drawn by stretching a fill rectangle, so no sprites are needed.
    /// </summary>
    public sealed class PlayerHud : MonoBehaviour
    {
        [Header("Sources")]
        [SerializeField] private Health health;
        [SerializeField] private Stamina stamina;
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerInputHandler input;

        [Header("Elements")]
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private RectTransform staminaFill;
        [SerializeField] private Graphic staminaFillGraphic;
        [SerializeField] private Text promptText;
        [SerializeField] private GameObject deathMessage;

        [Header("Colours")]
        [SerializeField] private Color staminaColour = new Color(0.78f, 0.66f, 0.3f);
        [SerializeField] private Color staminaExhaustedColour = new Color(0.38f, 0.3f, 0.14f);

        private void Update()
        {
            SetFill(healthFill, health.Model.Normalised);
            SetFill(staminaFill, stamina.Model.Normalised);
            staminaFillGraphic.color = stamina.Model.IsExhausted ? staminaExhaustedColour : staminaColour;

            string prompt = interactor.CurrentPrompt;
            promptText.text = string.IsNullOrEmpty(prompt) ? string.Empty : $"{prompt}  [{input.InteractBindingDisplay}]";

            if (deathMessage.activeSelf != health.IsDead)
            {
                deathMessage.SetActive(health.IsDead);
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
