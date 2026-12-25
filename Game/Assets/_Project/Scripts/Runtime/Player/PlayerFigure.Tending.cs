using System.Collections.Generic;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>What becomes of the things in the left hand: a cork is thumbed off, a bottle emptied, a fuse lit, linen wound on.</summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>A bandage stays on the arm this long, and then goes with the next change of weapon.</summary>
        private const float WrapStays = 45f;

        private CorkedBottle _bottle;
        private Transform _cork;
        private bool _drunk;
        private FuseSparks _fuse;
        private LinenWrap _wrap;
        private float _wrapAge;
        private bool _measured;
        /// <summary>What is worn, and how much of it has been measured for the linen to lie on.</summary>
        private List<SkinnedMeshRenderer> _worn;
        private int _wornDone;
        private readonly float[] _girth = new float[LinenWrap.Ways * LinenWrap.Slices];
        private Vector3 _itemWas;
        private Vector3 _itemGoing;
        private bool _stillHeld;

        private Transform ItemShape => _item != null && _item.transform.childCount > 0 ? _item.transform.GetChild(0) : null;

        private bool IsBomb => HeldItems.IsBomb(_itemKey);

        /// <summary>How far the trunk is turned behind the left hand's work.</summary>
        private float LeftTrunk => _busy * (_busyAct == FigureAct.UseItem ? UseMotion.Trunk(_itemUse, _busyAt) : ThrowMotion.Trunk(IsBomb, _busyAct == FigureAct.ThrowLoose, _busyAt));

        /// <summary>The left hand, and the shape in it. Null when there is nothing there to be seen.</summary>
        public Transform LeftHolds(out Transform shape)
        {
            shape = ItemShape;
            return Shown && shape != null ? _armL.End : null;
        }

        /// <summary>A thing newly in the hand: its cork put in, or its fuse dead.</summary>
        private void MakeReady()
        {
            Transform shape = ItemShape;
            (_bottle, _cork, _drunk, _fuse, _itemGoing, _measured, _worn) = (null, null, false, null, Vector3.zero, false, null);
            if (shape == null)
            {
                return;
            }

            if (_signal.Act == FigureAct.ThrowDraw)
            {
                _fuse = IsBomb ? FuseSparks.On(shape.gameObject) : null;
                return;
            }

            _bottle = _itemUse == ItemUse.Drink ? CorkedBottle.Of(_itemKey) : null;
            if (_bottle == null || UseMotion.CorkAt > 1f)
            {
                _bottle = null;
                return;
            }

            _cork = new GameObject("Cork") { layer = gameObject.layer }.transform;
            _cork.SetParent(shape, false);
            _cork.gameObject.AddComponent<MeshFilter>().sharedMesh = _bottle.Cork;
            _cork.gameObject.AddComponent<MeshRenderer>().sharedMaterial = shape.GetComponent<MeshRenderer>().sharedMaterial;
        }

        /// <summary>The thumb goes to the near side of the cork, under its edge, and follows it out.</summary>
        private void ThumbToCork(ref HandHold hold)
        {
            float share = Handles && _signal.Act == FigureAct.UseItem && _bottle != null ? UseMotion.ThumbOut(_itemUse, _busyAt) * _busy : 0f;
            Transform shape = ItemShape;
            if (share <= 0f || shape == null)
            {
                return;
            }

            // The item goes where the hand has just been put, so the thumb finds it there.
            PlaceItem();
            Transform root = null;
            foreach (Bone bone in _fingersL)
            {
                root = bone.Thumb && bone.Part == 0 ? bone.Joint : root;
            }

            if (root == null)
            {
                return;
            }

            float gone = Mathf.InverseLerp(UseMotion.CorkAt, UseMotion.CorkAt + 0.07f / UseMotion.DrinkTime, _busyAt);
            float up = Mathf.Lerp(_bottle.Lip, _bottle.Top, 0.45f) + 0.006f * UseMotion.CorkLoose(_busyAt) + 0.016f * gone;
            Vector3 near = shape.InverseTransformPoint(root.position);
            near.y = 0f;
            hold.ThumbAt = shape.TransformPoint(near.normalized * (_bottle.Radius * (0.95f - 1.4f * gone)) + Vector3.up * up);
            hold.ThumbOut = share;
        }

        /// <summary>Once the hand and what is in it are placed.</summary>
        private void Tend()
        {
            if (_wrap != null)
            {
                TendWrap();
            }

            Transform shape = ItemShape;
            if (shape == null)
            {
                return;
            }

            if (_stepTime > 0.0001f)
            {
                _itemGoing = Vector3.Lerp(_itemGoing, (_item.transform.position - _itemWas) / _stepTime, 0.6f);
            }

            _itemWas = _item.transform.position;
            if (_fuse != null && _signal.Act == FigureAct.ThrowDraw && Handles && _busyAt >= ThrowMotion.LitAt)
            {
                _fuse.Light();
            }

            if (!Handles || _signal.Act != FigureAct.UseItem)
            {
                return;
            }

            if (_cork != null)
            {
                _cork.localPosition = new Vector3(0f, 0.006f * UseMotion.CorkLoose(_busyAt), 0f);
                if (_busyAt >= UseMotion.CorkAt)
                {
                    PopCork(shape);
                }
            }

            if (_bottle != null && !_drunk && _busyAt >= UseMotion.DrunkAt)
            {
                _drunk = true;
                shape.GetComponent<MeshFilter>().sharedMesh = _bottle.Empty;
            }

            if (_itemUse == ItemUse.Wind && !_measured && _busyAt >= UseMotion.ArmThere && Application.isPlaying)
            {
                // The arm is held out by now, and the other hand hasn't come to it yet.
                if (_worn == null)
                {
                    (_worn, _wornDone) = (LinenWrap.Near(body, _armR.Lower, _armR.End.position), 0);
                }

                _measured = LinenWrap.Measure(_girth, _armR.Lower, _armR.End.position, _worn, ref _wornDone, UseMotion.Round(_busyAt) > 0f);
                _worn = _measured ? null : _worn;
            }

            if (_itemUse == ItemUse.Wind && _measured && _wrap == null && UseMotion.Round(_busyAt) > 0f)
            {
                _wrap = new LinenWrap(_armR.Lower, shape.GetComponent<MeshRenderer>(), shape.GetComponent<MeshFilter>().sharedMesh, gameObject.layer, _girth);
                TendWrap();
            }
        }

        private void PopCork(Transform shape)
        {
            GameObject cork = _cork.gameObject;
            _cork = null;
            if (!Application.isPlaying)
            {
                Remove(cork);
                return;
            }

            Quaternion turn = _own ? _view.rotation : _handFrame;
            FallingThing.Let(cork, _itemGoing * 0.5f + shape.up * 1.5f + turn * new Vector3(0.75f, 0.35f, 0.5f), Random.onUnitSphere, 900f, 0.008f);
        }

        /// <summary>Lets go of an empty bottle, which falls. False for anything still wanted.</summary>
        private bool DropEmpty()
        {
            if (!_drunk || _item == null || !Application.isPlaying)
            {
                return false;
            }

            Quaternion turn = _own ? _view.rotation : _handFrame;
            FallingThing.Let(_item, Vector3.ClampMagnitude(_itemGoing, 1.6f) + turn * new Vector3(-0.35f, 0.1f, 0.25f), turn * new Vector3(0.4f, 0.2f, 1f), 260f, 0.03f, Deepfall.Audio.Sound.PotionLands);
            _item = null;
            return true;
        }

        private void TendWrap()
        {
            _wrapAge += _stepTime;
            bool winding = Handles && _signal.Act == FigureAct.UseItem && _itemUse == ItemUse.Wind;
            if (_wrap.Gone || (winding && UseMotion.Round(_busyAt) <= 0f) || (!winding && (_wrapAge > WrapStays && _signal.Act == FigureAct.Draw)))
            {
                RemoveWrap();
                return;
            }

            if (!winding)
            {
                if (_wrapAge < 0f)
                {
                    // Called away half done: it comes undone.
                    RemoveWrap();
                }

                return;
            }

            // Below nothing until it has been tucked in.
            _wrapAge = UseMotion.IsTucked(_busyAt) ? 0f : -100f;
            UseMotion.Forearm(BusyPlace(_gear.Weapon != (byte)WeaponVisual.Fists), out Vector3 along, out Vector3 off, out Vector3 over);
            Vector3? roll = UseMotion.IsTucked(_busyAt) || _item == null ? null : _item.transform.position;
            _wrap.Lay(_armR.End.position, along, off, over, UseMotion.Round(_busyAt), roll);
        }

        private void RemoveWrap()
        {
            _wrap.Remove();
            _wrap = null;
        }
    }
}
