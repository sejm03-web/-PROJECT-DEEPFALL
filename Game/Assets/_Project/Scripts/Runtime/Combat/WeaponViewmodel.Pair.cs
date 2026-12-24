using Deepfall.World;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// The second pistol of a pair, in the left hand (0.8.13). While one is loaded the other is put up out of the way, as
    /// both hands are needed; then they change over.
    /// </summary>
    public sealed partial class WeaponViewmodel
    {
        private bool _pair;
        private WeaponPose _leftPose;
        private bool _workOnLeft;
        private float _leftUp;

        /// <summary>The hand holding the gun being loaded.</summary>
        private Transform Loaded => _workOnLeft ? leftHand : hand;

        /// <summary>Long guns, and the left of two pistols, are loaded with the right hand.</summary>
        private bool RightWorks => LongGun || _workOnLeft;

        /// <summary>Where a pistol goes when put up, from where it is held: down out of view, towards the belt.</summary>
        private static Vector3 PutUp(float side) => new Vector3(0.05f * side, -0.55f, -0.14f);

        private WeaponDefinition _leftShown;
        private int _leftGrade;

        private void ShowLeft(WeaponDefinition weapon, int grade)
        {
            grade = Deepfall.Progression.Mastered.Look(weapon.visual, grade);
            if (weapon != _leftShown || grade != _leftGrade)
            {
                _leftShown = weapon;
                _leftGrade = grade;
                HeldModel.Show(leftPistol, weapon.look, grade);
            }
        }

        private void FollowLeft(WeaponDefinition weapon, float loading, Vector3 shift, Vector3 lean, float dt)
        {
            bool busy = LeftBusy || (_work > 0f && !_workOnLeft);
            _leftUp = weapon.visual == WeaponVisual.Pistol ? Mathf.MoveTowards(_leftUp, _pair && !busy ? 1f : 0f, dt * 4f) : 0f;
            SetActive(leftPivot.gameObject, _leftUp > 0f && !Empty);
            if (_leftUp <= 0f)
            {
                return;
            }

            float own = _workOnLeft ? loading : 0f;
            leftPivot.localPosition = weapon.pivotOffset + _shownLeft.offset + MotionOffset * (1f + own) + shift * own + PutUp(-1f) * (1f - Mathf.SmoothStep(0f, 1f, _leftUp));
            leftPivot.localRotation = Quaternion.Euler(lean * own) * MotionTurn * Quaternion.Euler(_shownLeft.pitch, _shownLeft.yaw, _shownLeft.roll);
            leftHand.localPosition = new Vector3(0f, 0f, _shownLeft.extension);
        }

        /// <summary>Sets a moment with a pistol in each hand at once, for pictures and tests.</summary>
        public void PreviewPair(WeaponDefinition weapon, bool loadingLeft = false, ReloadAction? step = null, float progress = 0f)
        {
            _initialised = false;
            _pair = true;
            _workOnLeft = loadingLeft;
            _leftUp = 0f;
            _leftPose = WeaponDefinition.Mirror(step.HasValue && loadingLeft ? ReloadMotion.GunPose(step.Value, progress, weapon.visual) : weapon.Idle, weapon.pivotOffset);
            Set(weapon, weapon.Idle, false, false, step, progress);
        }
    }
}
