using System;
using System.Collections.Generic;
using Deepfall.Interaction;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// An altar that offers a choice of three blessings (0.17.7). Every player has their own three, and may choose once.
    /// Nothing about it needs sending: only whoever chose sees its light go out.
    /// </summary>
    public sealed class BlessingAltar : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject flame;

        public bool IsSpent { get; private set; }

        /// <summary>What this player may choose from. The same however often they look.</summary>
        public List<Blessing> Offer { get; private set; }

        public event Action<BlessingAltar> Asked;

        public string GetPrompt(PlayerInteractor interactor) => "Kneel at the altar: choose a blessing until you leave";

        public bool CanInteract(PlayerInteractor interactor) => !IsSpent;

        public void Interact(PlayerInteractor interactor) => Open();

        public void Open()
        {
            if (!IsSpent)
            {
                Offer ??= BlessingRules.Offer(Blessed.Held, new System.Random(Guid.NewGuid().GetHashCode()));
                Asked?.Invoke(this);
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
