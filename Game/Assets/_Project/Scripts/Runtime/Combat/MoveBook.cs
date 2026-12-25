using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>A movement drawn by hand, key by key, in Blender (see ArtSource/moves.py).</summary>
    public enum MoveKind : byte
    {
        Draw,
        PutAway,
        /// <summary>The left hand's own movements, whatever is in the right.</summary>
        Drink,
        LightBomb,
        ThrowBomb,
    }

    /// <summary>One moment of a drawn movement: both hands from the eyes, how the weapon is turned, and the trunk behind them.</summary>
    [Serializable]
    public struct MoveMoment
    {
        public Vector3 hand;
        public Quaternion turn;
        public float elbow;
        /// <summary>How far the trunk is turned to the right, in degrees.</summary>
        public float trunk;
        /// <summary>0 to 1: how far the shoulders are set for holding a gun.</summary>
        public float stance;
        public Vector3 left;
        /// <summary>The ways the left thumb and fingers point.</summary>
        public Vector3 leftThumb;
        public Vector3 leftAlong;
        public float leftFist;
        /// <summary>0 to 1: how far the left hand has left what it was doing for this.</summary>
        public float leftSure;
        /// <summary>0 to 1: how far the left thumb has left its grip for the cork.</summary>
        public float leftThumbOut;
        /// <summary>For the left hand's own movements: how far its elbow is from hanging, in degrees, below 0 out to the side.</summary>
        public float leftElbow;

        public static MoveMoment Lerp(in MoveMoment a, in MoveMoment b, float t) => new MoveMoment
        {
            hand = Vector3.Lerp(a.hand, b.hand, t),
            turn = Quaternion.Slerp(a.turn, b.turn, t),
            elbow = Mathf.Lerp(a.elbow, b.elbow, t),
            trunk = Mathf.Lerp(a.trunk, b.trunk, t),
            stance = Mathf.Lerp(a.stance, b.stance, t),
            left = Vector3.Lerp(a.left, b.left, t),
            leftThumb = Vector3.Lerp(a.leftThumb, b.leftThumb, t),
            leftAlong = Vector3.Lerp(a.leftAlong, b.leftAlong, t),
            leftFist = Mathf.Lerp(a.leftFist, b.leftFist, t),
            leftSure = Mathf.Lerp(a.leftSure, b.leftSure, t),
            leftThumbOut = Mathf.Lerp(a.leftThumbOut, b.leftThumbOut, t),
            leftElbow = Mathf.Lerp(a.leftElbow, b.leftElbow, t),
        };
    }

    /// <summary>A whole movement, evenly timed from beginning to end.</summary>
    [Serializable]
    public sealed class Move
    {
        public WeaponVisual weapon;
        public MoveKind kind;
        [Tooltip("How far through it the weapon is ready to use, from 0 to 1. The rest is the hand settling, and may be cut short.")]
        public float ready = 1f;
        [Tooltip("When each thing in it happens, from 0 to 1, in the order of its markers.")]
        public float[] marks = new float[0];
        public MoveMoment[] moments = new MoveMoment[0];

        public float Mark(int i, float otherwise = 1f) => marks != null && i < marks.Length ? marks[i] : otherwise;

        public MoveMoment At(float t)
        {
            float at = Mathf.Clamp01(t) * (moments.Length - 1);
            int i = Mathf.Clamp((int)at, 0, moments.Length - 2);
            return MoveMoment.Lerp(moments[i], moments[i + 1], at - i);
        }

        /// <summary>A moment of it as a weapon's pose, with the arm behind it.</summary>
        public static WeaponPose Pose(in MoveMoment moment, WeaponDefinition weapon) => WeaponPose.From(
            moment.hand - weapon.pivotOffset, moment.turn, weapon.idlePose.extension, weapon.idlePose.supportHand,
            new ArmPose { Trunk = moment.trunk, Elbow = moment.elbow, Shoulder = weapon.idlePose.arm.Shoulder * moment.stance, Sure = 1f });
    }

    /// <summary>Every movement drawn by hand. Made by MoveBaker; only looked up in play.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MoveBook : ScriptableObject
    {
        /// <summary>Where <see cref="Active"/> looks, under a Resources folder.</summary>
        public const string ResourcePath = "DeepfallMoves";

        private static MoveBook _active;
        private static bool _looked;

        [SerializeField] private List<Move> moves = new List<Move>();

        public static MoveBook Active
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _active = Resources.Load<MoveBook>(ResourcePath);
                }

                return _active;
            }
        }

        /// <summary>Looks again, once they have been baked afresh.</summary>
        public static void Forget() => _looked = false;

        /// <summary>Uses these for now, whatever was baked: for trying movements out.</summary>
        public static void Try(MoveBook book) => (_active, _looked) = (book, true);

        public IReadOnlyList<Move> Moves => moves;

        public void Fill(List<Move> all) => moves = all;

        /// <summary>A movement, or null for a weapon that hasn't one yet.</summary>
        public static Move Find(WeaponVisual weapon, MoveKind kind)
        {
            MoveBook book = Active;
            if (book != null)
            {
                foreach (Move move in book.moves)
                {
                    if (move.weapon == weapon && move.kind == kind && move.moments.Length > 1)
                    {
                        return move;
                    }
                }
            }

            return null;
        }
    }

    /// <summary>How long it takes to change weapons, by the weight of the one being drawn.</summary>
    public static class DrawRules
    {
        /// <summary>The share of the time spent putting the old weapon away. The rest is the new one coming up.</summary>
        public const float Away = 1f / 3f;

        /// <summary>Seconds the hand takes to settle once the weapon is ready. Anything the player does cuts it short.</summary>
        public const float Settle = 0.22f;

        /// <summary>Seconds from the key to a weapon that can be used.</summary>
        public static float Seconds(WeaponVisual weapon) => weapon switch
        {
            WeaponVisual.Cutlass => 0.45f,
            WeaponVisual.Pistol => 0.45f,
            WeaponVisual.Club => 0.5f,
            WeaponVisual.Hammer => 0.65f,
            WeaponVisual.Musket => 0.65f,
            WeaponVisual.Blunderbuss => 0.65f,
            _ => 0.35f,
        };
    }
}
