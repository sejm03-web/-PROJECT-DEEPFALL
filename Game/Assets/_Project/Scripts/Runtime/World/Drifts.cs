using UnityEngine;

namespace Deepfall.World
{
    /// <summary>Turns slowly about its own middle and rises and sinks a little: dust hanging in the light (0.18.7).</summary>
    public sealed class Drifts : MonoBehaviour
    {
        [SerializeField] private float turn = 2f;
        [SerializeField] private float rise = 0.3f;

        private Vector3 _from;

        public void Configure(float degreesASecond, float height)
        {
            turn = degreesASecond;
            rise = height;
        }

        private void Awake() => _from = transform.localPosition;

        private void Update() => transform.SetLocalPositionAndRotation(_from + Vector3.up * (Mathf.Sin(Time.time * 0.23f + turn) * rise), Quaternion.Euler(0f, Time.time * turn, 0f));
    }
}
