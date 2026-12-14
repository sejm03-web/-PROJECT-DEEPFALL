namespace Deepfall.Core
{
    /// <summary>Anything that can take damage: the player, enemies, and later breakables.</summary>
    public interface IDamageable
    {
        bool IsDead { get; }

        /// <summary>Applies damage and returns how much was actually taken.</summary>
        float ApplyDamage(float amount);
    }
}
