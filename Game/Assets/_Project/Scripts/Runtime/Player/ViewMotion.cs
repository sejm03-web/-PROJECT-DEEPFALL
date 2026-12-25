using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// Gives the view and the held weapon the body's motion (0.6.7): a small sway in time with the footsteps, a dip on
    /// landing, a slight lean when moving sideways or sliding, and a weapon that trails behind quick turns. How strong
    /// is the player's choice, down to none. It never turns where the view points, only rolls and shifts it, so aim is
    /// unaffected.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class ViewMotion : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerSounds steps;
        [SerializeField] private CameraKick view;
        [SerializeField] private WeaponViewmodel weapon;

        [Header("View (metres and degrees, at full walking speed)")]
        [SerializeField, Min(0f)] private float stepRise = 0.018f;
        [SerializeField, Min(0f)] private float stepSway = 0.012f;
        [SerializeField, Min(0f)] private float strafeLean = 1.1f;
        [SerializeField, Min(0f)] private float slideLean = 3f;
        [Tooltip("How far the view drops for each metre per second of landing speed.")]
        [SerializeField, Min(0f)] private float landingDip = 0.016f;
        [SerializeField, Min(0f)] private float maxDip = 0.22f;

        [Header("Weapon")]
        [SerializeField, Min(0f)] private float weaponSway = 0.012f;
        [Tooltip("Degrees the weapon trails for each degree per second of turning.")]
        [SerializeField, Min(0f)] private float turnLag = 0.012f;
        [SerializeField, Min(0f)] private float maxLag = 4f;
        [Tooltip("Where the weapon is carried while sprinting, from its usual place.")]
        [SerializeField] private Vector3 sprintCarry = new Vector3(0f, -0.05f, -0.03f);

        private float _amount;
        private float _lean;
        private float _dip;
        private float _dipSpeed;
        private float _sprint;
        private Vector2 _sway;
        private Glide _lag;
        private Glide _travel;
        private Glide _thrown;
        private Glide _rolled;
        private PlayerCombat _combat;
        private float _lastYaw;
        private float _lastPitch;

        private void OnEnable()
        {
            motor.Landed += OnLanded;
            _lastYaw = transform.eulerAngles.y;
        }

        private void OnDisable() => motor.Landed -= OnLanded;

        private void OnLanded(float speed) => _dipSpeed -= Mathf.Min(speed * landingDip, maxDip) * 18f;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // At its default the setting is "subtle"; all the way up doubles it.
            float strength = GameSettings.ViewMotion * 2f;
            Vector3 velocity = motor.Velocity;
            velocity.y = 0f;
            bool stepping = motor.IsGrounded && !motor.IsSliding && !motor.Downed;
            float pace = stepping ? Mathf.Clamp(velocity.magnitude / 3.2f, 0f, 1.8f) : 0f;
            _amount = Mathf.Lerp(_amount, pace, Blend(9f, dt));
            _sway = Vector2.Lerp(_sway, MovementRules.StepSway(steps.StepPhase), Blend(22f, dt));

            float sideways = Vector3.Dot(velocity, transform.right) / 3.2f;
            float lean = motor.IsSliding ? slideLean : -Mathf.Clamp(sideways, -1f, 1f) * strafeLean;
            _lean = Mathf.Lerp(_lean, lean, Blend(8f, dt));

            // A damped spring: down with the landing, then back up. Small steps keep it steady at low frame rates.
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.01f)
            {
                float step = Mathf.Min(left, 0.01f);
                _dipSpeed += (-_dip * 170f - _dipSpeed * 22f) * step;
                _dip += _dipSpeed * step;
            }

            view.Shift = new Vector3(_sway.x * stepSway * _amount, _sway.y * stepRise * _amount + _dip, 0f) * strength;
            // The body turns behind a blow or a draw, and its weight goes in with it: felt more than seen.
            if (_combat == null)
            {
                _combat = motor.GetComponent<PlayerCombat>();
            }

            bool striking = _combat.IsAttacking && _combat.Timeline.IsRunning;
            float stage = !striking ? 2f : _combat.Phase == AttackPhase.Windup ? _combat.Timeline.PhaseProgress - 1f : _combat.Timeline.PhaseProgress + (_combat.Phase == AttackPhase.Recovery ? 1f : 0f);
            float turned = striking || (_combat.IsChanging && !_combat.CurrentWeapon.isFirearm) ? _combat.CurrentPose.arm.Trunk : weapon.LeftTrunk;
            Vector3 thrown = _thrown.Step(striking ? SwingMotion.Weight(stage, _combat.IsHeavyAttack, SwingMotion.Heft(_combat.CurrentWeapon.visual)) : Vector3.zero, 26f, dt);
            Vector3 rolled = _rolled.Step(new Vector3(0f, 0f, Mathf.Clamp(turned * -0.045f, -1.8f, 1.8f)), 26f, dt);
            view.Shift += thrown * strength;
            view.Roll = (_lean + rolled.z) * strength;

            float yaw = transform.eulerAngles.y;
            float pitch = motor.ViewPitch;
            var turn = new Vector2(Mathf.DeltaAngle(_lastPitch, pitch), Mathf.DeltaAngle(_lastYaw, yaw)) / dt;
            _lastYaw = yaw;
            _lastPitch = pitch;
            Vector3 lag = _lag.Step(Vector2.ClampMagnitude(-turn * turnLag, maxLag), 14f, dt);
            _sprint = Mathf.Lerp(_sprint, motor.IsSprinting && velocity.magnitude > 3.5f ? 1f : 0f, Blend(6f, dt));

            // The hands have weight: they trail when the body sets off, and settle as it keeps going.
            Vector3 going = Quaternion.Inverse(transform.rotation) * velocity / 3.2f;
            going.y = Mathf.Clamp(motor.Velocity.y / 5f, -1f, 1f) * (motor.IsGrounded ? 0f : 1f);
            Vector3 travel = _travel.Step(Vector3.ClampMagnitude(going, 1.6f), 8f, dt);
            weapon.Travel = travel;

            weapon.MotionOffset = new Vector3(_sway.x, _sway.y * 0.7f, 0f) * (weaponSway * _amount * strength)
                + Vector3.up * (_dip * 0.4f * strength)
                + new Vector3(travel.x * -0.016f, travel.y * -0.03f, travel.z * -0.014f) * strength
                + sprintCarry * _sprint;
            weapon.MotionTurn = Quaternion.Euler(lag.x * strength + 7f * _sprint, lag.y * strength + travel.x * 1.5f * strength - 10f * _sprint, travel.x * -2.5f * strength);
        }

        private static float Blend(float sharpness, float dt) => 1f - Mathf.Exp(-sharpness * dt);
    }
}
