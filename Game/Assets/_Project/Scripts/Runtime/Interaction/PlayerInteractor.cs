using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Interaction
{
    /// <summary>
    /// Looks along the camera for an <see cref="IInteractable"/> within reach and uses it
    /// when the interact key is pressed. Walls and other solid objects block the check.
    /// </summary>
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private Transform viewOrigin;
        [SerializeField, Min(0.1f)] private float reach = 2.2f;
        [SerializeField] private LayerMask layers = ~0;

        public IInteractable CurrentTarget { get; private set; }

        public string CurrentPrompt => CurrentTarget != null ? CurrentTarget.GetPrompt(this) : null;

        private void Update()
        {
            CurrentTarget = FindTarget();

            if (CurrentTarget != null && input.InteractPressed)
            {
                CurrentTarget.Interact(this);
            }
        }

        private IInteractable FindTarget()
        {
            if (!input.ControlsEnabled)
            {
                return null;
            }

            if (!Physics.Raycast(viewOrigin.position, viewOrigin.forward, out RaycastHit hit, reach, layers, QueryTriggerInteraction.Ignore))
            {
                return null;
            }

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            return interactable != null && interactable.CanInteract(this) ? interactable : null;
        }
    }
}
