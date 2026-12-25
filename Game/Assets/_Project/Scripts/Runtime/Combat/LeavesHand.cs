using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Draws something thrown leaving the hand that threw it. It flies from in front of the eyes, where a throw is aimed from;
    /// for the first moment its shape is drawn on the way from the hand to there. What it hits is not changed.
    /// </summary>
    public sealed class LeavesHand : MonoBehaviour
    {
        private const float Held = 0.025f, Free = 0.16f;

        private Transform _hand;
        private Vector3 _at;
        private Quaternion _turned;
        private Vector3 _size;
        private Vector3 _own;
        private float _age;

        /// <param name="thrown">Its shape is its first child, the same one that was in the hand.</param>
        public static void From(Component thrown, GameObject thrower)
        {
            PlayerFigure figure = thrower != null ? thrower.GetComponentInChildren<PlayerFigure>() : null;
            Transform hand = figure != null ? figure.LeftHolds(out Transform shape) : shape = null;
            if (thrown == null || hand == null || thrown.transform.childCount == 0)
            {
                return;
            }

            var leaves = thrown.transform.GetChild(0).gameObject.AddComponent<LeavesHand>();
            (leaves._hand, leaves._at, leaves._turned) = (hand, hand.InverseTransformPoint(shape.position), Quaternion.Inverse(hand.rotation) * shape.rotation);
            (leaves._own, leaves._size) = (leaves.transform.localScale, shape.lossyScale);
            leaves.LateUpdate();
        }

        private void LateUpdate()
        {
            _age += Time.deltaTime;
            float gone = _hand == null ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Held, Free, _age));
            Transform path = transform.parent;
            if (gone >= 1f)
            {
                transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                transform.localScale = _own;
                Destroy(this);
                return;
            }

            // As big as it was in the hand, and then as big as it is.
            Vector3 held = new Vector3(_size.x / path.lossyScale.x, _size.y / path.lossyScale.y, _size.z / path.lossyScale.z);
            transform.localScale = Vector3.Lerp(held, _own, gone);
            transform.SetPositionAndRotation(Vector3.Lerp(_hand.TransformPoint(_at), path.position, gone), Quaternion.Slerp(_hand.rotation * _turned, path.rotation, gone));
        }
    }
}
