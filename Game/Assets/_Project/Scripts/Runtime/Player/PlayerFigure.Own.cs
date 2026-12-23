using Deepfall.Combat;
using UnityEngine;
using Limb = Deepfall.Enemies.EnemyRig.Limb;

namespace Deepfall.Player
{
    /// <summary>
    /// The figure as the player's own body (0.6.11), seen from inside: no head, kept under and just behind the camera,
    /// its arms reaching for wherever the view's hands are.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        private bool _own;
        private Transform _view;
        private WeaponViewmodel _held;
        private Vector3 _shoulderL;
        private Vector3 _shoulderR;

        private float _setBack;
        private float _steps;
        private bool _stepping;

        public bool IsOwn => _own;

        /// <summary>
        /// Where the shoulders and arms are in their swing. The player's own go with the footsteps they hear and feel, which
        /// are slower than legs this short need to be to keep up with the ground (0.6.15).
        /// </summary>
        private float ArmPhase => _stepping ? ArmSwing(_steps) : _gait;

        /// <summary>One swing there and back for every two footsteps, the left hand furthest ahead as the right foot lands.</summary>
        public static float ArmSwing(float steps) => steps * 0.5f - 0.25f - 1.2f / (Mathf.PI * 2f);

        /// <summary>Keeps the arms in time with the footsteps. Eased, as the count jumps to a whole step on landing.</summary>
        public void KeepStep(float steps, float dt)
        {
            _steps = _stepping ? Mathf.Lerp(_steps, steps, 1f - Mathf.Exp(-16f * dt)) : steps;
            _stepping = true;
        }

        /// <summary>Makes this the player's own body. Call once it has its bones.</summary>
        public void BecomeOwn(Transform view, WeaponViewmodel held)
        {
            _own = true;
            _view = view;
            _held = held;
            _shoulderL = _armL.Upper.localPosition;
            _shoulderR = _armR.Upper.localPosition;

            // The camera is where the head would be.
            _neck.Joint.localScale = Vector3.one * 0.001f;
            capeShoulders.gameObject.SetActive(false);
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>Keeps the neck behind the camera, further back looking down, so the view is over the chest and never inside it.</summary>
        private void StayUnderView()
        {
            Vector3 eye = _view.position;
            Vector3 neck = _neck.Joint.position;
            // Far enough that a long gun held across the chest is in front of it, not inside it (0.10.4).
            _setBack = 0.2f * Mathf.InverseLerp(15f, 75f, _pitch) + 0.2f * Mathf.InverseLerp(40f, 75f, ViewPitch);
            Vector3 move = eye - body.forward * (0.14f + _setBack) - neck;
            move.y = Mathf.Min(0f, eye.y - 0.2f - neck.y);
            _hips.Joint.position += move;
        }

        /// <summary>How far down the player looks, in degrees.</summary>
        private float ViewPitch => Mathf.Asin(Mathf.Clamp(Vector3.Dot(_view.forward, Vector3.down), -1f, 1f)) * Mathf.Rad2Deg;

        /// <summary>
        /// What the arms take their bearings from. A player's own are turned with the view, as the weapon is: left with the
        /// body, they would be wrung round as the hands went down past the belt (0.10.4).
        /// </summary>
        private Quaternion ArmFrame => _own && !_held.Empty
            ? body.rotation * Quaternion.Euler(ViewPitch, 0f, 0f)
            : body.rotation;

        /// <summary>Puts a shoulder where it would be looking straight ahead, then brings it round the eyes with the view.</summary>
        private void Shoulder(Limb arm, Vector3 shoulder)
        {
            arm.Upper.localPosition = shoulder;
            Vector3 level = arm.Upper.position + body.forward * _setBack - _view.position;
            arm.Upper.position = _view.position + ArmFrame * (Quaternion.Inverse(body.rotation) * level);
        }

        /// <summary>Where the palms ended up, for tests.</summary>
        public void OwnPalms(out Vector3 right, out Vector3 left)
        {
            Palm(_armR, 1f, out right);
            Palm(_armL, -1f, out left);
        }

        /// <summary>The free left hand from its shoulder: elbow bent, forearm just in view.</summary>
        private static readonly Vector3 FreeHand = new Vector3(-0.09f, 0.0f, 0.51f);

        /// <summary>
        /// Hangs the free hand from its shoulder, wherever the body has taken that, so the whole arm moves together. It swings
        /// against the legs, pumps in a run, and goes out for balance in the air or a slide.
        /// </summary>
        private void HangFreeHand(float stride, float run, float breath)
        {
            Shoulder(_armL, _shoulderL);
            Quaternion turn = ArmFrame * Quaternion.Euler(0f, _hold.Twist * 0.4f, 0f);
            float swing = -Mathf.Sin(ArmPhase * Mathf.PI * 2f + 1.2f) * stride;
            Vector3 at = FreeHand + new Vector3(
                swing * Mathf.Lerp(0.012f, 0.05f, run),
                breath * 0.005f + Mathf.Abs(swing) * 0.015f + run * stride * 0.05f + swing * 0.05f * run,
                swing * Mathf.Lerp(0.04f, 0.11f, run) - 0.05f * run * stride);
            at += new Vector3(-0.12f, 0.09f, -0.04f) * Mathf.Max(_air, _slide) + new Vector3(-0.08f, 0.03f, -0.06f) * _dash;
            _held.FreePlace = _armL.Upper.position + turn * at;
            _held.FreeTurn = turn;
        }

        private void PoseOwnArms(float stride, float run, float breath)
        {
            HangFreeHand(stride, run, breath);
            _held.Hands(out HandHold right, out HandHold left);
            OwnArm(_armR, 1f, _shoulderR, right);
            OwnArm(_armL, -1f, _shoulderL, left);
            Curl(_fingersR, right.Fist, false);
            Curl(_fingersL, left.Fist, false);
        }

        private void OwnArm(Limb arm, float side, Vector3 shoulder, in HandHold hold)
        {
            Shoulder(arm, shoulder);
            Quaternion frame = ArmFrame;
            (side > 0f ? _restR : _restL).Loose = hold.Loose;
            float high = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f, 0.38f, Vector3.Dot(hold.Place - _view.position, frame * Vector3.up)));
            arm.Upper.position += body.right * (side * 0.12f * high);
            Vector3 away = hold.Place - arm.Upper.position;
            // The view's hands go a little further than arms do: the shoulder goes with them. It starts before the arm is
            // straight, since an elbow locking out jumps several degrees over the last few millimetres.
            float past = away.magnitude - (arm.Reach * 0.9f + 0.05f);
            arm.Upper.position += away.normalized * (0.5f * (past + Mathf.Sqrt(past * past + 0.0016f)));

            // With a hand up high the elbow goes out to the side, to leave the middle of the view clear.
            Vector3 pole = frame * new Vector3(side * Mathf.Lerp(0.6f, 1.7f, high), Mathf.Lerp(-1f, -0.35f, high), -0.3f);
            Vector3 place = hold.Place;
            float dt = _stepTime;
            for (int i = 0; i < 3; i++)
            {
                // Time only passes on the first try; the others just bring the palm onto the grip.
                _stepTime = i == 0 ? dt : 0f;
                Reach(arm, side, place, hold.Thumb, pole, true, hold.Along);
                Palm(arm, side, out Vector3 palm);
                place += hold.Place - palm;
            }

            _stepTime = dt;

            // At full stretch, the whole arm takes up what is left, so the hand is always on its grip.
            Palm(arm, side, out Vector3 last);
            arm.Upper.position += hold.Place - last;
        }
    }
}
