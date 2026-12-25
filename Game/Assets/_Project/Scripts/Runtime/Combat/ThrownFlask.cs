using Deepfall.Audio;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A smoke bomb, powder grenade or flask of holy water in flight (0.7.3). Glass bursts on the first thing it hits;
    /// a grenade bounces and rolls until its fuse runs out. A copy shows another player's throw: it only flies, and the
    /// burst comes from the thrower's game, so it is in the same place for everyone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ThrownFlask : MonoBehaviour
    {
        private ThrowableDefinition _definition;
        private GameObject _thrower;
        private Material _material;
        private Light _spark;
        private float _age;
        private bool _burst;
        private bool _copy;

        public static ThrownFlask Throw(ThrowableDefinition definition, GameObject thrower, Vector3 position, Vector3 velocity, Collider[] ignore, Material material, bool copy = false)
        {
            GameObject shape = ShotEffects.Shape(PrimitiveType.Sphere, definition.displayName, definition.colour, material, 0f, true);
            shape.transform.position = position;
            shape.transform.localScale = Vector3.one * 0.16f;
            var own = shape.GetComponent<SphereCollider>();
            if (ItemModel.Put(shape, ItemModel.Prefix + definition.name, Quaternion.identity, out _))
            {
                own.radius = 0.08f;
            }

            if (definition.fuse > 0f)
            {
                own.material = new PhysicsMaterial("Iron") { bounciness = 0.35f, dynamicFriction = 0.7f, staticFriction = 0.7f };
            }

            foreach (Collider other in ignore)
            {
                if (other != null)
                {
                    Physics.IgnoreCollision(own, other);
                }
            }

            var body = shape.AddComponent<Rigidbody>();
            body.mass = definition.fuse > 0f ? 1.2f : 0.5f;
            body.angularDamping = definition.fuse > 0f ? 2.5f : 0.05f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 10f;

            var flask = shape.AddComponent<ThrownFlask>();
            flask._definition = definition;
            flask._thrower = thrower;
            flask._material = material;
            flask._copy = copy;
            if (definition.fuse > 0f)
            {
                flask.LightFuse();
                FuseSparks fuse = shape.transform.childCount > 0 ? FuseSparks.On(shape.transform.GetChild(0).gameObject) : null;
                if (fuse != null)
                {
                    // It has a light and a hiss of its own, which say how long is left.
                    fuse.Light(false, false, true);
                }
            }

            return flask;
        }

        private void LightFuse()
        {
            _spark = new GameObject("Fuse").AddComponent<Light>();
            _spark.transform.SetParent(transform, false);
            _spark.type = LightType.Point;
            _spark.range = 3f;
            _spark.intensity = 0f;
            _spark.color = new Color(1f, 0.65f, 0.3f);
            _spark.shadows = LightShadows.None;
            AudioClip hiss = GameAudio.ClipFor(Sound.FuseHiss);
            if (hiss != null)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.clip = hiss;
                source.loop = true;
                source.volume = 0.8f;
                GameAudio.ConfigureSpatial(source, 18f);
                source.Play();
            }
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_spark != null)
            {
                // Spits faster as it burns down, so you can judge the time left.
                float left = 1f - Mathf.Clamp01(_age / _definition.fuse);
                _spark.intensity = Mathf.PerlinNoise(_age * Mathf.Lerp(40f, 14f, left), 0f) * Mathf.Lerp(7f, 3f, left);
                // Faint while it is still by the hand that threw it.
                _spark.intensity *= Mathf.InverseLerp(0.05f, 0.25f, _age);
            }

            if (_age >= (_definition.fuse > 0f ? _definition.fuse : _definition.maxFlightTime))
            {
                Burst(transform.position);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_definition.fuse > 0f)
            {
                if (collision.relativeVelocity.sqrMagnitude > 4f)
                {
                    GameAudio.PlayAt(Sound.HitWall, transform.position, 0.5f);
                }

                return;
            }

            Deepfall.Enemies.GreatBell bell = collision.collider.GetComponentInParent<Deepfall.Enemies.GreatBell>();
            if (bell != null)
            {
                bell.Strike();
            }

            // Just short of what it hit, so the burst is never on the far side of a wall.
            ContactPoint contact = collision.GetContact(0);
            Burst(contact.point + contact.normal * 0.1f);
        }

        private void Burst(Vector3 point)
        {
            if (_burst)
            {
                return;
            }

            _burst = true;
            if (!_copy)
            {
                FlaskBurst.At(_definition, _thrower, point, _material);
                Deepfall.Net.CoopHooks.FlaskBurst?.Invoke(_definition, point);
            }

            Destroy(gameObject);
        }
    }
}
