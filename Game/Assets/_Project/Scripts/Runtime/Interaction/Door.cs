using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Interaction
{
    /// <summary>
    /// A hinged door. Put this on the hinge object, with the door panel as a child extending
    /// along the hinge's local X axis. Opens away from whoever uses it.
    /// </summary>
    public sealed class Door : MonoBehaviour, IInteractable
    {
        [SerializeField, Range(10f, 180f)] private float openAngle = 100f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)] private float swingSpeed = 180f;

        private Quaternion _closedRotation;
        private float _currentAngle;
        private float _targetAngle;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _closedRotation = transform.localRotation;
        }

        public string GetPrompt(PlayerInteractor interactor) => IsOpen ? "Close door" : "Open door";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            GameAudio.PlayAt(Sound.Door, transform.position + Vector3.up, 0.8f);
            if (IsOpen)
            {
                IsOpen = false;
                _targetAngle = 0f;
                return;
            }

            IsOpen = true;

            // A positive angle swings the panel towards the hinge's -Z side, so pick the side
            // facing away from the user.
            Vector3 toUser = interactor.transform.position - transform.position;
            float side = Vector3.Dot(transform.forward, toUser) >= 0f ? 1f : -1f;
            _targetAngle = openAngle * side;
        }

        private void Update()
        {
            if (Mathf.Approximately(_currentAngle, _targetAngle))
            {
                return;
            }

            _currentAngle = Mathf.MoveTowards(_currentAngle, _targetAngle, swingSpeed * Time.deltaTime);
            transform.localRotation = _closedRotation * Quaternion.Euler(0f, _currentAngle, 0f);
        }
    }
}
