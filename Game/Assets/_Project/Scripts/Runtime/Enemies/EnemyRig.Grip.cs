using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// The hands on a weapon (0.8.6): each turns so the haft runs through the fist, thumb towards the point and the
    /// fingers closed round it. A long weapon has the other hand behind the first, near its pommel.
    /// </summary>
    public sealed partial class EnemyRig
    {
        /// <summary>The furthest the wrist bends, in degrees. Past it the haft lies slantwise across the palm.</summary>
        private const float WristLimit = 70f;

        /// <summary>How far each joint of the fingers closes about a haft, in degrees.</summary>
        private const float FingerCurl = 95f;

        /// <summary>How far each joint of the thumb closes, from its root to its tip, in degrees: over the haft, then back round it.</summary>
        private static readonly float[] ThumbCurl = { 60f, 45f, 125f };

        /// <summary>The same for a broad hand, whose thumb is part of the palm and only leans in.</summary>
        private static readonly float[] BroadThumbCurl = { 12f, 25f, 25f };

        /// <summary>The same for a whole hand, made as ours are (0.12.5): over the haft and down onto the fingers.</summary>
        private static readonly float[] WholeThumbCurl = { 48f, 50f, 60f };

        /// <summary>How far in front of a pistol's heel the hand holds it, in metres.</summary>
        private const float PistolGrip = 0.09f;

        /// <summary>How fast a hand turns about the haft it holds, in degrees a second.</summary>
        private const float HandTurn = 900f;

        /// <summary>The most a hand turns about its haft from one preview to the next, in degrees: no limit unless set.</summary>
        public float PreviewTurn { get; set; } = 180f;

        private float TurnNow => Application.isPlaying ? HandTurn * Time.deltaTime : PreviewTurn;

        /// <summary>Held by a pistol's butt: fingers towards the muzzle, thumb on top.</summary>
        public bool HoldsPistol { get; set; }

        /// <summary>Where the other hand goes, in metres along the weapon from the first (behind it is negative). 0 for one-handed.</summary>
        public float SupportHand { get; set; }

        private Fist _fistR;
        private Fist _fistL;

        /// <summary>Where the haft runs through the weapon hand.</summary>
        public Vector3 Palm => _fistR.Palm;

        /// <summary>The way the weapon hand's thumb points, which for a blade is towards its point.</summary>
        public Vector3 Thumb => _fistR.Thumb;

        /// <summary>How far the other hand is from the haft, in metres, and whether it is holding on.</summary>
        public float SupportGap { get; private set; }

        /// <summary>A hand that can close on something: how it is made, learnt at rest.</summary>
        private sealed class Fist
        {
            public Limb Arm;
            public float Side;
            public Vector3 Palm;
            public Vector3 Thumb;
            private Vector3 _fingersAtRest;
            private Vector3 _backAtRest;
            private float _along;
            private float _out;
            private readonly bool _broad;
            private readonly bool _whole;
            private Vector3 _lead;
            private bool _held;
            private Quaternion _onHaft;
            private readonly List<Transform> _fingers = new List<Transform>();
            private readonly List<Quaternion> _fingerRest = new List<Quaternion>();
            private readonly List<Transform> _thumb = new List<Transform>();
            private readonly List<Quaternion> _thumbRest = new List<Quaternion>();
            private Vector3 _thumbRoot;
            private Quaternion _thumbInHand;

            public Fist(Limb arm, float side, Transform body)
            {
                Arm = arm;
                Side = side;
                Quaternion inverse = Quaternion.Inverse(body.rotation);
                Transform finger = ChildLike(arm.End, "hand");
                Vector3 along = finger != null ? finger.position - arm.End.position : arm.End.position - arm.Lower.position;
                _fingersAtRest = (inverse * along).normalized;
                Vector3 back = Vector3.ProjectOnPlane(Vector3.up, _fingersAtRest);
                _backAtRest = back.sqrMagnitude > 0.01f ? back.normalized : Vector3.right;
                // A thin hand has a thumb of its own and closes right round; a broad one is a mitten, its thumb hung from the forearm.
                _broad = Other(arm.End, null) == null;
                // One with flesh on it holds a haft against the roots of its fingers.
                _whole = !_broad && Other(arm.End, null).name.StartsWith("thumb");
                _along = finger != null ? along.magnitude * (_broad || _whole ? 0.8f : 0.6f) : 0f;
                _out = finger != null ? along.magnitude * (_whole ? 0.27f : _broad ? 0.35f : 0.62f) : 0f;
                for (; finger != null; finger = ChildLike(finger, "hand"))
                {
                    _fingers.Add(finger);
                    _fingerRest.Add(finger.localRotation);
                }

                Palm = arm.End.position;

                // The thumb hangs from the hand on some models and from the forearm on others: either way it goes with the hand.
                Transform thumb = Other(arm.End, null);
                if (thumb == null)
                {
                    thumb = Other(arm.End.parent, arm.End);
                }

                if (thumb != null)
                {
                    _thumbRoot = arm.End.InverseTransformPoint(thumb.position);
                    _thumbInHand = Quaternion.Inverse(arm.End.rotation) * thumb.rotation;
                }

                for (; thumb != null; thumb = thumb.childCount > 0 ? thumb.GetChild(0) : null)
                {
                    _thumb.Add(thumb);
                    _thumbRest.Add(thumb.localRotation);
                }
            }

            /// <summary>Adds its fingers and thumb to a list of joints.</summary>
            public void Collect(List<Transform> joints)
            {
                foreach (Transform joint in _fingers)
                {
                    joints.Add(joint);
                }

                foreach (Transform joint in _thumb)
                {
                    joints.Add(joint);
                }
            }

            /// <summary>A child bone that isn't the fingers, or null.</summary>
            private static Transform Other(Transform parent, Transform than)
            {
                foreach (Transform child in parent)
                {
                    if (child != than && !child.name.StartsWith("hand") && !child.name.EndsWith("_end"))
                    {
                        return child;
                    }
                }

                return null;
            }

            /// <summary>How far from the shoulder it can hold something, in metres.</summary>
            public float Span => Arm.Reach + _along;

            /// <summary>Reaches for a haft and closes on it. <paramref name="thumb"/> runs along it; the fingers go towards <paramref name="lead"/>, as far as the wrist allows.</summary>
            public void Hold(Vector3 at, Vector3 thumb, Vector3 lead, float armsSay, Vector3 pole, float turn, Transform body)
            {
                bool held = _held;
                Vector3 before = held ? Vector3.ProjectOnPlane(body.TransformDirection(_lead), thumb) : Vector3.zero;
                held &= before.sqrMagnitude > 0.01f;
                Quaternion haft = Quaternion.LookRotation(thumb, lead);
                Quaternion heldAs = _onHaft;
                Quaternion hand = Arm.End.rotation;
                Vector3 fingers = Vector3.zero, back = Vector3.zero;

                // More than once: which way the wrist can turn depends on where the arm ends up, and that on how the hand is turned.
                Solve(Arm, at, pole);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 forearm = (Arm.End.position - Arm.Lower.position).normalized;
                    // The forearm decides which way the hand lies round the haft; the blade does as the two come into line.
                    Vector3 across = Vector3.ProjectOnPlane(forearm, thumb) * armsSay;
                    float line = 1f - Mathf.Clamp01(across.magnitude);
                    fingers = across + Vector3.ProjectOnPlane(lead, thumb) * (armsSay > 0f ? line * line : 1f);
                    fingers = fingers.sqrMagnitude > 0.0001f ? fingers.normalized : Vector3.ProjectOnPlane(lead, thumb).normalized;
                    if (held)
                    {
                        // Round the haft at a hand's pace, never flipping over.
                        float round = Vector3.SignedAngle(before, fingers, thumb);
                        fingers = Quaternion.AngleAxis(Mathf.Clamp(round, -turn, turn), thumb) * before.normalized;
                    }

                    _lead = body.InverseTransformDirection(fingers);
                    _held = true;
                    Vector3 up = thumb;
                    float bent = Vector3.Angle(fingers, forearm);
                    if (bent > WristLimit)
                    {
                        Quaternion ease = Quaternion.AngleAxis(bent - WristLimit, Vector3.Cross(fingers, forearm).normalized);
                        fingers = ease * fingers;
                        up = ease * up;
                    }

                    // The bend of the wrist keeps to the same pace.
                    Quaternion onHaft = Quaternion.Inverse(haft) * Quaternion.LookRotation(fingers, up);
                    if (held)
                    {
                        onHaft = Quaternion.RotateTowards(heldAs, onHaft, turn);
                        fingers = haft * onHaft * Vector3.forward;
                        up = haft * onHaft * Vector3.up;
                    }

                    _onHaft = onHaft;
                    Thumb = up;
                    back = Vector3.Cross(up, fingers) * Side;
                    hand = Quaternion.LookRotation(fingers, back) * Quaternion.Inverse(Quaternion.LookRotation(_fingersAtRest, _backAtRest)) * Arm.EndRotationInBody;
                    Solve(Arm, at - fingers * _along + back * _out, pole);
                }

                Arm.End.rotation = hand;
                Close(fingers, back, FingerCurl);
                Palm = Arm.End.position + fingers * _along - back * _out;
            }

            /// <summary>Lets go: the hand hangs loosely.</summary>
            public void Open()
            {
                Vector3 fingers = (Arm.End.position - Arm.Lower.position).normalized;
                _held = false;
                Vector3 back = Arm.End.rotation * Quaternion.Inverse(Arm.EndRotationInBody) * _backAtRest;
                Close(fingers, Vector3.ProjectOnPlane(back, fingers).normalized, 25f);
            }

            private void Close(Vector3 fingers, Vector3 back, float curl)
            {
                for (int i = 0; i < _fingers.Count; i++)
                {
                    _fingers[i].localRotation = _fingerRest[i];
                    _fingers[i].rotation = Quaternion.AngleAxis(i > 0 || (!_broad && _fingers.Count == 1) ? curl * 1.2f : curl, Vector3.Cross(fingers, -back)) * _fingers[i].rotation;
                }

                for (int i = 0; i < _thumb.Count; i++)
                {
                    if (i == 0)
                    {
                        _thumb[0].SetPositionAndRotation(Arm.End.TransformPoint(_thumbRoot), Arm.End.rotation * _thumbInHand);
                    }
                    else
                    {
                        _thumb[i].localRotation = _thumbRest[i];
                    }

                    float bend = curl / FingerCurl * (_whole ? WholeThumbCurl : _broad ? BroadThumbCurl : ThumbCurl)[Mathf.Min(i, 2)];
                    _thumb[i].rotation = Quaternion.AngleAxis(bend, Vector3.Cross(fingers, -back)) * _thumb[i].rotation;
                }
            }
        }

        private void BindGrip()
        {
            _fistR = new Fist(_armR, 1f, _body);
            _fistL = new Fist(_armL, -1f, _body);
        }

        /// <summary>Reaches the weapon arm for the grip, closes the hand round the haft, and puts the weapon in it.</summary>
        private void HoldWeapon(Vector3 pole)
        {
            if (HoldsPistol)
            {
                _fistR.Hold(_grip.position + _grip.forward * PistolGrip, _grip.up, _grip.forward, 0f, pole, TurnNow, _body);
                _grip.position = _fistR.Palm - _grip.forward * PistolGrip;
                return;
            }

            _fistR.Hold(_grip.position, _grip.forward, -_grip.up * 0.5f, 1f, pole, TurnNow, _body);

            // The arms are shorter than the reach blows are traced with: the weapon is carried in the hand, at the
            // traced angle. Only the picture moves; hits are traced from the enemy's eyes, not from this.
            _grip.position = _fistR.Palm;
        }

        /// <summary>
        /// The other hand on a long weapon. It lets go when a blow carries the hilt out of its reach, easing off to
        /// <paramref name="free"/>, and takes hold again as the hilt comes back.
        /// </summary>
        private bool SupportWeapon(Vector3 free, Vector3 pole)
        {
            if (SupportHand == 0f || _grip == null)
            {
                return false;
            }

            Vector3 hilt = _grip.position + _grip.forward * SupportHand;
            float reach = Vector3.Distance(_armL.Upper.position, hilt) / _fistL.Span;
            float holding = Mathf.InverseLerp(1.2f, 1.02f, reach);
            if (holding <= 0f)
            {
                SupportGap = -1f;
                return false;
            }

            _fistL.Hold(Vector3.Lerp(free, hilt, holding), _grip.forward, -_grip.up * 0.5f, 1f, pole, TurnNow, _body);
            SupportGap = Vector3.Distance(_fistL.Palm, hilt);
            return true;
        }
    }
}
