using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// What heals you works when it goes down, not when the key is pressed: at the swallow, or as the wrap is pulled tight. A
    /// blow, or doing anything else with your hands before then, stops it and wastes nothing. One thing at a time.
    /// </summary>
    public sealed partial class PlayerInventory
    {
        /// <summary>The hand is free for another this long before the last of the movement.</summary>
        private const float FreeBefore = 0.1f;
        /// <summary>A press just before the hands are free still counts.</summary>
        private const float Patience = 0.5f;

        private ItemDefinition _taking;
        private ItemStack _takingFrom;
        /// <summary>Seconds since starting on it, until it works, and until the hand is free for another.</summary>
        private float _taken;
        private float _worksAt;
        private float _freeAt;
        private float _patience;
        private PlayerDodge _dodging;

        /// <summary>From starting on something that heals until it works.</summary>
        public bool IsTaking => _taking != null && _patience <= 0f;

        /// <summary>What was last used was put away before it had done anything.</summary>
        public bool UseCutShort { get; private set; }

        /// <summary>Starts on something that heals, as soon as your hands are free for it.</summary>
        private void BeginTaking(ItemDefinition what, ItemStack from)
        {
            if (_taking != null)
            {
                return;
            }

            (_taking, _takingFrom, _patience) = (what, from, Patience);
            if (FreeToTake)
            {
                StartTaking();
            }
        }

        private void StartTaking()
        {
            StopMending();
            _patience = 0f;
            _taken = 0f;
            UseCutShort = false;
            ItemUse use = HeldItems.UseOf(_taking.worldModel);
            float seconds = UseMotion.SecondsFor(use);
            (_worksAt, _freeAt) = (UseMotion.WorksAfter(use), seconds - FreeBefore);
            RaiseUsed(_taking, seconds);
        }

        private bool FreeToTake => _taken >= _freeAt && !HandsBusy && !Dodging;

        private bool Dodging
        {
            get
            {
                if (_dodging == null)
                {
                    TryGetComponent(out _dodging);
                }

                return _dodging != null && _dodging.IsDashing;
            }
        }

        private void StopTaking()
        {
            UseCutShort |= IsTaking;
            _taken = IsTaking ? _freeAt : _taken;
            (_taking, _takingFrom, _patience) = (null, null, 0f);
        }

        /// <summary>A moment more of it.</summary>
        public void StepTaking(float dt)
        {
            _taken += dt;
            if (_taking == null)
            {
                return;
            }

            if (health != null && health.IsDead)
            {
                StopTaking();
                return;
            }

            if (_patience > 0f)
            {
                if (FreeToTake)
                {
                    StartTaking();
                }
                else if ((_patience -= dt) <= 0f)
                {
                    StopTaking();
                    GameAudio.Play2D(Sound.UiDenied, 0.4f);
                }

                return;
            }

            // It may have been put down or given away since.
            if (HandsBusy || Dodging || !StillHave(out GridItem item, out InventoryGrid grid) || !WouldHelp(_taking))
            {
                StopTaking();
                return;
            }

            if (_taken < _worksAt)
            {
                return;
            }

            ItemDefinition what = _taking;
            (_taking, _takingFrom) = (null, null);
            health.Heal(what.healAmount);
            bleeding.Stop();
            Poisoned.Cure(this);
            item.Stack.Count--;
            grid.NotifyChanged();
            // The swallow or the pull is heard as the hand makes it (PlayerFigure.Hearing).
            if (UseMotion.Moments(HeldItems.UseOf(what.worldModel)).Length == 0)
            {
                GameAudio.Play2D(SoundChoice.Item(what), 0.9f);
            }
        }

        /// <summary>The very one that was asked for, or another of its kind.</summary>
        private bool StillHave(out GridItem item, out InventoryGrid grid)
        {
            foreach (InventoryGrid each in InReach())
            {
                foreach (GridItem held in each.Items)
                {
                    if (held.Stack == _takingFrom && held.Stack.Count > 0)
                    {
                        (item, grid) = (held, each);
                        return true;
                    }
                }
            }

            item = FindKit(_taking, out grid);
            return item != null;
        }
    }
}
