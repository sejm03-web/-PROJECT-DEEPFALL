using Deepfall.Core;
using UnityEngine;
using Limb = Deepfall.Enemies.EnemyRig.Limb;

namespace Deepfall.Player
{
    /// <summary>
    /// How arms bend (0.6.12). Every bone is set outright from where the hand and elbow are, never turned on from where
    /// it was last frame, so nothing can wind up over time.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>
        /// How quickly the wrist and forearm settle to a new bend. With a hand bent far back, a hair's breadth changes which
        /// way round is shorter, so they ease over rather than following at once.
        /// </summary>
        private const float WristSharpness = 20f;

        /// <summary>
        /// The most a wrist bends, in degrees (0.14.6): towards the palm or its back, towards the thumb, and towards the
        /// little finger. Past that the handle turns, or lies slantwise, in the hand.
        /// </summary>
        public const float WristBend = 40f;
        public const float WristToThumb = 20f;
        public const float WristToLittle = 42f;
        public const float ForearmTurn = 75f;
        private const float MostSlant = 48f;

        /// <summary>The quickest a hand turns, in degrees a second: just let go or about to take hold, and quite free.</summary>
        private const float FirmTurn = 2400f;
        private const float LooseTurn = 620f;

        private sealed class ArmRest
        {
            public Quaternion Upper;
            public Quaternion Lower;
            public Quaternion Hand;
            public Glide Elbow;
            public Glide Wrist;
            public Glide Twist;
            public bool Placed;
            /// <summary>Which way the elbow of a gripping arm goes, from the arm's frame.</summary>
            public Vector3 Pole = Vector3.down;
            /// <summary>How free the hand is, and how it was last turned, from the body.</summary>
            public float Loose;
            /// <summary>How much nearer the palm the middle of its grip is, to seat what it holds (0.15.1).</summary>
            public float Seat;
            /// <summary>Where a tool is from the middle of the closed hand: across it, towards its back, and along the fingers (0.15.2).</summary>
            public Vector3 At;
            /// <summary>How far along the handle it is moved, clear of any guard.</summary>
            public Vector3 Slide;
            public Quaternion Turned;
            /// <summary>How firmly the hand keeps its place on the handle, how slantwise that is, and where the elbow should be (0.15.1).</summary>
            public float Locked;
            public float Slant;
            public float Swivel;
            public float Sure;
        }

        /// <summary>What a friend's hands take their bearings from.</summary>
        private Quaternion _handFrame = Quaternion.identity;

        /// <summary>
        /// The shoulder itself moves (0.15.1): forward with a long reach, and up and in as the hand goes above it, as the
        /// blade of a real one slides round the ribs. As blows.py, which works the blows out.
        /// </summary>
        private static Vector3 Girdle(Vector3 home, Vector3 wrist, Quaternion frame, float side, float length)
        {
            Vector3 away = wrist - home;
            float gap = away.magnitude;
            float reach = Mathf.SmoothStep(0f, 1f, (gap / length - 0.62f) / 0.42f);
            float high = Mathf.SmoothStep(0f, 1f, (Vector3.Dot(away, frame * Vector3.up) - 0.02f) / 0.4f);
            return home + away / Mathf.Max(gap, 0.0001f) * (0.075f * reach) + frame * new Vector3(-side * 0.025f * high, 0.065f * high, 0f);
        }

        /// <summary>Which way an elbow points when it is a known way round from hanging.</summary>
        private Vector3 Swivelled(Vector3 way, float side, float swivel)
        {
            Vector3 hang = Vector3.ProjectOnPlane((_own ? ArmFrame : _handFrame) * new Vector3(side * 0.6f, -1f, -0.3f), way).normalized;
            return Quaternion.AngleAxis(swivel, way) * hang;
        }

        /// <summary>The furthest a locked hand lets its wrist go before the handle gives in it, in degrees.</summary>
        private const float FirmBend = 54f;

        /// <summary>A hand that keeps its place: slantwise as it took hold, and giving only what a wrist can't.</summary>
        private static Vector2 Firm(Vector3 forearm, Vector3 fingers, Vector3 thumb, float side, float slant)
        {
            var give = new Vector2(0f, slant);
            Vector3 f = fingers, t = thumb;
            Yield(give, side, ref f, ref t);
            float aside = Bent(forearm, f, t, side).y;
            give.y += Mathf.Max(0f, aside - WristToLittle - 4f) + Mathf.Min(0f, aside + WristToThumb + 8f);
            f = fingers;
            t = thumb;
            Yield(give, side, ref f, ref t);
            float bend = Bent(forearm, f, t, side).x;
            give.x = Mathf.Max(0f, bend - FirmBend) + Mathf.Min(0f, bend + FirmBend);
            return give;
        }

        private readonly ArmRest _restL = new ArmRest();
        private readonly ArmRest _restR = new ArmRest();
        private float _stepTime = 10f;

        /// <summary>How far round, each way, an elbow may go from its usual place to spare the wrist, in degrees.</summary>
        private const float SwivelMost = 75f;
        private const int Swivels = 12;
        private readonly float[] _costs = new float[Swivels + 1];

        /// <summary>Remembers an arm as it is at rest, held straight out: the elbow's hinge is then upright.</summary>
        private void RememberArm(Limb arm, ArmRest rest, float side)
        {
            Vector3 hinge = body.up * side;
            rest.Upper = Quaternion.Inverse(Quaternion.LookRotation(arm.Lower.position - arm.Upper.position, hinge)) * arm.Upper.rotation;
            rest.Lower = Quaternion.Inverse(Quaternion.LookRotation(arm.End.position - arm.Lower.position, hinge)) * arm.Lower.rotation;
            rest.Hand = arm.End.localRotation;
            rest.Placed = false;
        }

        /// <summary>
        /// Which side of the arm the elbow is on. It swings round after the hand rather than snapping to a new side, which
        /// it otherwise would as the hand passes in front of where the elbow points.
        /// </summary>
        private Vector3 Elbow(ArmRest rest, Vector3 pole, Vector3 way)
        {
            Quaternion frame = ArmFrame;
            Vector3 local = Quaternion.Inverse(frame) * Vector3.ProjectOnPlane(pole.normalized, way);
            if (!rest.Placed)
            {
                rest.Placed = true;
                rest.Elbow.Set(local);
            }

            Vector3 before = rest.Elbow.At;
            Vector3 turned = Quaternion.Inverse(frame) * way;
            Vector3 at = Vector3.ProjectOnPlane(rest.Elbow.Step(local, Mathf.Lerp(13f, 90f, rest.Sure), _stepTime), turned);
            if (at.sqrMagnitude < 0.0001f)
            {
                at = Vector3.ProjectOnPlane(before, turned);
            }

            // Always at arm's length from the line of the arm, so it goes round it. Cutting across the middle would spin it.
            rest.Elbow.At = _own ? Hanging(at.normalized, turned, rest == _restR ? 1f : -1f, rest.Sure) : at.normalized;
            rest.Elbow.Velocity = Vector3.ProjectOnPlane(rest.Elbow.Velocity, rest.Elbow.At);
            return frame * rest.Elbow.At;
        }

        /// <summary>How far round from hanging the player's own elbows may go, in degrees.</summary>
        private const float OwnElbowMost = 62f;

        /// <summary>
        /// Keeps one of the player's own elbows down and out (0.14.8). Coming back from a blow it could otherwise go round over
        /// the top, and the upper arm rose through the middle of the view.
        /// </summary>
        private static Vector3 Hanging(Vector3 elbow, Vector3 way, float side, float sure)
        {
            Vector3 hang = Vector3.ProjectOnPlane(new Vector3(side * 0.75f, -1f, -0.25f).normalized, way);
            // With the arm along that line there is no lower side to keep to.
            float most = Mathf.Lerp(180f, OwnElbowMost, Mathf.InverseLerp(0.1f, 0.5f, hang.magnitude));
            most = Mathf.Lerp(most, 180f, sure * 2f);
            float off = Vector3.SignedAngle(hang, elbow, way);
            return Mathf.Abs(off) <= most ? elbow : Quaternion.AngleAxis(Mathf.Sign(off) * most, way) * hang.normalized;
        }

        private void Bend(Limb arm, ArmRest rest, Vector3 wrist, Vector3 pole)
        {
            Vector3 shoulder = arm.Upper.position;
            Vector3 away = wrist - shoulder;
            float far = Mathf.Clamp(away.magnitude, Mathf.Abs(arm.UpperLength - arm.LowerLength) + 0.01f, arm.Reach * 0.999f);
            Vector3 way = away.sqrMagnitude > 0.000001f ? away.normalized : Vector3.down;
            Vector3 hinge = Vector3.Cross(way, Elbow(rest, pole, way));
            hinge = hinge.sqrMagnitude > 0.0001f ? hinge.normalized : Vector3.Cross(way, Vector3.forward).normalized;
            float cos = (arm.UpperLength * arm.UpperLength + far * far - arm.LowerLength * arm.LowerLength) / (2f * arm.UpperLength * far);
            float angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            Vector3 upper = way * Mathf.Cos(angle) + Vector3.Cross(hinge, way) * Mathf.Sin(angle);
            arm.Upper.rotation = Quaternion.LookRotation(upper, hinge) * rest.Upper;
            Vector3 lower = shoulder + way * far - arm.Lower.position;
            arm.Lower.rotation = Quaternion.LookRotation(lower, hinge) * rest.Lower;
        }

        /// <summary>
        /// Reaches a hand for a place, its palm meeting it, the thumb pointing as asked. The fingers go the way of
        /// <paramref name="along"/> as strongly as it is long, and otherwise carry on from the arm.
        /// </summary>
        private void Reach(Limb arm, float side, Vector3 place, Vector3 thumb, Vector3 pole, bool gripping, Vector3 along = default)
        {
            ArmRest rest = side > 0f ? _restR : _restL;
            bool fresh = !rest.Placed;
            float side1 = side > 0f ? 1f : -1f;
            thumb = thumb.sqrMagnitude > 0.0001f ? thumb.normalized : body.forward;
            float say = Mathf.Min(along.magnitude, 3f);
            Vector3 line = (place - arm.Upper.position).normalized;
            Vector3 fingers = Fingers(along, say, line, thumb);
            Vector3 laid = Quaternion.AngleAxis(rest.Slant * rest.Locked, Vector3.Cross(fingers, thumb)) * fingers;
            Vector3 wrist = place - laid * (gripping ? 0.08f : 0.05f);
            if (gripping && _stepTime > 0f)
            {
                Vector3 known = rest.Sure > 0f ? Swivelled((wrist - arm.Upper.position).normalized, side1, rest.Swivel) : pole;
                Vector3 to = rest.Sure > 0.999f ? known : Vector3.Slerp(Spare(arm, side1, wrist, pole, thumb, along, say).normalized, known.normalized, rest.Sure);
                rest.Pole = Quaternion.Inverse(ArmFrame) * to;
            }

            Bend(arm, rest, wrist, gripping ? ArmFrame * rest.Pole : pole);

            Vector3 forearm = (arm.End.position - arm.Lower.position).normalized;
            fingers = Fingers(along, say, forearm, thumb);
            Vector3 give = Give(forearm, HingeOf(arm, rest), fingers, thumb, side1, say, out _);
            if (rest.Locked > 0f)
            {
                give = Vector2.Lerp(give, Firm(forearm, fingers, thumb, side1, rest.Slant), rest.Locked);
            }

            if (fresh)
            {
                rest.Wrist.Set(give);
            }

            // The short way round.
            give.x = rest.Wrist.At.x + Mathf.DeltaAngle(rest.Wrist.At.x, give.x);
            Yield(rest.Wrist.Step(give, WristSharpness, _stepTime), side1, ref fingers, ref thumb);

            if (_lying > 0.5f && side > 0f)
            {
                // Flat on the floor.
                fingers = body.forward;
                thumb = -body.right;
            }

            Vector3 back = side > 0f ? Vector3.Cross(thumb, fingers) : Vector3.Cross(fingers, thumb);
            Quaternion open = Quaternion.LookRotation(new Vector3(side, 0f, 0f), Vector3.up);
            Quaternion hand = Quaternion.LookRotation(fingers, back) * Quaternion.Inverse(open) * arm.EndRotationInBody;

            // Letting go of a weapon or catching it again, the hand turns over in its own time.
            Quaternion frame = ArmFrame;
            Quaternion from = Quaternion.Inverse(frame) * hand;
            if (!fresh && rest.Loose > 0.001f)
            {
                from = Quaternion.RotateTowards(rest.Turned, from, Mathf.Lerp(FirmTurn, LooseTurn, Mathf.Sqrt(rest.Loose)) * _stepTime);
                hand = frame * from;
            }

            rest.Turned = from;

            // The forearm takes half the turn of the hand, as its two bones do, so the wrist doesn't wring.
            Quaternion turn = hand * Quaternion.Inverse(arm.Lower.rotation * rest.Hand);
            float half = Mathf.DeltaAngle(0f, 2f * Mathf.Rad2Deg * Mathf.Atan2(Vector3.Dot(new Vector3(turn.x, turn.y, turn.z), forearm), turn.w)) * 0.5f;
            half *= Mathf.InverseLerp(90f, 60f, Mathf.Abs(half));
            var twist = new Vector3(half, 0f, 0f);
            if (fresh)
            {
                rest.Twist.Set(twist);
            }

            half = rest.Twist.Step(twist, WristSharpness, _stepTime).x;
            arm.Lower.rotation = Quaternion.AngleAxis(half, forearm) * arm.Lower.rotation;
            arm.End.rotation = hand;
        }

        /// <summary>
        /// How a hand is bent from the line of its forearm, in degrees: x towards the palm (or its back, below 0), y towards
        /// the little finger (or the thumb, below 0).
        /// </summary>
        private static Vector2 Bent(Vector3 forearm, Vector3 fingers, Vector3 thumb, float side)
        {
            Vector3 back = Vector3.Cross(thumb, fingers) * side;
            return new Vector2(
                Mathf.Atan2(Vector3.Dot(forearm, back), Vector3.Dot(forearm, fingers)) * Mathf.Rad2Deg,
                Mathf.Asin(Mathf.Clamp(Vector3.Dot(forearm, thumb), -1f, 1f)) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// How a hand best takes hold of something, with the arm where it is (0.14.6): turned round the handle (x), and then
        /// slantwise across it (y). Two things pull on the fingers: the way of the arm, so the wrist is straight, and the way
        /// they were meant to go. The elbow then swings to where the forearm is least wrung. The sum of the two moves smoothly
        /// as the arm does, where picking the best of many ways would jump from one to another.
        /// </summary>
        private static Vector2 Give(Vector3 forearm, Vector3 hinge, Vector3 fingers, Vector3 thumb, float side, float say, out float strain)
        {
            float aside = Mathf.Asin(Mathf.Clamp(Vector3.Dot(forearm, thumb), -1f, 1f)) * Mathf.Rad2Deg;
            float slant = Mathf.Clamp(aside > 0f ? Mathf.Max(0f, aside - WristToLittle) : Mathf.Min(0f, aside + WristToThumb), -MostSlant, MostSlant);
            float over = aside > 0f ? Mathf.Max(0f, aside - 25f) : Mathf.Max(0f, -aside - 12f);
            float meant = Mathf.Lerp(0.23f, 1.2f, Mathf.InverseLerp(0.6f, 1f, say)) + 1.5f * Mathf.Max(0f, say - 1f);

            // With the arm coming from one particular way there is no best way to hold, and just beside it the hand would
            // spin. There is always one such way: the slight lean puts it where no blow goes, measured over every weapon.
            Vector3 best = Vector3.ProjectOnPlane(forearm, thumb) + fingers * meant + Vector3.Cross(thumb, fingers) * (side * 0.04f);
            var give = new Vector2(Vector3.SignedAngle(fingers, best, thumb) * side, slant);
            Yield(give, side, ref fingers, ref thumb);
            float bend = Bent(forearm, fingers, thumb, side).x * Mathf.Deg2Rad;
            float twist = Twist(forearm, hinge, fingers, thumb, side) * Mathf.Deg2Rad;
            strain = (1f - Mathf.Cos(bend)) * 2f + (1f - Mathf.Cos(twist)) * 1.5f + over / 20f;
            return give;
        }

        private static void Yield(Vector2 give, float side, ref Vector3 fingers, ref Vector3 thumb)
        {
            fingers = Quaternion.AngleAxis(give.x * side, thumb) * fingers;
            Quaternion slant = Quaternion.AngleAxis(give.y, Vector3.Cross(fingers, thumb));
            fingers = slant * fingers;
            thumb = slant * thumb;
        }

        /// <summary>How far a hand is turned over from the easy way, thumb on the side the elbow bends to.</summary>
        private static float Twist(Vector3 forearm, Vector3 hinge, Vector3 fingers, Vector3 thumb, float side) =>
            Vector3.SignedAngle(Vector3.ProjectOnPlane(hinge, forearm) * side, Vector3.ProjectOnPlane(Vector3.Cross(thumb, fingers) * side, forearm), forearm);

        /// <summary>The line an arm's elbow turns about, however straight the arm.</summary>
        private static Vector3 HingeOf(Limb arm, ArmRest rest) => arm.Lower.rotation * Quaternion.Inverse(rest.Lower) * Vector3.up;

        /// <summary>
        /// Where the elbow should be for the wrist to be easy (0.14.6). People bring an elbow out or in to suit how a thing is
        /// held; left in one place, the wrist had to take up all of the difference. Every place round the arm is weighed, and
        /// the answer is their balance, so it never jumps from one to another.
        /// </summary>
        private Vector3 Spare(Limb arm, float side, Vector3 wrist, Vector3 pole, Vector3 thumb, Vector3 along, float say)
        {
            Vector3 shoulder = arm.Upper.position;
            Vector3 away = wrist - shoulder;
            if (away.sqrMagnitude < 0.0001f)
            {
                return pole;
            }

            Vector3 way = away.normalized;
            Vector3 usual = Vector3.ProjectOnPlane(pole, way).normalized;
            float far = Mathf.Clamp(away.magnitude, Mathf.Abs(arm.UpperLength - arm.LowerLength) + 0.01f, arm.Reach * 0.999f);
            float cos = Mathf.Clamp((arm.UpperLength * arm.UpperLength + far * far - arm.LowerLength * arm.LowerLength) / (2f * arm.UpperLength * far), -1f, 1f);
            float sin = Mathf.Sqrt(1f - cos * cos);
            float all = 0f;
            float swivel = 0f;
            float least = float.MaxValue;
            for (int i = 0; i <= Swivels; i++)
            {
                float turn = Mathf.Lerp(-SwivelMost, SwivelMost, i / (float)Swivels);
                Vector3 to = Quaternion.AngleAxis(turn, way) * usual;
                Vector3 elbow = (way * cos + to * sin) * arm.UpperLength;
                Vector3 forearm = (way * far - elbow).normalized;
                Give(forearm, Vector3.Cross(way, to), Fingers(along, say, forearm, thumb), thumb, side, say, out float strain);
                float cost = strain + turn * turn / (_own ? 700f : 2000f) + InTheWay(shoulder, shoulder + elbow, wrist);
                _costs[i] = cost;
                least = Mathf.Min(least, cost);
            }

            for (int i = 0; i <= Swivels; i++)
            {
                float weight = Mathf.Exp((least - _costs[i]) * 0.25f);
                all += weight;
                swivel += weight * Mathf.Lerp(-SwivelMost, SwivelMost, i / (float)Swivels);
            }

            return Quaternion.AngleAxis(swivel / all, way) * usual;
        }

        /// <summary>The player's own arm is kept from passing across their eyes, as one raised with both hands on a haft would.</summary>
        private float InTheWay(Vector3 shoulder, Vector3 elbow, Vector3 wrist)
        {
            if (!_own)
            {
                return 0f;
            }

            Vector3 eye = _view.position + _view.forward * 0.12f;
            float near = Mathf.Min(Vector3.Distance(eye, elbow), Mathf.Min(Vector3.Distance(eye, (elbow + wrist) * 0.5f), Vector3.Distance(eye, (shoulder + elbow) * 0.5f)));
            near = Mathf.Min(near, Vector3.Distance(eye, Vector3.Lerp(elbow, wrist, 0.8f)));
            float in1 = Mathf.Max(0f, 0.3f - near) / 0.1f;
            return in1 * 1.5f;
        }

        /// <summary>
        /// Which way the fingers go about a haft: with the knuckles' own way, turned some of the way towards the arm's. The
        /// turn dies away as the two become opposite, so there is no point at which it changes sides.
        /// </summary>
        private Vector3 Fingers(Vector3 along, float say, Vector3 arm, Vector3 thumb)
        {
            if (say < 0.01f)
            {
                return Across(arm, thumb);
            }

            if (say > 0.5f)
            {
                // The hand itself weighs how far to turn towards the arm: see Give.
                return Across(along, thumb);
            }

            Vector3 knuckles = Across(along, thumb);
            Vector3 aside = Vector3.Cross(thumb, knuckles);
            // None of it left by the time the knuckles have all the say, or the hand would jump there.
            float turn = Vector3.Dot(arm, aside) * (1f - 2f * say) * 100f;
            Vector3 fingers = Quaternion.AngleAxis(turn, thumb) * knuckles;
            return Vector3.Slerp(Across(arm, thumb), fingers, say * 2f).normalized;
        }

        /// <summary>The part of a direction square to another.</summary>
        private Vector3 Across(Vector3 way, Vector3 axis)
        {
            Vector3 across = Vector3.ProjectOnPlane(way, axis);
            return across.sqrMagnitude > 0.0001f ? across.normalized : Vector3.ProjectOnPlane(ArmFrame * new Vector3(0f, -0.5f, 1f), axis).normalized;
        }

        /// <summary>How far each wrist is bent and each forearm turned from easy, in degrees, for tests: see <see cref="Bent"/>.</summary>
        public void Wrists(out Vector3 right, out Vector3 left)
        {
            right = WristOf(_armR, 1f);
            left = WristOf(_armL, -1f);
        }

        private static Vector3 WristOf(Limb arm, float side)
        {
            Quaternion open = Quaternion.LookRotation(new Vector3(side, 0f, 0f), Vector3.up);
            Quaternion hand = arm.End.rotation * Quaternion.Inverse(arm.EndRotationInBody) * open;
            Vector3 fingers = hand * Vector3.forward, back = hand * Vector3.up;
            Vector3 thumb = Vector3.Cross(fingers, back) * side;
            Vector3 forearm = (arm.End.position - arm.Lower.position).normalized;
            Vector3 hinge = Vector3.Cross(forearm, arm.Lower.position - arm.Upper.position);
            Vector2 bent = Bent(forearm, fingers, thumb, side);
            return new Vector3(bent.x, bent.y, Twist(forearm, hinge, fingers, thumb, side));
        }

        /// <summary>How the left hand and forearm are turned, for tests.</summary>
        public void OwnLeftArm(out Quaternion hand, out Quaternion forearm)
        {
            hand = _armL.End.rotation;
            forearm = _armL.Lower.rotation;
        }

        /// <summary>How the right hand and forearm are turned, for tests.</summary>
        public void OwnRightArm(out Quaternion hand, out Quaternion forearm)
        {
            hand = _armR.End.rotation;
            forearm = _armR.Lower.rotation;
        }
    }
}
