using System;
using System.Collections.Generic;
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
        [Tooltip("If the exact centre of the view misses, small objects within this radius of it still count.")]
        [SerializeField, Min(0f)] private float aimAssistRadius = 0.12f;

        private readonly RaycastHit[] _hits = new RaycastHit[16];

        public IInteractable CurrentTarget { get; private set; }

        public string CurrentPrompt => CurrentTarget != null ? CurrentTarget.GetPrompt(this) : null;

        private void Update()
        {
            CurrentTarget = input.ControlsEnabled
                ? FindInteractable(viewOrigin.position, viewOrigin.forward, reach, aimAssistRadius, layers, transform, this, _hits)
                : null;

            if (CurrentTarget != null && input.InteractPressed)
            {
                CurrentTarget.Interact(this);
            }
        }

        /// <summary>
        /// Finds what the player is aiming at. First an exact line from the centre of the view;
        /// if that misses an interactable, a slightly wider sweep, limited to just past whatever the
        /// line struck so nothing is found through walls.
        /// </summary>
        /// <param name="ignore">The player's own hierarchy, skipped by the sweep.</param>
        /// <param name="interactor">Used for <see cref="IInteractable.CanInteract"/>; may be null in tests.</param>
        public static IInteractable FindInteractable(
            Vector3 origin,
            Vector3 direction,
            float reach,
            float assistRadius,
            LayerMask layers,
            Transform ignore,
            PlayerInteractor interactor,
            RaycastHit[] buffer)
        {
            // The view starts inside the player's own body capsule, which a plain raycast can report
            // (especially looking down), so gather every hit and skip the player's own colliders.
            float limit = reach;
            int lineCount = Physics.RaycastNonAlloc(origin, direction, buffer, reach, layers, QueryTriggerInteraction.Ignore);
            Array.Sort(buffer, 0, lineCount, HitDistanceComparer.Instance);
            for (int i = 0; i < lineCount; i++)
            {
                RaycastHit hit = buffer[i];
                if (ignore != null && hit.collider.transform.IsChildOf(ignore))
                {
                    continue;
                }

                IInteractable direct = Usable(hit.collider, interactor);
                if (direct != null)
                {
                    return direct;
                }

                // The first solid thing blocks the view. Allow a little past it so objects resting
                // on that surface still count.
                const float surfaceAllowance = 0.25f;
                limit = Mathf.Min(reach, hit.distance + surfaceAllowance);
                break;
            }

            if (assistRadius <= 0f)
            {
                return null;
            }

            int count = Physics.SphereCastNonAlloc(origin, assistRadius, direction, buffer, limit, layers, QueryTriggerInteraction.Ignore);
            Array.Sort(buffer, 0, count, HitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                Collider other = buffer[i].collider;
                if (ignore != null && other.transform.IsChildOf(ignore))
                {
                    continue;
                }

                IInteractable assisted = Usable(other, interactor);
                if (assisted != null)
                {
                    return assisted;
                }
            }

            return null;
        }

        private static IInteractable Usable(Collider collider, PlayerInteractor interactor)
        {
            IInteractable interactable = collider.GetComponentInParent<IInteractable>();
            if (interactable == null)
            {
                return null;
            }

            return interactor == null || interactable.CanInteract(interactor) ? interactable : null;
        }

        private sealed class HitDistanceComparer : IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();

            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
