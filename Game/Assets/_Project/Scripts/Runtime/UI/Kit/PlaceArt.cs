using System.Collections.Generic;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>The pictures of places, people and foes that the hub's menus show (0.19.5). MenuPictures takes them as the hub is built.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlaceArt
    {
        /// <summary>Who has their picture taken.</summary>
        public static readonly IReadOnlyList<string> People = new[] { "Ansel", "Gambler", "Hild", "Bram", "Maud", "Fenn", "Odo", "Vey" };

        /// <summary>Whether an area is ever seen at a level: some are never in ruins.</summary>
        public static bool IsShown(Area area, int level) => level >= AreaRules.StartLevel(area);

        public static string Area(Area area, int level) => $"Area_{area}_{level}";

        public static string Gate(string expedition, bool open) => $"Gate_{expedition.Replace(' ', '_')}_{(open ? 1 : 0)}";

        public static string Decor(DecorKind kind, int style) => $"Decor_{kind}_{style}";

        public static string Person(string name) => "Person_" + name;

        /// <summary>Whoever minds a trader's counter.</summary>
        public static string Person(Trader trader) => Person(trader switch
        {
            Trader.Blacksmith => "Hild",
            Trader.Armourer => "Bram",
            Trader.Medic => "Maud",
            Trader.Alchemist => "Fenn",
            _ => "Odo",
        });

        public static string Foe(string enemy) => "Foe_" + enemy;

        /// <summary>One of the Gambler's sealed crates.</summary>
        public static string Crate(int number) => "Crate_" + number;

        public static Texture2D Get(string name) => Resources.Load<Texture2D>("UI/Places/" + name);
    }
}
