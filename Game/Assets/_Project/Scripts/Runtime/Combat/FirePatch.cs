using Deepfall.Audio;
using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>A patch of burning oil: hurts everything standing in it, enemies and player alike, until it burns out.</summary>
    public sealed class FirePatch : MonoBehaviour
    {
        private const float TickInterval = 0.25f;
        private const float Height = 2f;

        private readonly Collider[] _overlaps = new Collider[32];
        private readonly HashSet<IDamageable> _burnt = new HashSet<IDamageable>();
        private float _radius;
        private float _duration;
        private float _damagePerSecond;
        private float _power = 1f;
        private float _age;
        private bool _copy;
        private AudioSource _crackle;
        private float _tick;
        private Light _light;
        private Transform _flames;

        public float Radius => _radius;
        public bool Burning => _age < _duration;

        public static FirePatch Create(ThrowableDefinition definition, Vector3 ground, Material material, bool copy = false)
        {
            var root = new GameObject("Fire");
            root.transform.position = ground;
            var fire = root.AddComponent<FirePatch>();
            fire.SetUp(definition, copy);

            // Placeholder flames: a glowing disc and a few flickering blocks.
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Flames";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(root.transform, false);
            disc.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            disc.transform.localScale = new Vector3(definition.fireRadius * 2f, 0.02f, definition.fireRadius * 2f);
            Paint(disc, material, new Color(1f, 0.45f, 0.1f), 3f);
            fire._flames = disc.transform;

            for (int i = 0; i < 6; i++)
            {
                GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(flame.GetComponent<Collider>());
                flame.transform.SetParent(disc.transform.parent, false);
                Vector2 spot = Random.insideUnitCircle * definition.fireRadius * 0.7f;
                flame.transform.localPosition = new Vector3(spot.x, 0.3f, spot.y);
                flame.transform.localScale = new Vector3(0.2f, 0.6f, 0.2f);
                flame.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                Paint(flame, material, new Color(1f, 0.6f, 0.15f), 4f);
                flame.AddComponent<Flicker>();
            }

            fire._light = new GameObject("FireLight").AddComponent<Light>();
            fire._light.transform.SetParent(root.transform, false);
            fire._light.transform.localPosition = Vector3.up * 0.8f;
            fire._light.type = LightType.Point;
            fire._light.range = definition.fireRadius * 4f;
            fire._light.intensity = 4f;
            fire._light.color = new Color(1f, 0.55f, 0.2f);
            fire._light.shadows = LightShadows.None;

            AudioClip crackle = GameAudio.ClipFor(Sound.HearthBurn);
            if (crackle != null)
            {
                fire._crackle = root.AddComponent<AudioSource>();
                fire._crackle.clip = crackle;
                fire._crackle.loop = true;
                fire._crackle.volume = 0.7f;
                GameAudio.ConfigureSpatial(fire._crackle, 20f);
                fire._crackle.Play();
            }

            return fire;
        }

        /// <summary>How big, how long and how hot; and whether another player lit it.</summary>
        public void SetUp(ThrowableDefinition definition, bool copy)
        {
            _copy = copy;
            _radius = definition.fireRadius;
            _duration = definition.fireDuration;
            _damagePerSecond = definition.damagePerSecond;
            _power = definition.Power;
        }

        private static void Paint(GameObject target, Material material, Color colour, float glow)
        {
            var renderer = target.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_EmissionColor", colour * glow);
            renderer.SetPropertyBlock(block);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            // Dies down over the last second.
            float strength = Mathf.Clamp01((_duration - _age) / 1f);
            _light.intensity = (3.5f + Mathf.PerlinNoise(Time.time * 8f, 0f) * 1.5f) * strength;
            if (_crackle != null)
            {
                _crackle.volume = 0.7f * strength;
            }

            transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, strength);

            _tick -= dt;
            if (_tick <= 0f)
            {
                _tick += TickInterval;
                Burn(_damagePerSecond * TickInterval);
            }
        }

        /// <summary>Damages each thing in the fire once.</summary>
        public void Burn(float amount)
        {
            Vector3 bottom = transform.position + Vector3.up * 0.1f;
            Vector3 top = transform.position + Vector3.up * Height;
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, _radius, _overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            _burnt.Clear();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target != null && Burns(_copy, _overlaps[i]) && _burnt.Add(target))
                {
                    DamageInfo burn = DamageInfo.Environmental(Deepfall.Player.Players.IsPlayer(_overlaps[i].gameObject) ? amount : amount * _power);
                    burn.Cause = "fire";
                    target.ApplyDamage(burn);
                }
            }
        }

        /// <summary>
        /// Another player's fire burns only enemies (the host counts those; elsewhere they shrug it off) and the
        /// player here. Doors and walls are left to the game of whoever lit it, or they would burn twice as fast.
        /// </summary>
        private static bool Burns(bool copy, Collider thing) =>
            !copy || thing.GetComponentInParent<Deepfall.Enemies.EnemyController>() != null || Deepfall.Player.Players.IsLocalPlayer(thing.gameObject);

        /// <summary>Makes a flame block sway and change height.</summary>
        private sealed class Flicker : MonoBehaviour
        {
            private float _seed;

            private void Awake() => _seed = Random.value * 100f;

            private void Update()
            {
                float noise = Mathf.PerlinNoise(_seed, Time.time * 6f);
                transform.localScale = new Vector3(0.2f, 0.3f + noise * 0.7f, 0.2f);
                transform.Rotate(0f, 90f * Time.deltaTime, 0f);
            }
        }
    }
}
