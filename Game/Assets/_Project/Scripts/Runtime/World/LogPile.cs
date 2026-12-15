using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// A pile of dry logs left in a corner of the dungeon. Light it and, while it burns, standing by it slowly restores
    /// a little health and stops bleeding; then it burns down to ash and is spent. Lighting it is loud, and the fire
    /// shows: enemies nearby come to look.
    /// </summary>
    public sealed class LogPile : MonoBehaviour, IInteractable
    {
        /// <summary>Health a second while you stand by the fire.</summary>
        public const float HealPerSecond = 4f;
        /// <summary>The most it can restore in all, before it burns out.</summary>
        public const float TotalHealing = 30f;

        [SerializeField, Min(1f)] private float burnTime = 25f;
        [SerializeField, Min(0.5f)] private float radius = 2.2f;
        [SerializeField, Min(0f)] private float noiseRadius = 10f;
        [SerializeField] private GameObject flames;
        [SerializeField] private Light glow;
        [SerializeField] private Renderer[] logs = new Renderer[0];
        [SerializeField] private Material ash;

        private enum Stage
        {
            Unlit,
            Burning,
            Ash,
        }

        private Stage _stage;
        private float _burned;
        private float _healed;

        public bool IsSpent => _stage == Stage.Ash;

        private void Awake()
        {
            flames.SetActive(false);
            glow.enabled = false;
        }

        public string GetPrompt(PlayerInteractor interactor) => _stage == Stage.Unlit ? "Light the log pile" : null;

        public bool CanInteract(PlayerInteractor interactor) => _stage == Stage.Unlit;

        public void Interact(PlayerInteractor interactor)
        {
            if (_stage != Stage.Unlit)
            {
                return;
            }

            _stage = Stage.Burning;
            flames.SetActive(true);
            glow.enabled = true;
            GameAudio.PlayAt(Sound.Smash, transform.position, 0.4f);
            Deepfall.Enemies.EnemyHearing.MakeNoise(transform.position, noiseRadius);
        }

        private void Update()
        {
            if (_stage != Stage.Burning)
            {
                return;
            }

            _burned += Time.deltaTime;
            glow.intensity = 1.6f * (0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 4f, 0.3f)) * Mathf.Clamp01(1.2f - _burned / burnTime);
            Warm(Time.deltaTime);
            if (_burned >= burnTime || _healed >= TotalHealing)
            {
                BurnOut();
            }
        }

        private void Warm(float dt)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                return;
            }

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius)
            {
                return;
            }

            var bleeding = player.GetComponentInChildren<Bleeding>();
            if (bleeding != null && bleeding.IsBleeding)
            {
                bleeding.Stop();
            }

            var health = player.GetComponentInChildren<Health>();
            if (health != null && !health.IsDead)
            {
                _healed += health.Heal(Mathf.Min(HealPerSecond * dt, TotalHealing - _healed));
            }
        }

        private void BurnOut()
        {
            _stage = Stage.Ash;
            flames.SetActive(false);
            glow.enabled = false;
            foreach (Renderer log in logs)
            {
                if (log != null)
                {
                    log.sharedMaterial = ash;
                    log.transform.localScale = Vector3.Scale(log.transform.localScale, new Vector3(1f, 0.4f, 1f));
                }
            }
        }
    }
}
