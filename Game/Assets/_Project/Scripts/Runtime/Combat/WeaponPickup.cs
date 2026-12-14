using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A weapon lying in the world. Interacting equips it straight away. A stand-in until the
    /// inventory exists, when pickups will go into the inventory instead.
    /// </summary>
    public sealed class WeaponPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private WeaponDefinition weapon;

        public string GetPrompt(PlayerInteractor interactor) => $"Pick up {weapon.displayName}";

        public bool CanInteract(PlayerInteractor interactor) => interactor.GetComponent<PlayerCombat>() != null;

        public void Interact(PlayerInteractor interactor)
        {
            interactor.GetComponent<PlayerCombat>().Equip(weapon);
            Destroy(gameObject);
        }
    }
}
