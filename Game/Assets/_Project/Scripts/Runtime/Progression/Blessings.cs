using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Progression
{
    /// <summary>Saved and sent as one bit each: add new ones at the end.</summary>
    public enum Blessing
    {
        Embers,
        Tithe,
        Riposte,
        Cruelty,
        QuickHands,
        FreshPowder,
        Thunder,
        Stoneskin,
        Grace,
        SecondWind,
        LongBreath,
        SoftTread,
        Fleet,
        Gilded,
        Dowsing,
    }

    public enum BlessingKind
    {
        Blades,
        Guns,
        Life,
        Moving,
        Finding,
    }

    /// <summary>
    /// Blessings (0.17.7): powers from an altar that add up and last until you leave the dungeon or die. Each player
    /// has their own. All their figures are here.
    /// </summary>
    // Fixed tables only.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BlessingRules
    {
        public const int Offered = 3;
        public const double AltarChance = 0.8;

        public const float TitheHeal = 4f;
        public const float TitheReach = 8f;
        public const float RiposteBonus = 0.35f;
        public const float CrueltyBonus = 0.25f;
        public const float QuickHandsSpeed = 0.2f;
        public const float FreshSeconds = 5f;
        public const float FreshBonus = 0.3f;
        public const float ThunderReach = 2.2f;
        public const float StoneskinShare = 0.12f;
        public const float GraceHeal = 6f;
        public const float SecondWindShare = 0.25f;
        public const float LongBreathBonus = 0.25f;
        public const float SoftTreadShare = 0.4f;
        public const float FleetShare = 0.45f;
        public const float GildedShare = 0.25f;
        public const float DowsingReach = 25f;

        public readonly struct Entry
        {
            public Entry(BlessingKind kind, string name, string text)
            {
                Kind = kind;
                Name = name;
                Text = text;
            }

            public BlessingKind Kind { get; }
            public string Name { get; }
            public string Text { get; }
        }

        private static readonly Entry[] Table =
        {
            new Entry(BlessingKind.Blades, "Embers", "Heavy blows set the ground alight beneath what they strike."),
            new Entry(BlessingKind.Blades, "Blood Tithe", $"A foe falling within {TitheReach:0} metres of you heals {TitheHeal:0} health."),
            new Entry(BlessingKind.Blades, "Riposte", $"Counters after a perfect block hit {RiposteBonus * 100f:0}% harder."),
            new Entry(BlessingKind.Blades, "Cruelty", $"Your blows hit staggered foes {CrueltyBonus * 100f:0}% harder."),
            new Entry(BlessingKind.Guns, "Quick Hands", $"You load firearms {QuickHandsSpeed * 100f:0}% faster."),
            new Entry(BlessingKind.Guns, "Fresh Powder", $"A shot within {FreshSeconds:0} seconds of loading hits {FreshBonus * 100f:0}% harder."),
            new Entry(BlessingKind.Guns, "Thunder", "Your shots stagger lesser foes standing beside what they hit."),
            new Entry(BlessingKind.Life, "Stoneskin", $"You take {StoneskinShare * 100f:0}% less damage."),
            new Entry(BlessingKind.Life, "Grace", $"A perfect block heals {GraceHeal:0} health."),
            new Entry(BlessingKind.Life, "Second Wind", $"Once on each floor, a blow that would kill you leaves you with {SecondWindShare * 100f:0}% health."),
            new Entry(BlessingKind.Moving, "Long Breath", $"Stamina returns {LongBreathBonus * 100f:0}% faster."),
            new Entry(BlessingKind.Moving, "Soft Tread", $"Your footsteps carry {SoftTreadShare * 100f:0}% less far."),
            new Entry(BlessingKind.Moving, "Fleet", "You recover from a dodge in about half the time."),
            new Entry(BlessingKind.Finding, "Gilded", $"Coin you carry out alive is worth {GildedShare * 100f:0}% more."),
            new Entry(BlessingKind.Finding, "Dowsing", $"Unopened chests within {DowsingReach:0} metres show on your map."),
        };

        public static int Count => Table.Length;

        public static Entry Of(Blessing blessing) => Table[(int)blessing];

        public static bool Has(int held, Blessing blessing) => (held & (1 << (int)blessing)) != 0;

        public static int With(int held, Blessing blessing) => held | (1 << (int)blessing);

        public static IEnumerable<Blessing> Each(int held)
        {
            for (int i = 0; i < Table.Length; i++)
            {
                if ((held & (1 << i)) != 0)
                {
                    yield return (Blessing)i;
                }
            }
        }

        public static Color Colour(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.Blades: return new Color(0.9f, 0.38f, 0.26f);
                case BlessingKind.Guns: return new Color(0.88f, 0.7f, 0.36f);
                case BlessingKind.Life: return new Color(0.5f, 0.82f, 0.5f);
                case BlessingKind.Moving: return new Color(0.48f, 0.72f, 0.95f);
                default: return new Color(0.78f, 0.58f, 0.92f);
            }
        }

        public static string KindName(BlessingKind kind) =>
            kind == BlessingKind.Blades ? "Blades" : kind == BlessingKind.Guns ? "Firearms" : kind == BlessingKind.Life ? "Staying alive" : kind == BlessingKind.Moving ? "Moving" : "Finding";

        /// <summary>
        /// Three to choose from: never one already held, and of three different kinds while there are enough. Fewer only
        /// when hardly any are left.
        /// </summary>
        public static List<Blessing> Offer(int held, System.Random random)
        {
            var left = new List<Blessing>();
            for (int i = 0; i < Table.Length; i++)
            {
                if ((held & (1 << i)) == 0)
                {
                    left.Insert(random.Next(left.Count + 1), (Blessing)i);
                }
            }

            var offer = new List<Blessing>();
            foreach (bool anyKind in new[] { false, true })
            {
                foreach (Blessing blessing in left)
                {
                    if (offer.Count < Offered && !offer.Contains(blessing) && (anyKind || !offer.Exists(o => Of(o).Kind == Of(blessing).Kind)))
                    {
                        offer.Add(blessing);
                    }
                }
            }

            return offer;
        }
    }

    /// <summary>What this screen's player is blessed with now. Nothing outside the dungeon.</summary>
    // Set again with every floor, and cleared by the hub.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Blessed
    {
        public static int Held { get; set; }

        /// <summary>The fire that Embers lights.</summary>
        public static Deepfall.Combat.ThrowableDefinition Ember { get; set; }

        public static bool With(Blessing blessing) => BlessingRules.Has(Held, blessing);

        public static float BlowFactor(bool counter, bool staggered) =>
            (counter && With(Blessing.Riposte) ? 1f + BlessingRules.RiposteBonus : 1f) * (staggered && With(Blessing.Cruelty) ? 1f + BlessingRules.CrueltyBonus : 1f);

        public static float ShotFactor(float sinceLoaded) =>
            With(Blessing.FreshPowder) && sinceLoaded <= BlessingRules.FreshSeconds ? 1f + BlessingRules.FreshBonus : 1f;

        public static float ReloadFactor => With(Blessing.QuickHands) ? 1f + BlessingRules.QuickHandsSpeed : 1f;

        public static float RegenFactor => With(Blessing.LongBreath) ? 1f + BlessingRules.LongBreathBonus : 1f;

        public static float StepFactor => With(Blessing.SoftTread) ? 1f - BlessingRules.SoftTreadShare : 1f;

        public static float DodgeWaitFactor => With(Blessing.Fleet) ? 1f - BlessingRules.FleetShare : 1f;

        public static float TakenFactor => With(Blessing.Stoneskin) ? 1f - BlessingRules.StoneskinShare : 1f;

        public static int ExtraCoin(int copper) => With(Blessing.Gilded) ? Mathf.RoundToInt(copper * BlessingRules.GildedShare) : 0;
    }
}
