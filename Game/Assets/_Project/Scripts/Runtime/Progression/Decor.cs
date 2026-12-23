using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>What sort of thing goes in a place: each has its own styles.</summary>
    public enum DecorKind
    {
        Doorway,
        Rug,
        Lamp,
        Standards,
        Centrepiece,
        Paving,
        Strings,
    }

    /// <summary>One look for a kind of decoration.</summary>
    public sealed class DecorStyle
    {
        public readonly string Id;
        public readonly DecorKind Kind;
        public readonly string Name;
        public readonly AreaCost Cost;

        public DecorStyle(DecorKind kind, string id, string name, AreaCost cost)
        {
            Kind = kind;
            Id = id;
            Name = name;
            Cost = cost;
        }
    }

    /// <summary>
    /// Decorating the hub (0.11.9): set places in each area and on the plaza, and the styles that can go in them. A style is
    /// bought once, and can then be used in every place of its kind and changed at any time. Looks only.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DecorRules
    {
        /// <summary>In the order they are saved: add new places at the end. No area means the plaza.</summary>
        public static readonly IReadOnlyList<(Area? Area, DecorKind Kind)> Places =
            new[] { Area.Merchant, Area.Medical, Area.Blacksmith, Area.Crafting, Area.Library, Area.TrophyHall }
                .SelectMany(area => new[] { DecorKind.Doorway, DecorKind.Rug, DecorKind.Lamp }.Select(kind => ((Area?)area, kind)))
                .Concat(new (Area?, DecorKind)[]
                {
                    (Area.Training, DecorKind.Doorway), (Area.Training, DecorKind.Standards),
                    (null, DecorKind.Centrepiece), (null, DecorKind.Paving), (null, DecorKind.Strings),
                }).ToArray();

        /// <summary>A place holds 0 for as it comes, or the style's number among those of its kind, from 1. Add new ones after the others of their kind.</summary>
        public static readonly IReadOnlyList<DecorStyle> Styles = new[]
        {
            new DecorStyle(DecorKind.Doorway, "sentinels", "Stone Sentinels", new AreaCost(25)),
            new DecorStyle(DecorKind.Doorway, "firebowls", "Fire Bowls", new AreaCost(12, ("Blackwood", 2))),
            new DecorStyle(DecorKind.Doorway, "glowcaps", "Glowcap Planters", new AreaCost(16, ("Blackwood", 2))),
            new DecorStyle(DecorKind.Doorway, "lanternposts", "Lantern Posts", new AreaCost(10, ("Blackwood", 3))),
            new DecorStyle(DecorKind.Rug, "crimson", "Crimson and Gold", new AreaCost(12, ("Cloth", 4))),
            new DecorStyle(DecorKind.Rug, "midnight", "Midnight Weave", new AreaCost(12, ("Cloth", 4))),
            new DecorStyle(DecorKind.Rug, "forest", "Forest Weave", new AreaCost(12, ("Cloth", 4))),
            new DecorStyle(DecorKind.Rug, "bone", "Bone and Ash", new AreaCost(15, ("Cloth", 5))),
            new DecorStyle(DecorKind.Lamp, "candlewheel", "Candle Wheel", new AreaCost(10, ("Blackwood", 3))),
            new DecorStyle(DecorKind.Lamp, "ironlanterns", "Iron Lanterns", new AreaCost(12)),
            new DecorStyle(DecorKind.Lamp, "crystals", "Hanging Crystals", new AreaCost(22)),
            new DecorStyle(DecorKind.Lamp, "witchlight", "Witchlights", new AreaCost(20)),
            new DecorStyle(DecorKind.Standards, "redstandards", "Crimson Standards", new AreaCost(14, ("Cloth", 5))),
            new DecorStyle(DecorKind.Standards, "bluestandards", "Midnight Standards", new AreaCost(14, ("Cloth", 5))),
            new DecorStyle(DecorKind.Standards, "bonestandards", "Bone Standards", new AreaCost(14, ("Cloth", 5))),
            new DecorStyle(DecorKind.Centrepiece, "everflame", "The Everflame", new AreaCost(60, ("Blackwood", 8))),
            new DecorStyle(DecorKind.Centrepiece, "mourner", "The Mourner", new AreaCost(80)),
            new DecorStyle(DecorKind.Centrepiece, "drownedbell", "The Drowned Bell", new AreaCost(100, ("Blackwood", 6))),
            new DecorStyle(DecorKind.Paving, "brassstar", "Brass Star", new AreaCost(50)),
            new DecorStyle(DecorKind.Paving, "moonrings", "Moonstone Rings", new AreaCost(65)),
            new DecorStyle(DecorKind.Paving, "redmosaic", "Red Mosaic", new AreaCost(40)),
            new DecorStyle(DecorKind.Strings, "warmlanterns", "Warm Lanterns", new AreaCost(35, ("Cloth", 6))),
            new DecorStyle(DecorKind.Strings, "coldlanterns", "Cold Lanterns", new AreaCost(35, ("Cloth", 6))),
            new DecorStyle(DecorKind.Strings, "pennants", "Pennants", new AreaCost(25, ("Cloth", 10))),
        };

        public static DecorStyle[] Of(DecorKind kind) => Styles.Where(style => style.Kind == kind).ToArray();

        public static DecorStyle Find(string id) => Styles.FirstOrDefault(style => style.Id == id);

        public static int PlaceOf(Area? area, DecorKind kind)
        {
            for (int i = 0; i < Places.Count; i++)
            {
                if (Places[i].Area == area && Places[i].Kind == kind)
                {
                    return i;
                }
            }

            return -1;
        }

        public static string Name(DecorKind kind) => kind switch
        {
            DecorKind.Doorway => "By the door",
            DecorKind.Rug => "Rug",
            DecorKind.Lamp => "Lights",
            DecorKind.Standards => "Standards",
            DecorKind.Centrepiece => "Over the well",
            DecorKind.Paving => "Paving",
            _ => "Overhead",
        };

        /// <summary>Brings what each place holds into range.</summary>
        public static int[] Mend(int[] decor)
        {
            var mended = new int[Places.Count];
            for (int i = 0; decor != null && i < mended.Length && i < decor.Length; i++)
            {
                mended[i] = decor[i] >= 0 && decor[i] <= Of(Places[i].Kind).Length ? decor[i] : 0;
            }

            return mended;
        }

        public static bool Owns(SaveData save, DecorStyle style) => save.decorOwned.Contains(style.Id);

        /// <summary>Why a style can't be bought, or null if it can.</summary>
        public static string Blocker(SaveData save, DecorStyle style, int purse, Func<string, int> owned, Func<string, string> nameOf)
        {
            if (Owns(save, style))
            {
                return "Already yours";
            }

            foreach ((string item, int count) in style.Cost.Materials)
            {
                if (owned(item) < count)
                {
                    return $"You need {count} {nameOf(item)}";
                }
            }

            return purse < style.Cost.Copper ? "You can't afford it" : null;
        }

        /// <summary>Puts a style in a place: 0 for as it comes. False if it isn't owned or doesn't belong there.</summary>
        public static bool Choose(SaveData save, int place, int style)
        {
            if (place < 0 || place >= Places.Count || style < 0)
            {
                return false;
            }

            DecorStyle[] styles = Of(Places[place].Kind);
            if (style > styles.Length || (style > 0 && !Owns(save, styles[style - 1])))
            {
                return false;
            }

            save.decor[place] = style;
            return true;
        }
    }
}
