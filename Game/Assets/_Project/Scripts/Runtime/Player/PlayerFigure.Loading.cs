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

        /// <summary>Where the palm is on a gun's grip, from the gun's own middle: see the player's own hands.</summary>
        private static readonly Vector3 GunPalm = new Vector3(0f, -0.025f, -0.02f);

        [SerializeField, Optional] private Transform flask;
        [SerializeField, Optional] private Transform ramrod;
        [SerializeField, Optional] private Transform ball;

        private ReloadFrame _load;
        private bool _rightLoads;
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
            if (Loads)
            {
                _load = ReloadMotion.Frame((ReloadAction)_signal.Step, _actTime / Mathf.Max(_signal.Seconds, 0.02f), muzzle, side);
            }

            HandHold hold = ReloadMotion.Working(_load, gun, body.up, body.right, side);
            Vector3 belt = _hips.Joint.position + body.rotation * new Vector3(side * 0.22f, 0.04f, 0.14f);
            float arc = Mathf.Sin(_load.AtGun * Mathf.PI);
            hold.Place = Vector3.Lerp(belt, gunAt + gun * _load.Hand, _load.AtGun) + body.rotation * new Vector3(side * 0.08f, 0f, 0.04f) * arc;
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
            Show(ball, shown && _load.Prop == ReloadProp.Ball);
            Show(ramrod, shown && _load.RodShown);
            if (!shown)
            {
                return;
            }

            Limb arm = _rightLoads ? _armR : _armL;
            Palm(arm, _rightLoads ? 1f : -1f, out Vector3 palm);
            flask.SetPositionAndRotation(palm, Quaternion.FromToRotation(Vector3.up, hold.Thumb));
            ball.position = palm + gun * (Vector3.back * 0.03f);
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

        /// <summary>Puts what is being thrown or used in the left hand, by its number in the catalogue. Lying along the thumb, against the palm.</summary>
        private void HoldItem()
        {
            // A player's own hands are only seen to throw.
            bool holding = !_down && (_signal.Act == FigureAct.ThrowDraw || (_signal.Act == FigureAct.UseItem && !_own));
            int item = holding ? _signal.Item : 0;
            if (item != _itemShown)
            {
                _itemShown = item;
                if (_item != null)
                {
                    if (Application.isPlaying)
                    {
                        Destroy(_item);
                    }
                    else
                    {
                        DestroyImmediate(_item);
                    }

                    _item = null;
                }

                string key = DressingCatalogue.Active != null ? DressingCatalogue.Active.KeyOf(item) : null;
                if (key != null)
                {
                    var held = new GameObject("Held");
                    held.transform.SetParent(body, false);
                    if (ItemModel.Put(held, key, ItemModel.Held, out Vector3 size))
                    {
                        _item = held;
                        // Bigger things are held against the palm, not through it. Small stores are drawn larger on the ground than in the hand.
                        float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                        float scale = Mathf.Min(1f, 0.11f / Mathf.Min(size.x, size.y));
                        if (_signal.Act == FigureAct.UseItem)
                        {
                            scale = Mathf.Min(scale, 0.2f / longest);
                        }

                        held.transform.localScale = Vector3.one * scale;
                        _itemOut = Mathf.Max(0f, Mathf.Min(size.x, size.y) * 0.5f * scale - 0.018f);
                        foreach (Transform part in held.GetComponentsInChildren<Transform>(true))
                        {
                            part.gameObject.layer = gameObject.layer;
                        }
                    }
                    else if (Application.isPlaying)
                    {
                        Destroy(held);
                    }
                    else
                    {
                        DestroyImmediate(held);
                    }
                }
            }

            if (_item == null)
            {
                return;
            }

            Palm(_armL, -1f, out Vector3 palm);
            Quaternion hand = _armL.End.rotation * Quaternion.Inverse(_armL.EndRotationInBody) * Quaternion.LookRotation(Vector3.left, Vector3.up);
            Vector3 fingers = hand * Vector3.forward, back = hand * Vector3.up;
            _item.transform.SetPositionAndRotation(palm - back * _itemOut, Quaternion.LookRotation(Vector3.Cross(back, fingers), back));
            if (_itemOut > 0.01f)
            {
                Curl(_fingersL, 0.5f, false);
            }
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
