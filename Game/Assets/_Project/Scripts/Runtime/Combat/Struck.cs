using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>What a blow lands on, for how it sounds (0.14.2).</summary>
    public enum StruckMatter
    {
        Flesh,
        Bone,
        Armour,
        Wood,
        Stone,
    }

    /// <summary>What things are made of, for how it sounds to strike them or for them to fall (0.14.2).</summary>
    public static class Struck
    {
        public static StruckMatter Of(IDamageable target)
        {
            var thing = target as Component;
            if (thing == null)
            {
                return StruckMatter.Flesh;
            }

            if (thing.TryGetComponent(out EnemyController enemy))
            {
                return Of(enemy.Definition);
            }

            return target is Door || thing.TryGetComponent(out SparringPost _) ? StruckMatter.Wood
                : target is BreakableWall ? StruckMatter.Stone
                : target is GreatBell ? StruckMatter.Armour
                : StruckMatter.Flesh;
        }

        public static StruckMatter Of(EnemyDefinition enemy)
        {
            if (enemy == null)
            {
                return StruckMatter.Flesh;
            }

            return enemy.tread == Tread.Plate ? StruckMatter.Armour
                : enemy.voice == EnemyVoice.Mimic ? StruckMatter.Wood
                : enemy.tread == Tread.Bone ? StruckMatter.Bone
                : StruckMatter.Flesh;
        }
    }
}
