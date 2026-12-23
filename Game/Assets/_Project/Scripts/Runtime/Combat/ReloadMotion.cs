using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>What the hands do in a step of a reload.</summary>
    public enum ReloadAction
    {
        Cock,
        Prime,
        Powder,
        Ram,
        ReturnRod,
        PowderAndRam,
        PrimeAndCock,
    }

    /// <summary>What the working hand is holding.</summary>
    public enum ReloadProp
    {
        None,
        Flask,
        Ball,
        Rod,
    }

    /// <summary>One moment of a reload. Places are from the gun's grip: z along the barrel, y up from it.</summary>
    public struct ReloadFrame
    {
        public Vector3 Hand;
        /// <summary>0 at the belt to 1 at the gun.</summary>
        public float AtGun;
        public ReloadProp Prop;
        /// <summary>0 to 1: the flask tipped over to pour.</summary>
        public float Pour;
        public bool RodShown;
        /// <summary>The end of the ramrod nearest the grip. The rod runs along the barrel from there.</summary>
        public Vector3 Rod;
    }

    /// <summary>
    /// How a flintlock is loaded, by eye (0.6.11). The pistol is held in the right hand and loaded with the left; the
    /// musket is stood up in the left hand and loaded with the right. Only looks: the reload's timing is its stages'.
    /// </summary>
    public static class ReloadMotion
    {
        /// <summary>Where the flint and pan are: just ahead of the grip, further on a long gun.</summary>
        public static Vector3 LockAt(Vector3 muzzle) => new Vector3(0.02f, 0.06f, muzzle.z > 0.6f ? 0.17f : 0.03f);

        /// <summary>The ramrod's length for a barrel ending at <paramref name="muzzle"/>.</summary>
        public static float RodLength(Vector3 muzzle) => Mathf.Max(0.15f, muzzle.z * 0.88f);

        /// <summary>How the gun is held for a step: stood up to work at the muzzle, or level across the body for the lock.</summary>
        public static WeaponPose GunPose(ReloadAction action, float t, WeaponVisual gun)
        {
            bool longGun = gun.IsLongGun();
            float knock = 0f;
            if (Upright(action))
            {
                if (action == ReloadAction.Ram || (action == ReloadAction.PowderAndRam && t > 0.6f))
                {
                    knock = Mathf.Sin(t * 45f) * 0.005f;
                }

                return longGun
                    ? new WeaponPose(-6f, -74f, 0f, 0.2f, new Vector3(-0.09f, -1.16f + (WeaponVisual.Musket.BarrelEnd() - gun.BarrelEnd()) * 0.96f + knock, 0.25f), gun.BarrelEnd() * 0.81f)
                    : new WeaponPose(-14f, -60f, 0f, 0.2f, new Vector3(-0.08f, -0.32f + knock, 0.2f), 0f);
            }

            float cock = action == ReloadAction.Cock ? Peak(t, 0.4f, 0.55f, 0.7f) : action == ReloadAction.PrimeAndCock ? Peak(t, 0.78f, 0.86f, 0.95f) : 0f;
            return longGun
                ? new WeaponPose(-38f, -12f + cock * 5f, 12f, 0.14f, new Vector3(0.02f, 0.01f, 0.25f), 0.42f)
                : new WeaponPose(-34f, -16f + cock * 7f, 14f, 0.18f, new Vector3(-0.02f, -0.06f, 0.3f), 0f);
        }

        /// <summary>Whether the gun is stood up for a step.</summary>
        public static bool Upright(ReloadAction action) =>
            action == ReloadAction.Powder || action == ReloadAction.Ram || action == ReloadAction.ReturnRod || action == ReloadAction.PowderAndRam;

        /// <summary>
        /// How loading changes on the move (0.6.12). Standing, a musket's butt rests on the floor; walking, it is picked up,
        /// hugged in and leant the way the player goes. Held level, the muzzle swings that way instead. Going forward tips
        /// the gun back to the chest; going back lets it lead. Gives metres, and degrees about the gun's lower end.
        /// </summary>
        public static void OnTheMove(Vector3 travel, bool longGun, float upright, out Vector3 shift, out Vector3 lean)
        {
            travel = Vector3.ClampMagnitude(new Vector3(travel.x, 0f, travel.z), 1.2f);
            float going = Mathf.Clamp01(travel.magnitude);
            float size = longGun ? 1f : 0.7f;
            shift = new Vector3(-travel.x * 0.045f, going * (longGun ? 0.07f * upright : 0.02f), -going * 0.035f) * size;
            lean = new Vector3(-travel.z * 4f * size, travel.x * Mathf.Lerp(12f, 5f, upright) * size, -travel.x * Mathf.Lerp(5f, longGun ? 8f : 11f, upright));
        }

        /// <summary>The working hand, <paramref name="t"/> (0 to 1) through a step. Side is which hand works: -1 left, 1 right.</summary>
        public static ReloadFrame Frame(ReloadAction action, float t, Vector3 muzzle, float side)
        {
            t = Mathf.Clamp01(t);
            switch (action)
            {
                case ReloadAction.PowderAndRam:
                    return t < 0.36f ? Powder(t / 0.36f, muzzle, side) : Ram((t - 0.36f) / 0.64f, muzzle, true);
                case ReloadAction.PrimeAndCock:
                    return t < 0.62f ? Prime(t / 0.62f, muzzle, side) : Cock((t - 0.62f) / 0.38f, muzzle, side);
                case ReloadAction.Prime:
                    return Prime(t, muzzle, side);
                case ReloadAction.Powder:
                    return Powder(t, muzzle, side);
                case ReloadAction.Ram:
                    // The pistol's short rod goes straight back; the musket's has a step of its own.
                    return Ram(t, muzzle, side < 0f);
                case ReloadAction.ReturnRod:
                    return Return(t, muzzle);
                default:
                    return Cock(t, muzzle, side);
            }
        }

        private static ReloadFrame Cock(float t, Vector3 muzzle, float side) => new ReloadFrame
        {
            AtGun = Between(t, 0f, 0.3f, 0.82f, 1f),
            Hand = LockAt(muzzle) + new Vector3(side * 0.02f, 0.035f, 0.01f - 0.05f * Smooth(t, 0.38f, 0.6f)),
        };

        private static ReloadFrame Prime(float t, Vector3 muzzle, float side) => new ReloadFrame
        {
            AtGun = Between(t, 0f, 0.25f, 0.8f, 1f),
            Hand = LockAt(muzzle) + new Vector3(side * 0.04f, 0.13f, 0.02f),
            Prop = ReloadProp.Flask,
            Pour = Between(t, 0.25f, 0.4f, 0.68f, 0.8f),
        };

        private static ReloadFrame Powder(float t, Vector3 muzzle, float side) => new ReloadFrame
        {
            AtGun = Between(t, 0f, 0.22f, 0.84f, 1f),
            Hand = muzzle + new Vector3(side * 0.07f, 0.03f, 0.13f + 0.008f * Mathf.Sin(t * 50f) * Between(t, 0.35f, 0.4f, 0.65f, 0.7f)),
            Prop = ReloadProp.Flask,
            Pour = Between(t, 0.22f, 0.36f, 0.7f, 0.82f),
        };

        private static ReloadFrame Ram(float t, Vector3 muzzle, bool putBack)
        {
            float length = RodLength(muzzle);
            var stored = new Vector3(0f, -0.02f, muzzle.z - length);
            var above = new Vector3(muzzle.x, muzzle.y, muzzle.z + 0.02f);
            var frame = new ReloadFrame { AtGun = 1f, RodShown = true, Rod = stored };
            if (t < 0.2f)
            {
                // The ball, pressed into the muzzle with the thumb.
                frame.AtGun = Smooth(t, 0f, 0.1f);
                frame.Prop = ReloadProp.Ball;
                frame.Hand = muzzle + new Vector3(0f, 0f, 0.06f - 0.035f * Smooth(t, 0.12f, 0.18f));
                return frame;
            }

            frame.Prop = ReloadProp.Rod;
            float end = putBack ? 0.8f : 1f;
            float drawn = Mathf.InverseLerp(0.2f, 0.34f, t);
            float over = Smooth(t, 0.34f, 0.4f);
            float ram = Mathf.InverseLerp(0.4f, end, t);
            if (t < 0.4f)
            {
                frame.Rod = Vector3.Lerp(new Vector3(0f, stored.y, Mathf.Lerp(stored.z, above.z, Pull(drawn))), above, over);
                frame.Hand = new Vector3(0f, frame.Rod.y, muzzle.z + 0.04f + 0.16f * Pull(drawn));
                return frame;
            }

            if (t <= end)
            {
                float depth = Strokes(ram, muzzle, out float reach);
                frame.Rod = above + Vector3.back * (depth * length);
                frame.Hand = new Vector3(muzzle.x, muzzle.y, muzzle.z + Mathf.Min(reach, 0.02f + length * (1f - depth) + 0.05f));
                return frame;
            }

            // Out of the barrel and home under it.
            float back = Mathf.InverseLerp(0.8f, 1f, t);
            float outward = Smooth(back, 0f, 0.45f);
            float home = Smooth(back, 0.55f, 1f);
            frame.Rod = back < 0.5f ? above + Vector3.back * (length * (1f - outward)) : Vector3.Lerp(new Vector3(0f, stored.y, above.z), stored, home);
            frame.Hand = new Vector3(0f, frame.Rod.y, muzzle.z + (back < 0.5f ? 0.05f + 0.15f * outward : 0.2f - 0.15f * home));
            return frame;
        }

        private static ReloadFrame Return(float t, Vector3 muzzle)
        {
            float length = RodLength(muzzle);
            float outer = muzzle.z + 0.02f;
            const float hands = 0.19f;
            float outward = Mathf.InverseLerp(0.05f, 0.48f, t);
            float home = Mathf.InverseLerp(0.56f, 0.94f, t);
            var frame = new ReloadFrame { AtGun = 1f - Smooth(t, 0.95f, 1f), Prop = ReloadProp.Rod, RodShown = true };
            float y = Mathf.Lerp(muzzle.y, -0.02f, Smooth(t, 0.48f, 0.56f));
            if (home <= 0f)
            {
                frame.Rod = new Vector3(0f, y, outer - length * (1f - Grips(outward, 2, out float pulled)));
                frame.Hand = new Vector3(0f, y, muzzle.z + 0.05f + hands * pulled);
            }
            else
            {
                frame.Rod = new Vector3(0f, y, outer - length * Grips(home, 2, out float pushed));
                frame.Hand = new Vector3(0f, y, muzzle.z + 0.05f + hands * (1f - pushed));
            }

            return frame;
        }

        /// <summary>Pushes the rod home in as many strokes as its length needs, then tamps the ball twice. Gives how deep it is (0 to 1).</summary>
        private static float Strokes(float t, Vector3 muzzle, out float reach)
        {
            int count = RodLength(muzzle) > 0.5f ? 3 : 1;
            const float pushed = 0.62f;
            if (t < pushed)
            {
                float depth = Grips(t / pushed, count, out float hand) * 0.97f;
                reach = 0.05f + 0.18f * (1f - hand);
                return depth;
            }

            float tamp = Mathf.Abs(Mathf.Cos((t - pushed) / (1f - pushed) * Mathf.PI * 2f));
            float up = 1f - tamp;
            reach = 0.05f + 0.1f * up;
            return Mathf.Lerp(0.97f, 1f, Mathf.InverseLerp(pushed, 1f, t)) - Mathf.Min(0.3f, 0.09f / RodLength(muzzle)) * up;
        }

        /// <summary>Hand over hand: each stroke moves the rod, then the hand goes back for the next. Gives how far the rod has gone.</summary>
        private static float Grips(float t, int count, out float hand)
        {
            t = Mathf.Clamp01(t);
            float at = t * count;
            int stroke = Mathf.Min(count - 1, Mathf.FloorToInt(at));
            float part = at - stroke;
            float push = Smooth(part, 0f, stroke == count - 1 ? 1f : 0.62f);
            hand = push * (stroke == count - 1 ? 1f : 1f - Smooth(part, 0.66f, 1f));
            return (stroke + push) / count;
        }

        private static float Pull(float t) => Mathf.SmoothStep(0f, 1f, t);

        private static float Smooth(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        private static float Between(float t, float from, float full, float leave, float gone) => Smooth(t, from, full) * (1f - Smooth(t, leave, gone));

        private static float Peak(float t, float from, float at, float to) => Between(t, from, at, at, to);
    }
}
