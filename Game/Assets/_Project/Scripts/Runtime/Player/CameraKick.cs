using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// Short camera jolts (landing a hit, being hit, blocking) that spring back to rest.
    /// Sits on its own transform between the look pivot and the camera, so it never fights mouse look.
    /// </summary>
    public sealed class CameraKick : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float returnSpeed = 14f;
        [SerializeField, Min(0f)] private float maxDegrees = 8f;

        private Vector3 _offset;

        /// <summary>The body's motion on top (see <see cref="ViewMotion"/>): the view shifted, in metres.</summary>
        public Vector3 Shift { get; set; }

        /// <summary>The body's motion on top: the view tilted sideways, in degrees.</summary>
        public float Roll { get; set; }

        /// <param name="degrees">x tilts up (-) or down (+), y turns left (-) or right (+), z rolls.</param>
        public void Kick(Vector3 degrees)
        {
            _offset = Vector3.ClampMagnitude(_offset + degrees, maxDegrees);
        }

        private void LateUpdate()
        {
            // Unscaled, so the jolt still plays out during hit-stop.
            float t = 1f - Mathf.Exp(-returnSpeed * Time.unscaledDeltaTime);
            _offset = Vector3.Lerp(_offset, Vector3.zero, t);
            transform.localRotation = Quaternion.Euler(_offset + new Vector3(0f, 0f, Roll));
            transform.localPosition = Shift;
        }
    }
}
