using Deepfall.Audio;
using UnityEngine;
using UnityEngine.Events;

namespace Deepfall.Interaction
{
    /// <summary>An on/off lever. Turns linked lights on and off and raises an event for anything else.</summary>
    public sealed class ToggleSwitch : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private bool isOn;
        [SerializeField] private Light[] linkedLights = new Light[0];
        [Tooltip("Optional renderer that changes colour to show the state.")]
        [SerializeField] private Renderer indicator;
        [SerializeField] private Color onColour = new Color(0.9f, 0.7f, 0.25f);
        [SerializeField] private Color offColour = new Color(0.2f, 0.18f, 0.16f);
        [SerializeField] private UnityEvent<bool> toggled = new UnityEvent<bool>();

        private MaterialPropertyBlock _propertyBlock;

        public bool IsOn => isOn;

        private void Start()
        {
            ApplyState();
        }

        public string GetPrompt(PlayerInteractor interactor) => "Pull lever";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            GameAudio.PlayAt(Sound.Lever, transform.position, 0.8f);
            isOn = !isOn;
            ApplyState();
            toggled.Invoke(isOn);
        }

        private void ApplyState()
        {
            foreach (Light linked in linkedLights)
            {
                if (linked != null)
                {
                    linked.enabled = isOn;
                }
            }

            if (indicator != null)
            {
                _propertyBlock ??= new MaterialPropertyBlock();
                indicator.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, isOn ? onColour : offColour);
                indicator.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
