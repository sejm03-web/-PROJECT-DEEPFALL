using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A thrown knife, axe, javelin or spear, or a piece of junk such as a rock or bottle, in flight. It strikes the
    /// first thing it hits: a weapon then drops where it landed to be picked up again; junk breaks with a noise that
    /// draws enemies to look.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ThrownWeapon : MonoBehaviour
    {
        private ThrowableDefinition _definition;
        private GameObject _thrower;
        private Material _material;
        private float _age;
        private bool _done;
        private bool _copy;
        private bool _nothingLeft;

        /// <summary>While sparring (0.11.7) a thrown weapon is given back afterwards, so none is left lying to pick up.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static System.Func<bool> NothingLeft;

        /// <summary>Throws it. A copy shows another player's throw: it hurts nothing and leaves nothing to pick up.</summary>
        public static ThrownWeapon Throw(ThrowableDefinition definition, GameObject thrower, Vector3 position, Vector3 velocity, Collider[] ignore, Material material, bool copy = false)
        {
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shape.name = definition.displayName;
            shape.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity.sqrMagnitude > 0.01f ? velocity : Vector3.forward));
            shape.transform.localScale = definition.size;
            var renderer = shape.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", definition.colour);
            block.SetColor("_EmissionColor", Color.black);
            renderer.SetPropertyBlock(block);

            Collider own = shape.GetComponent<Collider>();
            if (Deepfall.World.ItemModel.Put(shape, Deepfall.World.ItemModel.Prefix + definition.name, Deepfall.World.ItemModel.Held, out _))
            {
                ((BoxCollider)own).size = definition.size;
            }

            foreach (Collider other in ignore)
            {
                if (other != null)
                {
                    Physics.IgnoreCollision(own, other);
                }
            }

            var body = shape.AddComponent<Rigidbody>();
            body.mass = 0.6f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = velocity;
            // Long weapons fly point first; short ones tumble.
            body.angularVelocity = definition.size.z > 0.6f ? Vector3.zero : shape.transform.right * 18f;

            var thrown = shape.AddComponent<ThrownWeapon>();
            thrown._definition = definition;
            thrown._thrower = thrower;
            thrown._material = material;
            thrown._copy = copy;
            thrown._nothingLeft = NothingLeft != null && NothingLeft();
            return thrown;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _definition.maxFlightTime)
            {
                Land(transform.position, null);
            }
        }

        private void FixedUpdate()
        {
            // Point a long weapon along its flight.
            var body = GetComponent<Rigidbody>();
            if (!_done && _definition.size.z > 0.6f && body.linearVelocity.sqrMagnitude > 1f)
            {
                body.MoveRotation(Quaternion.LookRotation(body.linearVelocity));
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_done)
            {
                return;
            }

            GreatBell bell = collision.collider.GetComponentInParent<GreatBell>();
            if (bell != null)
            {
                bell.Strike();
            }

            Vector3 point = collision.GetContact(0).point;
            var target = collision.collider.GetComponentInParent<IDamageable>();
            if (target != null && _definition.impactDamage > 0f)
            {
                Vector3 direction = GetComponent<Rigidbody>().linearVelocity;
                direction.y = 0f;
                direction = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
                if (!_copy && !target.IsDead)
                {
                    target.ApplyDamage(new DamageInfo(_definition.impactDamage * (Deepfall.Player.Players.IsPlayer(collision.gameObject) ? 1f : _definition.Power), _thrower, direction, point, _definition.impact));
                }
                GameAudio.PlayAt(SoundChoice.Hit(WeaponVisual.Club, false, Struck.Of(target)), point);
            }
            else
            {
                GameAudio.PlayAt(Sound.HitWall, point, 0.7f);
            }

            Land(point, target);
        }

        private void Land(Vector3 point, IDamageable hit)
        {
            if (_done)
            {
                return;
            }

            _done = true;
            if (_definition.kind == ThrowableKind.Junk)
            {
                GameAudio.PlayAt(Sound.Smash, point, 0.8f, 30f);
                if (_definition.noiseRadius > 0f)
                {
                    EnemyHearing.MakeNoise(point, _definition.noiseRadius);
                }

                Destroy(gameObject);
                return;
            }

            if (_definition.recover != null && !_copy && !_nothingLeft)
            {
                // Dropped just short of what it hit, so it can be picked up again.
                Vector3 drop = point - GetComponent<Rigidbody>().linearVelocity.normalized * 0.3f + Vector3.up * 0.2f;
                WorldItem recovered = WorldItem.Create(new ItemStack(_definition.recover, 1), drop, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), _material);
                Deepfall.Net.CoopHooks.ItemDropped?.Invoke(recovered);
            }

            Destroy(gameObject);
        }
    }
}
