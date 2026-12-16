using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Where a rigged monster's eye sockets are, measured from its skull when its prefab is built (0.6.0), and how tall it stands (0.6.1), so glowing
    /// eyes can sit in them. Positions are relative to the head bone, so they follow the head as it moves.
    /// </summary>
    public sealed class MonsterEyes : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Vector3 left;
        [SerializeField] private Vector3 right;
        [SerializeField] private float size = 0.03f;
        [SerializeField] private float height = 1.8f;

        public Transform Head => head;
        public Vector3 Left => left;
        public Vector3 Right => right;
        public float Size => size;

        /// <summary>How tall the model stands at rest, in metres, so it can be sized to the enemy it becomes.</summary>
        public float Height => height;

        /// <summary>Records how tall the model stands at rest.</summary>
        public void SetHeight(float metres) => height = metres;

        /// <summary>Records the sockets, given in world space while the model is at rest.</summary>
        public void Set(Transform headBone, Vector3 leftWorld, Vector3 rightWorld, float eyeSize)
        {
            head = headBone;
            left = headBone.InverseTransformPoint(leftWorld);
            right = headBone.InverseTransformPoint(rightWorld);
            size = eyeSize;
        }
    }
}
