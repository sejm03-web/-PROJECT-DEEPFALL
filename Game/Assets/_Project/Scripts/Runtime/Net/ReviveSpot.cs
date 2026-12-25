using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>On another player's figure (5.4): when they are down, look at them and press E to help them up.</summary>
    public sealed class ReviveSpot : MonoBehaviour, IInteractable
    {
        private CoopAvatar _avatar;

        public void Bind(CoopAvatar avatar) => _avatar = avatar;

        public string GetPrompt(PlayerInteractor interactor) => _avatar != null ? $"Help {_avatar.PlayerName} up" : "Help them up";

        public bool CanInteract(PlayerInteractor interactor)
        {
            PlayerPresence self = interactor.GetComponent<PlayerPresence>();
            return _avatar != null && _avatar.IsDowned && self != null && self.IsAlive
                && !(interactor.TryGetComponent(out CoopReviver reviver) && reviver.IsReviving);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!interactor.TryGetComponent(out CoopReviver reviver))
            {
                reviver = interactor.gameObject.AddComponent<CoopReviver>();
            }

            reviver.Begin(_avatar);
        }
    }
}
