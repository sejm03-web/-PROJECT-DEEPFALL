using Deepfall.Audio;
using System;
using System.Collections.Generic;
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
    /// nearby enemies.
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
        [Tooltip("Placeholder material for smoke, sparks and the flash.")]
        [SerializeField] private Material effectMaterial;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private ReloadModel _reload;
        private ItemStack _gun;
        private float _aim;
        private float _fireTimer = -1f;
        private float _recoil;
        private WeaponPose _loading;
        private string _notice;
        private float _noticeUntil;

        /// <summary>True while a firearm is held.</summary>
        public bool Active => _gun != null && Settings != null;
        public bool IsLoaded => _gun != null && _gun.Loaded;

        /// <summary>Shots ready to fire.</summary>
        public int Rounds => _gun != null ? _gun.Rounds : 0;

        /// <summary>Shots loaded beyond the first in a gun with more than one barrel, committed when the reload began.</summary>
        private int _pendingExtra;
        public bool IsReloading { get; private set; }
        public ReloadModel Reload => _reload;
        public float AimAmount => _aim;

        /// <summary>What the hands are doing in the reload, and how far through that they are, for drawing (0.6.11).</summary>
        public ReloadAction ReloadStep { get; private set; }

        public float ReloadProgress { get; private set; }

        /// <summary>0 with the gun held ready to 1 with it held for loading.</summary>
        public float ReloadBlend { get; private set; }

        public FirearmSettings Settings => combat.CurrentWeapon.isFirearm ? combat.CurrentWeapon.firearm : null;

        /// <summary>Name of the reload stage being worked on, or null.</summary>
        public string CurrentStageName =>
            Active && _reload != null && _reload.InProgress && _reload.Stage < Settings.reloadStages.Length ? Settings.reloadStages[_reload.Stage].name : null;

        /// <summary>A short message about the gun, such as being out of ammunition. Null when there's nothing to say.</summary>
        public string Notice => Time.time < _noticeUntil ? _notice : null;

        /// <summary>How much ammunition for the held gun is carried.</summary>
        public int AmmunitionCarried => Active && Settings.ammunition != null ? inventory.CountCarried(Settings.ammunition) : 0;

        public event Action Fired;

        /// <summary>Reload speed from upgrades: 1 normally; reload time is divided by this.</summary>
        public float ReloadSpeed { get; set; } = 1f;

        /// <summary>Set by the inventory: a powder horn speeds reloading.</summary>
        public float EquipmentReloadSpeed { get; set; } = 1f;

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            TrackHeldGun();

            if (!Active)
            {
                _aim = 0f;
                IsReloading = false;
                ReloadBlend = 0f;
                combat.FirearmAiming = false;
                return;
            }

            FirearmSettings settings = Settings;
            bool controls = input.ControlsEnabled && !combat.IsSwitching;

            // Aiming.
            bool aiming = controls && input.BlockHeld && !IsReloading;
            _aim = Mathf.MoveTowards(_aim, aiming ? 1f : 0f, dt / settings.aimTime);
            combat.FirearmAiming = aiming;

            // Firing: the trigger is pulled, then the shot goes off a moment later.
            if (_fireTimer >= 0f)
            {
                _fireTimer -= dt;
                if (_fireTimer < 0f)
                {
                    Shoot(settings);
                }
            }
            else if (controls && input.AttackPressed && !IsReloading)
            {
                if (_gun.Loaded && _gun.Broken)
                {
                    GameAudio.Play2D(Sound.DryFire, 0.7f);
                    ShowNotice("Too badly damaged to fire: have the blacksmith repair it");
                }
                else if (_gun.Loaded)
                {
                    _fireTimer = settings.fireDelay;
                }
                else
                {
                    GameAudio.Play2D(Sound.DryFire, 0.7f);
                    ShowNotice(AmmunitionCarried > 0 || _reload.InProgress ? "Not loaded: hold R to reload" : "Not loaded, and no powder and shot");
                }
            }

            UpdateReload(dt, controls, settings);

            // Movement: slower while aiming or reloading.
            float speed = 1f;
            if (IsReloading)
            {
                speed = settings.reloadMoveSpeedMultiplier;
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

            _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 4f);
            FollowReload(dt, settings);
            combat.FirearmPoseOffset = PoseOffset();
        }

        /// <summary>Notices when the held weapon changes. A reload in progress belongs to the gun it was started on.</summary>
        private void TrackHeldGun()
        {
            ItemStack held = inventory.HeldWeapon;
            if (held != null && !(held.Definition.weapon != null && held.Definition.weapon.isFirearm))
            {
                held = null;
            }

            if (held == _gun)
            {
                return;
            }

            _gun = held;
            _fireTimer = -1f;
            IsReloading = false;
            ReloadBlend = 0f;
            _reload = held != null ? new ReloadModel(StageDurations(held.Definition.weapon.firearm)) : null;
        }

        private static float[] StageDurations(FirearmSettings settings)
        {
            var durations = new float[settings.reloadStages.Length];
            for (int i = 0; i < durations.Length; i++)
            {
                durations[i] = settings.reloadStages[i].duration;
            }

            return durations;
        }

        private void UpdateReload(float dt, bool controls, FirearmSettings settings)
        {
            bool wantsReload = controls && input.ReloadHeld && !_gun.Loaded && _fireTimer < 0f;
            if (!wantsReload)
            {
                if (IsReloading)
                {
                    _reload.Interrupt();
                    IsReloading = false;
                }

                if (controls && input.ReloadHeld && _gun.Loaded)
                {
                    ShowNotice("Already loaded");
                }

                return;
            }

            if (!_reload.AmmunitionCommitted)
            {
                if (settings.ammunition != null && !inventory.TryConsumeCarried(settings.ammunition, 1))
                {
                    ShowNotice("No powder and shot");
                    IsReloading = false;
                    return;
                }

                _pendingExtra = 0;
                while (_pendingExtra < settings.barrels - 1 && (settings.ammunition == null || inventory.TryConsumeCarried(settings.ammunition, 1)))
                {
                    _pendingExtra++;
                }

                _reload.CommitAmmunition();
            }

            IsReloading = true;
            int stageBefore = _reload.Stage;
            float progressBefore = _reload.StageProgress;
            if (_reload.Tick(dt * ReloadSpeed * EquipmentReloadSpeed))
            {
                GameAudio.Play2D(Sound.ReloadDone, 0.8f);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(Sound.ReloadDone, transform.position, 0.8f);
                _gun.Loaded = true;
                _gun.ExtraRounds = _pendingExtra;
                _pendingExtra = 0;
                IsReloading = false;
                ShowNotice("Loaded");
                cameraKick.Kick(new Vector3(0.6f, 0f, 0f));
            }
            else
            {
                // Each step is heard as the hands do it: pouring, ramming home, the lock drawn back.
                float before = _reload.Stage == stageBefore ? progressBefore : 0f;
                if (_reload.Stage < settings.reloadStages.Length
                    && SoundChoice.Reached(settings.reloadStages[_reload.Stage].action, before, _reload.StageProgress, out Sound step))
                {
                    GameAudio.Play2D(step, 0.75f);
                    Deepfall.Net.CoopHooks.PlayerSound?.Invoke(step, transform.position, 0.6f);
                }
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Amount > 0f && IsReloading)
            {
                _reload.Interrupt();
                IsReloading = false;
                ShowNotice("Reload interrupted");
            }
        }

        // ------------------------------------------------------------ Shooting

        private void Shoot(FirearmSettings settings)
        {
            _gun.SpendRound();
            if (Random.value < Deepfall.Items.GearRules.MisfireChance(_gun.Condition))
            {
                // A worn lock: the powder flashes in the pan but the shot doesn't go off.
                GameAudio.Play2D(Sound.DryFire, 0.9f);
                ShowNotice("Misfire! The lock is worn: have it repaired");
                return;
            }

            _recoil = 1f;

            float spread = Mathf.Lerp(settings.hipSpread, settings.aimSpread, _aim);
            Vector2 offset = Random.insideUnitCircle * spread;
            Vector3 direction = Quaternion.AngleAxis(offset.x, viewOrigin.up) * Quaternion.AngleAxis(offset.y, viewOrigin.right) * viewOrigin.forward;
            Vector3 origin = viewOrigin.position;

            Vector3 end = origin + direction * settings.range;
            if (TryHit(origin, direction, settings.range, out RaycastHit hit))
            {
                end = hit.point;
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    Vector3 flat = direction;
                    flat.y = 0f;
                    bool wasAlive = target is Health hurt && !hurt.IsDead;
                    target.ApplyDamage(new DamageInfo(settings.DamageAt(hit.distance), gameObject, flat.normalized, hit.point, settings.impact) { Unblockable = true });
                    if (wasAlive)
                    {
                        combat.JoltFrom(false, ((Health)target).IsDead);
                    }
                }

                ShotEffects.Impact(hit.point, hit.normal, effectMaterial);
            }

            Transform barrel = combat.CurrentWeapon.visual == WeaponVisual.Musket && musketMuzzle != null ? musketMuzzle : muzzle;
            Vector3 from = barrel != null ? barrel.position : origin;
            ShotEffects.MuzzleBlast(from, direction, effectMaterial);
            ShotEffects.Tracer(from, end, effectMaterial);

            cameraKick.Kick(new Vector3(-settings.recoil, Random.Range(-1f, 1f), Random.Range(-2f, 2f)));
            EnemyHearing.MakeNoise(transform.position, settings.noiseRadius);
            Sound shot = SoundChoice.Shot(combat.CurrentWeapon.visual);
            GameAudio.Play2D(shot);
            Deepfall.Net.CoopHooks.PlayerSound?.Invoke(shot, from, 1f);
            Fired?.Invoke();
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

        /// <summary>Moves the gun between the ways it is held for each step of a reload, and back to ready.</summary>
        private void FollowReload(float dt, FirearmSettings settings)
        {
            if (IsReloading && _reload.Stage < settings.reloadStages.Length)
            {
                ReloadStep = settings.reloadStages[_reload.Stage].action;
                ReloadProgress = _reload.StageProgress;
                WeaponPose held = ReloadMotion.GunPose(ReloadStep, ReloadProgress, combat.CurrentWeapon.visual == WeaponVisual.Musket);
                _loading = ReloadBlend <= 0f ? held : WeaponPose.Lerp(_loading, held, 1f - Mathf.Exp(-9f * dt));
            }

            ReloadBlend = Mathf.MoveTowards(ReloadBlend, IsReloading ? 1f : 0f, dt * 3.5f);
        }

        /// <summary>Kick on firing, and how far the gun is from its usual place while it is loaded.</summary>
        private WeaponPose PoseOffset()
        {
            WeaponPose idle = combat.CurrentWeapon.idlePose;
            float t = Mathf.SmoothStep(0f, 1f, ReloadBlend);
            return new WeaponPose(
                (_loading.yaw - idle.yaw) * t,
                (_loading.pitch - idle.pitch) * t - 25f * _recoil,
                (_loading.roll - idle.roll) * t,
                (_loading.extension - idle.extension) * t - 0.08f * _recoil,
                (_loading.offset - idle.offset) * t,
                (_loading.supportHand - idle.supportHand) * t);
        }

        private void ShowNotice(string text)
        {
            _notice = text;
            _noticeUntil = Time.time + 1.5f;
        }
    }
}
