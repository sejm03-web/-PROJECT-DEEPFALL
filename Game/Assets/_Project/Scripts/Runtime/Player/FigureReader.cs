using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>Watches this screen's player and says what the others should see them doing (0.6.10).</summary>
    public sealed class FigureReader
    {
        public const float FireTime = 0.45f;
        public const float LooseTime = 0.5f;
        public const float UseTime = 1.4f;
        public const float GestureTime = 2.2f;
        private const float AirborneAfter = 0.12f;

        private readonly PlayerMotor _motor;
        private readonly PlayerDodge _dodge;
        private readonly PlayerCombat _combat;
        private readonly PlayerFirearm _firearm;
        private readonly PlayerThrowing _throwing;
        private readonly PlayerInventory _inventory;
        private readonly PlayerInputHandler _input;
        private readonly Health _health;
        private readonly Bleeding _bleeding;
        private CoopReviver _reviver;

        private FigureSignal _signal;
        private FigureAct _once;
        private float _onceLeft;
        private float _onceTime = UseTime;
        private bool _mending;
        private FigureAct _gesture;
        private float _gestureLeft;
        private float _airborne;
        private AttackPhase _phase;
        private bool _drawing;
        private int _stage = -1;
        private float _stageDone;

        public FigureReader(GameObject player)
        {
            _motor = player.GetComponent<PlayerMotor>();
            _dodge = player.GetComponent<PlayerDodge>();
            _combat = player.GetComponent<PlayerCombat>();
            _firearm = player.GetComponent<PlayerFirearm>();
            _throwing = player.GetComponent<PlayerThrowing>();
            _inventory = player.GetComponent<PlayerInventory>();
            _input = player.GetComponent<PlayerInputHandler>();
            _health = player.GetComponent<Health>();
            _bleeding = player.GetComponent<Bleeding>();
            if (_firearm != null)
            {
                _firearm.Fired += OnFired;
            }

            if (_inventory != null)
            {
                _inventory.ItemUsed += OnUsed;
            }

            if (_health != null)
            {
                _health.DamageTaken += OnStruck;
            }
        }

        /// <summary>Stops watching (the player is leaving this scene).</summary>
        public void Release()
        {
            if (_firearm != null)
            {
                _firearm.Fired -= OnFired;
            }

            if (_inventory != null)
            {
                _inventory.ItemUsed -= OnUsed;
            }

            if (_health != null)
            {
                _health.DamageTaken -= OnStruck;
            }
        }

        private void OnFired() => Once(_firearm.LastFiredLeft ? FigureAct.FireLeft : FigureAct.Fire, FireTime);

        private void OnUsed()
        {
            _signal.Item = Number(_inventory.LastUsed);
            _mending = _inventory.IsMending;
            Once(FigureAct.UseItem, _inventory.UseSeconds);
        }

        private static ushort Number(ItemDefinition item) =>
            item != null && DressingCatalogue.Active != null ? (ushort)DressingCatalogue.Active.NumberOf(item.worldModel) : (ushort)0;

        private void OnStruck(DamageInfo info)
        {
            // Bleeding ticks have no direction: only blows make you flinch.
            if (info.IsDirectional)
            {
                _signal.Struck++;
            }
        }

        private void Once(FigureAct act, float seconds)
        {
            _once = act;
            _onceLeft = _onceTime = seconds;
            _signal.Begin(act, seconds);
        }

        /// <summary>Starts a gesture. Anything else the hands do cuts it short.</summary>
        public void Gesture(FigureAct act)
        {
            _gesture = act;
            _gestureLeft = GestureTime;
            _signal.Begin(act, GestureTime);
        }

        public FigureSignal Read(float dt)
        {
            _onceLeft -= dt;
            if (_once == FigureAct.UseItem && ((_mending && !_inventory.IsMending) || (!_mending && _onceLeft > 0f && _inventory.UseCutShort)))
            {
                // Called away from it, or done with mending.
                _mending = false;
                _onceLeft = 0f;
            }

            _gestureLeft -= dt;
            _airborne = _motor != null && !_motor.IsGrounded ? _airborne + dt : 0f;

            FigureStance stance = FigureStance.None;
            if (_motor != null)
            {
                // Steps and slopes lift the feet for a frame or two: that isn't a jump.
                stance |= _airborne > AirborneAfter || (_airborne > 0f && _motor.Velocity.y > 1.5f) ? FigureStance.Airborne : 0;
                stance |= _motor.IsCrouching ? FigureStance.Crouching : 0;
                stance |= _motor.IsSprinting ? FigureStance.Sprinting : 0;
                stance |= _motor.IsSliding ? FigureStance.Sliding : 0;
            }

            stance |= _dodge != null && _dodge.IsDashing ? FigureStance.Dashing : 0;
            stance |= _bleeding != null && _bleeding.IsBleeding ? FigureStance.Bleeding : 0;
            _signal.Stance = stance;

            bool drawing = _throwing != null && _throwing.IsWindingUp;
            if (_drawing && !drawing && _throwing.JustThrown)
            {
                Once(FigureAct.ThrowLoose, LooseTime);
            }

            _drawing = drawing;

            FigureAct act = Choose(drawing, out float seconds);
            if (_once == FigureAct.UseItem && act != FigureAct.UseItem)
            {
                // Whatever the hands were doing, they have left it for something else and don't go back to it.
                _onceLeft = 0f;
            }

            AttackPhase phase = _combat != null && _combat.IsAttacking ? _combat.Timeline.Phase : AttackPhase.None;
            bool again = phase != _phase && phase == AttackPhase.Windup;
            _phase = phase;
            int stage = -1;
            float done = 0f;
            if (act == FigureAct.Reload || act == FigureAct.ReloadLeft)
            {
                // Each step is begun afresh, so the others see the same one at the same time.
                ReloadStage[] stages = _firearm.Settings.reloadStages;
                stage = Mathf.Min(_firearm.Reload.Stage, stages.Length - 1);
                if (stage >= 0)
                {
                    done = _firearm.Reload.StageProgress;
                    seconds = stages[stage].duration * (1f - done);
                    _signal.Step = (byte)stages[stage].action;
                }
            }

            // A step lost to a blow begins again for them too.
            again |= stage != _stage || done < _stageDone - 0.01f;
            _stage = stage;
            _stageDone = done;
            if (act == FigureAct.ThrowDraw)
            {
                _signal.Item = Number(_throwing.Equipped != null ? _throwing.Equipped.Definition : null);
            }
            else if (act != FigureAct.UseItem)
            {
                _signal.Item = 0;
            }

            if (act != _signal.Act || again)
            {
                bool quick = _combat != null && _combat.IsAttacking && !_combat.IsHeavyAttack;
                _signal.Swing = quick ? _combat.Swing.kind : SwingKind.Usual;
                _signal.Step = quick ? _combat.Swing.version : stage >= 0 ? _signal.Step : (byte)0;
                _signal.Begin(act, seconds);
            }

            return _signal;
        }

        private FigureAct Choose(bool drawing, out float seconds)
        {
            seconds = 1f;
            if (_reviver == null && _motor != null)
            {
                _reviver = _motor.GetComponent<CoopReviver>();
            }

            if (_reviver != null && _reviver.IsReviving)
            {
                return FigureAct.Revive;
            }

            if (_combat != null && _combat.IsAttacking && _combat.Timeline.IsRunning)
            {
                seconds = _combat.Timeline.PhaseDuration;
                return ActFor(_combat.Timeline.Phase, _combat.IsHeavyAttack);
            }

            if (_combat != null && _combat.IsBlocking)
            {
                return FigureAct.Block;
            }

            if (_onceLeft > 0f && (_once == FigureAct.Fire || _once == FigureAct.FireLeft))
            {
                seconds = FireTime;
                return _once;
            }

            if (_firearm != null && _firearm.IsReloading)
            {
                return _firearm.LoadingLeft ? FigureAct.ReloadLeft : FigureAct.Reload;
            }

            if (drawing)
            {
                seconds = _throwing.WindUpSeconds;
                return FigureAct.ThrowDraw;
            }

            if (_onceLeft > 0f)
            {
                seconds = _onceTime;
                return _once;
            }

            if (_combat != null && _combat.IsChanging)
            {
                seconds = _combat.ChangeSeconds;
                return FigureAct.Draw;
            }

            if (_firearm != null && _firearm.AimAmount > 0.3f)
            {
                return FigureAct.Aim;
            }

            LootContainer open = _inventory != null ? _inventory.OpenContainerTarget : null;
            if (open != null)
            {
                // Traders' counters and tables are talked over; anything lower is bent down to.
                return open.transform.position.y - _motor.transform.position.y > 0.6f || open.GetComponent<IMerchant>() != null ? FigureAct.Busy : FigureAct.Search;
            }

            if (_input != null && _input.MenuOpen)
            {
                return FigureAct.Busy;
            }

            if (_gestureLeft > 0f)
            {
                seconds = GestureTime;
                return _gesture;
            }

            return FigureAct.None;
        }

        /// <summary>The act for each part of an attack.</summary>
        public static FigureAct ActFor(AttackPhase phase, bool heavy)
        {
            switch (phase)
            {
                case AttackPhase.Windup:
                    return heavy ? FigureAct.HeavyWindUp : FigureAct.LightWindUp;
                case AttackPhase.Active:
                    return heavy ? FigureAct.HeavyStrike : FigureAct.LightStrike;
                case AttackPhase.Recovery:
                    return heavy ? FigureAct.HeavyRecover : FigureAct.LightRecover;
                default:
                    return FigureAct.None;
            }
        }

        /// <summary>What the player has on and in hand.</summary>
        public static FigureGear GearOf(PlayerInventory inventory, WeaponDefinition weapon)
        {
            var gear = new FigureGear
            {
                Head = Worn(inventory, EquipSlot.Head),
                Chest = Worn(inventory, EquipSlot.Chest),
                Hands = Worn(inventory, EquipSlot.Hands),
                Legs = Worn(inventory, EquipSlot.Legs),
                Boots = Worn(inventory, EquipSlot.Boots),
                Weapon = weapon != null ? (byte)weapon.visual : (byte)WeaponVisual.Fists,
            };
            foreach ((FigurePart part, EquipSlot slot) in Armour)
            {
                ItemStack piece = inventory != null ? inventory.Equipment.Get(slot) : null;
                gear.SetWornGrade(part, piece != null ? piece.Grade : 0);
                gear.SetDamage(part, piece != null ? piece.Condition : 1f);
            }

            gear.Model = (byte)(weapon != null ? weapon.look : 0);
            ItemStack held = inventory != null ? inventory.Equipment.Held : null;
            gear.Grade = (byte)(held != null && held.Definition.weapon == weapon ? Deepfall.Progression.Mastered.Look(weapon.visual, held.Grade) : 0);
            ItemStack left = weapon != null && inventory != null ? inventory.Equipment.LeftHand : null;
            if (left != null)
            {
                gear.Pair = 1;
                gear.LeftModel = (byte)left.Definition.weapon.look;
                gear.LeftGrade = (byte)Deepfall.Progression.Mastered.Look(left.Definition.weapon.visual, left.Grade);
            }

            return gear;
        }

        private static readonly (FigurePart part, EquipSlot slot)[] Armour =
        {
            (FigurePart.Head, EquipSlot.Head), (FigurePart.Chest, EquipSlot.Chest), (FigurePart.Hands, EquipSlot.Hands),
            (FigurePart.Legs, EquipSlot.Legs), (FigurePart.Boots, EquipSlot.Boots),
        };

        public FigureGear Gear()
        {
            FigureGear gear = GearOf(_inventory, _combat != null ? _combat.ShownWeapon : null);
            if (_combat != null && _combat.PuttingAway)
            {
                gear.Grade = (byte)Deepfall.Progression.Mastered.Look(_combat.ShownWeapon.visual, _combat.ShownGrade);
                gear.Pair = 0;
            }

            return gear;
        }

        private static byte Worn(PlayerInventory inventory, EquipSlot slot)
        {
            ItemStack stack = inventory != null ? inventory.Equipment.Get(slot) : null;
            return stack != null && stack.Definition != null ? stack.Definition.figureLook : (byte)0;
        }
    }
}
