using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Makes an enemy readable: draws its weapon in the same pose that is traced for hits, makes
    /// its eyes and weapon glow while winding up an attack, flashes when hit, reels when
    /// staggered and collapses on death. Placeholder greybox shapes until real models exist.
    /// </summary>
    public sealed class EnemyVisuals : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color OpenColour = new Color(1f, 0.85f, 0.4f);

        [SerializeField] private EnemyController controller;
        [Tooltip("Visual root, pivoting at the feet. Tilted when staggered, laid down on death.")]
        [SerializeField] private Transform bodyRoot;
        [Tooltip("Child of the eyes; rotates around the shoulder.")]
        [SerializeField] private Transform weaponPivot;
        [Tooltip("Child of the weapon pivot, moved out to the pose's extension.")]
        [SerializeField] private Transform hand;
        [Tooltip("Glow while noticing a target and winding up an attack.")]
        [SerializeField] private Renderer[] warningRenderers = new Renderer[0];
        [Tooltip("Flash when hit.")]
        [SerializeField] private Renderer[] fleshRenderers = new Renderer[0];

        [SerializeField] private Color eyeColour = new Color(0.55f, 0.6f, 0.5f);
        [SerializeField] private Color warningColour = new Color(1f, 0.12f, 0.04f);
        [SerializeField, Min(0f)] private float warningIntensity = 3f;
        [SerializeField] private Color fleshColour = new Color(0.42f, 0.44f, 0.38f);
        [SerializeField] private Color flashColour = new Color(1f, 0.95f, 0.85f);
        [SerializeField, Min(1f)] private float followSharpness = 25f;

        private const float DeathFallTime = 0.7f;

        /// <summary>A rigged body moves itself: only lying in wait still tilts the whole of it (0.6.9).</summary>
        public bool Rigged { get; set; }

        /// <summary>The dead body has been let go of: nothing here moves it or its weapon any more.</summary>
        public bool Released { get; set; }

        private Vector3 _reel = Vector3.back;
        private bool _laid;

        private MaterialPropertyBlock _block;

        /// <summary>Has more parts glow as a warning, such as a weapon chosen for this enemy.</summary>
        public void AlsoWarn(Renderer[] more)
        {
            int before = warningRenderers.Length;
            System.Array.Resize(ref warningRenderers, before + more.Length);
            more.CopyTo(warningRenderers, before);
            if (_block != null)
            {
                System.Array.Resize(ref _warningBase, warningRenderers.Length);
                for (int i = before; i < warningRenderers.Length; i++)
                {
                    _warningBase[i] = warningRenderers[i].sharedMaterial.GetColor(BaseColorId);
                }
            }
        }

        private WeaponPose _shown;
        private bool _initialised;
        private float _flash;
        private float _deathTime;
        private Color[] _warningBase;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _warningBase = new Color[warningRenderers.Length];
            for (int i = 0; i < warningRenderers.Length; i++)
            {
                _warningBase[i] = warningRenderers[i].sharedMaterial.GetColor(BaseColorId);
            }
        }

        /// <summary>A rigged model took over from the greybox (0.6.0): these renderers flash and tint instead.</summary>
        public void UseFlesh(Renderer[] renderers, Color colour)
        {
            fleshRenderers = renderers ?? new Renderer[0];
            fleshColour = colour;
        }

        private void OnEnable()
        {
            controller.Struck += OnStruck;
        }

        private void OnDisable()
        {
            controller.Struck -= OnStruck;
        }

        private void OnStruck(DamageInfo info)
        {
            if (info.Blocked)
            {
                // Taken on a shield, which shows it.
                return;
            }

            _flash = 1f;
            if (info.IsDirectional)
            {
                Vector3 way = transform.InverseTransformDirection(info.Direction);
                way.y = 0f;
                _reel = way.normalized;
                if (!controller.Definition.ghostly)
                {
                    bool armoured = Deepfall.Combat.Struck.Of(controller.Definition) == Deepfall.Combat.StruckMatter.Armour;
                    ImpactSpray.Burst(info, controller.Definition.bony, controller.Health.IsDead, armoured, controller.Definition.undead);
                }
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 6f);

            if (!Released)
            {
                UpdateWeapon(dt);
                UpdateBody(dt);
            }

            UpdateColours();
        }

        private void UpdateWeapon(float dt)
        {
            WeaponPose target = controller.CurrentPose;
            if (!_initialised)
            {
                _shown = target;
                _initialised = true;
            }
            else if (controller.State != EnemyState.Dead)
            {
                _shown = WeaponPose.Lerp(_shown, target, 1f - Mathf.Exp(-followSharpness * dt));
            }

            weaponPivot.localPosition = controller.Definition.weapon.pivotOffset + _shown.offset;
            weaponPivot.localRotation = Quaternion.Euler(_shown.pitch, _shown.yaw, _shown.roll);
            hand.localPosition = new Vector3(0f, 0f, _shown.extension);
        }

        private void UpdateBody(float dt)
        {
            Quaternion rotation = Quaternion.identity;
            if (Rigged)
            {
                if (controller.State == EnemyState.Dormant && controller.LyingDormant)
                {
                    rotation = Quaternion.Euler(-85f, 0f, 8f);
                }

                bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, rotation, 1f - Mathf.Exp(-12f * dt));
                return;
            }

            Vector3 topple = Vector3.Cross(Vector3.up, _reel);
            switch (controller.State)
            {
                case EnemyState.Staggered:
                {
                    // Reels back, then sways while recovering.
                    float t = controller.StateTime;
                    float duration = Mathf.Max(0.01f, controller.Definition.staggerDuration);
                    float reel = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                    rotation = Quaternion.AngleAxis(24f * reel, topple) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 9f) * 6f * reel);
                    break;
                }

                case EnemyState.Dead:
                {
                    _deathTime += dt;
                    float t = Mathf.Clamp01(_deathTime / DeathFallTime);
                    rotation = Quaternion.AngleAxis(86f * t * t, topple);
                    if (t >= 1f && !_laid)
                    {
                        _laid = true;
                        Vector3 feet = transform.position;
                        Vector3 head = feet + transform.TransformDirection(_reel) * 1.7f;
                        controller.LayCorpse(head, feet, (head + feet) * 0.5f);
                    }

                    break;
                }

                case EnemyState.Reloading:
                    rotation = Quaternion.Euler(14f, 0f, 0f);
                    break;

                case EnemyState.Dormant:
                    if (controller.LyingDormant)
                    {
                        rotation = Quaternion.Euler(-85f, 0f, 8f);
                    }

                    break;

                case EnemyState.Chasing:
                case EnemyState.Returning:
                {
                    // Shambling lurch from side to side.
                    float lurch = Mathf.Sin(Time.time * 5f) * 4f;
                    rotation = Quaternion.Euler(6f, 0f, lurch);
                    break;
                }
            }

            float bash = controller.DoorBashPhase;
            if (bash >= 0f)
            {
                // Hammering on a door: a lunge forward on the blow, then rearing back for the next.
                rotation = bash < 0.2f
                    ? Quaternion.Euler(28f * (1f - bash / 0.2f), 0f, 0f)
                    : Quaternion.Euler(-20f * ((bash - 0.2f) / 0.8f), 0f, 0f);
            }

            bodyRoot.localRotation = Quaternion.Slerp(bodyRoot.localRotation, rotation, 1f - Mathf.Exp(-12f * dt));
        }

        /// <summary>The eyes among the parts that glow become embers (0.13.1), once a body has put them in place.</summary>
        private void Start()
        {
            // Whatever body it ended up with shows its wounds (0.17.3).
            if (!controller.Definition.ghostly)
            {
                EnemyWounds.Attach(gameObject, controller, fleshRenderers, controller.Definition.undead);
            }

            Renderer[] eyes = System.Array.FindAll(warningRenderers, Embers.IsEye);
            _embers = eyes.Length > 0 ? new Embers(eyes, controller.Definition != null ? controller.Definition.name : string.Empty) : null;
        }

        private Embers _embers;

        private void UpdateColours()
        {
            float warning = WarningAmount();
            // Left open by a perfect block: a pulsing pale gold, until struck.
            float open = controller.IsOpen ? 0.65f + 0.35f * Mathf.Sin(Time.time * 12f) : 0f;
            for (int i = 0; i < warningRenderers.Length; i++)
            {
                Renderer target = warningRenderers[i];
                target.GetPropertyBlock(_block);
                Color glow = controller.State == EnemyState.Dead || controller.State == EnemyState.Dormant ? Color.black : Color.Lerp(eyeColour * 0.4f, warningColour * warningIntensity, warning);
                if (controller.AimSteadied)
                {
                    // About to fire: twice as bright, so the shot is unmistakable.
                    glow *= 2f;
                }

                Color baseColour = Color.Lerp(_warningBase[i], warningColour, warning);
                if (open > 0f)
                {
                    glow = OpenColour * (3f * open);
                    baseColour = Color.Lerp(baseColour, OpenColour, open);
                }

                _block.SetColor(BaseColorId, baseColour);
                _block.SetColor(EmissionColorId, glow);
                target.SetPropertyBlock(_block);
            }

            if (_embers != null)
            {
                Color flare = open > 0f ? OpenColour * (3f * open) : warningColour * (warningIntensity * (controller.AimSteadied || (controller.ShownAttack != null && controller.ShownAttack.IsHeavy) ? 2f : 1f));
                _embers.Burn(controller.State, Time.deltaTime, flare, controller.State == EnemyState.Dead ? 0f : Mathf.Max(warning, open));
            }

            Color flesh = Color.Lerp(Color.Lerp(fleshColour, OpenColour, open * 0.55f), flashColour, _flash);
            foreach (Renderer target in fleshRenderers)
            {
                target.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, flesh);
                target.SetPropertyBlock(_block);
            }
        }

        /// <summary>0 to 1: how strongly to show the warning glow.</summary>
        private float WarningAmount() => Mathf.Max(BaseWarningAmount(), controller.Enraged ? 0.6f : 0f);

        private float BaseWarningAmount()
        {
            switch (controller.State)
            {
                case EnemyState.Noticing:
                    return 0.5f + 0.5f * Mathf.Sin(controller.StateTime * 20f);
                case EnemyState.Aiming:
                {
                    // Builds up while aiming, then burns at full brightness once he holds his aim for the shot.
                    if (controller.AimSteadied)
                    {
                        return 1f;
                    }

                    float t = Mathf.Clamp01(controller.StateTime / Mathf.Max(0.01f, controller.Definition.aimTime));
                    return t * 0.7f;
                }

                case EnemyState.Attacking:
                    switch (controller.AttackPhase)
                    {
                        case AttackPhase.Windup:
                            return controller.AttackPhaseProgress;
                        case AttackPhase.Active:
                            return 1f;
                        case AttackPhase.Recovery:
                            return 1f - controller.AttackPhaseProgress;
                    }

                    return 0f;
                default:
                    return 0f;
            }
        }
    }
}
