using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// Mending in the field takes time (0.17.13): the kit is used up and the piece mended only once the work is done. A blow,
    /// or doing anything else with your hands, stops it and wastes nothing.
    /// </summary>
    public sealed partial class PlayerInventory
    {
        public const float StoneSeconds = 4f;
        public const float KitSeconds = 5f;
        private const float StrokeEvery = 1.4f;

        private ItemDefinition _mendingWith;
        private ItemStack _mending;
        private float _mended;
        private float _nextStroke;
        private PlayerThrowing _throwing;

        public bool IsMending => _mendingWith != null;

        /// <summary>How far through, 0 to 1.</summary>
        public float MendingProgress => IsMending ? Mathf.Clamp01(_mended / MendSeconds(_mendingWith.repairKit)) : 0f;

        public float MendingLeft => IsMending ? Mathf.Max(0f, MendSeconds(_mendingWith.repairKit) - _mended) : 0f;

        public ItemDefinition MendingPiece => _mending != null ? _mending.Definition : null;

        /// <summary>Raised when a piece has been mended, so that what shows its condition looks again.</summary>
        public event Action PieceMended;

        public static float MendSeconds(RepairKit kit) => kit == RepairKit.Melee ? StoneSeconds : KitSeconds;

        /// <summary>Sets to work on a piece with a kit you have. False if that would do no good, or your hands are full.</summary>
        public bool BeginMending(ItemDefinition kit, ItemStack piece)
        {
            if (IsMending || _taking != null || HandsBusy || FindKit(kit, out InventoryGrid grid) is not GridItem item || !Has(piece) || !FieldRepair.CanMend(item.Stack, piece))
            {
                GameAudio.Play2D(Sound.UiDenied, 0.5f);
                return false;
            }

            _mendingWith = kit;
            _mending = piece;
            _mended = 0f;
            _nextStroke = 0.4f;
            RaiseUsed(kit, MendSeconds(kit.repairKit));
            return true;
        }

        public void StopMending()
        {
            _mendingWith = null;
            _mending = null;
        }

        /// <summary>A moment's more work.</summary>
        public void StepMending(float dt)
        {
            if (!IsMending)
            {
                return;
            }

            GridItem kit = FindKit(_mendingWith, out InventoryGrid grid);
            if (kit == null || !Has(_mending) || HandsBusy || (health != null && health.IsDead))
            {
                StopMending();
                return;
            }

            _mended += dt;
            if (_mended >= MendSeconds(_mendingWith.repairKit))
            {
                ItemStack piece = _mending;
                StopMending();
                if (RepairWith(kit.Stack, piece))
                {
                    grid.NotifyChanged();
                    PieceMended?.Invoke();
                }

                return;
            }

            if (_mended >= _nextStroke)
            {
                _nextStroke += StrokeEvery;
                GameAudio.Play2D(Sound.Repair, 0.35f);
            }
        }

        private bool HandsBusy
        {
            get
            {
                if (_throwing == null)
                {
                    TryGetComponent(out _throwing);
                }

                return (combat != null && (combat.IsAttacking || combat.IsBlocking || combat.IsSwitching))
                    || (firearm != null && firearm.IsReloading) || (_throwing != null && _throwing.IsWindingUp);
            }
        }

        private void OnStruckWhileMending(DamageInfo info)
        {
            // Bleeding and poison have no direction, and don't jog your arm.
            if ((IsMending || IsTaking) && info.IsDirectional)
            {
                StopMending();
                StopTaking();
                GameAudio.Play2D(Sound.UiDenied, 0.5f);
            }
        }

        /// <summary>Everything within reach: what you carry, and what you are looking in.</summary>
        private IEnumerable<InventoryGrid> InReach()
        {
            yield return Pouch;
            yield return Backpack;
            LootContainer open = OpenContainerTarget;
            if (open == null)
            {
                yield break;
            }

            if (open.IsStash && open.Stash != null)
            {
                yield return open.Stash.Items;
                yield return open.Stash.Weapons;
                yield break;
            }

            yield return open.Contents;
        }

        private GridItem FindKit(ItemDefinition kit, out InventoryGrid grid)
        {
            foreach (InventoryGrid each in InReach())
            {
                foreach (GridItem item in each.Items)
                {
                    if (item.Stack.Definition == kit && item.Stack.Count > 0)
                    {
                        grid = each;
                        return item;
                    }
                }
            }

            grid = null;
            return null;
        }

        private bool Has(ItemStack piece)
        {
            foreach (ItemStack worn in Equipment.All)
            {
                if (worn == piece)
                {
                    return piece != null;
                }
            }

            foreach (InventoryGrid each in InReach())
            {
                foreach (GridItem item in each.Items)
                {
                    if (item.Stack == piece)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
