using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ Carrying a shield (0.7.4)

        private ShieldGuard _shield;
        private bool _shieldSought;
        private bool _guardBroken;

        /// <summary>The shield it carries, or null for most enemies.</summary>
        public ShieldGuard Shield
        {
            get
            {
                if (!_shieldSought)
                {
                    _shieldSought = true;
                    TryGetComponent(out _shield);
                }

                return _shield;
            }
        }

        /// <summary>The move being made: the host's word for a copy, else its own.</summary>
        public EnemyAttack ShownMove => State != EnemyState.Attacking ? null : _puppet ? _puppetAttack : _currentAttack;

        /// <summary>Whether its shield would stop this blow, for how the blow sounds.</summary>
        public bool ShieldStops(in DamageInfo info) => Shield != null && Shield.Stops(info);

        /// <summary>Takes most of a blow on the shield, if it is in the way. Returns whether it was.</summary>
        private bool TakeOnShield(ref DamageInfo info, bool wear)
        {
            if (!ShieldStops(info))
            {
                return false;
            }

            PlayerCombat combat = info.Source != null ? info.Source.transform.root.GetComponentInChildren<PlayerCombat>() : null;
            bool heavy = _strikeHeavy || (combat != null && combat.IsHeavyAttack);
            Shield.Clang(info, heavy);
            info.Amount *= ShieldRules.Leaks;
            info.Impact = 0f;
            info.Blocked = true;
            _guardBroken = wear && Shield.Rules.Wear(heavy, info.ArmourPiercing);
            return true;
        }

        /// <summary>Its guard has been beaten down: it reels, helpless, for longer than from a stagger.</summary>
        private void BreakGuard(DamageInfo info)
        {
            _guardBroken = false;
            Stagger(info);
            _stunTime = ShieldRules.BrokenFor;
            GameAudio.PlayAt(Sound.GuardBreak, eyes.position, 1f, 30f);
        }

        /// <summary>Enraged, it throws its shield aside, giving up whatever it was doing with it.</summary>
        private void GiveUpShield()
        {
            if (Shield != null && State == EnemyState.Attacking && _currentAttack != null && _currentAttack.withShield)
            {
                _timeline.Cancel();
                Enter(EnemyState.Chasing);
            }
        }
    }
}
