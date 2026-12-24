using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Poison in the blood (0.14.10): breathing a crawler's gas goes on hurting for a few seconds after getting out of it,
    /// until it wears off or a bandage or potion cures it. Added to whoever breathes it.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class Poisoned : MonoBehaviour
    {
        public const float Lasts = 5f;
        public const float TickInterval = 0.5f;
        public const float DamagePerSecond = 3f;

        private Health _health;
        private float _left;
        private float _tick;

        public bool IsPoisoned => _left > 0f;

        public float Left => _left;

        /// <summary>A breath of it. The cloud itself does the harm while they stand in it; this is what stays with them.</summary>
        public static Poisoned Breathe(GameObject who)
        {
            if (!who.TryGetComponent(out Poisoned poisoned))
            {
                poisoned = who.AddComponent<Poisoned>();
                poisoned._health = who.GetComponent<Health>();
            }

            poisoned._left = Lasts;
            poisoned._tick = TickInterval * 1.5f;
            return poisoned;
        }

        public static bool Is(Component who) => who != null && who.TryGetComponent(out Poisoned poisoned) && poisoned.IsPoisoned;

        /// <summary>Cures it. Returns true if there was anything to cure.</summary>
        public static bool Cure(Component who)
        {
            if (!Is(who))
            {
                return false;
            }

            who.GetComponent<Poisoned>()._left = 0f;
            return true;
        }

        private void Update() => Pass(Time.deltaTime);

        /// <summary>Time passes for it.</summary>
        public void Pass(float dt)
        {
            if (_left <= 0f)
            {
                return;
            }

            if (_health.IsDead)
            {
                _left = 0f;
                return;
            }

            _left -= dt;
            _tick -= dt;
            if (_tick > 0f)
            {
                return;
            }

            _tick += TickInterval;
            DamageInfo poison = DamageInfo.Environmental(DamagePerSecond * TickInterval);
            poison.Cause = "poison";
            poison.Unblockable = true;
            _health.ApplyDamage(poison);
        }
    }
}
