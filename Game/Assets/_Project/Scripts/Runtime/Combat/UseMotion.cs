using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Where things are, in the world, for a hand using something.</summary>
    public struct UsePlace
    {
        public Vector3 Eyes;
        /// <summary>The way the player faces.</summary>
        public Quaternion Turn;
        /// <summary>The other forearm.</summary>
        public Vector3 Elbow;
        public Vector3 Wrist;
        public Vector3 WeaponAt;
        public Quaternion WeaponTurn;
        public bool Armed;
        /// <summary>The weapon is held across the view, its tip to the left.</summary>
        public bool Across;
        public bool Gun;
        /// <summary>A dagger or a pistol, with less to stroke.</summary>
        public bool Short;
    }

    /// <summary>
    /// Drinking, bandaging and mending with the left hand (0.15.2), the same for the player's own arms and for friends'. The
    /// hand goes down for the thing, does its work and puts it away. Only looks: what was used has already worked.
    /// </summary>
    public static class UseMotion
    {
        private const float Taken = 0.1f, There = 0.29f, Done = 0.58f, Away = 0.81f, Back = 0.93f;

        /// <summary>
        /// Where the motion is for something that takes longer than a moment (0.17.13): it is fetched and put away at the
        /// usual pace, and the work between goes back and forth for as long as it lasts.
        /// </summary>
        public static float At(float t, float seconds)
        {
            const float usual = Deepfall.Player.FigureReader.UseTime;
            if (seconds <= usual + 0.05f)
            {
                return t;
            }

            float gone = Mathf.Clamp01(t) * seconds, left = seconds - gone;
            float before = There * usual, after = (1f - Done) * usual;
            if (gone <= before)
            {
                return gone / usual;
            }

            if (left <= after)
            {
                return 1f - left / usual;
            }

            float middle = seconds - before - after;
            // An odd number of passes, so that it ends where the putting away begins.
            int passes = Mathf.Max(0, Mathf.RoundToInt((middle / 0.62f - 1f) * 0.5f)) * 2 + 1;
            return Mathf.Lerp(There, Done, Mathf.PingPong((gone - before) / middle * passes, 1f));
        }

        /// <summary>Whether the thing is in the hand, <paramref name="t"/> (0 to 1) of the way through.</summary>
        public static bool InHand(float t) => t > Taken * 0.85f && t < Away;

        /// <summary>The other arm is held out for it, and the weapon put down meanwhile.</summary>
        public static bool TakesBoth(ItemUse use) => use == ItemUse.Wind || use == ItemUse.Press;

        /// <summary>How far each hand has left what it was doing.</summary>
        public static float Sure(float t) => Between(t, 0f, Taken, Away, Back);

        public static float ArmSure(float t) => Between(t, 0.04f, 0.24f, Done + 0.04f, Back);

        /// <summary>The player's own right arm, held across the view to be seen to.</summary>
        public static HandHold Arm(in UsePlace p) => new HandHold
        {
            Place = p.Eyes + p.Turn * new Vector3(0f, -0.085f, 0.46f),
            Thumb = p.Turn * new Vector3(0.1f, 0.85f, -0.5f),
            Fist = 0.5f,
        };

        public static HandHold Left(ItemUse use, float t, in UsePlace p)
        {
            var belt = new HandHold
            {
                Place = p.Eyes + p.Turn * new Vector3(-0.24f, -0.52f, 0.2f),
                Thumb = p.Turn * new Vector3(0.2f, 0.95f, 0.1f),
                Along = p.Turn * new Vector3(0.3f, -0.1f, 0.9f),
            };
            float work = Mathf.InverseLerp(There, Done, t);
            HandHold busy = use == ItemUse.Drink ? Drink(t, p)
                : use == ItemUse.Stroke && p.Armed ? Stroke(work, p)
                : use == ItemUse.Wind ? Wind(work, p)
                : Press(work, p);
            HandHold hold = HandHold.Lerp(belt, busy, Between(t, Taken, There, Done, Away));
            bool inHand = InHand(t);
            hold.Thing = inHand ? HeldThing.Item : HeldThing.None;
            hold.Fitted = inHand ? 1f : 0f;
            hold.Fist = inHand ? 1f : 0.5f;
            return hold;
        }

        /// <summary>Up to the lips, and tipped right back.</summary>
        private static HandHold Drink(float t, in UsePlace p)
        {
            float tip = Between(t, 0.2f, 0.37f, 0.51f, 0.7f);
            float swallow = Mathf.Sin(Mathf.InverseLerp(0.33f, 0.55f, t) * Mathf.PI * 3f) * 0.006f;
            Vector3 thumb = Vector3.Slerp(new Vector3(0.12f, 0.98f, -0.15f).normalized, new Vector3(0.25f, -0.2f, -0.95f).normalized, tip);
            var lips = new Vector3(0.005f, -0.105f + swallow, 0.085f);
            return new HandHold
            {
                Place = p.Eyes + p.Turn * (Vector3.Lerp(new Vector3(-0.06f, -0.13f, 0.37f), lips - thumb * 0.105f, tip)),
                Thumb = p.Turn * thumb,
                Along = p.Turn * Vector3.Lerp(new Vector3(0.8f, 0.05f, 1.1f), new Vector3(1.1f, 0.75f, 0.15f), tip),
            };
        }

        /// <summary>The forearm's line from the elbow, which way is up off it, and which way the fingers go over it.</summary>
        private static void Forearm(in UsePlace p, out Vector3 along, out Vector3 off, out Vector3 over)
        {
            along = (p.Wrist - p.Elbow).normalized;
            off = Vector3.ProjectOnPlane(p.Turn * new Vector3(-0.15f, 0.85f, -0.55f), along).normalized;
            over = Vector3.Cross(along, off);
            over = Vector3.Dot(over, p.Turn * new Vector3(0.3f, 0f, 1f)) < 0f ? -over : over;
        }

        /// <summary>Once round the forearm, from the wrist towards the elbow, as fast as a hand comfortably goes.</summary>
        private static HandHold Wind(float work, in UsePlace p)
        {
            Forearm(p, out Vector3 along, out Vector3 off, out Vector3 over);
            float round = Mathf.SmoothStep(0f, 1f, work) * Mathf.PI * 2f;
            Vector3 way = off * Mathf.Cos(round) + over * Mathf.Sin(round);
            Vector3 middle = p.Wrist - along * Mathf.Lerp(0.035f, 0.1f, work);
            // The hand rocks with the roll, as far as a wrist will, and is never turned right over.
            float rock = Mathf.Sin(round) * 34f;
            Quaternion lean = Quaternion.AngleAxis(rock, Vector3.Cross(off, over));
            return new HandHold { Place = middle + way * 0.078f + off * 0.012f, Thumb = Vector3.Cross(off, over), Along = lean * over * 1.3f };
        }

        /// <summary>Held down on the forearm, and pressed twice.</summary>
        private static HandHold Press(float work, in UsePlace p)
        {
            Forearm(p, out Vector3 along, out Vector3 off, out Vector3 over);
            float press = Mathf.Abs(Mathf.Sin(work * Mathf.PI * 2f));
            Vector3 place = p.Wrist - along * 0.075f + off * (0.074f - 0.012f * press);
            return new HandHold { Place = place, Thumb = Vector3.Cross(off, over), Along = (over - off * 0.25f) * 1.4f };
        }

        /// <summary>Up and down the blade or the barrel.</summary>
        private static HandHold Stroke(float work, in UsePlace p)
        {
            float along = p.Short ? 0.2f - 0.06f * Mathf.Cos(work * Mathf.PI * 4f) : 0.34f - 0.1f * Mathf.Cos(work * Mathf.PI * 3f);
            // Down onto the flat of it when it lies across; from the left when it stands up; from above on a level barrel.
            Vector3 side = p.Across ? new Vector3(1f, 0f, 0f) : p.Gun ? new Vector3(0f, 1f, 0f) : new Vector3(-1f, 0f, 0f);
            Vector3 fingers = !p.Across && p.Gun ? new Vector3(1.2f, 0f, -0.2f) : p.Across ? new Vector3(0f, -1.2f, -0.45f) : new Vector3(0f, -1.2f, 0.3f);
            Vector3 thumb = p.Across ? new Vector3(0f, 0.35f, -1f) : p.Gun ? new Vector3(0f, 0f, -1f) : new Vector3(0f, 0.25f, 1f);
            return new HandHold
            {
                Place = p.WeaponAt + p.WeaponTurn * (side * (p.Gun ? 0.032f : 0.022f) + new Vector3(0f, 0f, along)),
                Thumb = p.WeaponTurn * thumb,
                Along = p.WeaponTurn * fingers,
            };
        }

        private static float Between(float t, float from, float full, float leave, float gone) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, full, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(leave, gone, t)));
    }
}
