namespace Deepfall.Core
{
    /// <summary>Anything that can take damage: the player, enemies, and later breakables.</summary>
    public interface IDamageable
    {
        bool IsDead { get; }

        /// <summary>Applies damage and returns how much health was actually lost.</summary>
        float ApplyDamage(in DamageInfo info);
    }

    /// <summary>
    /// A component that can modify incoming damage before it reaches health, such as blocking
    /// or (later) armour. Put it on the same GameObject as <see cref="Health"/>.
    /// </summary>
    public interface IDamageFilter
    {
        void Filter(ref DamageInfo info);
    }
}
