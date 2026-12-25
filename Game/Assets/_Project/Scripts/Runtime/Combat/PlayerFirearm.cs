using Deepfall.Audio;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Deepfall.Combat
{
    /// <summary>
    /// The player's firearm, used while the held weapon is a firearm: left click fires (after a
    /// short delay as the flint strikes), right click aims down the sights, holding R works through
    /// a staged reload that uses ammunition from the backpack or pouch. Each shot is loud, drawing
    /// nearby enemies. With a pistol in each hand (0.8.13), each button fires its own and one long reload does both.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class PlayerFirearm : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Health health;
        [Tooltip("The camera: shots are fired from here.")]
        [SerializeField] private Transform viewOrigin;
        [SerializeField] private CameraKick cameraKick;
        [Tooltip("Where smoke and flash appear: the end of the barrel.")]
        [SerializeField] private Transform muzzle;
        [Tooltip("Where the musket's shot leaves from.")]
        [SerializeField] private Transform musketMuzzle;
        [Tooltip("Where the blunderbuss's shot leaves from.")]
        [SerializeField] private Transform blunderbussMuzzle;
        [Tooltip("Where the left pistol of a pair's shot leaves from.")]
        [SerializeField] private Transform leftMuzzle;
        [Tooltip("Placeholder material for smoke, sparks and the flash.")]
        [SerializeField] private Material effectMaterial;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly ShotTally _tally = new ShotTally();
        /// <summary>Every gun remembers how far its reload had got, even put away.</summary>
        private readonly ConditionalWeakTable<ItemStack, HeldGun> _known = new ConditionalWeakTable<ItemStack, HeldGun>();
        private HeldGun _right;
        private HeldGun _left;
        private float _aim;
        private float _handover;
        private string _notice;
        private float _noticeUntil;

        /// <summary>How fast each of a pair is loaded: putting one up to load the other makes the two take two and a half times as long as one.</summary>
        public const float PairPace = 0.8f;

        /// <summary>Seconds between loading the first of a pair and starting on the second.</summary>
        private const float HandoverTime = 0.7f;

        /// <summary>A gun in one hand.</summary>
        private sealed class HeldGun
        {
            public readonly ItemStack Stack;
            public readonly ReloadModel Reload;
            public float FireTimer = -1f;
            /// <summary>When it was last made ready, for the blessing of Fresh Powder.</summary>
            public float LoadedAt = -100f;
            /// <summary>Seconds since it went off.</summary>
            public float Fired = RecoilMotion.Over;
            /// <summary>Shots loaded beyond the first in a gun with more than one barrel, committed when the reload began.</summary>
            public int PendingExtra;
            public WeaponPose Loading;
            /// <summary>How it gives to the hand loading it, and which way that differs this time.</summary>
            public WeaponPose Answer;
            public float Whim;
            public int WhimFor = -1;
            public float Blend;

            public HeldGun(ItemStack stack)
            {
                Stack = stack;
                Reload = new ReloadModel(StageDurations(Settings));
            }

            public FirearmSettings Settings => Stack.Definition.weapon.firearm;

            /// <summary>Put away: nothing half done but the stages already finished.</summary>
            public void PutAway()
            {
                FireTimer = -1f;
                Fired = RecoilMotion.Over;
                Blend = 0f;
                Reload.Interrupt();
            }
        }

        /// <summary>True while a firearm is held.</summary>
        public bool Active => _right != null && combat.CurrentWeapon.isFirearm;

        /// <summary>A pistol is in each hand.</summary>
        public bool Paired => Active && _left != null;

        /// <summary>The gun held is loaded; both are, with a pair.</summary>
        public bool IsLoaded => _right != null && _right.Stack.Loaded && (_left == null || _left.Stack.Loaded);

        /// <summary>Shots ready to fire.</summary>
        public int Rounds => RoundsIn(false) + RoundsIn(true);

        /// <summary>Shots ready to fire in one hand. A gun on its own is in the right.</summary>
        public int RoundsIn(bool left)
        {
            HeldGun gun = left ? _left : _right;
            return gun != null ? gun.Stack.Rounds : 0;
        }

        /// <summary>The gun being loaded, or the next that would be: the right first, then the left.</summary>
        private HeldGun Working => _left != null && _right.Stack.Loaded ? _left : _right;

        /// <summary>It is the left pistol's turn to be loaded.</summary>
        public bool LoadingLeft => Paired && Working == _left;

        public bool IsReloading { get; private set; }
        public ReloadModel Reload => _right != null ? Working.Reload : null;
        public float AimAmount => _aim;

        /// <summary>What the hands are doing in the reload, and how far through that they are, for drawing (0.6.11).</summary>
        public ReloadAction ReloadStep { get; private set; }

        public float ReloadProgress { get; private set; }

        /// <summary>0 with the gun held ready to 1 with it held for loading.</summary>
        public float ReloadBlend => Mathf.Max(_right != null ? _right.Blend : 0f, _left != null ? _left.Blend : 0f);

        /// <summary>The settings of the gun being loaded or next to be.</summary>
        public FirearmSettings Settings => Active ? Working.Settings : null;

        /// <summary>Name of the reload stage being worked on, or null.</summary>
        public string CurrentStageName =>
            Active && Reload.InProgress && Reload.Stage < Settings.reloadStages.Length ? Settings.reloadStages[Reload.Stage].name : null;

        /// <summary>A short message about the gun, such as being out of ammunition. Null when there's nothing to say.</summary>
        public string Notice => Time.time < _noticeUntil ? _notice : null;

        /// <summary>How much ammunition for the held gun is carried.</summary>
        public int AmmunitionCarried => Active && Settings.ammunition != null ? inventory.CountCarried(Settings.ammunition) : 0;

        /// <summary>The gun that last went off, and whether it was in the left hand. Set before <see cref="Fired"/>.</summary>
        public ItemStack LastFired { get; private set; }

        public bool LastFiredLeft { get; private set; }

        /// <summary>The left pistol of a pair, and how it is held now.</summary>
        public WeaponDefinition LeftWeapon => _left != null ? _left.Stack.Definition.weapon : null;

        public int LeftGrade => _left != null ? _left.Stack.Grade : 0;

        public WeaponPose LeftPose =>
            WeaponDefinition.Mirror(RecoilMotion.Moved(LeftWeapon.Idle, PoseOffset(_left, LeftWeapon.idlePose)), LeftWeapon.pivotOffset);

        public event Action Fired;

        /// <summary>Reload speed from upgrades: 1 normally; reload time is divided by this.</summary>
        public float ReloadSpeed { get; set; } = 1f;

        /// <summary>Set by the inventory: a powder horn speeds reloading.</summary>
        public float EquipmentReloadSpeed { get; set; } = 1f;

        /// <summary>How fast the gun in hand is being loaded, all told.</summary>
        public float ReloadPace => ReloadSpeed * EquipmentReloadSpeed * (Paired ? PairPace : 1f) * (_right != null ? Deepfall.Progression.Mastered.LoadFactor(_right.Stack.Definition.weapon.visual) : 1f);

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
            combat.Drawn += OnDrawn;
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
            combat.Drawn -= OnDrawn;
        }

        /// <summary>A loaded gun is heard to be: its lock is drawn right back as it comes up. An empty one makes no sound.</summary>
        private void OnDrawn()
        {
            TrackHeldGuns();
            if (Active && !IsReloading && (Primed(_right) || Primed(_left)))
            {
                GameAudio.Play2D(SoundChoice.Ready(combat.CurrentWeapon.visual), 0.5f);
            }
        }

        private static bool Primed(HeldGun gun) => gun != null && gun.Stack.Loaded && !gun.Stack.Broken && gun.FireTimer < 0f;

        private void Update()
        {
            float dt = Time.deltaTime;
            TrackHeldGuns();

            if (!Active)
            {
                _aim = 0f;
                IsReloading = false;
                combat.FirearmAiming = false;
                return;
            }

            FirearmSettings settings = _right.Settings;
            bool controls = input.ControlsEnabled && !combat.IsSwitching;

            // Aiming. With a pistol in each hand there is no aiming: that button fires the right one.
            bool aiming = controls && input.BlockHeld && !IsReloading && !Paired;
            _aim = Mathf.MoveTowards(_aim, aiming ? 1f : 0f, dt / settings.aimTime * Deepfall.Progression.Mastered.AimFactor(_right.Stack.Definition.weapon.visual));
            combat.FirearmAiming = aiming;

            if (Paired)
            {
                WorkTrigger(_left, controls && input.AttackPressed, dt);
                WorkTrigger(_right, controls && input.BlockPressed, dt);
            }
            else
            {
                WorkTrigger(_right, controls && input.AttackPressed, dt);
            }

            UpdateReload(dt, controls);

            // Movement: slower while aiming or reloading.
            float speed = 1f;
            if (IsReloading)
            {
                speed = Mathf.Min(1f, settings.reloadMoveSpeedMultiplier * Deepfall.Progression.Mastered.LoadWalkFactor(_right.Stack.Definition.weapon.visual));
            }
            else if (_aim > 0f)
            {
                speed = Mathf.Lerp(1f, settings.aimMoveSpeedMultiplier, _aim);
            }

            if (!combat.IsSwitching)
            {
                motor.SpeedMultiplier = speed;
                motor.ActionLocked = IsReloading || aiming;
            }

            FollowReload(_right, dt);
            if (_left != null)
            {
                FollowReload(_left, dt);
            }

            combat.FirearmPoseOffset = PoseOffset(_right, combat.CurrentWeapon.idlePose);
        }

        /// <summary>Firing: the trigger is pulled, then the shot goes off a moment later.</summary>
        private void WorkTrigger(HeldGun gun, bool pulled, float dt)
        {
            if (gun.FireTimer >= 0f)
            {
                gun.FireTimer -= dt;
                if (gun.FireTimer < 0f)
                {
                    Shoot(gun);
                }

                return;
            }

            if (!pulled || IsReloading)
            {
                return;
            }

            if (Deepfall.Core.SafeGround.Refuses("No shooting up here. Try the sparring ring, where nothing is used up."))
            {
                return;
            }

            if (gun.Stack.Loaded && !gun.Stack.Broken)
            {
                gun.FireTimer = gun.Settings.fireDelay;
                GameAudio.Play2D(SoundChoice.Lock(gun.Stack.Definition.weapon.visual), 0.8f);
                return;
            }

            GameAudio.Play2D(SoundChoice.Dry(gun.Stack.Definition.weapon.visual), 0.8f);
            string which = !Paired ? string.Empty : gun == _left ? "Left pistol: " : "Right pistol: ";
            if (gun.Stack.Loaded)
            {
                ShowNotice(which + "Too badly damaged to fire: have the blacksmith repair it");
            }
            else
            {
                ShowNotice(which + (AmmunitionCarried > 0 || gun.Reload.InProgress ? $"Not loaded: hold {ControlKeys.Name("Reload")} to reload" : "Not loaded, and no powder and shot"));
            }
        }

        /// <summary>Notices when what is held changes. A reload in progress belongs to the gun it was started on.</summary>
        private void TrackHeldGuns()
        {
            HeldGun right = GunOf(inventory.HeldWeapon);
            HeldGun left = right != null ? GunOf(inventory.Equipment.LeftHand) : null;
            if (right == _right && left == _left)
            {
                return;
            }

            foreach (HeldGun before in new[] { _right, _left })
            {
                before?.PutAway();
            }

            _right = right;
            _left = left;
            _handover = 0f;
            IsReloading = false;
        }

        private HeldGun GunOf(ItemStack stack) =>
            stack != null && stack.Definition.weapon != null && stack.Definition.weapon.isFirearm ? _known.GetValue(stack, s => new HeldGun(s)) : null;

        private static float[] StageDurations(FirearmSettings settings)
        {
            var durations = new float[settings.reloadStages.Length];
            for (int i = 0; i < durations.Length; i++)
            {
                durations[i] = settings.reloadStages[i].duration;
            }

            return durations;
        }

        private void UpdateReload(float dt, bool controls)
        {
            HeldGun gun = Working;
            FirearmSettings settings = gun.Settings;
            bool firing = _right.FireTimer >= 0f || (_left != null && _left.FireTimer >= 0f);
            bool wantsReload = controls && input.ReloadHeld && !gun.Stack.Loaded && !firing;
            if (!wantsReload)
            {
                if (IsReloading)
                {
                    gun.Reload.Interrupt();
                    IsReloading = false;
                }

                _handover = 0f;
                if (controls && input.ReloadHeld && gun.Stack.Loaded)
                {
                    ShowNotice(Paired ? "Both loaded" : "Already loaded");
                }

                return;
            }

            if (_handover > 0f)
            {
                // The one just loaded is put up, and the other brought down.
                _handover -= dt;
                return;
            }

            if (!gun.Reload.AmmunitionCommitted)
            {
                if (settings.ammunition != null && !inventory.TryConsumeCarried(settings.ammunition, 1))
                {
                    ShowNotice("No powder and shot");
                    IsReloading = false;
                    return;
                }

                gun.PendingExtra = 0;
                while (gun.PendingExtra < settings.barrels - 1 && (settings.ammunition == null || inventory.TryConsumeCarried(settings.ammunition, 1)))
                {
                    gun.PendingExtra++;
                }

                gun.Reload.CommitAmmunition();
            }

            IsReloading = true;
            int stageBefore = gun.Reload.Stage;
            float progressBefore = gun.Reload.StageProgress;
            WeaponVisual kind = gun.Stack.Definition.weapon.visual;
            if (gun.Reload.Tick(dt * ReloadPace))
            {
                HearStep(settings, kind, stageBefore, progressBefore, 1f);
                Sound loaded = SoundChoice.Loaded(kind);
                GameAudio.Play2D(loaded, 0.8f);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(loaded, transform.position, 0.8f);
                gun.Stack.Loaded = true;
                gun.LoadedAt = Time.time;
                gun.Stack.ExtraRounds = gun.PendingExtra;
                gun.PendingExtra = 0;
                bool more = Paired && !Working.Stack.Loaded && (Working.Reload.AmmunitionCommitted || AmmunitionCarried > 0);
                IsReloading = more;
                _handover = more ? HandoverTime : 0f;
                ShowNotice(!Paired ? "Loaded" : more ? "One loaded" : "Both loaded");
                cameraKick.Kick(new Vector3(0.6f, 0f, 0f));
            }
            else
            {
                // Each step is heard as the hands do it: pouring, ramming home, the lock drawn back.
                bool same = gun.Reload.Stage == stageBefore;
                if (!same)
                {
                    // The last knock of the rod comes as its step ends, and must not be lost between two frames.
                    HearStep(settings, kind, stageBefore, progressBefore, 1f);
                }

                HearStep(settings, kind, gun.Reload.Stage, same ? progressBefore : 0f, gun.Reload.StageProgress);
            }
        }

        private void HearStep(FirearmSettings settings, WeaponVisual gun, int stage, float from, float to)
        {
            if (stage < settings.reloadStages.Length && SoundChoice.Reached(settings.reloadStages[stage].action, gun, from, to, out Sound step))
            {
                GameAudio.Play2D(step, 0.75f);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(step, transform.position, 0.6f);
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Amount > 0f && IsReloading)
            {
                Working.Reload.Interrupt();
                IsReloading = false;
                _handover = 0f;
                ShowNotice("Reload interrupted");
            }
        }

        // ------------------------------------------------------------ Shooting

        private void Shoot(HeldGun gun)
        {
            FirearmSettings settings = gun.Settings;
            gun.Stack.SpendRound();
            if (Random.value < Deepfall.Items.GearRules.MisfireChance(gun.Stack.Condition))
            {
                // A worn lock: the powder flashes in the pan but the shot doesn't go off.
                GameAudio.Play2D(SoundChoice.Misfire(gun.Stack.Definition.weapon.visual), 0.9f);
                ShowNotice("Misfire! The lock is worn: have it repaired");
                return;
            }

            gun.Fired = 0f;

            float spread = Mathf.Lerp(settings.hipSpread, settings.aimSpread, _aim);
            Vector2 offset = Random.insideUnitCircle * spread;
            Vector3 direction = Quaternion.AngleAxis(offset.x, viewOrigin.up) * Quaternion.AngleAxis(offset.y, viewOrigin.right) * viewOrigin.forward;
            Vector3 origin = viewOrigin.position;

            WeaponVisual visual = gun.Stack.Definition.weapon.visual;
            Transform barrel = gun == _left ? leftMuzzle : Barrel(visual);
            Vector3 from = barrel != null ? barrel.position : origin;
            Quaternion aim = Quaternion.LookRotation(direction, viewOrigin.up);
            float turn = Random.Range(0f, 360f);
            float fresh = Deepfall.Progression.Blessed.ShotFactor(Time.time - gun.LoadedAt);
            for (int i = 0; i < settings.pellets; i++)
            {
                Vector2 stray = PelletRules.Stray(i, settings.pellets, settings.pelletCone, turn);
                Vector3 way = aim * Quaternion.Euler(-stray.y, stray.x, 0f) * Vector3.forward;
                Vector3 end = origin + way * settings.range;
                if (TryHit(origin, way, settings.range, out RaycastHit hit))
                {
                    end = hit.point;
                    IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                    if (target != null)
                    {
                        _tally.Add(target, settings.DamageAt(hit.distance) * fresh, hit.point, way);
                    }

                    ShotEffects.Impact(hit.point, hit.normal, effectMaterial, settings.pellets > 1 ? 1 : 5);
                }

                ShotEffects.Tracer(from, end, effectMaterial);
            }

            (bool hurt, bool killed) = _tally.Land(gameObject, settings.impact, settings.pellets, visual);
            if (hurt)
            {
                combat.JoltFrom(false, killed);
            }

            ShotEffects.MuzzleBlast(from, direction, effectMaterial);

            cameraKick.Kick(new Vector3(-settings.recoil * Deepfall.Progression.Mastered.KickFactor(visual), Random.Range(-1f, 1f), Random.Range(-2f, 2f)));
            EnemyHearing.MakeNoise(transform.position, settings.noiseRadius);
            Deepfall.Net.CoopHooks.PlayerNoise?.Invoke(transform.position, settings.noiseRadius);
            Sound shot = SoundChoice.Shot(visual);
            GameAudio.Play2D(shot);
            Deepfall.Net.CoopHooks.PlayerSound?.Invoke(shot, from, 1f);
            LastFired = gun.Stack;
            LastFiredLeft = gun == _left;
            Fired?.Invoke();
        }

        private Transform Barrel(WeaponVisual visual)
        {
            Transform own = visual == WeaponVisual.Musket ? musketMuzzle : visual == WeaponVisual.Blunderbuss ? blunderbussMuzzle : muzzle;
            return own != null ? own : muzzle;
        }

        /// <summary>The nearest thing the shot hits, ignoring the player's own colliders and triggers.</summary>
        private bool TryHit(Vector3 origin, Vector3 direction, float range, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, _hits, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            nearest = default;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider.transform.IsChildOf(transform) || _hits[i].distance >= best)
                {
                    continue;
                }

                best = _hits[i].distance;
                nearest = _hits[i];
            }

            return best < float.MaxValue;
        }

        // ------------------------------------------------------------ Pose

        /// <summary>Moves a gun between the ways it is held for each step of a reload, and back to ready.</summary>
        private void FollowReload(HeldGun gun, float dt)
        {
            FirearmSettings settings = gun.Settings;
            bool loading = IsReloading && gun == Working && _handover <= 0f;
            if (loading && gun.Reload.Stage < settings.reloadStages.Length)
            {
                ReloadStep = settings.reloadStages[gun.Reload.Stage].action;
                ReloadProgress = gun.Reload.StageProgress;
                WeaponPose held = ReloadMotion.GunPose(ReloadStep, ReloadProgress, gun.Stack.Definition.weapon.visual);
                gun.Loading = gun.Blend <= 0f ? held : WeaponPose.Lerp(gun.Loading, held, 1f - Mathf.Exp(-9f * dt));
                if (gun.WhimFor != gun.Reload.Stage)
                {
                    gun.WhimFor = gun.Reload.Stage;
                    gun.Whim = Random.value;
                }

                // Quick enough to keep a knock sharp, and still easing when a step is broken off.
                WeaponPose answer = ReloadMotion.Answer(ReloadStep, ReloadProgress, settings.reloadStages[gun.Reload.Stage].duration, gun.Stack.Definition.weapon.visual, gun.Whim);
                gun.Answer = WeaponPose.Lerp(gun.Answer, answer, 1f - Mathf.Exp(-45f * dt));
            }
            else
            {
                gun.WhimFor = -1;
                gun.Answer = WeaponPose.Lerp(gun.Answer, default, 1f - Mathf.Exp(-12f * dt));
            }

            gun.Blend = Mathf.MoveTowards(gun.Blend, loading ? 1f : 0f, dt * 3.5f);
            gun.Fired = Mathf.Min(RecoilMotion.Over, gun.Fired + dt);
        }

        /// <summary>True just after a shot.</summary>
        public bool Kicking => (_right != null && _right.Fired < 0.25f) || (_left != null && _left.Fired < 0.25f);

        /// <summary>Kick on firing, and how far a gun is from its usual place while it is loaded.</summary>
        private static WeaponPose PoseOffset(HeldGun gun, WeaponPose idle)
        {
            float t = Mathf.SmoothStep(0f, 1f, gun.Blend);
            WeaponPose loading = gun.Loading, answer = gun.Answer;
            WeaponPose kick = RecoilMotion.Kick(gun.Fired, gun.Stack.Definition.weapon.visual.IsLongGun());
            ArmPose arm = kick.arm;
            arm.Press = gun.FireTimer >= 0f ? 1f - Mathf.Clamp01(gun.FireTimer / Mathf.Max(0.01f, gun.Settings.fireDelay)) * 0.6f : gun.Fired < RecoilMotion.Over ? arm.Press : 0f;
            arm.Sure = 1f - t;
            return new WeaponPose(
                (loading.yaw + answer.yaw - idle.yaw) * t,
                (loading.pitch + answer.pitch - idle.pitch) * t + kick.pitch,
                (loading.roll + answer.roll - idle.roll) * t + kick.roll,
                (loading.extension - idle.extension) * t + kick.extension,
                (loading.offset + answer.offset - idle.offset) * t + kick.offset,
                (loading.supportHand - idle.supportHand) * t)
            {
                arm = arm,
            };
        }

        private void ShowNotice(string text)
        {
            _notice = text;
            _noticeUntil = Time.time + 1.5f;
        }
    }
}
