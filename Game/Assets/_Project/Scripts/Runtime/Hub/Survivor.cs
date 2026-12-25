using System;
using Deepfall.Interaction;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>Someone who has come to live in the cave (0.18.7). They have no trade; they say a line, which changes as things get better.</summary>
    public sealed class Survivor : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private string who = "Tam";

        private int _said;

        public string GetPrompt(PlayerInteractor interactor) => $"Talk to {who}";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor) => hub.ShowMessage($"{who}: \"{SurvivorLines.For(who, hub.Data, _said++)}\"");
    }

    /// <summary>What the survivors say: one line of their own, then whatever the newest news is.</summary>
    public static class SurvivorLines
    {
        private static string Own(string who) => who switch
        {
            "Tam" => "First time my feet have been dry since the spring. Don't make me move.",
            "Iva" => "Dust, dust, dust. The rock makes it faster than I can sweep it.",
            "Garrick" => "I cut stone for forty years. I never cut any that hummed.",
            "Nell" => "Odo says he'll give me a fair price. Odo says a great many things.",
            "Corin" => "Eleven sacks of meal, two of salt. We'll see the month out, if nobody else turns up hungry.",
            "Bettany" => "Come and sit. You look as though something has been chewing on you.",
            "Osric" => "I count the lights out there. Some nights there's one more than there should be.",
            _ => "Things grow here that have no business growing in the dark. I like them.",
        };

        public static string For(string who, SaveData save, int said)
        {
            if (said % 2 == 0)
            {
                return Own(who);
            }

            Func<int, string> level = area => AreaRules.Name((Area)area);
            if (save.gateOpen > 0 && who == "Corin")
            {
                return "You've met him, then, behind the gate. Count your fingers after.";
            }

            if (save.abyssCompleted > 0)
            {
                return "They say you've been to the bottom of it. And you came back up for supper.";
            }

            if (save.bossesDefeated > 0)
            {
                return save.bossesDefeated == 1 ? "Is it true, about the Abbot? Good. Good." : $"{save.bossesDefeated} times you've put the Abbot down. I'd have stopped at one.";
            }

            for (int area = save.areas.Length - 1; area >= 2; area--)
            {
                if (save.areas[area] == 0 && save.areaFound[area] > 0)
                {
                    return $"There's someone waiting on the {level(area)}. It only wants clearing.";
                }
            }

            return save.friendsRevived > 0 ? "I heard you carried one of your own out. That's worth more than what's in the bag."
                : "Every time that portal lights, I hold my breath until I see it's you.";
        }
    }
}
