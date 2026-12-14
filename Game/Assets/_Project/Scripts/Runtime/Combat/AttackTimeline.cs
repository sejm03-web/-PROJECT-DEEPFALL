using System;
using UnityEngine;

namespace Deepfall.Combat
{
    public enum AttackPhase
    {
        None,
        Windup,
        Active,
        Recovery,
    }

    /// <summary>
    /// Steps an attack through wind-up, active and recovery. Free of Unity components so the
    /// timing can be unit tested. A long frame can pass through several phases at once; every
    /// phase change is still reported, in order.
    /// </summary>
    public sealed class AttackTimeline
    {
        private float _recoveryScale = 1f;

        public AttackDefinition Attack { get; private set; }
        public AttackPhase Phase { get; private set; } = AttackPhase.None;
        public float PhaseTime { get; private set; }
        public bool IsRunning => Phase != AttackPhase.None;

        public float PhaseDuration
        {
            get
            {
                switch (Phase)
                {
                    case AttackPhase.Windup: return Attack.windup;
                    case AttackPhase.Active: return Attack.active;
                    case AttackPhase.Recovery: return Attack.recovery * _recoveryScale;
                    default: return 0f;
                }
            }
        }

        public float PhaseProgress => PhaseDuration > 0f ? Mathf.Clamp01(PhaseTime / PhaseDuration) : 1f;

        public event Action<AttackPhase> PhaseChanged;

        public void Start(AttackDefinition attack)
        {
            Attack = attack ?? throw new ArgumentNullException(nameof(attack));
            _recoveryScale = 1f;
            Enter(AttackPhase.Windup);
        }

        public void Cancel()
        {
            if (Phase != AttackPhase.None)
            {
                Enter(AttackPhase.None);
            }
        }

        /// <summary>Ends the swing early (e.g. the weapon struck a wall), with a longer recovery.</summary>
        public void InterruptToRecovery(float recoveryScale)
        {
            if (Phase == AttackPhase.None || Phase == AttackPhase.Recovery)
            {
                return;
            }

            _recoveryScale = Mathf.Max(0f, recoveryScale);
            Enter(AttackPhase.Recovery);
        }

        public void Tick(float deltaTime)
        {
            while (Phase != AttackPhase.None && deltaTime > 0f)
            {
                float remaining = PhaseDuration - PhaseTime;
                if (deltaTime < remaining)
                {
                    PhaseTime += deltaTime;
                    return;
                }

                deltaTime -= Mathf.Max(0f, remaining);
                Enter(Next(Phase));
            }

            // Zero-length phases still advance even when no time passes.
            while (Phase != AttackPhase.None && PhaseDuration <= 0f)
            {
                Enter(Next(Phase));
            }
        }

        private static AttackPhase Next(AttackPhase phase)
        {
            switch (phase)
            {
                case AttackPhase.Windup: return AttackPhase.Active;
                case AttackPhase.Active: return AttackPhase.Recovery;
                default: return AttackPhase.None;
            }
        }

        private void Enter(AttackPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            PhaseChanged?.Invoke(phase);
        }
    }
}
