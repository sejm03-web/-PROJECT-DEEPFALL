using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Lets attacks cause bleeding: each unblocked hit from an attacker has a small chance to open a
    /// wound that slowly drains health until a bandage (or other healing item) stops it. Left alone it
    /// will eventually kill. The drain bypasses the hurt flash, so it reads as a steady loss.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class Bleeding : MonoBehaviour
    {
        [SerializeField] private Health health;
        [Tooltip("Chance (0 to 1) that an unblocked hit from an attacker starts bleeding.")]
        [SerializeField, Range(0f, 1f)] private float chancePerHit = 0.08f;
        [Tooltip("Health lost per second while bleeding. 0.75 takes a full 100 health in a little over two minutes.")]
        [SerializeField, Min(0f)] private float damagePerSecond = 0.75f;

        /// <summary>Everything bleeding right now, for the mark over wounded enemies (0.7.1).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly System.Collections.Generic.List<Bleeding> Open = new System.Collections.Generic.List<Bleeding>();

        private bool _listed;
        private BleedModel _model;
        private float _nextDrop;
        private bool _mirrored;
        private bool _shownBleeding;

        public BleedModel Model => _model ??= new BleedModel(chancePerHit, damagePerSecond);
        public bool IsBleeding => _mirrored ? _shownBleeding : Model.IsBleeding;

        /// <summary>
        /// On a co-op player's copy of an enemy run by the host (0.5.7): the wound is the host's to count, so this only
        /// shows the trail of blood while the host says it bleeds, and never hurts the copy itself.
        /// </summary>
        public void ShowAsHost(bool bleeding)
        {
            _mirrored = true;
            _shownBleeding = bleeding;
            Model.Stop();
        }

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
            List(false);
        }

        private void List(bool bleeding)
        {
            if (bleeding == _listed)
            {
                return;
            }

            _listed = bleeding;
            if (bleeding)
            {
                Open.Add(this);
            }
            else
            {
                Open.Remove(this);
            }
        }

        private void Update()
        {
            if (health.IsDead)
            {
                Model.Stop();
                List(false);
                return;
            }

            List(IsBleeding);

            // Leave a trail of blood on the floor while the wound is open.
            if (IsBleeding && Time.time >= _nextDrop)
            {
                _nextDrop = Time.time + BloodDrips.Interval * Random.Range(0.7f, 1.3f);
                Vector2 offset = Random.insideUnitCircle * 0.25f;
                BloodDrips.Drop(transform.position + new Vector3(offset.x, 0f, offset.y));
            }

            if (_mirrored)
            {
                return;
            }

            float damage = Model.Tick(Time.deltaTime);
            if (damage > 0f)
            {
                health.NoteCause("bleeding");
                health.Model.ApplyDamage(damage);
            }
        }

        /// <summary>Treats the wound. Returns true if it was bleeding.</summary>
        public bool Stop() => Model.Stop();

        private void OnDamageTaken(DamageInfo info)
        {
            if (_mirrored)
            {
                return;
            }

            Model.OnHit(info, Random.value);
        }
    }
}
