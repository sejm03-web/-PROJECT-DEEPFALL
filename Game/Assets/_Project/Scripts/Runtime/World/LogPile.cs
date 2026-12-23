using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Interaction;
using Deepfall.Net;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// A pile of dry logs left in a corner of the dungeon. Light it and, while it burns, standing by it slowly restores
    /// a little health and stops bleeding; then it burns down to ash and is spent. Lighting it is loud, and the fire
    /// shows: enemies nearby come to look. In co-op it burns for everyone, and what it has to give is shared (0.8.9).
    /// </summary>
    public sealed class LogPile : MonoBehaviour, IInteractable
    {
        /// <summary>Health a second while you stand by the fire.</summary>
        public const float HealPerSecond = 4f;
        /// <summary>The most it can restore in all, to everyone together, before it burns out.</summary>
        public const float TotalHealing = 30f;

        /// <summary>How often a game tells the others how much its player has used.</summary>
        private const float ReportEvery = 0.4f;
        /// <summary>A joined player's fire waits this long for the host's word before going out by itself.</summary>
        private const float FollowerGrace = 3f;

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
        private float _unreported;
        private float _reportIn;
        private float _nextFlame;

        public bool IsBurning => _stage == Stage.Burning;
        public bool IsSpent => _stage == Stage.Ash;

        /// <summary>Health restored so far, to everyone together.</summary>
        public float Healed => _healed;

        /// <summary>In a joined player's game: the host says when it is spent.</summary>
        public bool Follower { get; set; }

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

            LightAsOthersDid();
            CoopHooks.PileLit?.Invoke(this);
        }

        /// <summary>Lights it without telling anyone: a friend lit it in their game.</summary>
        public void LightAsOthersDid()
        {
            if (_stage != Stage.Unlit)
            {
                return;
            }

            _stage = Stage.Burning;
            flames.SetActive(true);
            glow.enabled = true;
            GameAudio.PlayAt(Sound.VentBurst, transform.position, 0.4f);
            FireSound.Burn(flames, transform.position + Vector3.up * 0.4f, Sound.HearthBurn, 0.5f, 9f);
            Deepfall.Enemies.EnemyHearing.MakeNoise(transform.position, noiseRadius);
        }

        /// <summary>Another player was warmed by it: that much less is left.</summary>
        public void OthersWarmed(float amount) => _healed += Mathf.Max(0f, amount);

        private void Update()
        {
            if (_stage != Stage.Burning)
            {
                return;
            }

            _burned += Time.deltaTime;
            float strength = Mathf.Clamp01(1.2f - _burned / burnTime);
            glow.intensity = 1.8f * (0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 4f, 0.3f)) * strength;
            Blaze(strength);
            Warm(Time.deltaTime);
            if (_burned >= burnTime + (Follower ? FollowerGrace : 0f) || !Follower && _healed >= TotalHealing)
            {
                BurnOut();
                CoopHooks.PileSpent?.Invoke(this);
            }
        }

        /// <summary>Tongues of flame licking up between the logs.</summary>
        private void Blaze(float strength)
        {
            if (Time.time < _nextFlame)
            {
                return;
            }

            _nextFlame = Time.time + Mathf.Lerp(0.12f, 0.045f, strength);
            Vector3 from = transform.TransformPoint(new Vector3(Random.Range(-0.24f, 0.24f), 0.22f, Random.Range(-0.24f, 0.24f)));
            bool smoke = Random.value < 0.1f;
            Color colour = smoke ? new Color(0.2f, 0.18f, 0.17f, 0.35f) : Color.Lerp(new Color(1f, 0.32f, 0.06f, 0.85f), new Color(1f, 0.74f, 0.28f, 0.9f), Random.value);
            SoftPuff.Make(smoke ? "Smoke" : "Flame", from, 0.24f, colour, smoke ? 0f : 2.2f)
                .Drift(Vector3.up * Random.Range(0.9f, 1.7f) * (0.6f + 0.4f * strength), smoke ? 0.2f : 0.36f, smoke ? 0.6f : 0.1f, Random.Range(0.4f, 0.75f));
        }

        /// <summary>Each game warms the player at its own screen, and tells the others what that used up.</summary>
        private void Warm(float dt)
        {
            float left = Mathf.Max(0f, TotalHealing - _healed);
            float restored = left > 0f ? Deepfall.Player.Warmth.Tend(transform.position, radius, Mathf.Min(HealPerSecond * dt, left)) : 0f;
            _healed += restored;
            _unreported += restored;
            _reportIn -= dt;
            if (_unreported > 0f && _reportIn <= 0f)
            {
                CoopHooks.PileWarmed?.Invoke(this, _unreported);
                _unreported = 0f;
                _reportIn = ReportEvery;
            }
        }

        /// <summary>Falls to ash.</summary>
        public void BurnOut()
        {
            if (_stage == Stage.Ash)
            {
                return;
            }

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
