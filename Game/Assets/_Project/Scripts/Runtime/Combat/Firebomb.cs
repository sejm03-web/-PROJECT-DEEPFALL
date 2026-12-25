using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>A thrown flask in flight. Breaks on the first thing it hits and leaves a patch of fire.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Firebomb : MonoBehaviour
    {
        private ThrowableDefinition _definition;
        private Material _material;
        private float _age;
        private bool _broken;
        private bool _copy;

        /// <summary>Creates a flask and throws it. The thrower's colliders are ignored. A copy shows another player's throw.</summary>
        public static Firebomb Throw(ThrowableDefinition definition, Vector3 position, Vector3 velocity, Collider[] ignore, Material material, bool copy = false)
        {
            GameObject flask = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flask.name = definition.displayName;
            flask.transform.position = position;
            flask.transform.localScale = Vector3.one * 0.16f;
            var renderer = flask.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", definition.colour);
            block.SetColor("_EmissionColor", definition.colour * 0.6f);
            renderer.SetPropertyBlock(block);

            Collider own = flask.GetComponent<Collider>();
            if (Deepfall.World.ItemModel.Put(flask, Deepfall.World.ItemModel.Prefix + definition.name, Quaternion.identity, out _))
            {
                ((SphereCollider)own).radius = 0.08f;
                FuseSparks fuse = FuseSparks.On(flask.transform.GetChild(0).gameObject);
                if (fuse != null)
                {
                    fuse.Light(burning: true);
                }
            }

            foreach (Collider other in ignore)
            {
                if (other != null)
                {
                    Physics.IgnoreCollision(own, other);
                }
            }

            var body = flask.AddComponent<Rigidbody>();
            body.mass = 0.5f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * 10f;

            var bomb = flask.AddComponent<Firebomb>();
            bomb._definition = definition;
            bomb._material = material;
            bomb._copy = copy;
            return bomb;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _definition.maxFlightTime)
            {
                Break(transform.position);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            Deepfall.Enemies.GreatBell bell = collision.collider.GetComponentInParent<Deepfall.Enemies.GreatBell>();
            if (bell != null)
            {
                bell.Strike();
            }

            Break(collision.GetContact(0).point);
        }

        private void Break(Vector3 point)
        {
            if (_broken)
            {
                return;
            }

            _broken = true;

            // The fire spreads over the floor beneath where it broke.
            Vector3 ground = point;
            if (Physics.Raycast(point + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                ground = hit.point;
            }

            GameAudio.PlayAt(Sound.Smash, ground);
            FirePatch.Create(_definition, ground, _material, _copy);
            Destroy(gameObject);
        }
    }
}
