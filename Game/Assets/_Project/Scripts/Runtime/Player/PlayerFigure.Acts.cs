using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The pose for each act with each weapon. Drawn larger than life, so a friend across a dark room can tell a
    /// wind-up from a block at a glance.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        private static bool TwoHanded(WeaponVisual weapon) =>
            weapon == WeaponVisual.Club || weapon == WeaponVisual.Hammer || weapon.IsLongGun();

        /// <summary>How far along the weapon the left hand holds.</summary>
        private static float SupportAt(WeaponVisual weapon)
        {
            switch (weapon)
            {
                case WeaponVisual.Musket:
                    return 0.4f;
                case WeaponVisual.Blunderbuss:
                    return 0.3f;
                case WeaponVisual.Hammer:
                    return 0.32f;
                default:
                    return 0.16f;
            }
        }

        private static Hold Idle(WeaponVisual weapon)
        {
            var hold = new Hold { LeftHangs = 1f, LeftFist = 0.25f, RightFist = 1f, LeftThumb = Vector3.forward, Left = new Vector3(-0.24f, -0.4f, 0.2f) };
            switch (weapon)
            {
                case WeaponVisual.Club:
                case WeaponVisual.Hammer:
                    hold.Right = new Vector3(0.15f, -0.44f, 0.24f);
                    hold.Point = new Vector3(-58f, -42f, 0f);
                    hold.LeftHangs = 0f;
                    hold.LeftGrips = 1f;
                    break;
                case WeaponVisual.Musket:
                case WeaponVisual.Blunderbuss:
                    hold.Right = new Vector3(0.18f, -0.42f, 0.16f);
                    hold.Point = new Vector3(-42f, -48f, 0f);
                    hold.LeftHangs = 0f;
                    hold.LeftGrips = 1f;
                    break;
                case WeaponVisual.Pistol:
                    hold.Right = new Vector3(0.24f, -0.4f, 0.24f);
                    hold.Point = new Vector3(18f, -6f, 0f);
                    break;
                case WeaponVisual.Dagger:
                case WeaponVisual.Cutlass:
                    hold.Right = new Vector3(0.27f, -0.42f, 0.22f);
                    hold.Point = new Vector3(-32f, -12f, 0f);
                    break;
                default:
                    hold.RightHangs = 1f;
                    hold.Right = new Vector3(0.24f, -0.4f, 0.2f);
                    break;
            }

            return hold;
        }

        /// <summary>The rest of a run of quick attacks: back from the left, down from the shoulder, in from the right, or the left fist.</summary>
        private static void Slash(ref Hold hold, SwingKind swing, bool struck, bool two)
        {
            Ready(ref hold, two);
            hold.Lean = struck ? 14f : -3f;
            hold.Ahead = struck ? 0.1f : 0f;
            switch (swing)
            {
                case SwingKind.FromLeft:
                    hold.Twist = struck ? 30f : -34f;
                    hold.Right = struck ? (two ? new Vector3(0.26f, -0.12f, 0.36f) : new Vector3(0.4f, -0.1f, 0.38f)) : two ? new Vector3(-0.06f, -0.04f, 0.3f) : new Vector3(-0.16f, -0.02f, 0.3f);
                    hold.Point = struck ? new Vector3(2f, 62f, 0f) : new Vector3(-18f, -104f, 0f);
                    break;
                case SwingKind.Down:
                    hold.Twist = struck ? -18f : 20f;
                    hold.Lean = struck ? 24f : -9f;
                    hold.Right = struck ? new Vector3(-0.02f, -0.34f, 0.44f) : two ? new Vector3(0.14f, 0.22f, 0.08f) : new Vector3(0.26f, 0.3f, 0f);
                    hold.Point = struck ? new Vector3(34f, -24f, 0f) : new Vector3(-128f, 22f, 0f);
                    break;
                case SwingKind.OffHand:
                    hold.Twist = struck ? 28f : -22f;
                    hold.Left = struck ? new Vector3(-0.05f, 0f, 0.56f) : new Vector3(-0.28f, -0.12f, 0.04f);
                    hold.LeftHangs = 0f;
                    hold.LeftFist = 1f;
                    hold.RightHangs = 0f;
                    hold.Right = new Vector3(0.16f, -0.02f, 0.24f);
                    break;
                default:
                    hold.Twist = struck ? -30f : 32f;
                    hold.Right = struck ? new Vector3(-0.1f, -0.1f, 0.48f) : new Vector3(0.4f, 0f, 0.1f);
                    hold.Point = struck ? new Vector3(4f, -58f, 0f) : new Vector3(-10f, 78f, 0f);
                    break;
            }
        }

        /// <summary>The pose an act is heading for, <paramref name="time"/> seconds in.</summary>
        public static Hold Target(FigureAct act, WeaponVisual weapon, float time, bool down, SwingKind swing = SwingKind.Usual)
        {
            Hold hold = Idle(weapon);
            if (down)
            {
                return hold;
            }

            if (swing != SwingKind.Usual && (act == FigureAct.LightWindUp || act == FigureAct.LightStrike))
            {
                Slash(ref hold, swing, act == FigureAct.LightStrike, TwoHanded(weapon));
                return hold;
            }

            bool two = TwoHanded(weapon);
            bool fists = weapon == WeaponVisual.Fists;
            bool stab = weapon == WeaponVisual.Dagger || fists;
            switch (act)
            {
                case FigureAct.LightWindUp:
                    Ready(ref hold, two);
                    hold.Twist = 30f;
                    hold.Lean = -3f;
                    hold.Right = stab ? new Vector3(0.3f, -0.12f, 0.02f) : two ? new Vector3(0.24f, 0.03f, 0.1f) : new Vector3(0.36f, 0.12f, 0f);
                    hold.Point = stab ? new Vector3(-6f, -8f, 0f) : two ? new Vector3(-104f, 40f, 0f) : new Vector3(-112f, 28f, 0f);
                    break;
                case FigureAct.LightStrike:
                    Ready(ref hold, two);
                    hold.Twist = -30f;
                    hold.Lean = 14f;
                    hold.Ahead = 0.1f;
                    hold.Right = stab ? new Vector3(0.06f, 0f, 0.56f) : two ? new Vector3(-0.08f, -0.24f, 0.42f) : new Vector3(-0.12f, -0.22f, 0.46f);
                    hold.Point = stab ? new Vector3(0f, -4f, 0f) : new Vector3(14f, -62f, 0f);
                    break;
                case FigureAct.HeavyWindUp:
                    Ready(ref hold, two);
                    hold.Twist = 16f;
                    hold.Lean = -14f;
                    hold.Right = stab ? new Vector3(0.3f, 0.26f, -0.02f) : two ? new Vector3(0.05f, 0.27f, 0.08f) : new Vector3(0.16f, 0.36f, -0.02f);
                    hold.Point = stab ? new Vector3(-20f, -6f, 0f) : new Vector3(-150f, 4f, 0f);
                    break;
                case FigureAct.HeavyStrike:
                    Ready(ref hold, two);
                    hold.Twist = -14f;
                    hold.Lean = 30f;
                    hold.Sink = 0.12f;
                    hold.Ahead = 0.16f;
                    hold.Right = stab ? new Vector3(0.04f, -0.2f, 0.52f) : new Vector3(0.02f, -0.36f, 0.46f);
                    hold.Point = stab ? new Vector3(38f, -4f, 0f) : new Vector3(38f, -6f, 0f);
                    break;
                case FigureAct.LightRecover:
                case FigureAct.HeavyRecover:
                    hold.Brace = 0.5f;
                    break;
                case FigureAct.Block:
                    Ready(ref hold, two);
                    hold.Lean = -3f;
                    hold.Sink = 0.07f;
                    hold.Right = two ? new Vector3(0.24f, 0f, 0.38f) : fists ? new Vector3(0.12f, 0.06f, 0.3f) : new Vector3(0.2f, -0.04f, 0.4f);
                    hold.Point = two ? new Vector3(-14f, -82f, 0f) : new Vector3(-38f, -62f, 0f);
                    hold.Left = new Vector3(-0.12f, 0.02f, 0.3f);
                    hold.LeftThumb = new Vector3(0.6f, 0.5f, -0.4f);
                    hold.LeftHangs = 0f;
                    break;
                case FigureAct.Aim:
                case FigureAct.Fire:
                    Level(ref hold, weapon);
                    if (act == FigureAct.Fire)
                    {
                        // The kick, and settling from it.
                        float kick = Mathf.Exp(-Mathf.Max(0f, time - 0.05f) * 9f);
                        hold.Point.x -= (weapon.IsLongGun() ? 16f : 34f) * kick;
                        hold.Right += new Vector3(0f, 0.07f, -0.1f) * kick;
                        hold.Lean -= 9f * kick;
                    }

                    break;
                case FigureAct.Reload:
                    Load(ref hold, weapon, time);
                    break;
                case FigureAct.ThrowDraw:
                    Ready(ref hold, false);
                    hold.LeftHangs = 0f;
                    hold.Twist = -34f;
                    hold.Lean = -9f;
                    hold.Left = new Vector3(-0.38f, 0.26f, -0.1f);
                    hold.LeftThumb = new Vector3(0.3f, 0.2f, -1f);
                    hold.LeftFist = 0.8f;
                    break;
                case FigureAct.ThrowLoose:
                    Ready(ref hold, false);
                    hold.LeftHangs = 0f;
                    hold.Twist = 26f;
                    hold.Lean = 18f;
                    hold.Ahead = 0.1f;
                    hold.Left = new Vector3(-0.02f, 0f, 0.56f);
                    hold.LeftThumb = new Vector3(1f, 0f, 0.2f);
                    hold.LeftFist = 0.1f;
                    break;
                case FigureAct.UseItem:
                    hold.LeftHangs = 0f;
                    hold.LeftGrips = 0f;
                    hold.Left = new Vector3(0.03f + Mathf.Cos(time * 11f) * 0.05f, -0.14f + Mathf.Sin(time * 11f) * 0.05f, 0.27f);
                    hold.LeftThumb = Vector3.up;
                    hold.LeftFist = 0.7f;
                    hold.Nod = 24f;
                    hold.Lean = 6f;
                    break;
                case FigureAct.Search:
                    // Both hands down among the contents, one then the other.
                    hold.LeftHangs = hold.RightHangs = hold.LeftGrips = 0f;
                    hold.Lean = 48f;
                    hold.Sink = 0.22f;
                    hold.Brace = 1f;
                    hold.Nod = 34f;
                    hold.Right = new Vector3(0.14f, -0.3f + Mathf.Sin(time * 5f) * 0.07f, 0.38f + Mathf.Cos(time * 3.1f) * 0.05f);
                    hold.Left = new Vector3(-0.14f, -0.3f - Mathf.Sin(time * 5f) * 0.07f, 0.38f + Mathf.Sin(time * 3.7f) * 0.05f);
                    hold.LeftThumb = new Vector3(0.8f, 0.3f, 0.4f);
                    hold.LeftFist = 0.4f;
                    hold.RightFist = 0.4f;
                    break;
                case FigureAct.Busy:
                    // Going through something held in front of them.
                    hold.LeftHangs = hold.RightHangs = hold.LeftGrips = 0f;
                    hold.Nod = 28f;
                    hold.Lean = 4f;
                    hold.Left = new Vector3(-0.1f, -0.22f, 0.32f);
                    hold.LeftThumb = new Vector3(-0.5f, 0.2f, 0.8f);
                    hold.LeftFist = 0.35f;
                    hold.Right = new Vector3(0.08f + Mathf.Sin(time * 2.3f) * 0.05f, -0.2f + Mathf.Sin(time * 4.1f) * 0.02f, 0.32f);
                    hold.RightFist = 0.5f;
                    break;
                case FigureAct.Revive:
                    hold.LeftHangs = hold.RightHangs = hold.LeftGrips = 0f;
                    hold.Kneel = 1f;
                    hold.Sink = 0.37f;
                    hold.Lean = 36f;
                    hold.Nod = 26f;
                    float press = Mathf.Sin(time * 6f) * 0.05f;
                    hold.Right = new Vector3(0.06f, -0.3f + press, 0.42f);
                    hold.Left = new Vector3(-0.06f, -0.3f + press, 0.42f);
                    hold.LeftThumb = new Vector3(0.8f, 0.2f, 0.4f);
                    hold.RightFist = hold.LeftFist = 0.15f;
                    break;
                case FigureAct.Wave:
                    Free(ref hold);
                    hold.Left = new Vector3(-0.36f + Mathf.Sin(time * 11f) * 0.13f, 0.42f, 0.08f);
                    hold.LeftThumb = Vector3.right;
                    break;
                case FigureAct.Point:
                    Free(ref hold);
                    hold.Aims = 1f;
                    hold.Left = new Vector3(-0.1f, 0.08f, 0.62f);
                    hold.LeftThumb = Vector3.up;
                    hold.Twist = 14f;
                    break;
                case FigureAct.Beckon:
                    Free(ref hold);
                    float pull = 0.5f + 0.5f * Mathf.Sin(time * 8f);
                    hold.Left = Vector3.Lerp(new Vector3(-0.24f, 0.02f, 0.5f), new Vector3(-0.2f, 0.18f, 0.2f), pull);
                    hold.LeftThumb = Vector3.left;
                    hold.LeftFist = pull * 0.6f;
                    break;
                case FigureAct.Cheer:
                    Free(ref hold);
                    hold.RightHangs = 0f;
                    float pump = Mathf.Abs(Mathf.Sin(time * 7f)) * 0.12f;
                    hold.Left = new Vector3(-0.28f, 0.4f + pump, 0.04f);
                    hold.Right = new Vector3(0.28f, 0.4f + pump, 0.04f);
                    hold.Point = new Vector3(-84f, 0f, 0f);
                    hold.LeftThumb = new Vector3(0.6f, 0f, -0.6f);
                    hold.LeftFist = 1f;
                    hold.Lean = -7f;
                    hold.Nod = -14f;
                    break;
            }

            return hold;
        }

        /// <summary>Set for a fight: feet apart, and the free hand up.</summary>
        private static void Ready(ref Hold hold, bool two)
        {
            hold.Brace = 1f;
            hold.Sink = 0.05f;
            hold.RightHangs = 0f;
            hold.Aims = 0.4f;
            hold.LeftHangs = two ? 0f : 0.35f;
            hold.LeftGrips = two ? 1f : 0f;
            hold.LeftFist = 0.8f;
        }

        private static void Free(ref Hold hold)
        {
            hold.LeftHangs = 0f;
            hold.LeftGrips = 0f;
            hold.LeftFist = 0f;
        }

        /// <summary>A gun brought up to the eye.</summary>
        private static void Level(ref Hold hold, WeaponVisual weapon)
        {
            hold.Aims = 1f;
            hold.Brace = 0.8f;
            hold.RightHangs = 0f;
            hold.Point = Vector3.zero;
            if (weapon.IsLongGun())
            {
                hold.Right = new Vector3(0.14f, 0.05f, 0.24f);
                hold.Twist = 22f;
                hold.Lean = 5f;
            }
            else
            {
                hold.Right = new Vector3(0.1f, 0.1f, 0.54f);
                hold.Twist = -8f;
            }
        }

        /// <summary>The gun stood on end, the left hand ramming the shot home.</summary>
        private static void Load(ref Hold hold, WeaponVisual weapon, float time)
        {
            bool musket = weapon.IsLongGun();
            hold.LeftHangs = 0f;
            hold.LeftGrips = 0f;
            hold.Nod = 20f;
            hold.Lean = 6f;
            hold.Right = musket ? new Vector3(0.12f, -0.5f, 0.24f) : new Vector3(0.1f, -0.28f, 0.28f);
            hold.Point = new Vector3(musket ? -84f : -72f, -24f, 0f);
            Vector3 along = Quaternion.Euler(hold.Point) * Vector3.forward;
            float ram = 0.5f + 0.5f * Mathf.Sin(time * 7f);
            hold.Left = hold.Right + along * ((musket ? weapon.BarrelEnd() - 0.38f : 0.34f) + ram * 0.14f) + new Vector3(-0.03f, 0f, 0f);
            hold.LeftThumb = Vector3.up;
            hold.LeftFist = 0.9f;
        }
    }
}
