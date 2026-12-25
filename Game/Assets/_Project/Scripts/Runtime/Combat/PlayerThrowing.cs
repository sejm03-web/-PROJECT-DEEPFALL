using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Throws the equipped throwable (such as a firebomb) with the throw key.</summary>
    public sealed class PlayerThrowing : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private PlayerInventory inventory;
        [Tooltip("The camera: throws go where the player looks.")]
        [SerializeField] private Transform viewOrigin;
        [SerializeField] private CameraKick cameraKick;
        [SerializeField, Deepfall.Core.Optional] private Deepfall.Core.Stamina stamina;
        [Tooltip("Placeholder material for flasks and flames.")]
        [SerializeField] private Material effectMaterial;

        /// <summary>Seconds between pressing throw and the item leaving the hand (0.5.7): long enough that a throw is a commitment.</summary>
        public const float WindUpTime = 0.35f;

        /// <summary>The same for a bomb, whose fuse has to be lit first: you stand there with it burning in your hand.</summary>
        public const float BombWindUpTime = 0.5f;

        public static float WindUpFor(ItemDefinition what) => HeldItems.IsBomb(what.worldModel) ? BombWindUpTime : WindUpTime;

        /// <summary>How long the last throw begun takes to leave the hand.</summary>
        public float WindUpSeconds { get; private set; } = WindUpTime;

        private float _cooldown;
        private float _windUp = -1f;

        /// <summary>True from pressing throw until the item leaves the hand.</summary>
        public bool IsWindingUp => _windUp > 0f;

        /// <summary>True just after something left the hand.</summary>
        public bool JustThrown => _cooldown > 0f;

        /// <summary>The equipped throwable and how many are left, or null.</summary>
        public ItemStack Equipped => inventory.Equipment.Get(EquipSlot.Throwable);

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            if (_windUp > 0f)
            {
                // Drawing back the arm: the throw goes when it is drawn, unless a swing, a block or a swap took over.
                if (combat.IsAttacking || combat.IsBlocking || combat.IsSwitching)
                {
                    _windUp = -1f;
                    return;
                }

                _windUp -= Time.deltaTime;
                if (_windUp <= 0f)
                {
                    _windUp = -1f;
                    Release();
                }

                return;
            }

            if (_cooldown > 0f || !input.ThrowPressed || combat.IsAttacking || combat.IsBlocking || combat.IsSwitching)
            {
                return;
            }

            ItemStack equipped = Equipped;
            if (equipped == null || equipped.Definition.throwable == null)
            {
                return;
            }

            if (Deepfall.Core.SafeGround.Refuses("Best not throw that up here. Try the sparring ring, where nothing is used up."))
            {
                return;
            }

            if (stamina != null && !stamina.Model.TrySpend(equipped.Definition.throwable.staminaCost))
            {
                GameAudio.Play2D(Sound.UiDenied, 0.4f);
                return;
            }

            _windUp = WindUpSeconds = WindUpFor(equipped.Definition);
            cameraKick.Kick(new Vector3(-0.8f, 0.8f, 1.5f));
        }

        /// <summary>The item leaves the hand, if it is still there to throw.</summary>
        private void Release()
        {
            ItemStack equipped = Equipped;
            if (equipped == null || equipped.Definition.throwable == null)
            {
                return;
            }

            ThrowableDefinition throwable = equipped.Definition.throwable;
            inventory.TakeThrowable();
            // A bomb is heard from the arm that throws it, for you and for friends (PlayerFigure.Hearing).
            if (!HeldItems.IsBomb(equipped.Definition.worldModel))
            {
                GameAudio.Play2D(Sound.Throw, 0.6f);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(Sound.Throw, viewOrigin.position, 0.6f);
            }

            _cooldown = throwable.cooldown;

            Vector3 direction = Quaternion.AngleAxis(-throwable.upwardAngle, viewOrigin.right) * viewOrigin.forward;
            Vector3 start = viewOrigin.position + viewOrigin.forward * 0.4f + viewOrigin.right * 0.15f - viewOrigin.up * 0.1f;
            Launch(throwable.With(Power), transform.root.gameObject, start, direction * throwable.throwSpeed, transform.root.GetComponentsInChildren<Collider>(), effectMaterial);
            cameraKick.Kick(new Vector3(1.2f, -1f, 0f));
        }

        /// <summary>How much harder than usual this player's throws hit enemies, from the trainer (0.14.10).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static float Power { get; set; } = 1f;

        /// <summary>Sends a throw on its way, and tells the other players in co-op.</summary>
        public static void Launch(ThrowableDefinition throwable, GameObject thrower, Vector3 start, Vector3 velocity, Collider[] ignore, Material material)
        {
            if (throwable.kind == ThrowableKind.Firebomb)
            {
                LeavesHand.From(Firebomb.Throw(throwable, start, velocity, ignore, material), thrower);
            }
            else if (throwable.Bursts)
            {
                LeavesHand.From(ThrownFlask.Throw(throwable, thrower, start, velocity, ignore, material), thrower);
            }
            else
            {
                ThrownWeapon.Throw(throwable, thrower, start, velocity, ignore, material);
            }

            Deepfall.Net.CoopHooks.Thrown?.Invoke(throwable, start, velocity);
        }
    }
}
