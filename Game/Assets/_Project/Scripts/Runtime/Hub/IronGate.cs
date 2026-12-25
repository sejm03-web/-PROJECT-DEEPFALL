using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Net;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The iron gate in the low passage (0.18.6). Whoever's cave it is may open it, once, with a key from below; it stays open.</summary>
    public sealed class IronGate : MonoBehaviour, IInteractable
    {
        private const float Takes = 2.4f;

        [SerializeField] private HubController hub;
        [SerializeField] private HideoutShare hideout;
        [Tooltip("What rises out of the way.")]
        [SerializeField] private Transform bars;
        [SerializeField] private Collider barrier;
        [Tooltip("What is behind it, only there once it is open.")]
        [SerializeField] private GameObject beyond;
        [SerializeField] private float rise = 2.35f;

        private float _open = -1f;

        private void Update()
        {
            float to = hideout.GateOpen ? 1f : 0f;
            if (_open < 0f)
            {
                _open = to;
            }
            else if (_open < to && _open <= 0f)
            {
                GameAudio.PlayAt(Sound.GateRise, transform.position, 1f, 26f);
            }

            _open = Mathf.MoveTowards(_open, to, Time.deltaTime / Takes);
            bars.localPosition = Vector3.up * (Mathf.SmoothStep(0f, 1f, _open) * rise);
            barrier.enabled = _open < 0.75f;
            if (beyond.activeSelf != _open > 0f)
            {
                beyond.SetActive(_open > 0f);
            }
        }

        public string GetPrompt(PlayerInteractor interactor) =>
            !hub.HasGateKey ? "An old iron gate. It is locked, and the key is long gone"
            : CoopSession.Active && !CoopSession.IsHost ? "Your key would open the gate in your own cave" : "Unlock the iron gate";

        public bool CanInteract(PlayerInteractor interactor) => !hideout.GateOpen;

        public void Interact(PlayerInteractor interactor)
        {
            if (hub.OpenGate())
            {
                GameAudio.PlayAt(Sound.LockWork, transform.position, 1f);
            }
            else if (!hub.HasGateKey)
            {
                GameAudio.PlayAt(Sound.GateLock, transform.position, 0.5f);
            }
        }
    }
}
