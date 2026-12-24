using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>How one hand closes on one weapon, tool or item: each joint turned until the finger meets the wood or metal (0.15.1).</summary>
    [Serializable]
    public sealed class GripShape
    {
        public byte weapon;
        public byte model;
        public bool woman;
        [Tooltip("What it is when it isn't a weapon: an item by its key in the catalogue, or a loading tool (0.15.2).")]
        public string item = "";
        [Tooltip("The other hand of a two-handed weapon, further up it.")]
        public bool support;
        [Tooltip("How far the weapon lies from the middle of the closed hand, towards the palm, in metres.")]
        public float seat;
        [Tooltip("How far the hand is moved along the handle, towards the blade or barrel, in metres.")]
        public float slide;
        [Tooltip("How far the handle is moved in from the roots of the fingers, towards the wrist, in metres (0.16.2).")]
        public float deep;
        [Tooltip("How far each joint bends, in degrees: index, middle, ring and little finger, knuckle first.")]
        public float[] bends = new float[12];
        [Tooltip("How far the first finger leans towards the others, in degrees.")]
        public float lean = 7f;
        [Tooltip("Each joint of the thumb: 0 open, 1 beside the handle, 2 folded across the fingers.")]
        public float[] thumb = new float[3];
        [Tooltip("How far the whole thumb is swung from there: up towards the first finger, and out from the palm, in degrees.")]
        public Vector2 swing;
        [Tooltip("How far the fingers keep apart round something wide: 0 together, 1 as they are at rest.")]
        public float spread;
        [Header("Where an item is in the left hand (0.15.2)")]
        [Tooltip("Its middle, from the middle of the closed hand: towards the thumb, the back of the hand and the fingertips.")]
        public Vector3 at;
        [Tooltip("How it is turned, with the thumb along z and the back of the hand along y.")]
        public Vector3 turn;
        public float size = 1f;
        [Header("How well it fits, in metres")]
        [Tooltip("How deep the worst of the hand is in what it holds.")]
        public float sunk;
        [Tooltip("How far the finger that is furthest off is from touching.")]
        public float clear;
        [Tooltip("How far the first finger is from the trigger.")]
        public float miss;
        [Tooltip("What it was fitted to: fitted again only when this changes.")]
        public string key;
    }

    /// <summary>Every fitted grip, found by the editor and only looked up in play.</summary>
    public sealed class GripBook : ScriptableObject
    {
        [SerializeField] private List<GripShape> grips = new List<GripShape>();

        public IReadOnlyList<GripShape> Grips => grips;

        public void Fill(List<GripShape> fitted) => grips = fitted;

        /// <summary>The grip for a weapon, or null for one that was never fitted.</summary>
        public GripShape Find(byte weapon, byte model, bool woman, bool support)
        {
            foreach (GripShape grip in grips)
            {
                if (string.IsNullOrEmpty(grip.item) && grip.weapon == weapon && grip.model == model && grip.woman == woman && grip.support == support)
                {
                    return grip;
                }
            }

            return null;
        }

        /// <summary>What a loading tool is called here.</summary>
        public static string Tool(Deepfall.Combat.HeldThing thing) => "Tool/" + thing;

        /// <summary>The grip for an item or a loading tool, or null for one that was never fitted.</summary>
        public GripShape Find(string item, bool woman)
        {
            foreach (GripShape grip in grips)
            {
                if (!string.IsNullOrEmpty(item) && grip.item == item && grip.woman == woman)
                {
                    return grip;
                }
            }

            return null;
        }
    }
}
