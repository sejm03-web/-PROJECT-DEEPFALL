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

    /// <summary>A touch in using something that heals. Tight is a wrap pulled home, or a cloth pressed hard.</summary>
    public enum UseMoment { InHand, CorkOut, AtLips, Swallow, Laid, Winds, Tight, Tucked, LetGo }

    /// <summary>
    /// Drinking, bandaging and mending with the left hand (0.15.2), the same for the player's own arms and for friends'. The
    /// hand goes down for the thing, does its work and puts it away. What heals works at <see cref="WorksAfter"/>, when the draught
    /// goes down or the wrap is pulled tight. Drinking is drawn by hand (see ArtSource/moves.py).
    /// </summary>
    public static class UseMotion
    {
        /// <summary>Seconds to bind a wound, and to drink a draught: the more it heals, the longer you are open to a blow.</summary>
        public const float BindTime = 1.8f;
        public const float DrinkTime = 3.083f;

        /// <summary>Seconds in, for a draught: when it is at the lips, and the three swallows. It works at the last.</summary>
        private const float AtLips = 1.45f, FirstSwallow = 1.51f, NextSwallow = 1.88f, Swallowed = 2.24f;

        /// <summary>How long something that heals takes, and how far into that it works.</summary>
        public static float SecondsFor(ItemUse use) => Binds(use) ? BindTime : use == ItemUse.Drink ? DrinkTime : Deepfall.Player.FigureReader.UseTime;

        public static float WorksAfter(ItemUse use) => use == ItemUse.Drink ? Swallowed : Works * SecondsFor(use);

        /// <summary>
        /// The moments that are felt and heard, in seconds from the start and in order, for whatever has to keep step with the
        /// hand. None for what isn't taken to heal.
        /// </summary>
        public static (UseMoment What, float At)[] Moments(ItemUse use)
        {
            switch (use)
            {
                case ItemUse.Drink when Drawn(use) is Move drink:
                    return new[]
                    {
                        (UseMoment.InHand, drink.Mark(0) * DrinkTime), (UseMoment.CorkOut, drink.Mark(1) * DrinkTime), (UseMoment.AtLips, AtLips),
                        (UseMoment.Swallow, FirstSwallow), (UseMoment.Swallow, NextSwallow), (UseMoment.Swallow, Swallowed), (UseMoment.LetGo, drink.Mark(3) * DrinkTime),
                    };
                case ItemUse.Wind:
                    return new[]
                    {
                        (UseMoment.InHand, Taken * 0.85f * BindTime), (UseMoment.Laid, Laid * BindTime), (UseMoment.Winds, Winds * BindTime),
                        (UseMoment.Tight, Works * BindTime), (UseMoment.Tucked, Tucked * BindTime), (UseMoment.LetGo, Leaves * BindTime),
                    };
                case ItemUse.Staunch:
                    return new[] { (UseMoment.InHand, Taken * 0.85f * BindTime), (UseMoment.Laid, Laid * BindTime), (UseMoment.Tight, Works * BindTime), (UseMoment.LetGo, Leaves * BindTime) };
                default:
                    return System.Array.Empty<(UseMoment, float)>();
            }
        }

        private const float Taken = 0.1f, There = 0.29f, Done = 0.58f, Away = 0.81f, Back = 0.93f;
        // Binding: laid on, wound, pulled tight (when it works), tucked in, and let go.
        private const float Works = 0.571f;
        private const float Laid = 0.27f, Winds = 0.31f, Wound = 0.505f, Slack = 0.665f, Tucked = 0.725f, Leaves = 0.76f, Gone = 0.895f, Home = 0.97f;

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

        /// <summary>The same for what it is used for: a wound is bound once round, and a bottle drunk once, however long that takes.</summary>
        public static float At(ItemUse use, float t, float seconds) => Binds(use) || use == ItemUse.Drink ? t : At(t, seconds);

        /// <summary>Whether the thing is in the hand, <paramref name="t"/> (0 to 1) of the way through.</summary>
        public static bool InHand(ItemUse use, float t) => Drawn(use) is Move drink ? t >= drink.Mark(0) && t < drink.Mark(3)
            : t > Taken * 0.85f && t < (Binds(use) ? Gone : Away);

        /// <summary>When the cork comes out, and when the bottle has been drunk.</summary>
        public static float CorkAt => Drawn(ItemUse.Drink) is Move drink ? drink.Mark(1) : 2f;

        public static float DrunkAt => Drawn(ItemUse.Drink) is Move drink ? drink.Mark(2) : 2f;

        /// <summary>How far the thumb has gone to the cork, and how far it has worked it out, 0 to 1.</summary>
        public static float ThumbOut(ItemUse use, float t) => Drawn(use) is Move drink ? drink.At(t).leftThumbOut : 0f;

        public static float CorkLoose(float t) => Mathf.Pow(Mathf.InverseLerp(CorkAt - 0.075f, CorkAt, t), 2f);

        /// <summary>How far the trunk is turned for it, in degrees to the right.</summary>
        public static float Trunk(ItemUse use, float t) => Drawn(use) is Move drink ? drink.At(t).trunk : Binds(use) ? -7f * Tight(t) : 0f;

        /// <summary>How far round the arm a wrap has gone, 0 to 1, and whether its end is tucked in.</summary>
        public static float Round(float t) => Mathf.Lerp(0f, Under, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Winds, Wound, t))) + (1f - Under) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Works + 0.03f, Tucked - 0.02f, t));

        /// <summary>The share of the way round at which it has come up the near side, where it is pulled tight.</summary>
        private const float Under = 0.7f;

        public static bool IsTucked(float t) => t > Tucked;

        /// <summary>How hard it is being pulled.</summary>
        private static float Tight(float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Wound, Works, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Works + 0.02f, Slack, t)));

        private static bool Binds(ItemUse use) => use == ItemUse.Wind || use == ItemUse.Staunch;

        private static Move Drawn(ItemUse use) => use == ItemUse.Drink ? MoveBook.Find(WeaponVisual.Fists, MoveKind.Drink) : null;

        /// <summary>The other arm is held out for it, and the weapon put down meanwhile.</summary>
        public static bool TakesBoth(ItemUse use) => use == ItemUse.Wind || use == ItemUse.Press || use == ItemUse.Staunch;

        /// <summary>How far each hand has left what it was doing.</summary>
        public static float Sure(ItemUse use, float t) => Drawn(use) is Move drink ? drink.At(t).leftSure : Binds(use) ? Between(t, 0f, Taken, Gone, 1f) : Between(t, 0f, Taken, Away, Back);

        public static float Sure(float t) => Sure(ItemUse.None, t);

        /// <summary>When the forearm is as good as in place for a wrap.</summary>
        public const float ArmThere = 0.19f;

        public static float ArmSure(ItemUse use, float t) => Binds(use) ? Between(t, 0.03f, 0.23f, Leaves, Home) : Between(t, 0.04f, 0.24f, Done + 0.04f, Back);

        /// <summary>The player's own right arm, held across the view to be seen to.</summary>
        public static HandHold Arm(ItemUse use, float t, in UsePlace p)
        {
            // It gives a little to the hand working on it, and clenches as the wrap bites.
            float tight = Binds(use) ? Tight(t) : 0f, round = use == ItemUse.Wind ? Mathf.Sin(Round(t) * LinenWrap.Turns * Mathf.PI * 2f) : 0f;
            float laid = Binds(use) ? Between(t, Laid - 0.03f, Laid + 0.02f, Winds, Winds + 0.06f) : 0f;
            return new HandHold
            {
                Place = p.Eyes + p.Turn * (new Vector3(0f, -0.085f, 0.46f) + new Vector3(-0.016f, 0.004f, -0.012f) * tight + new Vector3(0.004f * round, -0.008f * laid - 0.004f * Mathf.Abs(round), 0f)),
                Thumb = p.Turn * (new Vector3(0.1f, 0.85f, -0.5f) + new Vector3(0.12f, 0f, 0f) * round),
                Fist = 0.5f + 0.4f * tight,
            };
        }

        public static HandHold Left(ItemUse use, float t, in UsePlace p)
        {
            if (Drawn(use) is Move drink)
            {
                return Drinking(drink, t, p);
            }

            var belt = new HandHold
            {
                Place = p.Eyes + p.Turn * new Vector3(-0.24f, -0.52f, 0.2f),
                Thumb = p.Turn * new Vector3(0.2f, 0.95f, 0.1f),
                Along = p.Turn * new Vector3(0.3f, -0.1f, 0.9f),
            };
            float work = Mathf.InverseLerp(There, Done, t);
            HandHold busy = use == ItemUse.Drink ? Drink(t, p)
                : use == ItemUse.Stroke && p.Armed ? Stroke(work, p)
                : use == ItemUse.Wind ? Bind(t, p)
                : use == ItemUse.Staunch ? Staunch(t, p)
                : Press(work, p);
            HandHold hold = HandHold.Lerp(belt, busy, Binds(use) ? Between(t, Taken, Laid, Leaves, Gone) : Between(t, Taken, There, Done, Away));
            bool inHand = InHand(use, t);
            hold.Thing = inHand ? HeldThing.Item : HeldThing.None;
            hold.Fitted = inHand ? 1f : 0f;
            hold.Fist = inHand ? 1f : 0.5f;
            return hold;
        }

        /// <summary>The cork thumbed off, up to the lips, and the empty bottle let fall.</summary>
        private static HandHold Drinking(Move drink, float t, in UsePlace p)
        {
            MoveMoment now = drink.At(t);
            bool inHand = t >= drink.Mark(0) && t < drink.Mark(3);
            return new HandHold
            {
                Place = p.Eyes + p.Turn * now.left,
                Thumb = p.Turn * now.leftThumb,
                Along = p.Turn * now.leftAlong,
                Thing = inHand ? HeldThing.Item : HeldThing.None,
                Fitted = inHand ? 1f : 0f,
                Fist = inHand ? 1f : now.leftFist,
                Elbow = now.leftElbow,
                Sure = 1f,
            };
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
        public static void Forearm(in UsePlace p, out Vector3 along, out Vector3 off, out Vector3 over)
        {
            along = (p.Wrist - p.Elbow).normalized;
            off = Vector3.ProjectOnPlane(p.Turn * new Vector3(-0.15f, 0.85f, -0.55f), along).normalized;
            over = Vector3.Cross(along, off);
            over = Vector3.Dot(over, p.Turn * new Vector3(0.3f, 0f, 1f)) < 0f ? -over : over;
        }

        /// <summary>
        /// The end laid on and held, once round and a little over, then pulled up hard, and the end pressed in under itself. The
        /// hand goes round no faster than a hand comfortably does.
        /// </summary>
        private static HandHold Bind(float t, in UsePlace p)
        {
            Forearm(p, out Vector3 along, out Vector3 off, out Vector3 over);
            float round = Round(t), angle = round * LinenWrap.Turns * Mathf.PI * 2f;
            Vector3 way = off * Mathf.Cos(angle) + over * Mathf.Sin(angle);
            Vector3 middle = p.Wrist - along * Mathf.Lerp(0.04f, 0.092f, round);
            float laid = Between(t, Laid - 0.03f, Laid + 0.02f, Winds, Winds + 0.05f), tuck = Between(t, Slack, Slack + 0.04f, Tucked, Leaves);
            // The hand rocks with the roll, as far as a wrist will, and is never turned right over.
            Quaternion lean = Quaternion.AngleAxis(Mathf.Sin(angle) * 34f * (1f - Tight(t)), Vector3.Cross(off, over));
            Vector3 pull = p.Turn * new Vector3(-0.085f, 0.075f, -0.03f);
            return new HandHold
            {
                Place = middle + way * (0.08f - 0.012f * laid - 0.012f * tuck) + off * 0.012f - over * 0.03f + pull * Tight(t),
                // Tipped back a little, so the roll shows past the thumb.
                Thumb = Vector3.Cross(off, over) + off * 0.45f,
                Along = lean * over * 1.3f,
            };
        }

        /// <summary>Laid on, and then leaned on hard.</summary>
        private static HandHold Staunch(float t, in UsePlace p)
        {
            Forearm(p, out Vector3 along, out Vector3 off, out Vector3 over);
            float press = 0.4f * Between(t, Laid, Laid + 0.05f, 0.36f, 0.42f) + Between(t, 0.44f, Works, Slack + 0.03f, Leaves);
            return new HandHold { Place = p.Wrist - along * 0.075f + off * (0.074f - 0.016f * press), Thumb = Vector3.Cross(off, over) + off * 0.4f, Along = (over - off * 0.25f) * 1.4f };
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
