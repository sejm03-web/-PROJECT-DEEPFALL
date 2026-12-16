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
            else if (_reload.Stage != stageBefore)
            {
                GameAudio.Play2D(Sound.ReloadStage, 0.6f);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(Sound.ReloadStage, transform.position, 0.6f);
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
                    target.ApplyDamage(new DamageInfo(settings.DamageAt(hit.distance), gameObject, flat.normalized, hit.point, settings.impact) { Unblockable = true });
                }

                ShotEffects.Impact(hit.point, hit.normal, effectMaterial);
            }

            Transform barrel = combat.CurrentWeapon.visual == WeaponVisual.Musket && musketMuzzle != null ? musketMuzzle : muzzle;
            Vector3 from = barrel != null ? barrel.position : origin;
            ShotEffects.MuzzleBlast(from, direction, effectMaterial);
            ShotEffects.Tracer(from, end, effectMaterial);

            cameraKick.Kick(new Vector3(-settings.recoil, Random.Range(-1f, 1f), Random.Range(-2f, 2f)));
            EnemyHearing.MakeNoise(transform.position, settings.noiseRadius);
            GameAudio.Play2D(Sound.Gunshot);
            Deepfall.Net.CoopHooks.PlayerSound?.Invoke(Sound.Gunshot, from, 1f);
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

        /// <summary>Kick on firing, and the gun tipped up and pulled in while reloading.</summary>
        private WeaponPose PoseOffset()
        {
            var pose = new WeaponPose(0f, -25f * _recoil, 0f, -0.08f * _recoil);
            if (IsReloading || (_reload != null && _reload.InProgress && !_gun.Loaded && input.ReloadHeld))
            {
                float bob = Mathf.Sin(Time.time * 9f) * 3f;
                pose = new WeaponPose(-25f, -45f + bob, 60f, -0.15f, new Vector3(-0.08f, 0.04f, 0f), 0f);
            }

            return pose;
        }

        private void ShowNotice(string text)
        {
            _notice = text;
            _noticeUntil = Time.time + 1.5f;
        }
    }
}
