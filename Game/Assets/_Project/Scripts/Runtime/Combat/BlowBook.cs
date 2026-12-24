using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>How the arms behind a weapon are held, where that has been worked out (0.15.1).</summary>
    [Serializable]
    public struct ArmPose
    {
        /// <summary>How far the trunk is turned to the right, in degrees.</summary>
        public float Trunk;
        /// <summary>How far round from hanging each elbow is, in degrees.</summary>
        public float Elbow;
        public float ElbowLeft;
        /// <summary>How far each shoulder is moved from where it hangs: a person shooting brings their head down to the gun, and stands side on.</summary>
        public Vector3 Shoulder;
        public Vector3 ShoulderLeft;
        /// <summary>
        /// How hard the hand holds: below 0 the last fingers let the handle move, 0 is firm. Above 0, how far the trigger is
        /// squeezed.
        /// </summary>
        public float Press;
        /// <summary>1 where this is known, 0 where the arm finds its own way.</summary>
        public float Sure;

        public static ArmPose Lerp(in ArmPose a, in ArmPose b, float t)
        {
            float sure = Mathf.LerpUnclamped(a.Sure, b.Sure, t);
            // An arm that isn't known has no say in where a known one goes.
            float share = Mathf.Abs(sure) > 0.0001f ? b.Sure * t / sure : t;
            return new ArmPose
            {
                Trunk = Mathf.LerpUnclamped(a.Trunk, b.Trunk, share),
                Elbow = Mathf.LerpUnclamped(a.Elbow, b.Elbow, share),
                ElbowLeft = Mathf.LerpUnclamped(a.ElbowLeft, b.ElbowLeft, share),
                Shoulder = Vector3.LerpUnclamped(a.Shoulder, b.Shoulder, share),
                ShoulderLeft = Vector3.LerpUnclamped(a.ShoulderLeft, b.ShoulderLeft, share),
                Press = Mathf.LerpUnclamped(a.Press, b.Press, share),
                Sure = sure,
            };
        }

        /// <summary>The same in a mirror.</summary>
        public ArmPose Mirrored => new ArmPose { Trunk = -Trunk, Elbow = -ElbowLeft, ElbowLeft = -Elbow, Shoulder = Across(ShoulderLeft), ShoulderLeft = Across(Shoulder), Press = Press, Sure = Sure };

        private static Vector3 Across(Vector3 at) => new Vector3(-at.x, at.y, at.z);
    }

    /// <summary>One moment of a blow: where the hand is from the eyes, how the weapon is turned, and the arms behind it.</summary>
    [Serializable]
    public struct BlowMoment
    {
        public Vector3 hand;
        public Quaternion turn;
        public ArmPose arm;

        public static BlowMoment Lerp(in BlowMoment a, in BlowMoment b, float t) => new BlowMoment
        {
            hand = Vector3.Lerp(a.hand, b.hand, t),
            turn = Quaternion.Slerp(a.turn, b.turn, t),
            arm = ArmPose.Lerp(a.arm, b.arm, t),
        };

        public BlowMoment Mirrored => new BlowMoment
        {
            hand = new Vector3(-hand.x, hand.y, hand.z),
            turn = new Quaternion(turn.x, -turn.y, -turn.z, turn.w),
            arm = arm.Mirrored,
        };
    }

    /// <summary>
    /// A blow as an arm really carries it, from drawing back to coming to rest (0.15.1). Worked out in ArtSource/blows.py,
    /// where every joint is kept to what a person's can do, and played by the hit trace, the player's own arms and the
    /// figures of friends alike.
    /// </summary>
    [Serializable]
    public sealed class Blow
    {
        /// <summary>How many steps each part is kept in: drawing back, the blow, coming back. As blows.py.</summary>
        public const int Wind = 16;
        public const int Strike = 24;
        public const int Back = 24;

        public WeaponVisual weapon;
        public SwingKind kind;
        public bool heavy;
        public BlowMoment[] moments = new BlowMoment[0];

        /// <summary>A moment by its stage: -1 to 0 drawing back, 0 to 1 the blow, 1 to 2 coming back.</summary>
        public BlowMoment At(float stage)
        {
            stage = Mathf.Clamp(stage, -1f, 2f);
            float at = stage < 0f ? (stage + 1f) * Wind : stage < 1f ? Wind + stage * Strike : Wind + Strike + (stage - 1f) * Back;
            int i = Mathf.Clamp((int)at, 0, moments.Length - 2);
            return BlowMoment.Lerp(moments[i], moments[i + 1], at - i);
        }
    }

    /// <summary>How a kind of weapon sits in the hands, and the easy ways to stand with it (0.15.1).</summary>
    [Serializable]
    public sealed class BlowStance
    {
        public WeaponVisual weapon;
        [Tooltip("How far each hand is turned round the handle from square to its edge, in degrees.")]
        public float right;
        public float left;
        [Tooltip("How far the handle lies slantwise across the palm, in degrees.")]
        public float slant;
        public BlowMoment idle;
        public BlowMoment guard;
    }

    /// <summary>Every blow in the game. Made by BlowBaker; only looked up in play.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class BlowBook : ScriptableObject
    {
        /// <summary>Where <see cref="Active"/> looks, under a Resources folder.</summary>
        public const string ResourcePath = "DeepfallBlows";

        private static BlowBook _active;
        private static bool _looked;

        [SerializeField] private List<BlowStance> stances = new List<BlowStance>();
        [SerializeField] private List<Blow> blows = new List<Blow>();

        public static BlowBook Active
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _active = Resources.Load<BlowBook>(ResourcePath);
                }

                return _active;
            }
        }

        /// <summary>Looks again, once they have been baked afresh.</summary>
        public static void Forget() => _looked = false;

        public IReadOnlyList<BlowStance> Stances => stances;

        public IReadOnlyList<Blow> Blows => blows;

        public void Fill(List<BlowStance> newStances, List<Blow> newBlows)
        {
            stances = newStances;
            blows = newBlows;
        }

        /// <summary>How a kind of weapon is held, or null for one that has not been worked out, as guns have not.</summary>
        public static BlowStance Stance(WeaponVisual weapon)
        {
            BlowBook book = Active;
            if (book != null)
            {
                foreach (BlowStance stance in book.stances)
                {
                    if (stance.weapon == weapon)
                    {
                        return stance;
                    }
                }
            }

            return null;
        }

        /// <summary>A blow, or null. One with the left hand is the first in a mirror.</summary>
        public static Blow Find(WeaponVisual weapon, SwingKind kind, bool heavy)
        {
            BlowBook book = Active;
            if (book != null)
            {
                kind = heavy || kind == SwingKind.OffHand ? SwingKind.Usual : kind;
                foreach (Blow blow in book.blows)
                {
                    if (blow.weapon == weapon && blow.heavy == heavy && blow.kind == kind)
                    {
                        return blow;
                    }
                }
            }

            return null;
        }
    }
}
