using System;
using System.Collections.Generic;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Progression
{
    /// <summary>The sorts of weapon that can be mastered (0.17.9). Kept in saves by number: only add to the end.</summary>
    public enum MasteryKind
    {
        Dagger,
        Cutlass,
        Club,
        Hammer,
        Pistols,
        LongGuns,
    }

    /// <summary>
    /// Weapon mastery (0.17.9): five ranks for each sort of weapon, earned by fighting with it and kept whatever happens.
    /// Three small perks that suit it, never plain damage, and at the last a look of its own.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MasteryRules
    {
        public const int Kinds = 6;
        public const int MaxRank = 5;

        // Small on purpose: a new player beside a master is not left behind.
        public const float StaminaShare = 0.1f;
        public const float BlockShare = 0.15f;
        public const float StaggerBonus = 0.1f;
        public const float BleedBonus = 0.1f;
        public const float FootworkBonus = 0.15f;
        public const float BlockRefund = 8f;
        public const float AimBonus = 0.15f;
        public const float LoadWalkBonus = 0.25f;
        public const float LoadBonus = 0.08f;
        public const float KickShare = 0.25f;

        // Health taken from foes, a tenth of it, counted for more at higher danger.
        private static readonly int[] Needed = { 0, 300, 1000, 2400, 5000 };

        private static readonly string[] Names = { "Dagger", "Cutlass", "Club", "War hammer", "Pistols", "Long guns" };

        private static readonly string[][] Perks =
        {
            new[] { "Light Hand: blows cost 10% less stamina.", "Opened Veins: wounds bleed more often.", "Quick Feet: move faster as you strike." },
            new[] { "Steady Guard: blocking costs 15% less stamina.", "Light Hand: blows cost 10% less stamina.", "Second Breath: a perfect block returns some stamina." },
            new[] { "Light Hand: blows cost 10% less stamina.", "Heavy Hand: blows stagger 10% harder.", "Quick Feet: move faster as you strike." },
            new[] { "Light Hand: blows cost 10% less stamina.", "Heavy Hand: blows stagger 10% harder.", "Quick Feet: move faster as you strike." },
            new[] { "Quick Eye: take aim 15% faster.", "Practised: walk faster while loading.", "Quick Hands: load 8% faster." },
            new[] { "Quick Eye: take aim 15% faster.", "Braced: a quarter less kick.", "Quick Hands: load 8% faster." },
        };

        public static string Name(MasteryKind kind) => Names[(int)kind];

        /// <summary>The perk a rank brings, 2 to 4; the last brings the look.</summary>
        public static string Perk(MasteryKind kind, int rank) =>
            rank >= MaxRank ? "Master's finish: watered steel and gold, which friends see." : Perks[(int)kind][Mathf.Clamp(rank, 2, 4) - 2];

        /// <summary>What sort a weapon is, or null for bare hands.</summary>
        public static MasteryKind? Of(WeaponVisual visual)
        {
            switch (visual)
            {
                case WeaponVisual.Dagger: return MasteryKind.Dagger;
                case WeaponVisual.Cutlass: return MasteryKind.Cutlass;
                case WeaponVisual.Club: return MasteryKind.Club;
                case WeaponVisual.Hammer: return MasteryKind.Hammer;
                case WeaponVisual.Pistol: return MasteryKind.Pistols;
                case WeaponVisual.Musket: case WeaponVisual.Blunderbuss: return MasteryKind.LongGuns;
                default: return null;
            }
        }

        /// <summary>Points needed in all for a rank.</summary>
        public static int For(int rank) => Needed[Mathf.Clamp(rank, 1, MaxRank) - 1];

        public static int Rank(float points)
        {
            int rank = 1;
            while (rank < MaxRank && points >= Needed[rank])
            {
                rank++;
            }

            return rank;
        }

        /// <summary>How far along towards the next rank, 0 to 1.</summary>
        public static float Share(float points)
        {
            int rank = Rank(points);
            return rank >= MaxRank ? 1f : Mathf.InverseLerp(For(rank), For(rank + 1), points);
        }

        /// <summary>What health taken from a foe is worth. Nothing outside the dungeon, where danger is 0.</summary>
        public static float Earned(float healthTaken, int danger, bool elite) =>
            danger <= 0 ? 0f : Mathf.Max(0f, healthTaken) * 0.1f * (1f + 0.1f * (danger - 1)) * (elite ? 1.5f : 1f);
    }

    /// <summary>How far this screen's player has mastered each weapon. It writes straight into their save.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Mastered
    {
        /// <summary>The grade that shows the master's finish: one past Exquisite.</summary>
        public const int Finish = Deepfall.Items.Grades.Exquisite + 1;

        private static float[] _points = new float[MasteryRules.Kinds];
        private static bool[] _plain = new bool[MasteryRules.Kinds];

        /// <summary>The danger now: 0 in the hub, where nothing is learnt.</summary>
        public static int Danger { get; set; }

        /// <summary>A rank was reached.</summary>
        public static event Action<MasteryKind, int> Ranked;

        /// <summary>Takes up a save's progress. Saves from before have none: they start at the first rank.</summary>
        public static void Use(Deepfall.Persistence.SaveData save, int danger)
        {
            Array.Resize(ref save.mastery, MasteryRules.Kinds);
            Array.Resize(ref save.masteryPlain, MasteryRules.Kinds);
            _points = save.mastery;
            _plain = save.masteryPlain;
            Danger = danger;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallMastered") >= 0)
            {
                // For pictures: a master of everything, on test saves alone.
                Array.Fill(_points, MasteryRules.For(MasteryRules.MaxRank));
            }
        }

        public static float Points(MasteryKind kind) => _points[(int)kind];

        public static int Rank(MasteryKind kind) => MasteryRules.Rank(_points[(int)kind]);

        /// <summary>Whether the master's finish is on.</summary>
        public static bool Shows(MasteryKind kind) => Rank(kind) >= MasteryRules.MaxRank && !_plain[(int)kind];

        public static void Show(MasteryKind kind, bool on) => _plain[(int)kind] = !on;

        /// <summary>The grade a weapon in hand is drawn at.</summary>
        public static int Look(WeaponVisual visual, int grade)
        {
            MasteryKind? kind = MasteryRules.Of(visual);
            return kind.HasValue && Shows(kind.Value) ? Finish : grade;
        }

        public static void Learn(WeaponVisual visual, float healthTaken, bool elite)
        {
            MasteryKind? kind = MasteryRules.Of(visual);
            float earned = MasteryRules.Earned(healthTaken, Danger, elite);
            if (!kind.HasValue || earned <= 0f)
            {
                return;
            }

            int before = Rank(kind.Value);
            _points[(int)kind.Value] += earned;
            int after = Rank(kind.Value);
            if (after > before)
            {
                Ranked?.Invoke(kind.Value, after);
            }
        }

        private static bool Has(WeaponVisual visual, MasteryKind kind, int rank) => MasteryRules.Of(visual) == kind && Rank(kind) >= rank;

        public static float StaminaFactor(WeaponVisual v) =>
            Has(v, MasteryKind.Dagger, 2) || Has(v, MasteryKind.Cutlass, 3) || Has(v, MasteryKind.Club, 2) || Has(v, MasteryKind.Hammer, 2) ? 1f - MasteryRules.StaminaShare : 1f;

        public static float BlockFactor(WeaponVisual v) => Has(v, MasteryKind.Cutlass, 2) ? 1f - MasteryRules.BlockShare : 1f;

        public static float BlockRefund(WeaponVisual v) => Has(v, MasteryKind.Cutlass, 4) ? MasteryRules.BlockRefund : 0f;

        public static float StaggerFactor(WeaponVisual v) => Has(v, MasteryKind.Club, 3) || Has(v, MasteryKind.Hammer, 3) ? 1f + MasteryRules.StaggerBonus : 1f;

        public static float BleedBonus(WeaponVisual v) => Has(v, MasteryKind.Dagger, 3) ? MasteryRules.BleedBonus : 0f;

        public static float StrikeSpeed(WeaponVisual v) =>
            Has(v, MasteryKind.Dagger, 4) || Has(v, MasteryKind.Club, 4) || Has(v, MasteryKind.Hammer, 4) ? 1f + MasteryRules.FootworkBonus : 1f;

        public static float AimFactor(WeaponVisual v) => Has(v, MasteryKind.Pistols, 2) || Has(v, MasteryKind.LongGuns, 2) ? 1f + MasteryRules.AimBonus : 1f;

        public static float LoadWalkFactor(WeaponVisual v) => Has(v, MasteryKind.Pistols, 3) ? 1f + MasteryRules.LoadWalkBonus : 1f;

        public static float KickFactor(WeaponVisual v) => Has(v, MasteryKind.LongGuns, 3) ? 1f - MasteryRules.KickShare : 1f;

        public static float LoadFactor(WeaponVisual v) => Has(v, MasteryKind.Pistols, 4) || Has(v, MasteryKind.LongGuns, 4) ? 1f + MasteryRules.LoadBonus : 1f;
    }
}
