using System;

namespace Deepfall.Core
{
    /// <summary>
    /// One place to hear about every hit in the game, for feedback such as damage numbers. Raised by
    /// <see cref="Health"/> with the damage as it arrived and as it was applied (after blocking, armour
    /// and the like), so the difference can be shown.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DamageEvents
    {
        public delegate void Hit(Health target, in DamageInfo incoming, in DamageInfo applied);

        public static event Hit AnyHit;

        internal static void Raise(Health target, in DamageInfo incoming, in DamageInfo applied) => AnyHit?.Invoke(target, incoming, applied);
    }
}
