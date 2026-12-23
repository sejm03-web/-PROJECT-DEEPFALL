using System;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// A dark shrine (0.11.3): using it raises the danger by one, brings more enemies, and betters every chest and crate
    /// nobody has opened yet. Once only. Anyone may walk past it.
    /// </summary>
    public sealed class DangerShrine : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject flame;

        public bool IsSpent { get; private set; }

        /// <summary>Someone here has laid a hand on it.</summary>
        public event Action Touched;

        public string GetPrompt(PlayerInteractor interactor) => "Wake the dark shrine: danger rises by one, and what is still unopened holds more";

        public bool CanInteract(PlayerInteractor interactor) => !IsSpent;

        public void Interact(PlayerInteractor interactor) => Touch();

        public void Touch()
        {
            if (!IsSpent)
            {
                Touched?.Invoke();
            }
        }

        public void Spend()
        {
            IsSpent = true;
            if (flame != null)
            {
                flame.SetActive(false);
            }
        }
    }
}
