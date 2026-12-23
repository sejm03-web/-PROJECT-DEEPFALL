using Deepfall.Interaction;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The medical and alchemy stations (0.10.2): places to make things, kept by nobody. They start broken, and have to be
    /// repaired before anything can be made at them.
    /// </summary>
    public sealed class CraftStation : StationMenu
    {
        [SerializeField] private Station station = Station.Medical;

        public override Station Station => station;

        protected override string Title => StationRules.Name(station).ToUpperInvariant();

        protected override string Words => station == Station.Medical
            ? "Clean linen, clean water and a steady hand. "
            : "Stand well back from anything that hisses. ";

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (Hub != null && Hub.StationLevel(station) < 1)
            {
                return $"Look over the broken {StationRules.Name(station).ToLowerInvariant()}";
            }

            return station == Station.Medical
                ? "Use the medical station (bandages and potions)"
                : "Use the alchemy station (flasks and bombs)";
        }
    }
}
