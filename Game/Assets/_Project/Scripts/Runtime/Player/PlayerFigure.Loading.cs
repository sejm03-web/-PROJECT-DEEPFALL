using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.World;
using UnityEngine;
using Limb = Deepfall.Enemies.EnemyRig.Limb;

namespace Deepfall.Player
{
    /// <summary>
    /// Loading a gun as others see it (0.14.6): the same steps, in the same order and time, as the player's own view, with
    /// the flask, ball and rod in hand. Also whatever is being thrown or used.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>From a long gun's grip to the floor when it is stood on its butt.</summary>
        private const float ButtBelow = 0.285f;

        [SerializeField, Optional] private Transform flask;
        [SerializeField, Optional] private Transform ramrod;
        [SerializeField, Optional] private Transform ball;

        private ReloadFrame _load;
        private Grasp _loadGrasp;
        private bool _rightLoads;
        private BrokenStep _broken;
        /// <summary>The loading hand as it was last, and as it was when a step was broken off. From the body.</summary>
        private HandHold _loadLast;
        private HandHold _brokenFrom;
        private GameObject _item;
        private int _itemShown;
        private float _itemOut;

        public void GiveTools(Transform flask, Transform ramrod, Transform ball)
        {
            this.flask = flask;
            this.ramrod = ramrod;
            this.ball = ball;
        }

        private bool Loads => (_signal.Act == FigureAct.Reload || _signal.Act == FigureAct.ReloadLeft) && !_down && !_stowed;

        /// <summary>The gun held for a step: stood up to work at its muzzle, or level across the body for its lock.</summary>
        private static void Load(ref Hold hold, WeaponVisual weapon, ReloadAction step)
        {
            bool longGun = weapon.IsLongGun();
            bool upright = ReloadMotion.Upright(step);
            hold.LeftHangs = hold.RightHangs = 0f;
            hold.LeftGrips = longGun ? 1f : 0f;
            hold.LeftFist = 0.6f;
            hold.LeftThumb = Vector3.up;
            hold.Works = 1f;
            hold.Nod = 24f;
            hold.Lean = 4f;
            if (longGun)
            {
                hold.Right = upright ? new Vector3(0.02f, -0.95f, 0.36f) : new Vector3(0.1f, -0.3f, 0.3f);
                hold.Point = upright ? new Vector3(-83f, 0f, 0f) : new Vector3(-10f, -34f, 8f);
                hold.Stands = upright ? 1f : 0f;
            }
            else
            {
                hold.Right = upright ? new Vector3(0.09f, -0.34f, 0.32f) : new Vector3(0.09f, -0.22f, 0.34f);
                hold.Point = upright ? new Vector3(-62f, -14f, 0f) : new Vector3(-14f, -34f, 12f);
            }
        }

        /// <summary>Makes each step a little unlike the last. Not sent to anyone: every game picks its own.</summary>
        private float _loadWhim;

        /// <summary>A pistol gives to the hand loading it, as in the player's own view.</summary>
        private void Answer(ref Hold hold, in FigureSignal signal, float time)
        {
            float seconds = Mathf.Max(signal.Seconds, 0.02f);
            WeaponPose by = ReloadMotion.Answer((ReloadAction)signal.Step, time / seconds, seconds, (WeaponVisual)_gear.Weapon, _loadWhim);
            if (signal.Act == FigureAct.ReloadLeft)
            {
                hold.LeftPoint += new Vector3(by.pitch, -by.yaw, -by.roll);
                hold.Left += Across(by.offset);
                return;
            }

            hold.Point += new Vector3(by.pitch, by.yaw, by.roll);
            hold.Right += by.offset;
        }

        /// <summary>A long gun stood up rests its butt on the floor, and is carried a little clear of it on the move.</summary>
        private Vector3 Stood(Vector3 gripAt, float stride)
        {
            if (_hold.Stands <= 0f)
            {
                return gripAt;
            }

            float shorter = WeaponVisual.Musket.BarrelEnd() - ((WeaponVisual)_gear.Weapon).BarrelEnd();
            float height = ButtBelow + shorter * 0.8f + 0.06f * Mathf.Clamp01(stride);
            gripAt.y = Mathf.Lerp(gripAt.y, body.position.y + height, _hold.Stands);
            return gripAt;
        }

        /// <summary>Where the hand doing the loading is, with the gun here, and how it is turned.</summary>
        private HandHold Loading(Vector3 gunAt, Quaternion gun, float side)
        {
            Vector3 muzzle = LoadedMuzzle;
            bool held = false;
            if (Loads)
            {
                held = _load.Short && _load.AtGun > 0.5f;
                _load = ReloadMotion.Frame((ReloadAction)_signal.Step, _actTime / Mathf.Max(_signal.Seconds, 0.02f), muzzle, side);
            }

            HandHold hold = ReloadMotion.Working(_load, gun, body.up, body.right, side);
            _loadGrasp.Step(_load.Thing, _hold.Works < 0.05f ? 1f : _stepTime);
            hold.Thing = _loadGrasp.Thing;
            hold.Fitted = _loadGrasp.Fitted;
            hold.Open = _load.Open;
            Vector3 belt = _hips.Joint.position + body.rotation * new Vector3(side * 0.22f, 0.04f, 0.14f);
            float arc = Mathf.Sin(_load.AtGun * Mathf.PI);
            Vector3 there = gunAt + gun * _load.Hand;
            if (_load.Short)
            {
                belt += body.rotation * new Vector3(0f, 0.09f, 0.06f);
            }

            belt = Vector3.Lerp(belt, gunAt + gun * muzzle + body.rotation * new Vector3(side * 0.12f, -0.27f, -0.1f), _load.Near);
            hold.Place = Vector3.Lerp(belt, there, _load.AtGun) + body.rotation * new Vector3(side * 0.08f, 0f, 0.04f) * arc;
            if (Loads && _broken.Follow((ReloadAction)_signal.Step, _actTime / Mathf.Max(_signal.Seconds, 0.02f), _hold.Works < 0.05f, _stepTime, held && _load.AtGun < 0.5f))
            {
                _brokenFrom = _loadLast;
            }

            float back = _broken.Share;
            if (back > 0f)
            {
                hold.Place = Vector3.Lerp(hold.Place, body.TransformPoint(_brokenFrom.Place), back) + body.rotation * new Vector3(side * 0.5f, -1f, 0f) * _broken.Dip;
                hold.Thumb = Vector3.Slerp(hold.Thumb.normalized, body.rotation * _brokenFrom.Thumb, back);
                hold.Along = Vector3.Lerp(hold.Along, body.rotation * _brokenFrom.Along, back);
            }

            Quaternion fromBody = Quaternion.Inverse(body.rotation);
            _loadLast.Place = body.InverseTransformPoint(hold.Place);
            _loadLast.Thumb = fromBody * hold.Thumb.normalized;
            _loadLast.Along = fromBody * hold.Along;
            return hold;
        }

        private Vector3 LoadedMuzzle
        {
            get
            {
                var weapon = (WeaponVisual)_gear.Weapon;
                return new Vector3(0f, weapon.IsLongGun() ? 0.034f : 0.035f, weapon.BarrelEnd());
            }
        }

        private void ShowTools(Vector3 gunAt, Quaternion gun, in HandHold hold)
        {
            if (flask == null)
            {
                return;
            }

            bool shown = Loads && _hold.Works > 0.3f;
            Show(flask, shown && _load.Prop == ReloadProp.Flask);
            Show(ball, shown && _load.Prop == ReloadProp.Ball && _broken.Share < 0.3f);
            Show(ramrod, shown && _load.RodShown);
            if (!shown)
            {
                return;
            }

            Limb arm = _rightLoads ? _armR : _armL;
            Palm(arm, _rightLoads ? 1f : -1f, out Vector3 palm);
            flask.SetPositionAndRotation(palm, FlaskTurn(arm, _rightLoads ? 1f : -1f, hold.Thumb));
            ball.position = palm;
            ramrod.SetPositionAndRotation(gunAt + gun * _load.Rod, gun);
            ramrod.localScale = new Vector3(1f, 1f, ReloadMotion.RodLength(LoadedMuzzle));
        }

        private static void Show(Transform tool, bool shown)
        {
            if (tool.gameObject.activeSelf != shown)
            {
                tool.gameObject.SetActive(shown);
            }
        }

        // ------------------------------------------------------------------ Throwing and using (0.15.2)

        private string _itemKey = "";
        private int _itemKnown;
        private ItemGrip _itemGrip;
        private ItemUse _itemUse;
        private FigureAct _busyAct;
        private float _busyAt;
        /// <summary>Where the hand last was with it, from the eyes.</summary>
        private HandHold _leftAt;
        /// <summary>How far the left hand has left everything else for this, and the right hand with it.</summary>
        private float _busy;
        private float _busyBoth;
        /// <summary>When it is called away: how far from its place it was then, and how far back it has come.</summary>
        private float _busyFrom;
        private float _busyGone = 1f;
        /// <summary>How far the player's own weapon is brought across to be seen to.</summary>
        private float _busyAcross;

        private float ActAt => _signal.Act == FigureAct.UseItem
            ? UseMotion.At(_itemUse, _actTime / Mathf.Max(_signal.Seconds, 0.02f), _signal.Seconds)
            : _actTime / Mathf.Max(_signal.Seconds, 0.02f);

        private bool Handles => !_down && (_signal.Act == FigureAct.ThrowDraw || _signal.Act == FigureAct.ThrowLoose || _signal.Act == FigureAct.UseItem);

        /// <summary>Where the left hand is to throw or use what it has. False when it has nothing to do with either.</summary>
        private bool Attend(out HandHold hold, in UsePlace place)
        {
            if (Handles)
            {
                _busyAct = _signal.Act;
                _busyAt = Mathf.Clamp01(ActAt);
            }
            else
            {
                // Called away: the hand comes back from wherever it was, and puts away what it still has.
                _busyGone = Mathf.MoveTowards(_busyGone, 1f, _stepTime * (_stillHeld ? 4f : 5f));
                _busy = _busyFrom * (1f - Mathf.SmoothStep(0f, 1f, _busyGone));
                _busyBoth = Mathf.MoveTowards(_busyBoth, 0f, _stepTime * 6f);
                _busyAcross = Mathf.MoveTowards(_busyAcross, 0f, _stepTime * 6f);
            }

            float sure;
            if (_busyAct == FigureAct.UseItem)
            {
                hold = UseMotion.Left(_itemUse, _busyAt, place);
                sure = UseMotion.Sure(_itemUse, _busyAt);
            }
            else
            {
                hold = _busyAct == FigureAct.ThrowLoose ? ThrowMotion.Loose(_itemGrip, IsBomb, _busyAt, out sure) : ThrowMotion.Draw(_itemGrip, IsBomb, _busyAt, out sure);
                hold.Place = place.Eyes + place.Turn * hold.Place;
                hold.Thumb = place.Turn * hold.Thumb;
                hold.Along = place.Turn * hold.Along;
            }

            if (Handles)
            {
                (_leftAt, _leftAt.Place) = (hold, Quaternion.Inverse(place.Turn) * (hold.Place - place.Eyes));
                (_leftAt.Thumb, _leftAt.Along) = (Quaternion.Inverse(place.Turn) * hold.Thumb, Quaternion.Inverse(place.Turn) * hold.Along);
            }
            else
            {
                // From where it was, and not after whatever it was working on: the other arm is off to its weapon.
                (hold, hold.Place) = (_leftAt, place.Eyes + place.Turn * _leftAt.Place);
                (hold.Thumb, hold.Along) = (place.Turn * _leftAt.Thumb, place.Turn * _leftAt.Along);
            }

            if (!Handles && _stillHeld)
            {
                hold.Place += place.Turn * new Vector3(-0.1f, -0.5f, -0.05f) * (1f - _busy);
            }

            if (Handles)
            {
                _busy = _busyFrom = sure;
                _busyGone = 0f;
                _busyBoth = _own && _busyAct == FigureAct.UseItem && UseMotion.TakesBoth(_itemUse) ? UseMotion.ArmSure(_itemUse, _busyAt) : 0f;
                _busyAcross = _own && place.Armed && _busyAct == FigureAct.UseItem && _itemUse == ItemUse.Stroke ? UseMotion.ArmSure(_itemUse, _busyAt) : 0f;
            }

            return _busy > 0f;
        }

        private UsePlace BusyPlace(bool armed)
        {
            Transform weapon = _own ? _held.Held : grip;
            Quaternion turn = _own ? _view.rotation : _handFrame;
            var kind = (WeaponVisual)_gear.Weapon;
            return new UsePlace
            {
                Eyes = _own ? _view.position : _head.Joint.position + turn * new Vector3(0f, 0.08f, 0.03f),
                Turn = turn,
                Elbow = _armR.Lower.position,
                Wrist = _armR.End.position,
                WeaponAt = weapon.position,
                WeaponTurn = weapon.rotation,
                Armed = armed,
                Across = _own,
                Gun = kind == WeaponVisual.Pistol || kind == WeaponVisual.Musket || kind == WeaponVisual.Blunderbuss,
                Short = kind == WeaponVisual.Pistol || kind == WeaponVisual.Dagger,
            };
        }

        /// <summary>Gets out what is being thrown or used, by its number in the catalogue, once the hand has been down for it.</summary>
        private void TakeItem()
        {
            DressingCatalogue catalogue = DressingCatalogue.Active;
            if (Handles && _signal.Item != 0 && _signal.Item != _itemKnown && catalogue != null)
            {
                _itemKnown = _signal.Item;
                _itemKey = catalogue.KeyOf(_itemKnown) ?? "";
                _itemGrip = HeldItems.GripOf(_itemKey);
                _itemUse = HeldItems.UseOf(_itemKey);
                FindGrips();
            }

            bool inHand = Handles && (_signal.Act == FigureAct.UseItem ? UseMotion.InHand(_itemUse, ActAt) : _signal.Act == FigureAct.ThrowDraw && ActAt > ThrowMotion.Taken);
            // Called away with it still in the hand, it goes back down out of sight before it is gone.
            _stillHeld = !Handles && !_down && _item != null && _busy > 0.12f;
            int item = inHand ? _signal.Item : _stillHeld ? _itemShown : 0;
            if (item == _itemShown)
            {
                return;
            }

            _itemShown = item;
            if (!DropEmpty())
            {
                Remove(_item);
            }

            _item = null;
            if (item == 0 || catalogue == null)
            {
                return;
            }

            var held = new GameObject("Held");
            held.transform.SetParent(body, false);
            string shape = catalogue.Find(HeldItems.ShapeOf(_itemKey)) != null ? HeldItems.ShapeOf(_itemKey) : _itemKey;
            if (!ItemModel.Put(held, shape, HeldItems.Ahead(_itemKey), out Vector3 size))
            {
                Remove(held);
                return;
            }

            _item = held;
            // One that was never fitted lies against the palm, made small enough to be held.
            float scale = _gripItem != null ? _gripItem.size : Mathf.Min(1f, 0.08f / Mathf.Min(size.x, size.y));
            held.transform.localScale = Vector3.one * scale;
            _itemOut = Mathf.Max(0f, Mathf.Min(size.x, size.y) * 0.5f * scale - 0.018f);
            foreach (Transform part in held.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = gameObject.layer;
            }

            MakeReady();
        }

        private static void Remove(GameObject thing)
        {
            if (thing == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(thing);
            }
            else
            {
                DestroyImmediate(thing);
            }
        }

        /// <summary>Puts it in the left hand just as the fingers were fitted to it.</summary>
        private void PlaceItem()
        {
            if (_item == null)
            {
                return;
            }

            Quaternion hand = HandTurn(_armL, -1f);
            Vector3 at = _gripItem != null ? _gripItem.at : new Vector3(0f, -_itemOut, 0f);
            Vector3 turn = _gripItem != null ? _gripItem.turn : Vector3.zero;
            _item.transform.SetPositionAndRotation(
                _armL.End.position + hand * (new Vector3(0f, -0.028f, 0.085f) + at),
                Quaternion.LookRotation(hand * Vector3.right, hand * Vector3.up) * Quaternion.Euler(turn));
        }

        /// <summary>How the flask is turned in a hand: its spout the way the thumb is meant to point, its flat side to the palm.</summary>
        private Quaternion FlaskTurn(Limb arm, float side, Vector3 spout)
        {
            // Its shape stands spout up, front to the back of the hand.
            return Quaternion.LookRotation(spout, HandTurn(arm, side) * Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.up, Vector3.back));
        }

        /// <summary>What is held in the left hand to throw or use, and what tool is out, for tests.</summary>
        public GameObject HeldItem => _item;

        public ReloadFrame LoadFrame => _load;

        public bool ToolOut(out Transform tool)
        {
            tool = flask != null && flask.gameObject.activeSelf ? flask : ramrod != null && ramrod.gameObject.activeSelf ? ramrod : null;
            return tool != null;
        }
    }
}
