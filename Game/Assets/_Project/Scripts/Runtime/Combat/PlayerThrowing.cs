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
        [Tooltip("Placeholder material for flasks and flames.")]
        [SerializeField] private Material effectMaterial;

        private float _cooldown;

        /// <summary>The equipped throwable and how many are left, or null.</summary>
        public ItemStack Equipped => inventory.Equipment.Get(EquipSlot.Throwable);

        private void Update()
        {
            _cooldown -= Time.deltaTime;
            if (_cooldown > 0f || !input.ThrowPressed || combat.IsAttacking || combat.IsBlocking || combat.IsSwitching)
            {
                return;
            }

            ItemStack equipped = Equipped;
            if (equipped == null || equipped.Definition.throwable == null)
            {
                return;
            }

            ThrowableDefinition throwable = equipped.Definition.throwable;
            inventory.TakeThrowable();
            GameAudio.Play2D(Sound.Throw, 0.6f);
            _cooldown = throwable.cooldown;

            Vector3 direction = Quaternion.AngleAxis(-throwable.upwardAngle, viewOrigin.right) * viewOrigin.forward;
            Vector3 start = viewOrigin.position + viewOrigin.forward * 0.4f + viewOrigin.right * 0.15f - viewOrigin.up * 0.1f;
            if (throwable.kind == ThrowableKind.Firebomb)
            {
                Firebomb.Throw(throwable, start, direction * throwable.throwSpeed, GetComponentsInChildren<Collider>(), effectMaterial);
            }
            else
            {
                ThrownWeapon.Throw(throwable, transform.root.gameObject, start, direction * throwable.throwSpeed, transform.root.GetComponentsInChildren<Collider>(), effectMaterial);
            }
            cameraKick.Kick(new Vector3(1.2f, -1f, 0f));
        }
    }
}
