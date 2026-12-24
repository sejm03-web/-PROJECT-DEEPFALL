using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Traps;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// A cracked section of wall hiding a secret room. It looks a little different from the stone
    /// around it and sounds hollow when struck. A few melee hits, a pistol shot or a firebomb
    /// bring it down.
    /// </summary>
    public sealed class BreakableWall : MonoBehaviour, IDamageable, IIgnoredByTraps, Deepfall.Core.IMoves
    {
        [SerializeField, Min(1f)] private float strength = 60f;
        [Tooltip("Shown while standing; hidden when it breaks.")]
        [SerializeField] private GameObject intact;
        [Tooltip("Shown when it breaks.")]
        [SerializeField] private GameObject rubble;

        private float _damage;

        public bool IsDead { get; private set; }

        public float Remaining => Mathf.Max(0f, strength - _damage);

        public void Configure(GameObject intact, GameObject rubble)
        {
            this.intact = intact;
            this.rubble = rubble;
        }

        public float ApplyDamage(in DamageInfo info)
        {
            if (IsDead || info.Amount <= 0f)
            {
                return 0f;
            }

            float taken = Mathf.Min(info.Amount, Remaining);
            _damage += taken;
            if (_damage >= strength)
            {
                Break();
            }
            else
            {
                // Hollow knock: not the dull thud of solid stone.
                GameAudio.PlayAt(Sound.WallKnock, transform.position + Vector3.up, 0.9f);
            }

            return taken;
        }

        public void Break() => Break(true);

        /// <summary>Breaks it because another co-op player did (5.2): not passed on again.</summary>
        public void BreakAsOthersDid() => Break(false);

        private void Break(bool tellOthers)
        {
            if (IsDead)
            {
                return;
            }

            if (tellOthers)
            {
                Deepfall.Net.CoopHooks.WallBroken?.Invoke(this);
            }

            IsDead = true;
            GameAudio.PlayAt(Sound.WallBreak, transform.position + Vector3.up, 1f, 30f);
            if (intact != null)
            {
                intact.SetActive(false);
            }

            if (rubble != null)
            {
                rubble.SetActive(true);
            }
        }
    }
}
