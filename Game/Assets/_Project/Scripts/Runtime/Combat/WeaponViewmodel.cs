using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Draws the held weapon in front of the camera, following the same pose that the swing
    /// trace uses. Greybox shapes, with art models laid over some of them when the packs are present.
    /// </summary>
    public sealed class WeaponViewmodel : MonoBehaviour
    {
        [SerializeField] private PlayerCombat combat;
        [Tooltip("Rotates around the shoulder point.")]
        [SerializeField] private Transform pivot;
        [Tooltip("Child of the pivot, moved out to the weapon's extension.")]
        [SerializeField] private Transform hand;
        [SerializeField] private GameObject fistVisual;
        [SerializeField] private GameObject clubVisual;
        [SerializeField] private GameObject pistolVisual;
        [SerializeField] private GameObject daggerVisual;
        [SerializeField] private GameObject cutlassVisual;
        [SerializeField] private GameObject hammerVisual;
        [SerializeField] private GameObject musketVisual;
        [SerializeField] private GameObject offHandFist;
        [Tooltip("The off hand when gripping a two-handed weapon; slides along the weapon.")]
        [SerializeField] private Transform supportHand;
        [Tooltip("How tightly the drawn weapon follows its target pose. Higher is snappier.")]
        [SerializeField, Min(1f)] private float followSharpness = 30f;

        private WeaponDefinition _tinted;
        private WeaponPose _shown;
        private bool _initialised;

        private void LateUpdate()
        {
            WeaponDefinition weapon = combat.CurrentWeapon;
            SetActive(clubVisual, weapon.visual == WeaponVisual.Club);
            SetActive(pistolVisual, weapon.visual == WeaponVisual.Pistol);
            SetActive(fistVisual, weapon.visual == WeaponVisual.Fists);
            SetActive(daggerVisual, weapon.visual == WeaponVisual.Dagger);
            SetActive(cutlassVisual, weapon.visual == WeaponVisual.Cutlass);
            SetActive(hammerVisual, weapon.visual == WeaponVisual.Hammer);
            SetActive(musketVisual, weapon.visual == WeaponVisual.Musket);
            SetActive(offHandFist, !weapon.twoHanded);
            SetActive(supportHand.gameObject, weapon.twoHanded);
            if (weapon != _tinted)
            {
                _tinted = weapon;
                TintModels(weapon.modelTint);
            }

            WeaponPose target = combat.CurrentPose;
            if (!_initialised)
            {
                _shown = target;
                _initialised = true;
            }
            else
            {
                float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
                _shown = WeaponPose.Lerp(_shown, target, t);
            }

            pivot.localPosition = combat.PivotOffset + _shown.offset;
            pivot.localRotation = Quaternion.Euler(_shown.pitch, _shown.yaw, _shown.roll);
            hand.localPosition = new Vector3(0f, 0f, _shown.extension);
            supportHand.localPosition = new Vector3(0f, 0f, _shown.supportHand);
        }

        /// <summary>Tints any art models laid over the shown weapon shapes.</summary>
        private void TintModels(Color colour)
        {
            foreach (GameObject visual in new[] { clubVisual, pistolVisual, daggerVisual, cutlassVisual, hammerVisual, musketVisual })
            {
                if (visual != null && visual.activeSelf && visual.TryGetComponent(out Deepfall.World.Dressing dressing))
                {
                    dressing.Tint(colour);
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
