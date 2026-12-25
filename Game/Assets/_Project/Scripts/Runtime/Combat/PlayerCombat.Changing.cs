using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Changing weapons: the old one is put away and the new one drawn, by movements drawn in Blender where there are any
    /// (see <see cref="MoveBook"/>). The new weapon is the one that counts from the start; the old one is only still seen.
    /// </summary>
    public sealed partial class PlayerCombat
    {
        private WeaponDefinition _putAway;
        private int _putAwayGrade;
        private WeaponPose _putAwayFrom;
        private float _changed = 100f;
        private float _changeTime = 1f;
        private bool _swapping;
        private bool _drawHeard = true;
        private bool _drawnTold = true;
        private float _livelySince = -1f;
        private MoveMoment _moment;
        private bool _moving;

        /// <summary>The new weapon has come up and is ready.</summary>
        public event System.Action Drawn;

        private bool HandsFree => _state == State.Idle || _state == State.Switching;

        /// <summary>The last weapon is still on its way out of sight.</summary>
        public bool PuttingAway => _putAway != null && HandsFree && _changed < _changeTime * DrawRules.Away;

        /// <summary>The weapon to be seen in the hand: the last one, until it has been put away.</summary>
        public WeaponDefinition ShownWeapon => PuttingAway ? _putAway : CurrentWeapon;

        public int ShownGrade => PuttingAway ? _putAwayGrade : WeaponGrade;

        /// <summary>One weapon is being put away and another drawn, or the hand is settling after it.</summary>
        public bool IsChanging => HandsFree && _changed < ChangeSeconds;

        /// <summary>How long the whole of a change is to be seen, settling and all.</summary>
        public float ChangeSeconds => _changeTime + DrawRules.Settle;

        /// <summary>Where the left hand is in a change of weapons, from the eyes. False if it has nothing to do with it.</summary>
        public bool LeftInChange(out MoveMoment moment)
        {
            moment = _moment;
            return _moving && moment.leftSure > 0f;
        }

        private void BeginChange(WeaponDefinition from, int grade)
        {
            // What is held as a place is entered was in the hand already.
            if (_livelySince < 0f || Time.time - _livelySince < 0.5f)
            {
                return;
            }

            _putAway = from;
            _putAwayGrade = grade;
            _putAwayFrom = CurrentPose;
            _changed = 0f;
            _changeTime = DrawRules.Seconds(CurrentWeapon.visual);
            _drawHeard = !_swapping;
            _drawnTold = !_swapping;
            if (_swapping && from != null && SoundChoice.PutAway(from.visual) is Sound away)
            {
                GameAudio.Play2D(away, 0.7f);
            }
        }

        private void StepChange(float dt)
        {
            if (_livelySince < 0f)
            {
                _livelySince = Time.time;
            }

            _changed += dt;
            if (!_drawHeard && _changed >= _changeTime * DrawRules.Away)
            {
                _drawHeard = true;
                GameAudio.Play2D(SoundChoice.Draw(CurrentWeapon.visual), 0.7f);
            }

            if (!_drawnTold && _changed >= _changeTime)
            {
                _drawnTold = true;
                if (HandsFree)
                {
                    Drawn?.Invoke();
                }
            }
        }

        /// <summary>How a weapon stands when nothing is being done with it: at rest, or still settling after being drawn.</summary>
        private WeaponPose Standing(WeaponDefinition weapon) => _changed < ChangeSeconds ? InChange(weapon) : weapon.Idle;

        private WeaponPose InChange(WeaponDefinition weapon)
        {
            float share = _changed / _changeTime;
            if (share < DrawRules.Away && _putAway != null)
            {
                float t = share / DrawRules.Away;
                Move away = MoveBook.Find(_putAway.visual, MoveKind.PutAway);
                if (away == null)
                {
                    return WeaponPose.Blend(_putAwayFrom, Lowered(_putAway), t * t);
                }

                _moment = away.At(t);
                if (_moment.leftSure <= 0f && MoveBook.Find(CurrentWeapon.visual, MoveKind.Draw) is Move next)
                {
                    // With nothing to do here, the left hand is already on its way to the next one's sheath.
                    MoveMoment first = next.At(0f);
                    (_moment.left, _moment.leftThumb, _moment.leftAlong, _moment.leftFist) = (first.left, first.leftThumb, first.leftAlong, first.leftFist);
                    _moment.leftSure = first.leftSure * Ease(t);
                }

                _moving = true;
                return WeaponPose.Carry(Move.Pose(_moment, _putAway), Move.Pose(away.At(0f), _putAway), _putAwayFrom, 1f - Ease(t * 1.4f));
            }

            float drawn = (share - DrawRules.Away) / (1f - DrawRules.Away);
            Move draw = MoveBook.Find(weapon.visual, MoveKind.Draw);
            if (draw == null)
            {
                return WeaponPose.Blend(Lowered(weapon), weapon.Idle, Ease(drawn));
            }

            _moment = draw.At(drawn < 1f ? drawn * draw.ready : Mathf.Lerp(draw.ready, 1f, (_changed - _changeTime) / DrawRules.Settle));
            _moving = true;
            return Move.Pose(_moment, weapon);
        }

        /// <summary>Down out of view.</summary>
        private static WeaponPose Lowered(WeaponDefinition weapon)
        {
            WeaponPose lowered = weapon.Idle;
            lowered.pitch += 70f;
            lowered.offset += new Vector3(0f, -0.15f, 0f);
            return lowered;
        }
    }
}
