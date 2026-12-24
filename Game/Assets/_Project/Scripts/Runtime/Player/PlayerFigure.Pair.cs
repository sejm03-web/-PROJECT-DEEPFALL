using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>A pistol in each hand, as others see it (0.8.13).</summary>
    public sealed partial class PlayerFigure
    {
        [Tooltip("Holds the second pistol of a pair; moved with the left hand.")]
        [SerializeField, Optional] private Transform gripLeft;
        [SerializeField, Optional] private GameObject leftPistol;

        public void GiveSecondPistol(Transform gripLeft, GameObject leftPistol)
        {
            this.gripLeft = gripLeft;
            this.leftPistol = leftPistol;
        }

        private bool Paired => _gear.Pair != 0 && leftPistol != null && _gear.Weapon == (byte)WeaponVisual.Pistol;

        /// <summary>The left hand has its pistol in it, rather than doing something else.</summary>
        private bool LeftArmed => Paired && !_stowed && !_down && HoldsPair(_signal.Act) && _signal.Act != FigureAct.Reload;

        /// <summary>The right pistol is out of the way while the left is loaded.</summary>
        private bool RightPutUp => Paired && _signal.Act == FigureAct.ReloadLeft;

        /// <summary>Whether two pistols are about what the player is doing. Anything else is done as with one.</summary>
        private static bool HoldsPair(FigureAct act) =>
            act == FigureAct.None || act == FigureAct.Fire || act == FigureAct.FireLeft || act == FigureAct.Reload || act == FigureAct.ReloadLeft;

        /// <summary>Shows each pistol only while its hand holds it.</summary>
        private void ArmLeft()
        {
            if (leftPistol == null)
            {
                return;
            }

            bool shown = LeftArmed;
            if (leftPistol.activeSelf != shown)
            {
                leftPistol.SetActive(shown);
            }

            if (Paired)
            {
                GameObject right = weapons[(int)WeaponVisual.Pistol];
                bool held = !_stowed && !RightPutUp;
                if (right.activeSelf != held)
                {
                    right.SetActive(held);
                }
            }
        }

        private static Vector3 Across(Vector3 at) => new Vector3(-at.x, at.y, at.z);

        private static Vector3 Turned(Vector3 point) => new Vector3(point.x, -point.y, -point.z);

        private static Hold PairHold(FigureAct act, float time, ReloadAction step)
        {
            Hold hold = Idle(WeaponVisual.Pistol);
            hold.LeftHangs = 0f;
            hold.LeftFist = 1f;
            switch (act)
            {
                case FigureAct.Reload:
                    Load(ref hold, WeaponVisual.Pistol, step);
                    return hold;
                case FigureAct.ReloadLeft:
                    Load(ref hold, WeaponVisual.Pistol, step);
                    (hold.Left, hold.Right) = (Across(hold.Right), Across(hold.Left));
                    hold.LeftPoint = Turned(hold.Point);
                    hold.RightFist = 0.9f;
                    return hold;
                case FigureAct.Fire:
                case FigureAct.FireLeft:
                    Level(ref hold, WeaponVisual.Pistol);
                    hold.Twist = 0f;
                    hold.Right = new Vector3(0.17f, 0.04f, 0.5f);
                    hold.Left = Across(hold.Right);
                    hold.LeftPoint = Vector3.zero;
                    float climb = RecoilMotion.Climb(time, false) * 1.3f;
                    Vector3 jump = RecoilMotion.Hand(time, false);
                    if (act == FigureAct.Fire)
                    {
                        hold.Point.x -= climb;
                        hold.Right += jump;
                    }
                    else
                    {
                        hold.LeftPoint.x -= climb;
                        hold.Left += jump;
                    }

                    hold.Lean -= RecoilMotion.Trunk(time, false);
                    return hold;
                default:
                    hold.Left = Across(hold.Right);
                    hold.LeftPoint = Turned(hold.Point);
                    return hold;
            }
        }

        /// <summary>Where the second pistol is and whether it shows, for tests.</summary>
        public bool SecondPistol(out Vector3 at)
        {
            at = gripLeft != null ? gripLeft.position : Vector3.zero;
            return leftPistol != null && leftPistol.activeSelf;
        }
    }
}
