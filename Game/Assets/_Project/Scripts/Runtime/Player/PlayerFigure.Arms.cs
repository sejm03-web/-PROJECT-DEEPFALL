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

        /// <summary>The most a hand gripping a weapon bends from the line of its forearm, in degrees.</summary>
        private const float WristLimit = 55f;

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
            /// <summary>How free the hand is, and how it was last turned, from the body.</summary>
            public float Loose;
            public Quaternion Turned;
        }

        private readonly ArmRest _restL = new ArmRest();
        private readonly ArmRest _restR = new ArmRest();
        private float _stepTime = 10f;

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
            Vector3 at = Vector3.ProjectOnPlane(rest.Elbow.Step(local, 13f, _stepTime), turned);
            if (at.sqrMagnitude < 0.0001f)
            {
                at = Vector3.ProjectOnPlane(before, turned);
            }

            // Always at arm's length from the line of the arm, so it goes round it. Cutting across the middle would spin it.
            rest.Elbow.At = at.normalized;
            rest.Elbow.Velocity = Vector3.ProjectOnPlane(rest.Elbow.Velocity, rest.Elbow.At);
            return frame * rest.Elbow.At;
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
            thumb = thumb.sqrMagnitude > 0.0001f ? thumb.normalized : body.forward;
            float say = Mathf.Clamp01(along.magnitude);
            Vector3 line = (place - arm.Upper.position).normalized;
            Vector3 fingers = Fingers(along, say, line, thumb);
            Bend(arm, rest, place - fingers * (gripping ? 0.08f : 0.05f), pole);

            Vector3 forearm = (arm.End.position - arm.Lower.position).normalized;
            fingers = Fingers(along, say, forearm, thumb);
            float bent = Vector3.Angle(fingers, forearm);
            Vector3 give = Vector3.zero;
            if (say > 0f && bent > WristLimit)
            {
                // Wrists only go so far: past that the weapon lies slantwise in the hand.
                // Eased off again towards straight back, where there is no telling which way round to go.
                give = Vector3.Cross(fingers, forearm).normalized * ((bent - WristLimit) * Mathf.InverseLerp(180f, 110f, bent) * say);
            }

            // Kept as the hand sees it, so it goes along with a swing instead of trailing it.
            Quaternion held = Quaternion.LookRotation(fingers, thumb);
            give = Quaternion.Inverse(held) * give;
            if (fresh)
            {
                rest.Wrist.Set(give);
            }

            give = held * rest.Wrist.Step(give, WristSharpness, _stepTime);
            Quaternion ease = Quaternion.AngleAxis(give.magnitude, give.normalized);
            fingers = ease * fingers;
            thumb = ease * thumb;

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
        /// Which way the fingers go about a haft: with the knuckles' own way, turned some of the way towards the arm's. The
        /// turn dies away as the two become opposite, so there is no point at which it changes sides.
        /// </summary>
        private Vector3 Fingers(Vector3 along, float say, Vector3 arm, Vector3 thumb)
        {
            if (say < 0.01f)
            {
                return Across(arm, thumb);
            }

            Vector3 knuckles = Across(along, thumb);
            Vector3 aside = Vector3.Cross(thumb, knuckles);
            float turn = Vector3.Dot(arm, aside) * (1f - say) * 100f;
            Vector3 fingers = Quaternion.AngleAxis(turn, thumb) * knuckles;
            return say > 0.5f ? fingers : Vector3.Slerp(Across(arm, thumb), fingers, say * 2f).normalized;
        }

        /// <summary>The part of a direction square to another.</summary>
        private Vector3 Across(Vector3 way, Vector3 axis)
        {
            Vector3 across = Vector3.ProjectOnPlane(way, axis);
            return across.sqrMagnitude > 0.0001f ? across.normalized : Vector3.ProjectOnPlane(ArmFrame * new Vector3(0f, -0.5f, 1f), axis).normalized;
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
