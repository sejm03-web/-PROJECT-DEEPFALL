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
        /// <summary>What the flask pours into: the pan or the muzzle (0.14.6).</summary>
        public Vector3 Mouth;
        /// <summary>The hand comes along the gun from behind, as on a long gun, and not across it.</summary>
        public bool Along;
        /// <summary>How far the fingers are off what they are working: coming to the cock, or sliding back along the rod (0.15.2).</summary>
        public float Open;
        /// <summary>The hand is round the wood under the barrel, and holds a pistol steady for the other's thumb.</summary>
        public bool Steadies;
        /// <summary>How far the thumb of the hand that holds the pistol is up on its cock, and how far it has drawn it.</summary>
        public float Cocking;
        public float Drawn;
        /// <summary>1 where the hand only drops clear of the gun and comes back to it, and doesn't go all the way to the belt.</summary>
        public float Near;
        /// <summary>How far the hand has gone over from the ball to the rod.</summary>
        public float Turned;
        /// <summary>How far the hand has done with the gun, and gone back to where it hangs.</summary>
        public float Idle;
        /// <summary>A pistol's loading hand is turned as an arm would bring it. A long gun's is as it was.</summary>
        public bool Short;

        /// <summary>What the fingers are closed on.</summary>
        public HeldThing Thing => Steadies ? HeldThing.Stock : Short && Prop == ReloadProp.None ? HeldThing.None : Prop switch
        {
            ReloadProp.Flask => HeldThing.Flask,
            ReloadProp.Ball => HeldThing.Shot,
            ReloadProp.Rod => HeldThing.Rod,
            _ => HeldThing.Cock,
        };
    }

    /// <summary>
    /// How a flintlock is loaded, by eye (0.6.11). The pistol is held in the right hand and loaded with the left; the
    /// musket is stood up in the left hand and loaded with the right. Only looks: the reload's timing is its stages'.
    /// </summary>
    public static class ReloadMotion
    {
        /// <summary>The top of the cock, which holds the flint, on the painted guns: on the right, by the grip.</summary>
        public static Vector3 CockAt(Vector3 muzzle) => muzzle.z > 0.6f ? new Vector3(0.032f, 0.06f, 0.027f) : new Vector3(0.022f, 0.0465f, 0.0225f);

        /// <summary>The pan, just ahead of it, which takes a pinch of powder.</summary>
        public static Vector3 PanAt(Vector3 muzzle) => muzzle.z > 0.6f ? new Vector3(0.0305f, 0.034f, 0.061f) : new Vector3(0.0205f, 0.0275f, 0.047f);

        /// <summary>From the middle of the hand round its neck to the tip of the flask's spout.</summary>
        public const float SpoutLength = 0.11f;

        /// <summary>The ramrod's length for a barrel ending at <paramref name="muzzle"/>.</summary>
        public static float RodLength(Vector3 muzzle) => Mathf.Max(0.15f, muzzle.z * 0.88f);

        /// <summary>How the gun is held for a step: stood up to work at the muzzle, or level across the body for the lock.</summary>
        public static WeaponPose GunPose(ReloadAction action, float t, WeaponVisual gun)
        {
            bool longGun = gun.IsLongGun();
            float knock = 0f;
            if (Upright(action))
            {
                if (longGun && (action == ReloadAction.Ram || (action == ReloadAction.PowderAndRam && t > 0.6f)))
                {
                    knock = Mathf.Sin(t * 45f) * 0.005f;
                }

                return longGun
                    ? new WeaponPose(-6f, -74f, 0f, 0.2f, new Vector3(-0.09f, -1.16f + (WeaponVisual.Musket.BarrelEnd() - gun.BarrelEnd()) * 0.96f + knock, 0.25f), gun.BarrelEnd() * 0.81f)
                    : new WeaponPose(-14f, -60f, 0f, 0.2f, new Vector3(-0.08f, -0.32f + knock, 0.2f), 0f);
            }

            float cock = action == ReloadAction.Cock ? Peak(t, 0.4f, 0.55f, 0.7f) : action == ReloadAction.PrimeAndCock ? Peak(t, 0.78f, 0.86f, 0.95f) : 0f;
            // A pistol gives to the hand that works it: see Answer.
            return longGun
                ? new WeaponPose(-38f, -12f + cock * 5f, 12f, 0.14f, new Vector3(0.02f, 0.01f, 0.25f), 0.42f)
                : new WeaponPose(-34f, -16f, 14f, 0.18f, new Vector3(-0.02f, -0.06f, 0.3f), 0f);
        }

        /// <summary>
        /// What a pistol does as the other hand works on it, added to how it is held: it leans to meet the hand, strains against
        /// the cock's spring, gives as the ball is pressed in and jumps as the rod strikes home. Slow parts come from how far
        /// through the step it is, knocks from the <paramref name="seconds"/> the step takes. <paramref name="whim"/> (0 to 1)
        /// makes each a little unlike the last. A long gun stands on the floor or lies along the arm, and needs none of it.
        /// </summary>
        public static WeaponPose Answer(ReloadAction action, float t, float seconds, WeaponVisual gun, float whim)
        {
            var pose = new WeaponPose(0f, 0f, 0f, 0f, Vector3.zero, 0f);
            if (gun.IsLongGun())
            {
                return pose;
            }

            t = Mathf.Clamp01(t);
            // Held up in one hand it is never quite still.
            float now = t * seconds, about = whim * 6.283f;
            float held = Between(t, 0f, 0.1f, 0.9f, 1f);
            pose.yaw += 0.9f * Mathf.Sin(now * 1.9f + about) * held;
            pose.pitch += 0.7f * Mathf.Sin(now * 2.7f + about * 2f) * held;
            pose.offset += new Vector3(0f, 0.003f * Mathf.Sin(now * 2.3f + about * 3f) * held, 0f);
            float hard = 1f + 0.3f * Mathf.Sin(about * 5f);
            switch (action)
            {
                case ReloadAction.Cock:
                    Cocked(ref pose, t, seconds, hard);
                    break;
                case ReloadAction.Prime:
                    Primed(ref pose, t, seconds, hard);
                    break;
                case ReloadAction.PrimeAndCock when t < 0.62f:
                    Primed(ref pose, t / 0.62f, seconds * 0.62f, hard);
                    break;
                case ReloadAction.PrimeAndCock:
                    Cocked(ref pose, (t - 0.62f) / 0.38f, seconds * 0.38f, hard);
                    break;
                case ReloadAction.Powder:
                    Poured(ref pose, t, seconds, hard);
                    break;
                case ReloadAction.PowderAndRam when t < 0.36f:
                    Poured(ref pose, t / 0.36f, seconds * 0.36f, hard);
                    break;
                case ReloadAction.PowderAndRam:
                    Rammed(ref pose, (t - 0.36f) / 0.64f, seconds * 0.64f, hard);
                    break;
                case ReloadAction.Ram:
                    Rammed(ref pose, t, seconds, hard);
                    break;
            }

            return pose;
        }

        /// <summary>The lock turned up to the hand, then the spring: the wrist holds against it, and jumps as it clicks.</summary>
        private static void Cocked(ref WeaponPose pose, float t, float seconds, float hard)
        {
            float meet = Between(t, 0.05f, 0.32f, 0.72f, 0.95f);
            pose.roll += 9f * meet;
            pose.offset += new Vector3(-0.014f, 0.012f, 0f) * meet;
            float strain = Smooth(t, 0.34f, Click) * (1f - Smooth(t, Click, Click + 0.06f));
            pose.pitch -= 6f * strain;
            pose.offset += new Vector3(0f, -0.004f, -0.012f) * strain;
            float click = Knock(t - Click, seconds, 0.035f) * hard;
            pose.pitch += 4.5f * click;
            pose.offset += new Vector3(0f, -0.006f, 0.006f) * click;
        }

        /// <summary>The pan brought level under the spout, and a touch as it meets it.</summary>
        private static void Primed(ref WeaponPose pose, float t, float seconds, float hard)
        {
            float level = Between(t, 0.14f, 0.42f, 0.76f, 0.95f);
            pose.roll -= 10f * level;
            pose.pitch += 8f * level;
            pose.offset += new Vector3(-0.012f, 0.008f, 0f) * level;
            float touch = (Knock(t - 0.42f, seconds, 0.05f) - 0.6f * Knock(t - 0.74f, seconds, 0.05f)) * hard;
            pose.offset += new Vector3(0.004f, -0.005f, 0f) * touch;
            pose.roll += 1.6f * touch;
        }

        /// <summary>The muzzle leans to the flask and is steadied against it, and the charge is jogged down after.</summary>
        private static void Poured(ref WeaponPose pose, float t, float seconds, float hard)
        {
            float lean = Between(t, 0.02f, 0.26f, 0.7f, 0.86f);
            pose.yaw -= 7f * lean;
            pose.pitch += 5f * lean;
            float touch = Knock(t - 0.24f, seconds, 0.05f) * hard;
            pose.offset += new Vector3(0.006f, -0.007f, 0f) * touch;
            pose.yaw += 2.2f * touch;
            pose.offset += new Vector3(0f, 0.01f * Between(t, 0.79f, 0.86f, 0.86f, 0.9f) - 0.01f * Knock(t - 0.88f, seconds, 0.04f) * hard, 0f);
        }

        /// <summary>Pressed down by the thumb on the ball, dragged up by the rod as it comes, and struck by it as it goes home.</summary>
        private static void Rammed(ref WeaponPose pose, float t, float seconds, float hard)
        {
            pose.offset += Vector3.down * (0.016f * Between(t, 0.11f, 0.17f, 0.175f, 0.23f));
            pose.pitch += 3f * Between(t, 0.11f, 0.17f, 0.175f, 0.23f);
            float drag = Smooth(t, 0.21f, 0.32f) * (1f - Smooth(t, 0.33f, 0.36f));
            pose.offset += Vector3.up * (0.014f * drag);
            pose.offset += Vector3.down * (0.008f * Knock(t - 0.34f, seconds, 0.05f));
            // The rod goes down with the arm's weight behind it.
            pose.offset += Vector3.down * (0.018f * Between(t, 0.42f, 0.58f, 0.6f, 0.68f));
            foreach (float at in Hits)
            {
                float hit = Knock(t - at, seconds, 0.035f) * hard;
                pose.offset += Vector3.down * (0.017f * hit);
                pose.pitch += 1.8f * hit;
            }

            // Out again, and home under the barrel.
            pose.offset += Vector3.up * (0.01f * Between(t, 0.81f, 0.86f, 0.88f, 0.91f));
            pose.offset += Vector3.down * (0.009f * Knock(t - 0.94f, seconds, 0.03f) * (1f - Smooth(t, 0.96f, 1f)));
        }

        /// <summary>When the cock clicks, by how far through its part of the step it is. Its sound comes with it.</summary>
        private const float Click = 0.5f;

        /// <summary>When a short rod strikes home: as it first gets there, and at the end of each tamp (see Strokes).</summary>
        private static readonly float[] Hits = { 0.6f, 0.7f, 0.8f };

        /// <summary>Struck: greatest after so many seconds, then dying away.</summary>
        private static float Knock(float since, float seconds, float greatest)
        {
            float x = since * seconds / greatest;
            return x <= 0f ? 0f : x * Mathf.Exp(1f - x);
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
            return muzzle.z > 0.6f ? LongFrame(action, t, muzzle, side) : ShortFrame(action, t, muzzle, side);
        }

        /// <summary>A pistol, which the other hand holds: its own thumb draws the cock, while this one steadies the barrel.</summary>
        private static ReloadFrame ShortFrame(ReloadAction action, float t, Vector3 muzzle, float side)
        {
            ReloadFrame frame;
            switch (action)
            {
                case ReloadAction.PowderAndRam when t < 0.36f:
                    frame = Powder(t / 0.36f, muzzle, side);
                    frame.AtGun = Between(t / 0.36f, 0f, 0.24f, 0.76f, 1f);
                    frame.Near = Smooth(t / 0.36f, 0.4f, 0.6f) * 0.55f;
                    break;
                case ReloadAction.PowderAndRam:
                    float rammed = (t - 0.36f) / 0.64f;
                    frame = Ram(rammed, muzzle, true);
                    frame.AtGun *= Smooth(rammed, 0f, 0.13f);
                    frame.Near = 0.55f * (1f - Smooth(rammed, 0.3f, 0.5f));
                    Turn(ref frame, rammed);
                    break;
                case ReloadAction.PrimeAndCock:
                    float primed = t / 0.62f;
                    frame = PrimeAcross(Mathf.Min(1f, primed), muzzle, side, primed > 0.17f);
                    frame.AtGun = Between(primed, 0.14f, 0.42f, 0.76f, 1.05f);
                    frame.Idle = Smooth(t, 0.68f, 0.95f);
                    if (t >= 0.651f)
                    {
                        frame.Prop = ReloadProp.None;
                    }

                    Draw(ref frame, (t - 0.62f) / 0.38f);
                    break;
                case ReloadAction.Prime:
                    frame = PrimeAcross(t, muzzle, side);
                    break;
                case ReloadAction.Powder:
                    frame = Powder(t, muzzle, side);
                    break;
                case ReloadAction.Ram:
                    frame = Ram(t, muzzle, true);
                    frame.AtGun = Smooth(t, 0f, 0.15f);
                    Turn(ref frame, t);
                    break;
                default:
                    frame = new ReloadFrame
                    {
                        AtGun = Between(t, 0f, 0.28f, 0.66f, 1f),
                        Hand = new Vector3(0f, 0.02f, 0.118f),
                        Steadies = true,
                        Near = 1f - Smooth(t, 0.4f, 0.6f),
                        Open = 1f - Between(t, 0.16f, 0.3f, 0.64f, 0.74f),
                    };
                    Draw(ref frame, t);
                    break;
            }

            frame.Short = true;
            return frame;
        }

        /// <summary>From the ball to the rod: the hand turns over as it goes.</summary>
        private static void Turn(ref ReloadFrame frame, float t)
        {
            frame.Turned = Smooth(t, 0.16f, 0.26f);
        }

        /// <summary>Primed from the near side: the flask is brought across level, and its spout tipped down into the pan.</summary>
        private static ReloadFrame PrimeAcross(float t, Vector3 muzzle, float side, bool fetched = true) => new ReloadFrame
        {
            AtGun = Between(t, 0f, 0.25f, 0.76f, 1f),
            Hand = Pouring(PanAt(muzzle) + Vector3.up * 0.007f, new Vector3(-side * 0.55f, -0.56f, -0.6f)),
            Mouth = PanAt(muzzle),
            Prop = fetched ? ReloadProp.Flask : ReloadProp.None,
            Pour = Between(t, 0.36f, 0.5f, 0.7f, 0.82f),
        };

        /// <summary>The thumb goes up on the cock, draws it until it clicks, and comes back down to the grip.</summary>
        private static void Draw(ref ReloadFrame frame, float t)
        {
            frame.Cocking = Between(t, 0.1f, 0.33f, 0.62f, 0.88f);
            frame.Drawn = Smooth(t, 0.34f, Click);
        }

        /// <summary>Where the pad of that thumb goes: on the back of the cock's spur, and with it as it comes.</summary>
        public static Vector3 SpurAt(float drawn) => new Vector3(0.019f, 0.0535f - 0.004f * drawn, 0.0155f - 0.008f * drawn);

        private static ReloadFrame LongFrame(ReloadAction action, float t, Vector3 muzzle, float side)
        {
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
            // Over the top of the gun, the cock between finger and thumb, and drawn back a little (0.15.2).
            Along = muzzle.z > 0.6f,
            Hand = CockAt(muzzle) + new Vector3(0f, 0.002f, -0.016f * (muzzle.z > 0.6f ? Smooth(t, 0.4f, 0.55f) : Smooth(t, 0.34f, Click))),
            Open = 1f - Between(t, 0.24f, 0.36f, 0.7f, 0.8f),
        };

        private static ReloadFrame Prime(float t, Vector3 muzzle, float side) => new ReloadFrame
        {
            AtGun = Between(t, 0f, 0.25f, 0.8f, 1f),
            Hand = Pouring(PanAt(muzzle) + Vector3.up * 0.006f, new Vector3(-side * (muzzle.z > 0.6f ? 0.35f : 0.12f), -1f, 0.1f)),
            Mouth = PanAt(muzzle),
            Prop = ReloadProp.Flask,
            Pour = Between(t, 0.25f, 0.4f, 0.68f, 0.8f),
        };

        /// <summary>Where the hand is for the spout to meet a place, pouring this way.</summary>
        private static Vector3 Pouring(Vector3 mouth, Vector3 way) => mouth - way.normalized * SpoutLength;

        private static ReloadFrame Powder(float t, Vector3 muzzle, float side) => new ReloadFrame
        {
            AtGun = Between(t, 0f, 0.22f, 0.84f, 1f),
            Hand = Pouring(muzzle, new Vector3(-side * 0.45f, -0.1f, -1f)) + Vector3.forward * (0.004f + 0.004f * Mathf.Sin(t * 50f) * Between(t, 0.35f, 0.4f, 0.65f, 0.7f)),
            Mouth = muzzle,
            Prop = ReloadProp.Flask,
            Pour = Between(t, 0.22f, 0.36f, 0.7f, 0.82f),
        };

        /// <summary>
        /// How the working hand is turned and closed for what it is doing: thumb along the rod, along the flask's neck to its
        /// spout, or back over the cock. <paramref name="gun"/> is the gun's turn, and <paramref name="up"/> and
        /// <paramref name="across"/> (to the player's right) are for carrying. Shared by the player's own view and what friends see.
        /// </summary>
        public static HandHold Working(in ReloadFrame frame, Quaternion gun, Vector3 up, Vector3 across, float side)
        {
            if (frame.Short)
            {
                return ShortWorking(frame, gun, up, across, side);
            }

            switch (frame.Prop)
            {
                case ReloadProp.Rod:
                    return new HandHold { Thumb = gun * Vector3.forward, Fist = 1f };
                case ReloadProp.Flask:
                    // Tips inwards, over the top, as a wrist does.
                    Vector3 down = gun * (frame.Mouth - frame.Hand);
                    return new HandHold { Thumb = Vector3.Slerp((up - across * (side * 0.45f)).normalized, down.normalized, frame.Pour), Fist = 0.95f };
                case ReloadProp.Ball:
                    // Over the muzzle from the side, finger and thumb pointing down to it.
                    return new HandHold { Thumb = gun * new Vector3(0f, 1f, 0.1f), Along = gun * new Vector3(-side * 0.85f, 0f, -0.6f), Fist = 1f };
                default:
                    if (frame.Along)
                    {
                        // Palm down on the cock, the fingers ahead.
                        return new HandHold { Thumb = gun * new Vector3(-side * 0.85f, 0.15f, -0.5f), Along = gun * new Vector3(-side * 0.55f, -0.35f, 0.95f), Fist = 0.85f };
                    }

                    return new HandHold { Thumb = gun * new Vector3(0f, 0.25f, -1f), Along = gun * new Vector3(-side * 1.1f, -0.45f, 0f), Fist = 0.85f };
            }
        }

        /// <summary>
        /// The same at a pistol. Every hold is one the forearm comes straight into, and to and from the belt the hand turns as
        /// it goes: it reaches down with its fingers, and comes up with them ahead.
        /// </summary>
        private static HandHold ShortWorking(in ReloadFrame frame, Quaternion gun, Vector3 up, Vector3 across, float side)
        {
            Vector3 inward = across * -side, ahead = Vector3.Cross(across, up);
            var hold = new HandHold { Fist = 1f };
            if (frame.Steadies)
            {
                // Under the wood from the near side, the fingers round the far side and the thumb along the near one.
                hold.Thumb = gun * new Vector3(side * 0.35f, 0.48f, 0.8f);
                hold.Along = gun * new Vector3(-side * 0.5f, -0.34f, 0.36f);
            }
            else if (frame.Prop == ReloadProp.Flask || frame.Prop == ReloadProp.None)
            {
                // Carried nearly level, so it only has to be tipped.
                Vector3 carried = (inward * 0.92f + up * 0.36f + ahead * 0.1f).normalized;
                hold.Thumb = Vector3.Slerp(carried, (gun * (frame.Mouth - frame.Hand)).normalized, frame.Pour);
                hold.Fist = frame.Prop == ReloadProp.None ? 0.55f : 0.95f;
            }
            else
            {
                // The ball between finger and thumb, brought in level from the side; then the rod, a little slantwise across the
                // palm, or the wrist would be bent right over.
                Vector3 ball = (up * 0.95f + inward * 0.12f - ahead * 0.2f).normalized;
                hold.Thumb = Vector3.Slerp(ball, gun * new Vector3(0f, 0.37f, 0.93f), frame.Turned);
                hold.Along = (inward * 0.62f + up * 0.05f + ahead * 0.75f) * (1f - frame.Turned);
            }

            float come = Mathf.Lerp(Smooth(frame.AtGun, 0.04f, 0.8f), 1f, frame.Near);
            Vector3 belt = (inward * 0.55f + up * 0.75f + ahead * 0.2f).normalized;
            hold.Thumb = Vector3.Slerp(belt, hold.Thumb.normalized, come);
            hold.Along = Vector3.Lerp(ahead * 0.46f - up * 0.38f, hold.Along, come);
            return hold;
        }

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
                frame.Hand = muzzle + new Vector3(0f, 0f, 0.03f - 0.035f * Smooth(t, 0.12f, 0.18f));
                return frame;
            }

            frame.Prop = ReloadProp.Rod;
            float end = putBack ? 0.8f : 1f;
            float drawn = Mathf.InverseLerp(0.225f, 0.34f, t);
            float over = Smooth(t, 0.34f, 0.4f);
            float ram = Mathf.InverseLerp(0.4f, end, t);
            if (t < 0.4f)
            {
                frame.Rod = Vector3.Lerp(new Vector3(0f, stored.y, Mathf.Lerp(stored.z, above.z, Pull(drawn))), above, over);
                // From the ball it goes down to the rod before it pulls: it used to jump there, and friends saw it.
                frame.Hand = Vector3.Lerp(muzzle - new Vector3(0f, 0f, 0.005f), new Vector3(0f, frame.Rod.y, muzzle.z + 0.04f + 0.19f * Pull(drawn)), Smooth(t, 0.2f, 0.235f));
                return frame;
            }

            if (t <= end)
            {
                float depth = Strokes(ram, muzzle, out float reach, out frame.Open);
                frame.Rod = above + Vector3.back * (depth * length);
                frame.Hand = new Vector3(muzzle.x, muzzle.y, muzzle.z + Mathf.Min(reach, 0.02f + length * (1f - depth) + 0.05f));
                return frame;
            }

            // Out of the barrel and home under it.
            float back = Mathf.InverseLerp(0.8f, 1f, t);
            float outward = Smooth(back, 0f, 0.45f);
            float home = Smooth(back, 0.55f, 1f);
            // Clear of the muzzle it is brought down in front of it to its place: it used to jump there (Segment 2).
            float down = Smooth(back, 0.38f, 0.6f);
            frame.Rod = new Vector3(0f, Mathf.Lerp(above.y, stored.y, down), Mathf.Lerp(above.z - length * (1f - outward), stored.z, home));
            frame.Hand = new Vector3(0f, frame.Rod.y, muzzle.z + 0.05f + 0.15f * outward - 0.15f * home);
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
                frame.Rod = new Vector3(0f, y, outer - length * (1f - Grips(outward, 2, out float pulled, out frame.Open)));
                frame.Hand = new Vector3(0f, y, muzzle.z + 0.05f + hands * pulled);
            }
            else
            {
                frame.Rod = new Vector3(0f, y, outer - length * Grips(home, 2, out float pushed, out frame.Open));
                frame.Hand = new Vector3(0f, y, muzzle.z + 0.05f + hands * (1f - pushed));
            }

            return frame;
        }

        /// <summary>Pushes the rod home in as many strokes as its length needs, then tamps the ball twice. Gives how deep it is (0 to 1).</summary>
        private static float Strokes(float t, Vector3 muzzle, out float reach, out float open)
        {
            open = 0f;
            int count = RodLength(muzzle) > 0.5f ? 3 : 1;
            // A short rod's knocks fall where its sound does.
            float pushed = count > 1 ? 0.62f : 0.5f;
            if (t < pushed)
            {
                float depth = Grips(t / pushed, count, out float hand, out open) * 0.97f;
                reach = 0.05f + 0.18f * (1f - hand);
                return depth;
            }

            // Lifted, and dropped: slower up than down.
            float part = Mathf.Repeat((t - pushed) / (1f - pushed) * 2f, 1f);
            float up = t >= 1f ? 0f : part < 0.6f ? Mathf.Sin(part / 0.6f * Mathf.PI * 0.5f) : 1f - Mathf.Pow((part - 0.6f) / 0.4f, 2f);
            float lift = count > 1 ? 0.09f : 0.055f;
            reach = 0.05f + (lift + 0.01f) * up;
            return Mathf.Lerp(0.97f, 1f, Mathf.InverseLerp(pushed, 1f, t)) - Mathf.Min(0.3f, lift / RodLength(muzzle)) * up;
        }

        /// <summary>Hand over hand: each stroke moves the rod, then the hand goes back for the next. Gives how far the rod has gone.</summary>
        private static float Grips(float t, int count, out float hand, out float open)
        {
            t = Mathf.Clamp01(t);
            float at = t * count;
            int stroke = Mathf.Min(count - 1, Mathf.FloorToInt(at));
            float part = at - stroke;
            float push = Smooth(part, 0f, stroke == count - 1 ? 1f : 0.62f);
            hand = push * (stroke == count - 1 ? 1f : 1f - Smooth(part, 0.66f, 1f));
            open = stroke == count - 1 ? 0f : Between(part, 0.6f, 0.7f, 0.92f, 1f) * 0.45f;
            return (stroke + push) / count;
        }

        private static float Pull(float t) => Mathf.SmoothStep(0f, 1f, t);

        private static float Smooth(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        private static float Between(float t, float from, float full, float leave, float gone) => Smooth(t, from, full) * (1f - Smooth(t, leave, gone));

        private static float Peak(float t, float from, float at, float to) => Between(t, from, at, at, to);
    }

    /// <summary>
    /// A step lost to a blow, or let go of, and begun again: the loading hand goes from where it was by way of the belt, not there
    /// at once. Shared by the player's own view and what friends see.
    /// </summary>
    public struct BrokenStep
    {
        private const float Takes = 0.35f;

        private ReloadAction _step;
        private float _done;
        private float _left;

        /// <summary>1 to 0: how much of where the hand was is still in where it is.</summary>
        public float Share => Mathf.SmoothStep(0f, 1f, _left);

        /// <summary>How far the hand dips on its way, in metres.</summary>
        public float Dip => 0.64f * Share * (1f - Share);

        /// <summary>True on the frame a step begins again. <paramref name="fresh"/> when the hand wasn't loading before.</summary>
        public bool Follow(ReloadAction step, float done, bool fresh, float dt, bool held = false)
        {
            // One that ended with the hand at the gun, and the next begins at the belt, is no different.
            bool again = !fresh && (step == _step ? done < _done - 0.01f : held);
            _left = again ? 1f : fresh ? 0f : Mathf.MoveTowards(_left, 0f, dt / Takes);
            (_step, _done) = (step, done);
            return again;
        }
    }
}
