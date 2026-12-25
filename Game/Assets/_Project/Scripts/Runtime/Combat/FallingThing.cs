using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Something small let go of: a cork, or an empty bottle. It falls, knocks once or twice on the floor beneath and lies there
    /// a while. Only to be looked at: nothing can touch it, and it isn't sent to anyone.
    /// </summary>
    public sealed class FallingThing : MonoBehaviour
    {
        private const float Life = 12f;

        private Vector3 _velocity;
        private Vector3 _axis;
        private float _spin;
        private float _floor;
        private float _size;
        private float _age;
        private bool _still;
        /// <summary>What is heard when it first meets the floor.</summary>
        private Deepfall.Audio.Sound? _knock;

        public static void Let(GameObject thing, Vector3 velocity, Vector3 axis, float spin, float size, Deepfall.Audio.Sound? knock = null)
        {
            thing.transform.SetParent(null, true);
            var falling = thing.AddComponent<FallingThing>();
            (falling._velocity, falling._axis, falling._spin, falling._size, falling._knock) = (velocity, axis.normalized, spin, size, knock);
            Vector3 at = thing.transform.position;
            // Where it will come down, near enough.
            Vector3 over = at + new Vector3(velocity.x, 0f, velocity.z) * 0.4f;
            falling._floor = Physics.Raycast(over, Vector3.down, out RaycastHit hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point.y : at.y - 6f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (_age > Life)
            {
                Destroy(gameObject);
                return;
            }

            if (_still)
            {
                return;
            }

            _velocity += Physics.gravity * dt;
            Vector3 at = transform.position + _velocity * dt;
            if (at.y <= _floor + _size && _velocity.y < 0f)
            {
                at.y = _floor + _size;
                if (_knock is Deepfall.Audio.Sound knock)
                {
                    Deepfall.Audio.GameAudio.PlayAt(knock, at, 1f, 10f);
                    _knock = null;
                }

                _still = _velocity.y > -0.8f;
                _velocity = new Vector3(_velocity.x * 0.5f, -_velocity.y * 0.24f, _velocity.z * 0.5f);
                _spin *= 0.35f;
            }

            transform.position = at;
            transform.rotation = Quaternion.AngleAxis(_spin * dt, _axis) * transform.rotation;
        }
    }
}
