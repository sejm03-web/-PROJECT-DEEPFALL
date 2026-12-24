using System;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>A number of one kind of item, as held in an inventory slot or lying in the world.</summary>
    [Serializable]
    public sealed class ItemStack
    {
        [SerializeField] private ItemDefinition definition;
        [SerializeField, Min(1)] private int count = 1;
        [Tooltip("Firearms: whether it is loaded and ready to fire.")]
        [SerializeField] private bool loaded;
        [Tooltip("Firearms with more than one barrel: shots loaded beyond the first.")]
        [SerializeField, Min(0)] private int extraRounds;
        [Tooltip("Weapons and armour: 1 is perfect, 0 is broken.")]
        [SerializeField, Range(0f, 1f)] private float condition = 1f;
        [Tooltip("0 none, 1 reinforced (Honed or Reinforced), 2 Masterwork.")]
        [SerializeField, Range(0, 2)] private int reinforced;

        [Tooltip("How well made it is (0.11.4): 0 plain, 1 Fine, 2 Superior, 3 Exquisite.")]
        [SerializeField, Range(0, 3)] private int grade;

        public ItemStack(ItemDefinition definition, int count = 1)
        {
            this.definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            this.count = Mathf.Clamp(count, 1, Largest(definition));
        }

        /// <summary>How many more of each throwable this player may stack, from the trainer (0.14.10).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static int MoreThrown { get; set; }

        /// <summary>The most training can ever add.</summary>
        public const int MostMoreThrown = 6;

        /// <summary>
        /// The largest stack anyone could have. A friend may have trained further than you, so a stack of theirs is never cut
        /// down for being seen on your screen; <see cref="SpaceLeft"/> is what holds you to your own limit.
        /// </summary>
        private static int Largest(ItemDefinition definition) => definition.maxStack + (definition.IsStackable && definition.throwable != null ? MostMoreThrown : 0);

        /// <summary>How many of a thing this player can put in one stack.</summary>
        public static int MostOf(ItemDefinition definition) => definition.maxStack + (definition.IsStackable && definition.throwable != null ? MoreThrown : 0);

        public ItemDefinition Definition => definition;

        public int Count
        {
            get => count;
            set => count = Mathf.Clamp(value, 0, Largest(definition));
        }

        /// <summary>Firearms: loaded and ready to fire. Kept with the item, so a loaded gun stays loaded when swapped or stored.</summary>
        public bool Loaded
        {
            get => loaded;
            set
            {
                loaded = value;
                if (!value)
                {
                    extraRounds = 0;
                }
            }
        }

        /// <summary>Shots loaded beyond the first, for a gun with more than one barrel.</summary>
        public int ExtraRounds
        {
            get => loaded ? extraRounds : 0;
            set => extraRounds = Mathf.Max(0, value);
        }

        /// <summary>Shots ready to fire.</summary>
        public int Rounds => loaded ? 1 + extraRounds : 0;

        /// <summary>Fires one shot: the extra barrels first, then the last.</summary>
        public void SpendRound()
        {
            if (extraRounds > 0)
            {
                extraRounds--;
            }
            else
            {
                loaded = false;
            }
        }

        /// <summary>Weapons and armour: from 1 (perfect) to 0 (broken). Always 1 for anything else.</summary>
        public float Condition
        {
            get => definition.HasCondition ? condition : 1f;
            set => condition = Mathf.Clamp01(value);
        }

        public bool Broken => definition.HasCondition && condition <= 0f;

        /// <summary>0 none, 1 reinforced, 2 Masterwork.</summary>
        public int Reinforced
        {
            get => reinforced;
            set => reinforced = Mathf.Clamp(value, 0, GearRules.MaxReinforcement);
        }

        /// <summary>How well made it is; always plain for anything but weapons and armour.</summary>
        public int Grade
        {
            get => definition.HasCondition ? grade : Grades.Plain;
            set => grade = Mathf.Clamp(value, Grades.Plain, Grades.Exquisite);
        }

        /// <summary>Its name with its grade, such as "Fine Iron Helm".</summary>
        public string Name => Grade > Grades.Plain ? $"{Grades.Name(Grade)} {definition.displayName}" : definition.displayName;

        /// <summary>What one is worth, in copper.</summary>
        public int Value => Mathf.RoundToInt(definition.value * (Grade > Grades.Plain ? Grades.Worth(Grade) : 1f) * GearRules.Resale(definition));

        /// <summary>Copies what makes this one item different from another of its kind: loaded, condition and reinforcement.</summary>
        public void CopyStateFrom(ItemStack other)
        {
            if (other == null)
            {
                return;
            }

            loaded = other.loaded;
            extraRounds = other.extraRounds;
            condition = other.condition;
            reinforced = other.reinforced;
            grade = other.grade;
        }

        public int SpaceLeft => Mathf.Max(0, MostOf(definition) - count);

        /// <summary>Takes some of them off into a stack of their own (0.14.10). Never the whole stack: null if that can't be done.</summary>
        public ItemStack Split(int amount)
        {
            if (amount < 1 || amount >= count)
            {
                return null;
            }

            count -= amount;
            return new ItemStack(definition, amount);
        }
        public int TotalValue => Value * count;

        public bool CanStackWith(ItemStack other) => other != null && other.definition == definition && definition.IsStackable;

        /// <summary>Moves as many as fit from <paramref name="other"/> into this stack. Returns how many moved.</summary>
        public int TakeFrom(ItemStack other)
        {
            if (!CanStackWith(other) || other == this)
            {
                return 0;
            }

            int moved = Mathf.Min(SpaceLeft, other.count);
            count += moved;
            other.count -= moved;
            return moved;
        }

        public override string ToString() => count > 1 ? $"{Name} x{count}" : Name;
    }
}
