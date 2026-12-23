using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// The great bell hanging over the Abbot's nave: his weak spot. A gunshot (or a firebomb breaking
    /// on it) makes it toll and stuns him, once every so often. Melee hits don't ring it, so a
    /// player who jumps and swings at it isn't rewarded the same way as one who carries a gun.
    /// </summary>
    public sealed class GreatBell : MonoBehaviour, IDamageable
    {
        [Tooltip("Set by the dungeon when the Abbot is placed.")]
        [SerializeField, Optional] private AbbotBoss boss;
        [SerializeField, Optional] private Transform swing;

        private float _swingTime = 10f;

        public bool IsDead => false;

        public AbbotBoss Boss
        {
            get => boss;
            set => boss = value;
        }

        /// <summary>
        /// Only the player's gunshots ring it: they are the player's one unblockable damage, which tells them
        /// from a swung weapon (and keeps the Abbot's own toll from ringing it).
        /// </summary>
        public float ApplyDamage(in DamageInfo info)
        {
            if (info.Unblockable && Deepfall.Player.Players.IsPlayer(info.Source))
            {
                Strike();
                if (Deepfall.Player.Players.IsLocalPlayer(info.Source))
                {
                    Deepfall.Net.CoopHooks.BellRung?.Invoke(transform.position);
                }
            }

            return 0f;
        }

        /// <summary>Rings the bell. Returns true if it stunned the Abbot.</summary>
        public bool Strike()
        {
            GameAudio.PlayAt(Sound.Bell, transform.position, 1f, 60f);
            _swingTime = 0f;
            return boss != null && boss.TryBellStun();
        }

        private void Update()
        {
            if (swing == null || _swingTime > 3f)
            {
                return;
            }

            _swingTime += Time.deltaTime;
            float angle = 18f * Mathf.Exp(-_swingTime * 1.2f) * Mathf.Sin(_swingTime * 6f);
            swing.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }
    }
}
