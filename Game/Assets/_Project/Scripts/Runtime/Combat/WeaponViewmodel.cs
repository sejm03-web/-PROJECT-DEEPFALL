using Deepfall.Core;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Holds the weapon in front of the camera, following the same pose that the swing trace uses. Greybox shapes, with
    /// art models laid over some of them when the packs are present. Also decides where both hands are (0.6.11): the
    /// player's own body reaches for them (see <see cref="OwnBody"/>).
    /// </summary>
    public sealed partial class WeaponViewmodel : MonoBehaviour
    {
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerFirearm firearm;

        [Tooltip("Rotates around the shoulder point.")]
        [SerializeField] private Transform pivot;
        [Tooltip("Child of the pivot, moved out to the weapon's extension.")]
        [SerializeField] private Transform hand;
        [SerializeField] private GameObject clubVisual;
        [SerializeField] private GameObject pistolVisual;
        [SerializeField] private GameObject daggerVisual;
        [SerializeField] private GameObject cutlassVisual;
        [SerializeField] private GameObject hammerVisual;
        [SerializeField] private GameObject musketVisual;
        [SerializeField] private GameObject blunderbussVisual;
        [Header("The second pistol of a pair (0.8.13)")]
        [SerializeField] private Transform leftPivot;
        [SerializeField] private Transform leftHand;
        [SerializeField] private GameObject leftPistol;
        [Header("Reloading")]
        [Tooltip("Held at its middle, its nozzle along y.")]
        [SerializeField] private Transform flask;
        [Tooltip("Runs along z from its inner end, one metre long, scaled to the gun.")]
        [SerializeField] private Transform ramrod;
        [SerializeField] private Transform ball;
        [Header("Weight: how closely the drawn weapon follows. Higher is snappier.")]
        [SerializeField, Min(1f)] private float strikeSharpness = 110f;
        [SerializeField, Min(1f)] private float guardSharpness = 60f;
        [SerializeField, Min(1f)] private float readySharpness = 24f;
        [SerializeField, Min(1f)] private float reloadSharpness = 13f;

        private WeaponDefinition _tinted;
        private WeaponPose _shown;
        private WeaponPose _shownLeft;
        private PoseGlide _right;
        private PoseGlide _left;
        private bool _initialised;
        private PlayerPresence _presence;

        /// <summary>The body's motion on top of the pose (see <see cref="Deepfall.Player.ViewMotion"/>). Only drawn: hits are traced without it.</summary>
        public Vector3 MotionOffset { get; set; }

        public Quaternion MotionTurn { get; set; } = Quaternion.identity;

        /// <summary>How far the weapon is put down out of view, while both hands see to something else (0.15.2).</summary>
        public float PutBy { get; set; }

        /// <summary>How far the weapon is brought across the view, for the other hand to see to it with a stone or a rag (0.15.2).</summary>
        public float Lain { get; set; }

        /// <summary>How far the trunk is turned behind a throw, or what the left hand is doing, in degrees to the right.</summary>
        public float LeftTrunk { get; set; }

        /// <summary>The left hand is throwing or using something, so it has no gun in it.</summary>
        public bool LeftBusy { get; set; }

        /// <summary>Which way the player is going, sideways (x) and ahead (z), 1 at a walk. Trails behind changes, as weight does.</summary>
        public Vector3 Travel { get; set; }

        /// <summary>Down or dead: nothing is held.</summary>
        private int _shownGrade;

        /// <summary>Blood on what is held (0.17.3).</summary>
        private readonly BladeStain _stain = new BladeStain();

        public bool Empty { get; private set; }

        private void LateUpdate()
        {
            if (_presence == null)
            {
                _presence = combat.GetComponent<PlayerPresence>();
            }

            Empty = _presence != null && !_presence.IsAlive;
            SetActive(pivot.gameObject, !Empty);
            float dt = Time.deltaTime;
            bool reloading = firearm.Active && firearm.ReloadBlend > 0f;
            _pair = firearm.Paired && !combat.PuttingAway;
            if (_pair)
            {
                _leftPose = firearm.LeftPose;
                ShowLeft(firearm.LeftWeapon, firearm.LeftGrade);
            }

            if (_work <= 0f)
            {
                _workOnLeft = firearm.LoadingLeft;
            }

            // Between the two pistols, the hands change over: one is put up before the other is brought down.
            reloading &= _workOnLeft == firearm.LoadingLeft;
            HandOver(combat.ShownWeapon, dt);
            Follow(combat.ShownWeapon, combat.CurrentPose, combat.SwingingOffHand, combat.IsAttacking, dt);
            WorkHands(combat.ShownWeapon, reloading && firearm.IsReloading, firearm.ReloadStep, firearm.ReloadProgress, dt);
        }

        /// <summary>How far apart two sheaths are, in metres, for the hand not to be drawn going between them.</summary>
        private const float FarOff = 0.3f;

        /// <summary>Moves the weapon (or fists) towards where they should be.</summary>
        private void Follow(WeaponDefinition weapon, WeaponPose target, bool offHand, bool attacking, float dt)
        {
            // From one sheath to another a long way off, as from the shoulder to the belt, both are out of view: the hand is
            // simply there, or it would be seen to rush past.
            bool sheathed = combat.IsChanging && _weapon != null && _weapon != weapon && MoveBook.Find(_weapon.visual, MoveKind.PutAway) != null
                && MoveBook.Find(weapon.visual, MoveKind.Draw) != null && (_shown.Reach - target.Reach).sqrMagnitude > FarOff * FarOff;
            _weapon = weapon;
            _attacking = attacking;
            SetActive(clubVisual, weapon.visual == WeaponVisual.Club);
            SetActive(pistolVisual, weapon.visual == WeaponVisual.Pistol);
            SetActive(daggerVisual, weapon.visual == WeaponVisual.Dagger);
            SetActive(cutlassVisual, weapon.visual == WeaponVisual.Cutlass);
            SetActive(hammerVisual, weapon.visual == WeaponVisual.Hammer);
            SetActive(musketVisual, weapon.visual == WeaponVisual.Musket);
            SetActive(blunderbussVisual, weapon.visual == WeaponVisual.Blunderbuss);
            if (weapon != _tinted || _shownGrade != Deepfall.Progression.Mastered.Look(weapon.visual, combat.ShownGrade))
            {
                _tinted = weapon;
                _shownGrade = Deepfall.Progression.Mastered.Look(weapon.visual, combat.ShownGrade);
                ShowModels(weapon);
            }

            _stain.Show(MeleeModel(weapon.visual), weapon);

            // The other fist keeps its guard while one strikes; both come up together to block.
            WeaponPose right = offHand ? weapon.Idle : target;
            WeaponPose left = _pair ? _leftPose : offHand ? target : WeaponDefinition.Mirror(attacking ? weapon.Idle : target, weapon.pivotOffset);
            if (!_initialised)
            {
                _initialised = true;
                _right.Set(right);
                _left.Set(left);
            }
            else if (sheathed)
            {
                _right.Set(right);
            }

            // A shot goes off all at once.
            attacking |= weapon.isFirearm && firearm != null && firearm.Kicking;
            float sharpness = attacking || combat.IsChanging ? strikeSharpness : combat.IsBlocking ? guardSharpness : weapon.isFirearm && _work > 0f ? reloadSharpness : readySharpness;
            _shown = _right.Step(right, sharpness, dt);
            _shownLeft = _left.Step(left, sharpness, dt);

            // Loading on the move: the gun is carried, and leans, with the body.
            float loading = Mathf.SmoothStep(0f, 1f, _work);
            ReloadMotion.OnTheMove(Travel, LongGun, _upright, out Vector3 shift, out Vector3 lean);
            float carried = _workOnLeft ? 0f : loading;
            pivot.localPosition = weapon.pivotOffset + _shown.offset + MotionOffset * (1f + carried) + shift * carried + PutUp(1f) * (_workOnLeft ? loading : 0f) + new Vector3(0.06f, -1.05f, -0.1f) * PutBy;
            pivot.localRotation = Quaternion.Euler(lean * carried) * MotionTurn * Quaternion.Euler(_shown.pitch, _shown.yaw, _shown.roll);
            hand.localPosition = new Vector3(0f, 0f, _shown.extension);
            if (Lain > 0f)
            {
                // The tip to the left and a little up, the edge away, and the flat of it up and towards the player.
                Quaternion turn = MotionTurn * Quaternion.LookRotation(new Vector3(-0.8f, 0.42f, 0.22f), new Vector3(-0.15f, -0.3f, -0.9f)) * Quaternion.Inverse(hand.localRotation);
                Vector3 at = new Vector3(0.2f, -0.23f, 0.4f) + MotionOffset - turn * hand.localPosition;
                pivot.localPosition = Vector3.Lerp(pivot.localPosition, at, Lain);
                pivot.localRotation = Quaternion.Slerp(pivot.localRotation, turn, Lain);
            }

            FollowLeft(weapon, loading, shift, lean, dt);
        }

        /// <summary>The model of a melee weapon in hand, or null.</summary>
        private GameObject MeleeModel(WeaponVisual visual) => visual == WeaponVisual.Club ? clubVisual : visual == WeaponVisual.Dagger ? daggerVisual
            : visual == WeaponVisual.Cutlass ? cutlassVisual : visual == WeaponVisual.Hammer ? hammerVisual : null;

        /// <summary>Picks the shown weapon's model, and how worn it looks.</summary>
        private void ShowModels(WeaponDefinition weapon)
        {
            foreach (GameObject visual in new[] { clubVisual, pistolVisual, daggerVisual, cutlassVisual, hammerVisual, musketVisual, blunderbussVisual })
            {
                if (visual != null && visual.activeSelf)
                {
                    HeldModel.Show(visual, weapon.look, _shownGrade);
                }
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
