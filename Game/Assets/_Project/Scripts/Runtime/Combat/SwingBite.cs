using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// The weight of a blow in the hand (0.17.1): the weapon sticks in what it struck, drags, then pulls free and catches up
    /// with its swing. Only what is drawn is held back, never the blow's timing or what it can hit, so it is the same alone
    /// and with friends. It took the place of a freeze of the whole world, which could not be used online.
    /// </summary>
    public struct SwingBite
    {
        /// <summary>How one kind of weapon behaves as it lands.</summary>
        public readonly struct Manner
        {
            /// <summary>How far it still drags through while it is held, as a share of the swing it has missed.</summary>
            public readonly float Drag;
            /// <summary>Seconds to pull free and catch up.</summary>
            public readonly float Free;
            /// <summary>How hard it jars the hand, in degrees.</summary>
            public readonly float Shudder;
            /// <summary>How far it is thrown back, in metres.</summary>
            public readonly float Back;

            public Manner(float drag, float free, float shudder, float back)
            {
                Drag = drag;
                Free = free;
                Shudder = shudder;
                Back = back;
            }
        }

        private WeaponPose _stuck;
        private Manner _manner;
        private float _hold;
        private float _time;
        private bool _on;
        private float _jar;
        private float _jarTime;

        public readonly bool Active => _on;

        /// <summary>A dagger snaps in and out, a cutlass drags through, a club bounces, and a hammer thuds and stays.</summary>
        public static Manner Of(WeaponVisual weapon, StruckMatter matter)
        {
            Manner m = weapon switch
            {
                WeaponVisual.Dagger => new Manner(0.15f, 0.05f, 1f, 0f),
                WeaponVisual.Cutlass => new Manner(0.42f, 0.11f, 1.4f, 0f),
                WeaponVisual.Club => new Manner(0f, 0.12f, 3f, 0.05f),
                WeaponVisual.Hammer => new Manner(0.06f, 0.18f, 2.4f, 0.01f),
                _ => new Manner(0.1f, 0.06f, 1.2f, 0.015f),
            };
            bool hard = matter == StruckMatter.Armour || matter == StruckMatter.Stone;
            return hard ? new Manner(m.Drag * 0.3f, m.Free, m.Shudder * 1.7f, m.Back + 0.03f) : m;
        }

        /// <summary>How long it sticks, in seconds: the blow's own time, a little more for heavy blows and kills.</summary>
        public static float Hold(float blow, bool heavy, bool killed) => Mathf.Min(blow * 0.8f + (heavy ? 0.02f : 0f) + (killed ? 0.025f : 0f), 0.15f);

        /// <summary>It has landed, with the weapon at a pose.</summary>
        public void Land(in WeaponPose at, WeaponVisual weapon, StruckMatter matter, float hold)
        {
            // A second foe in the same swing doesn't stop it dead again.
            if (_on)
            {
                return;
            }

            _on = true;
            _stuck = at;
            _manner = Of(weapon, matter);
            _hold = hold;
            _time = 0f;
        }

        /// <summary>A blow taken on the guard: it drives the weapon back into the hands.</summary>
        public void Jar(float strength)
        {
            _jar = Mathf.Max(strength, 0f);
            _jarTime = 0f;
        }

        public void Clear() => this = default;

        /// <summary>The pose to draw, given where the swing really is.</summary>
        public WeaponPose Apply(in WeaponPose real, float dt)
        {
            WeaponPose pose = real;
            if (_on)
            {
                _time += dt;
                float caught = Caught(_time);
                if (caught >= 1f && _time > 0.3f)
                {
                    _on = false;
                }
                else
                {
                    pose = caught >= 1f ? real : WeaponPose.Blend(_stuck, real, caught);
                    pose = Shaken(pose, _manner.Shudder, _manner.Back, _time);
                }
            }

            if (_jar > 0f)
            {
                _jarTime += dt;
                pose = Shaken(pose, 4.5f * _jar, 0.085f * _jar, _jarTime);
                pose.offset += new Vector3(0.012f, -0.026f, 0f) * (_jar * Give(_jarTime));
                // It runs down the arm: the elbow gives a moment after the hand, then the shoulder, then the trunk.
                pose.arm.Elbow += 14f * _jar * Give(_jarTime - 0.02f);
                pose.arm.Shoulder += new Vector3(0.004f, 0.008f, -0.028f) * (_jar * Give(_jarTime - 0.035f));
                pose.arm.Trunk += 8f * _jar * Give(_jarTime - 0.05f);
                if (_jarTime > 0.4f)
                {
                    _jar = 0f;
                }
            }

            return pose;
        }

        /// <summary>How much of the way back to the real swing it is: 0 stuck fast, 1 free.</summary>
        public readonly float Caught(float time) => time < _hold
            ? _manner.Drag * (time / _hold)
            : Mathf.Lerp(_manner.Drag, 1f, Mathf.SmoothStep(0f, 1f, (time - _hold) / _manner.Free));

        /// <summary>Quickly given, slowly taken back. At most 1.</summary>
        public static float Give(float time) => time <= 0f ? 0f : 1.35f * Mathf.Exp(-time * 9f) * (1f - Mathf.Exp(-time * 45f));

        private static WeaponPose Shaken(WeaponPose pose, float degrees, float back, float time)
        {
            float shake = Mathf.Sin(time * 85f) * Mathf.Exp(-time * 17f) * degrees;
            pose.roll += shake;
            pose.pitch -= shake * 0.5f;
            pose.offset.z -= back * Mathf.Exp(-time * 13f) * (1f - Mathf.Exp(-time * 110f));
            return pose;
        }
    }
}
