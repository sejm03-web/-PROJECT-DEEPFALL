using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Where one of the player's own hands is in view, in world space (0.6.11).</summary>
    public struct HandHold
    {
        /// <summary>The middle of the closed hand.</summary>
        public Vector3 Place;
        /// <summary>The way the thumb points: along whatever is gripped.</summary>
        public Vector3 Thumb;
        /// <summary>The way the fingers point, as strongly as it is long (0 to 1). The arm's own line has the rest of the say.</summary>
        public Vector3 Along;
        /// <summary>0 open to 1 closed.</summary>
        public float Fist;
        /// <summary>0 holding something to 1 free. A free hand turns no faster than a wrist does; one on a weapon goes with it.</summary>
        public float Loose;

        public static HandHold Lerp(in HandHold a, in HandHold b, float t) => new HandHold
        {
            Place = Vector3.Lerp(a.Place, b.Place, t),
            Thumb = Vector3.Slerp(a.Thumb.normalized, b.Thumb.normalized, t),
            Along = Vector3.Lerp(a.Along, b.Along, t),
            Fist = Mathf.Lerp(a.Fist, b.Fist, t),
            Loose = Mathf.Lerp(a.Loose, b.Loose, t),
        };
    }
}
