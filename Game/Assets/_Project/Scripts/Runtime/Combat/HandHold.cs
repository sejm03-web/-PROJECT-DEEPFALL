using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Where one of the player's own hands is in view, in world space (0.6.11).</summary>
    public struct HandHold
    {
        /// <summary>
        /// Where the palm is on a gun, from the gun's own middle: high on a pistol's grip, right behind the lock, or round the
        /// narrow of a long gun's stock. Either way the first finger comes straight to the trigger (0.15.1).
        /// </summary>
        public static Vector3 GunPalm(bool longGun) => longGun ? new Vector3(0f, -0.024f, -0.042f) : new Vector3(0f, -0.022f, -0.0435f);

        /// <summary>
        /// The way the fingers go on a gun: along the barrel, and firmly, so the first finger runs down the side to the
        /// trigger with no turn of the hand across the stock (0.15.1). The longer, the more the wrist gives way to it. As
        /// ArtSource/gunhold.py, which works out the arm behind it.
        /// </summary>
        public static Vector3 GunAlong(bool longGun) => longGun ? new Vector3(-0.34f, -0.91f, 2.18f) : new Vector3(-0.26f, -0.28f, 1.46f);

        /// <summary>Which way the thumb side of the hand faces on a gun: up the slope of the grip, so every finger is on wood.</summary>
        public static Vector3 GunThumb(bool longGun) => longGun ? new Vector3(0.03f, 0.92f, 0.39f) : new Vector3(0.08f, 0.98f, 0.2f);

        /// <summary>The other hand lies under the wood, palm up, its fingers going across and up the far side and only a little slantwise,
        /// as its forearm comes in from the side (0.16.2).</summary>
        public static Vector3 UnderAlong => new Vector3(0.74f, 0.13f, 0.66f);

        public static Vector3 UnderThumb => new Vector3(-0.67f, -0.08f, 0.74f);

        /// <summary>The middle of the closed hand.</summary>
        public Vector3 Place;
        /// <summary>The way the thumb points: along whatever is gripped.</summary>
        public Vector3 Thumb;
        /// <summary>The way the fingers point, as strongly as it is long (0 to 1). The arm's own line has the rest of the say.</summary>
        public Vector3 Along;
        /// <summary>0 open to 1 closed.</summary>
        public float Fist;

        /// <summary>How far the thumb of an idle hand hangs beside the fingers, not across them.</summary>
        public float ThumbSlack;
        /// <summary>0 holding something to 1 free. A free hand turns no faster than a wrist does; one on a weapon goes with it.</summary>
        public float Loose;
        /// <summary>1 when the first finger is on a trigger rather than round the grip (0.14.10).</summary>
        public float Trigger;
        /// <summary>1 when the hand is an empty fist, with the thumb across its fingers, rather than round a handle (0.15.1).</summary>
        public float Bare;
        /// <summary>1 when the hand is on the weapon it was fitted to, 0 when it is anywhere else (0.15.1).</summary>
        public float Fitted;
        /// <summary>
        /// 1 when the hand keeps its place on the handle and the arm goes with it, as it does through a blow; 0 when the hand
        /// turns on the handle to suit the arm (0.15.1).
        /// </summary>
        public float Locked;
        /// <summary>How far a locked handle lies slantwise across the palm, in degrees.</summary>
        public float Slant;
        /// <summary>How far round from hanging the elbow is, in degrees, as far as it is sure (0 to 1).</summary>
        public float Elbow;
        public float Sure;
        /// <summary>How far the shoulder is moved from where it hangs, as far as that is sure.</summary>
        public Vector3 Brace;
        /// <summary>Below 0 the last fingers ease off the handle; above 0 the first squeezes the trigger.</summary>
        public float Press;
        /// <summary>What it is closed on, when that isn't the weapon (0.15.2).</summary>
        public HeldThing Thing;
        /// <summary>How far the fingers are opened from what they were fitted to: coming to it, leaving it or sliding along it.</summary>
        public float Open;

        /// <summary>Something the thumb leaves its grip for, in the world, and how far it has gone to it: the cock of a pistol.</summary>
        public Vector3 ThumbAt;
        public float ThumbOut;

        /// <summary>Where the wrist is for this hold: the middle of the closed hand, back along the hand.</summary>
        public Vector3 Wrist
        {
            get
            {
                Vector3 thumb = Thumb.normalized;
                Vector3 fingers = Vector3.ProjectOnPlane(Along, thumb).normalized;
                return Place - (Quaternion.AngleAxis(Slant * Locked, Vector3.Cross(fingers, thumb)) * fingers) * 0.08f;
            }
        }

        public static HandHold Lerp(in HandHold a, in HandHold b, float t) => new HandHold
        {
            Place = Vector3.Lerp(a.Place, b.Place, t),
            Thumb = Vector3.Slerp(a.Thumb.normalized, b.Thumb.normalized, t),
            Along = Vector3.Lerp(a.Along, b.Along, t),
            Fist = Mathf.Lerp(a.Fist, b.Fist, t),
            ThumbSlack = Mathf.Lerp(a.ThumbSlack, b.ThumbSlack, t),
            Loose = Mathf.Lerp(a.Loose, b.Loose, t),
            Trigger = Mathf.Lerp(a.Trigger, b.Trigger, t),
            Bare = Mathf.Lerp(a.Bare, b.Bare, t),
            // From one thing to another it lets go of the first before it takes hold of the second.
            Thing = a.Thing == b.Thing || t < 0.5f ? a.Thing : b.Thing,
            Fitted = a.Thing == b.Thing ? Mathf.Lerp(a.Fitted, b.Fitted, t) : t < 0.5f ? a.Fitted * (1f - 2f * t) : b.Fitted * (2f * t - 1f),
            Open = Mathf.Lerp(a.Open, b.Open, t),
            Locked = Mathf.Lerp(a.Locked, b.Locked, t),
            Slant = Mathf.Lerp(a.Slant, b.Slant, a.Locked + b.Locked > 0f ? b.Locked * t / Mathf.Max(0.0001f, Mathf.Lerp(a.Locked, b.Locked, t)) : t),
            Elbow = Mathf.Lerp(a.Elbow, b.Elbow, a.Sure + b.Sure > 0f ? b.Sure * t / Mathf.Max(0.0001f, Mathf.Lerp(a.Sure, b.Sure, t)) : t),
            Sure = Mathf.Lerp(a.Sure, b.Sure, t),
            Brace = Vector3.Lerp(a.Brace, b.Brace, a.Sure + b.Sure > 0f ? b.Sure * t / Mathf.Max(0.0001f, Mathf.Lerp(a.Sure, b.Sure, t)) : t),
            Press = Mathf.Lerp(a.Press, b.Press, t),
            ThumbAt = a.ThumbOut > b.ThumbOut ? a.ThumbAt : b.ThumbAt,
            ThumbOut = Mathf.Lerp(a.ThumbOut, b.ThumbOut, t),
        };
    }
}
