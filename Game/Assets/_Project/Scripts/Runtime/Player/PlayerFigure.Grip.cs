using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>The fingers: closing on whatever is held, and drawing together in a fist (0.15.1).</summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>How far each joint of a finger bends in a fist, knuckle first: the middle joint most and the last least, as real ones do.</summary>
        public static Vector3 FistBends => new Vector3(84f, 101f, 46f);

        private GripShape _gripR;
        private GripShape _gripL;
        private GripShape _gripItem;
        private readonly GripShape[] _tools = new GripShape[(int)HeldThing.Item];

        /// <summary>Looks up how the hands hold what they have now.</summary>
        private void FindGrips()
        {
            GripBook book = _skins != null ? _skins.Grips : null;
            bool woman = _skins != null && _skins.IsWoman(_face);
            _gripR = book != null ? book.Find(_gear.Weapon, _gear.Model, woman, false) : null;
            _gripL = book == null ? null : _gear.Pair != 0 ? book.Find(_gear.Weapon, _gear.LeftModel, woman, false) : book.Find(_gear.Weapon, _gear.Model, woman, true);
            _gripItem = book != null ? book.Find(_itemKey, woman) : null;
            for (int i = 1; i < _tools.Length; i++)
            {
                _tools[i] = book != null ? book.Find(GripBook.Tool((HeldThing)i), woman) : null;
            }
        }

        /// <summary>How a hand closes on what this hold has in it.</summary>
        private GripShape GripFor(HeldThing thing, bool left) => thing switch
        {
            HeldThing.None => left ? _gripL : _gripR,
            HeldThing.Item => _gripItem,
            _ => _tools[(int)thing],
        };

        /// <summary>Tries a grip out, for the editor to fit it.</summary>
        public void Try(GripShape right, GripShape left)
        {
            _gripR = right;
            _gripL = left;
        }

        /// <summary>Closes a hand to a grip at once, for the editor to fit it.</summary>
        public void Bend(bool left, GripShape grip) => Curl(left ? _fingersL : _fingersR, new HandHold { Fist = 1f, Fitted = 1f }, grip);

        /// <summary>The joints of the four fingers and then the thumb, three of each, knuckle first.</summary>
        public Transform[] FingerJoints(bool left)
        {
            string[] order = { "index", "middle", "ring", "pinky", "thumb" };
            return (left ? _fingersL : _fingersR).OrderBy(f => System.Array.FindIndex(order, n => f.Joint.name.StartsWith(n))).ThenBy(f => f.Part).Select(f => f.Joint).ToArray();
        }

        /// <summary>Spread fingers draw in against each other as they close: how far each turns towards the little finger, in degrees.</summary>
        private static float Together(string finger) => finger[0] switch
        {
            'i' => 7f,
            'm' => 1.5f,
            'r' => -5f,
            _ => -13f,
        };

        private static int Number(string finger) => finger[0] switch
        {
            'i' => 0,
            'm' => 1,
            'r' => 2,
            _ => 3,
        };

        /// <summary>A loose hand closes least at the first finger and most at the last, evening out into a fist (0.15.2).</summary>
        private static float Loosely(int finger, float closed) =>
            Mathf.Lerp(finger == 0 ? 0.58f : finger == 1 ? 0.84f : finger == 2 ? 1.03f : 1.18f, 1f, closed * closed);

        // ------------------------------------------------------------------ Small life (0.15.2)

        private float _life;
        private float _calm;

        /// <summary>
        /// How far a finger lifts off its grip just now, 0 to 1. Every so often a hand at rest eases and settles again, one
        /// finger after another from the last to the first. It never goes the other way, into what it holds.
        /// </summary>
        public static float Settling(float time, bool left, int finger)
        {
            float round = left ? 8.7f : 6.9f;
            float at = Mathf.Repeat(time + (left ? 2.1f : 0f), round) - round + 1.2f - (3 - finger) * 0.085f;
            // Up and down, and then again by less.
            return at > 0f && at < 0.9f ? Mathf.Pow(Mathf.Sin(at / 0.45f * Mathf.PI), 2f) * (at < 0.45f ? 1f : 0.4f) : 0f;
        }

        /// <summary>The small drift of a finger that is holding nothing, in degrees.</summary>
        private static float Drift(float time, bool left, int finger) =>
            (Mathf.PerlinNoise(time * 0.32f + (left ? 40f : 0f), finger * 0.37f + 5.3f) - 0.5f) * 15f;

        private void StepLife(float dt)
        {
            _life += dt;
            _calm = Mathf.MoveTowards(_calm, _signal.Act == FigureAct.None ? 1f : 0f, dt * 3f);
        }

        private void Curl(bool left, in HandHold hold, bool pointing = false, bool scissors = false) =>
            Curl(left ? _fingersL : _fingersR, hold, GripFor(hold.Thing, left), pointing, scissors, left, _life, hold.Thing == HeldThing.None ? _calm : 0f);

        /// <summary>Closes a hand: round what it holds as far as it is on it, and otherwise as a loose or empty fist.</summary>
        private static void Curl(List<Bone> fingers, in HandHold hold, GripShape grip, bool pointing = false, bool scissors = false, bool left = false, float life = 0f, float calm = 0f)
        {
            float fitted = grip != null && !pointing ? hold.Fitted : 0f;
            float closed = pointing ? 1f : hold.Fist;
            foreach (Bone finger in fingers)
            {
                if (finger.Thumb)
                {
                    Quaternion thumb = Quaternion.Slerp(finger.Local, Quaternion.Slerp(finger.Closed, finger.Fist, hold.Bare), closed);
                    if (fitted > 0f)
                    {
                        float at = grip.thumb[finger.Part];
                        Quaternion on = at <= 1f ? Quaternion.Slerp(finger.Local, finger.Closed, at) : Quaternion.Slerp(finger.Closed, finger.Fist, at - 1f);
                        if (finger.Part == 0)
                        {
                            on = Quaternion.AngleAxis(grip.swing.x, finger.UpAxis) * Quaternion.AngleAxis(grip.swing.y, finger.OutAxis) * on;
                        }

                        thumb = Quaternion.Slerp(thumb, on, fitted);
                    }

                    finger.Joint.localRotation = Quaternion.Slerp(thumb, finger.Local, hold.Open * 0.55f);
                    continue;
                }

                int number = Number(finger.Joint.name);
                float bend = (pointing && number == 0) || (scissors && number < 2) ? 0f : FistBends[finger.Part];
                if (number == 0 && hold.Trigger > 0f)
                {
                    // Along the lock and in through the guard (0.14.10), not wrapped round the grip with the others.
                    bend = Mathf.Lerp(bend, finger.Part == 0 ? 22f : finger.Part == 1 ? 58f : 32f, hold.Trigger);
                }

                float lean = finger.Part == 0 && bend > 0f ? Together(finger.Joint.name) * closed : 0f;
                bend *= closed * (pointing || scissors ? 1f : Loosely(number, closed));
                bend += Drift(life, left, number) * calm * (1f - closed) * (finger.Part == 1 ? 1f : 0.6f);
                if (fitted > 0f)
                {
                    bend = Mathf.Lerp(bend, grip.bends[number * 3 + finger.Part], fitted);
                    if (number == 0 && hold.Trigger > 0f)
                    {
                        // The squeeze is in the last two joints; the rest of the hand stays still.
                        bend += Mathf.Max(0f, hold.Press) * hold.Trigger * (finger.Part == 1 ? 13f : finger.Part == 2 ? 9f : 0f);
                    }

                    // The last fingers ease as a weapon is drawn back, and close again before it lands.
                    bend *= 1f + Mathf.Min(0f, hold.Press) * (number == 3 ? 0.16f : number == 2 ? 0.11f : number == 1 ? 0.04f : 0f);
                    lean = finger.Part > 0 ? 0f : Mathf.Lerp(lean, number == 0 ? grip.lean : Together(finger.Joint.name) * (1f - grip.spread), fitted);
                    if (number > 0 || hold.Trigger <= 0f)
                    {
                        bend *= 1f - Settling(life, left, number) * calm * fitted * (finger.Part == 0 ? 0.16f : 0.2f);
                    }
                }

                bend *= 1f - hold.Open * (finger.Part == 0 ? 0.3f : 0.45f);

                finger.Joint.localRotation = finger.Local * Quaternion.AngleAxis(lean, finger.SideAxis) * Quaternion.AngleAxis(bend, finger.CurlAxis);
            }
        }
    }
}
