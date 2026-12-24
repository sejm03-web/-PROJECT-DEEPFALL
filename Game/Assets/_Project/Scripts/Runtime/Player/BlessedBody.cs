using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The blessings that touch the player's own body (0.17.7): less harm taken, healing, and a second wind. Added to
    /// this screen's player as a floor begins, after everything else that softens a blow, so it has the last word.
    /// </summary>
    public sealed class BlessedBody : MonoBehaviour, IDamageFilter
    {
        private Health _health;
        private PlayerCombat _combat;

        /// <summary>Second Wind has already been spent on this floor.</summary>
        public bool WindSpent { get; private set; }

        /// <summary>Raised when Second Wind saves the player.</summary>
        public event System.Action Saved;

        public static BlessedBody On(GameObject player)
        {
            if (!player.TryGetComponent(out BlessedBody body))
            {
                body = player.AddComponent<BlessedBody>();
                body._health = player.GetComponent<Health>();
                body._combat = player.GetComponent<PlayerCombat>();
                if (body._combat != null)
                {
                    body._combat.BlockResolved += body.OnBlocked;
                }
            }

            return body;
        }

        private void OnDestroy()
        {
            if (_combat != null)
            {
                _combat.BlockResolved -= OnBlocked;
            }
        }

        private void OnBlocked(BlockOutcome outcome)
        {
            if (outcome == BlockOutcome.PerfectBlock && Blessed.With(Blessing.Grace))
            {
                _health.Heal(BlessingRules.GraceHeal);
            }
        }

        /// <summary>A foe has fallen somewhere.</summary>
        public void OnFoeFell(Vector3 where)
        {
            if (Blessed.With(Blessing.Tithe) && !_health.IsDead && (where - transform.position).sqrMagnitude <= BlessingRules.TitheReach * BlessingRules.TitheReach)
            {
                _health.Heal(BlessingRules.TitheHeal);
            }
        }

        void IDamageFilter.Filter(ref DamageInfo info)
        {
            info.Amount *= Blessed.TakenFactor;
            float left = _health.Model.Current;
            if (WindSpent || info.Amount < left || !Blessed.With(Blessing.SecondWind))
            {
                return;
            }

            // It lands, but not to the end; then the breath comes back.
            WindSpent = true;
            info.Amount = Mathf.Max(0f, left - 1f);
            StartCoroutine(Recover());
        }

        private System.Collections.IEnumerator Recover()
        {
            yield return null;
            _health.Heal(_health.Model.Max * BlessingRules.SecondWindShare - 1f);
            GameAudio.Play2D(Sound.ShrineWake, 0.6f);
            Saved?.Invoke();
        }
    }
}
