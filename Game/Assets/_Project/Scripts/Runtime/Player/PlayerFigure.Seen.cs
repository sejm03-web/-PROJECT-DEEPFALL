using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// How a friend is seen to drink, bind a wound or throw a bomb. The hand does as in the player's own view; here the rest of
    /// the body takes part: the eyes go to the work, the head tips back to drink, and the wounded arm is brought up to be seen to.
    /// Nothing here touches what the player sees of themselves.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>Between the lips, from the head's joint, as the faces are made (see ArtSource/faces.py).</summary>
        private static readonly Vector3 Mouth = new Vector3(0f, 0.018f, 0.084f);

        /// <summary>Where the bottle's lip is from the hand's place, as the hand is turned.</summary>
        private Vector3 _lipFrom;
        private bool _lipKnown;
        /// <summary>How far the eyes are on what the hands do, and how far they are closed for it, 0 to 1.</summary>
        private float _minds;
        private float _savours;

        private static float Swell(float t, float from, float full, float leave, float gone) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, full, t)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(leave, gone, t)));

        /// <summary>The body behind the hand, <paramref name="t"/> (0 to 1) of the way through.</summary>
        private void Partake(ref Hold hold, FigureAct act, float t)
        {
            (_minds, _savours) = (0f, 0f);
            if (act == FigureAct.UseItem && _itemUse == ItemUse.Drink)
            {
                Sip(ref hold, t);
            }
            else if (act == FigureAct.UseItem && (_itemUse == ItemUse.Wind || _itemUse == ItemUse.Staunch))
            {
                Dress(ref hold, t);
            }
            else if (IsBomb && ThrowMotion.IsDrawn && act == FigureAct.ThrowDraw)
            {
                // Down to the fuse until it has caught, then where it is to go. The free arm comes up ahead for balance.
                float back = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ThrowMotion.LitAt, 1f, t));
                _minds = Swell(t, 0.02f, 0.22f, ThrowMotion.LitAt + 0.05f, 0.75f);
                hold.Nod = 15f * _minds;
                hold.Look = -16f * _minds;
                hold.Lean = 5f * _minds - 10f * back;
                hold.Ahead = -0.05f * back;
                hold.Sink = 0.03f * back;
                hold.Brace = -0.8f;
                Carry(ref hold, new Vector3(-0.04f, 0.09f, 0.1f) * back, -10f * back);
            }
            else if (IsBomb && ThrowMotion.IsDrawn && act == FigureAct.ThrowLoose)
            {
                float after = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, t));
                hold.Lean = 17f * after;
                hold.Ahead = 0.1f * after;
                hold.Sink = 0.04f * after;
                hold.Brace = -0.8f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, t)));
                Carry(ref hold, new Vector3(0.05f, -0.03f, -0.13f) * after, 14f * after);
            }
        }

        private void Sip(ref Hold hold, float t)
        {
            float cork = UseMotion.CorkAt, drunk = UseMotion.DrunkAt;
            float looks = Swell(t, 0.03f, 0.18f, cork + 0.03f, cork + 0.12f), tips = Tips(t);
            float after = Swell(t, drunk + 0.03f, drunk + 0.1f, drunk + 0.14f, 1f);
            // Further back with each swallow, as the bottle empties.
            float back = Mathf.Lerp(17f, 27f, Mathf.InverseLerp(cork + 0.2f, drunk, t));
            // Someone already looking up has less far to go.
            back *= Mathf.InverseLerp(-70f, -25f, _pitch);
            hold.Nod = 17f * looks - back * tips + 9f * after;
            hold.Look = -20f * looks - 12f * after;
            hold.Lean = 5f * looks - 7f * tips + 3f * after;
            hold.Twist += -8f * looks - 3f * tips;
            hold.Ahead = 0.02f * tips;
            hold.Sink = 0.012f * looks;
            // The weapon is let down meanwhile.
            float down = Swell(t, 0.03f, 0.28f, drunk + 0.05f, 1f);
            Carry(ref hold, new Vector3(0.02f, -0.05f, -0.03f) * down, 26f * down);
            (_minds, _savours) = (Mathf.Max(looks, after), tips);
        }

        /// <summary>How far the head is back and the bottle at the lips.</summary>
        private static float Tips(float t) => Swell(t, UseMotion.CorkAt + 0.07f, UseMotion.CorkAt + 0.19f, UseMotion.DrunkAt + 0.012f, UseMotion.DrunkAt + 0.1f);

        private void Dress(ref Hold hold, float t)
        {
            float arm = Swell(t, 0f, UseMotion.ArmThere, 0.8f, 1f);
            var weapon = (WeaponVisual)_gear.Weapon;
            bool two = hold.LeftGrips > 0f;
            // Held well out from the chest, or the other hand could not go round it.
            Vector3 raised = weapon.IsLongGun() ? new Vector3(0.1f, -0.24f, 0.34f) : new Vector3(-0.01f, -0.12f, 0.43f);
            hold.Right = Vector3.Lerp(hold.Right, raised, arm);
            if (!two)
            {
                // Point up and out of the way of the hand that works.
                hold.Point = Vector3.Lerp(hold.Point, new Vector3(-66f, -18f, 0f), arm);
            }

            hold.RightHangs *= 1f - arm;
            hold.RightFist = Mathf.Lerp(hold.RightFist, 0.75f, arm);
            hold.Nod = 25f * arm;
            hold.Look = 8f * arm;
            hold.Lean = 9f * arm;
            hold.Twist += 5f * arm + 1.4f * UseMotion.Trunk(_itemUse, t);
            hold.Sink = 0.02f * arm;
            _minds = arm;
        }

        /// <summary>Moves a weapon held in one hand, and lets its point down.</summary>
        private static void Carry(ref Hold hold, Vector3 by, float down)
        {
            if (hold.LeftGrips > 0f || hold.RightHangs > 0f)
            {
                return;
            }

            hold.Right += by;
            hold.Point.x += down;
        }

        /// <summary>The elbow is lifted to lay a palm on the other arm, or the wrist would have to turn too far.</summary>
        private float Reaching => _busyAct == FigureAct.UseItem && (_itemUse == ItemUse.Wind || _itemUse == ItemUse.Staunch) ? Swell(_busyAt, 0.12f, 0.27f, 0.74f, 0.9f) * _busy : 0f;

        /// <summary>The hand goes down to the belt itself for the thing, and a bottle's neck comes to the mouth.</summary>
        private void Meet(ref HandHold busy, Quaternion frame)
        {
            if (_own)
            {
                return;
            }

            if (_busyAct != FigureAct.UseItem && IsBomb && ThrowMotion.IsDrawn)
            {
                // Friends see the arm drawn right back, and there the palm faces ahead with the thumb to the head: held as it is
                // in the player's own view, the forearm would have to turn further than one can.
                bool loose = _busyAct == FigureAct.ThrowLoose;
                float back = loose ? 1f - Mathf.SmoothStep(0f, 1f, _busyAt / 0.2f) : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ThrowMotion.LitAt, 0.9f, _busyAt));
                busy.Thumb = Vector3.Slerp(busy.Thumb.normalized, frame * new Vector3(0.74f, 0.5f, -0.45f).normalized, back);
                busy.Along = Vector3.Lerp(busy.Along, frame * new Vector3(0.05f, 1.6f, 0.45f), back);
                // Coming down across the body the hand hangs from the wrist, its thumb up rather than along the arm.
                float down = loose ? Swell(_busyAt, 0.22f, 0.42f, 0.9f, 1f) : 0f;
                busy.Thumb = Vector3.Slerp(busy.Thumb, frame * new Vector3(0.4f, 0.75f, -0.53f).normalized, 0.85f * down);
                busy.Along *= 1f - 0.65f * down;
            }

            float taken = _busyAct == FigureAct.ThrowDraw ? ThrowMotion.Taken : 0.1f;
            if (_busyAct != FigureAct.ThrowLoose)
            {
                busy.Place += frame * new Vector3(0.03f, -0.07f, -0.13f) * Swell(_busyAt, 0f, taken * 0.8f, taken * 1.1f, taken * 1.1f + 0.16f);
            }

            if (_busyAct == FigureAct.UseItem && _itemUse == ItemUse.Drink)
            {
                // Uncorked nearer the chest than it is in the player's own view, where it has to be seen past the nose.
                float near = Swell(_busyAt, 0.1f, 0.24f, UseMotion.CorkAt + 0.06f, UseMotion.CorkAt + 0.2f);
                busy.Place += frame * new Vector3(0.05f, -0.03f, -0.1f) * near;
                busy.Along *= 1f - 0.4f * near;
            }

            float tips = Handles && _busyAct == FigureAct.UseItem && _itemUse == ItemUse.Drink && _lipKnown ? Tips(_busyAt) : 0f;
            if (tips > 0f)
            {
                Quaternion back = Quaternion.AngleAxis((_hold.Nod - 6f) * tips, frame * Vector3.right);
                (busy.Thumb, busy.Along) = (back * busy.Thumb, back * busy.Along);
                Vector3 mouth = _head.Joint.position + _head.Joint.rotation * Quaternion.Inverse(_head.Rest) * Mouth;
                busy.Place = Vector3.Lerp(busy.Place, mouth - Quaternion.LookRotation(busy.Thumb, busy.Along) * _lipFrom, tips);
            }
        }

        /// <summary>Remembers where the bottle's lip came to, now that the hand has it.</summary>
        private void FindLip(in HandHold hand)
        {
            Transform shape = ItemShape;
            _lipKnown = !_own && Handles && _bottle != null && shape != null;
            if (_lipKnown)
            {
                PlaceItem();
                _lipFrom = Quaternion.Inverse(Quaternion.LookRotation(hand.Thumb, hand.Along)) * (shape.TransformPoint(Vector3.up * _bottle.Lip) - hand.Place);
            }
        }
    }
}
