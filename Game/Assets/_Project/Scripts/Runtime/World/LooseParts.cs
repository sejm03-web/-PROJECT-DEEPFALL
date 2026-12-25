using System;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// What moves by itself on somebody (0.20.1): cloth on chains of bones, which swings, keeps off the legs and lies along the floor;
    /// plates that go part of the way with the arm beneath them; and the jaw. It runs once whatever moves the body has moved it.
    /// </summary>
    [DefaultExecutionOrder(150)]
    public sealed class LooseParts : MonoBehaviour
    {
        /// <summary>Something round that cloth stays outside of, between two bones, with how far each point of the chain keeps from it.</summary>
        [Serializable]
        public struct Bar
        {
            public Transform from;
            public Transform to;
            public float[] thick;
        }

        /// <summary>A plate that turns part of the way with a bone that isn't its own.</summary>
        [Serializable]
        public struct Half
        {
            public Transform bone;
            public Transform leads;
            [Range(0f, 1f)] public float share;
            [Tooltip("Goes wherever that bone's joint is taken: a player's own arms are moved about with the view, and a woman's begin nearer the middle (0.20.4).")]
            public bool joined;
            [Tooltip("For a player's: which way that bone runs, as it was made. The plate follows where it points, and not how it is rolled about its own length (0.20.7).")]
            public Vector3 along;
            [Tooltip("How far back along it the spot is that stays still as the plate turns, in metres, so that a shoulder's cap stays closed beside the neck (0.20.7).")]
            public float pinned;

            [NonSerialized] public Quaternion Was;
        }

        [Serializable]
        public sealed class Chain
        {
            public Transform[] bones;
            [Tooltip("Where each bone starts, and then the tip, as it was made.")]
            public Vector3[] points;
            [Tooltip("Which way is out from the body at each of them.")]
            public Vector3[] outward;
            public Bar[] round;
            [Tooltip("How far the tip stays off the floor, in metres.")]
            public float clear;
            [Tooltip("Stiff enough to go wherever the body points, as a tail does.")]
            public bool tail;

            [NonSerialized] public Vector3[] At;
            [NonSerialized] public Vector3[] Was;
            [NonSerialized] public Vector3[] Next;

            /// <summary>Which two of the ends each bar runs between, how thick it is at most, and how long the chain is.</summary>
            [NonSerialized] public int[] Ends;
            [NonSerialized] public float[] Thickest;
            [NonSerialized] public float Length;
        }

        /// <summary>For each sixtieth of a second: how hard cloth seeks the shape it was made in, how much it swings on, and how it drops.</summary>
        private const float Stiff = 0.16f, Keep = 0.86f, Fall = 0.0022f;

        /// <summary>Beyond this it hangs still, as nobody would see it move.</summary>
        private const float StillBeyond = 26f;

        /// <summary>Beyond these its cloth moves every second frame, and then every third, which can't be told from here.</summary>
        private const float SecondBeyond = 8f, ThirdBeyond = 16f;
        private const int Rounds = 3, Settle = 40;

        /// <summary>How much further a player's plates go with an arm that reaches forward, and how soon that wears off as the arm sinks.</summary>
        private const float Reaching = 0.45f, Sinking = 1.4f;

        /// <summary>The fastest any piece of cloth turns, in degrees a second, so that nothing flicks from one place to another.</summary>
        private const float Quickest = 600f;

        [SerializeField] private Chain[] chains = new Chain[0];
        [SerializeField] private Half[] halves = new Half[0];
        [SerializeField, Optional] private Transform jaw;
        [SerializeField] private float jawOpen;
        [SerializeField] private float jawShut;
        [Tooltip("Whether it lies on the floor when it reaches it. Not for what floats.")]
        [SerializeField] private bool floor = true;

        [Tooltip("Moves however far off it seems, and even while the game is held still. For players, who are few, and are seen in pictures of their own.")]
        [SerializeField] private bool always;

        [Tooltip("Whatever it may stand or kneel on, and how high each of them is when it touches the floor.")]
        [SerializeField] private Transform[] feet = new Transform[0];
        [SerializeField] private float[] stands = new float[0];

        private static readonly int[] Close = new int[16];
        private static int _made;

        private Transform[] _ends = new Transform[0];
        private Vector3[] _at = new Vector3[0];
        private Renderer _seen;
        private int _turn;
        private float _waited;
        private float _pace = 1f;
        private bool _ready;
        private bool _placed;
        private int _still;

        /// <summary>How far the mouth is open, from 0 to 1.</summary>
        public float Jaw { get; set; }

        /// <summary>How far open it was made: a corpse's mouth hangs a little.</summary>
        public float JawAtRest => jawOpen > jawShut ? Mathf.InverseLerp(jawShut, jawOpen, 0f) : 0f;

        /// <summary>How many chains hang from it.</summary>
        public int Count => chains.Length;

        public void Set(Chain[] hung, Half[] plates, Transform mouth, float open, float shut, bool lies)
        {
            chains = hung;
            halves = plates;
            jaw = mouth;
            jawOpen = open;
            jawShut = shut;
            floor = lies;

            // Worked out while it stands as it was made. A foot stands as high as it was made to; a knee may touch the floor.
            string[] names = { "foot.L", "foot.R", "shin.L", "shin.R", "foot_l", "foot_r", "shin_l", "shin_r" };
            feet = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(GetComponentsInChildren<Transform>(true), t => Array.IndexOf(names, t.name) >= 0));
            stands = Array.ConvertAll(feet, t => t.name.StartsWith("foot") ? transform.InverseTransformPoint(t.position).y : 0.06f);
        }

        /// <summary>For players: it never hangs still for being far away.</summary>
        public void KeepMoving() => always = true;

        /// <summary>A bone by its name, anywhere below, or null.</summary>
        public static Transform Bone(Transform root, string name)
        {
            foreach (Transform each in root.GetComponentsInChildren<Transform>(true))
            {
                if (each.name == name)
                {
                    return each;
                }
            }

            return null;
        }

        private void Awake() => Ready();

        private void Ready()
        {
            if (_ready)
            {
                return;
            }

            _ready = true;
            _turn = _made++;
            Jaw = JawAtRest;
            var ends = new System.Collections.Generic.List<Transform>();
            foreach (Chain chain in chains)
            {
                chain.At = new Vector3[chain.points.Length];
                chain.Was = new Vector3[chain.points.Length];
                chain.Next = new Vector3[chain.points.Length];
                chain.Ends = new int[chain.round.Length * 2];
                chain.Thickest = Array.ConvertAll(chain.round, bar => Mathf.Max(bar.thick));
                chain.Length = 0f;
                for (int i = 1; i < chain.points.Length; i++)
                {
                    chain.Length += Vector3.Distance(chain.points[i], chain.points[i - 1]);
                }

                for (int i = 0; i < chain.Ends.Length; i++)
                {
                    Transform end = i % 2 == 0 ? chain.round[i / 2].from : chain.round[i / 2].to;
                    if (!ends.Contains(end))
                    {
                        ends.Add(end);
                    }

                    chain.Ends[i] = ends.IndexOf(end);
                }
            }

            _ends = ends.ToArray();
            _at = new Vector3[_ends.Length];
        }

        /// <summary>The body itself, by which it is judged to be in view: an eye or a buckle may be out of sight while the rest isn't.</summary>
        private Renderer Body()
        {
            int most = -1;
            Renderer body = null;
            foreach (Renderer each in GetComponentsInChildren<Renderer>())
            {
                int size = each is SkinnedMeshRenderer skin && skin.sharedMesh != null ? skin.sharedMesh.vertexCount : 0;
                if (size > most)
                {
                    (most, body) = (size, each);
                }
            }

            return body;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
            {
                if (always)
                {
                    Follow();
                }

                return;
            }

            // What it wears may have been changed.
            _seen = _seen != null && _seen.gameObject.activeInHierarchy ? _seen : Body();
            Camera eye = Camera.main;
            float away = always ? 0f : eye != null && transform.lossyScale.y > 0.5f ? (eye.transform.position - transform.position).sqrMagnitude : float.MaxValue;
            if (away > StillBeyond * StillBeyond)
            {
                HangStill();
                return;
            }

            Follow();
            _still = 0;
            if (_seen == null || !_seen.isVisible)
            {
                // Its cloth waits as it is, and carries on from there when it is seen again.
                _placed = false;
                return;
            }

            _waited += Time.deltaTime;
            int every = away > ThirdBeyond * ThirdBeyond ? 3 : away > SecondBeyond * SecondBeyond ? 2 : 1;
            if ((Time.frameCount + _turn) % every == 0)
            {
                Hang(Mathf.Min(_waited, 0.05f));
                _waited = 0f;
            }
        }

        /// <summary>Lets everything come to rest where it now is, for pictures and tests.</summary>
        public void Rehearse(int steps = 60)
        {
            Ready();
            foreach (Chain chain in chains)
            {
                foreach (Transform bone in chain.bones)
                {
                    bone.localRotation = Quaternion.identity;
                }
            }

            _placed = false;
            Follow();
            for (int i = 0; i < steps; i++)
            {
                Hang(1f / 60f);
            }
        }

        /// <summary>Too far off to see it move: it settles into the shape it was made in, and stays so.</summary>
        private void HangStill()
        {
            if (_still > Settle)
            {
                return;
            }

            _still++;
            _placed = false;
            float share = _still > Settle ? 1f : 0.12f;
            foreach (Chain chain in chains)
            {
                foreach (Transform bone in chain.bones)
                {
                    bone.localRotation = Quaternion.Slerp(bone.localRotation, Quaternion.identity, share);
                }
            }

            for (int i = 0; i < halves.Length; i++)
            {
                halves[i].bone.localRotation = Quaternion.Slerp(halves[i].bone.localRotation, Quaternion.identity, share);
                halves[i].Was = default;
            }
        }

        /// <summary>Plates and the jaw, which go with the body at once.</summary>
        private void Follow()
        {
            for (int i = 0; i < halves.Length; i++)
            {
                if (halves[i].joined)
                {
                    Transform bone = halves[i].bone, over = bone.parent;
                    Vector3 way = halves[i].along, still = way * -halves[i].pinned;
                    Quaternion turn = Leaning(way, Quaternion.Inverse(over.rotation) * (halves[i].leads.rotation * way), halves[i].share);
                    bone.localRotation = turn;
                    bone.position = halves[i].leads.position + over.TransformVector(still - turn * still);
                    continue;
                }

                Quaternion arm = Quaternion.Inverse(halves[i].bone.parent.rotation) * halves[i].leads.rotation;
                halves[i].Was = arm = Onward(halves[i].Was, arm);
                halves[i].bone.localRotation = Part(arm, halves[i].share);
            }

            if (jaw != null)
            {
                jaw.localRotation = Quaternion.Euler(Mathf.Lerp(jawShut, jawOpen, Jaw), 0f, 0f);
            }
        }

        /// <summary>
        /// The same turn, written so that it carries on from the last one. An arm swung over the head goes past half a circle,
        /// where the short way round would throw its plates to the other side.
        /// </summary>
        public static Quaternion Onward(Quaternion was, Quaternion now)
        {
            bool first = was.x == 0f && was.y == 0f && was.z == 0f && was.w == 0f;
            bool back = first ? now.w < 0f : Quaternion.Dot(was, now) < 0f;
            now = back ? new Quaternion(-now.x, -now.y, -now.z, -now.w) : now;
            // Two thirds of a circle is further than any arm: it has got turned about.
            return now.w < -0.5f ? new Quaternion(-now.x, -now.y, -now.z, -now.w) : now;
        }

        /// <summary>Part of a turn, the way it is written rather than the shortest way.</summary>
        public static Quaternion Part(Quaternion turn, float share)
        {
            var axis = new Vector3(turn.x, turn.y, turn.z);
            float sine = axis.magnitude;
            return sine < 0.0001f ? Quaternion.identity : Quaternion.AngleAxis(2f * Mathf.Atan2(sine, turn.w) * share * Mathf.Rad2Deg, axis / sine);
        }

        /// <summary>
        /// Part of the turn from one direction to another, with no roll in it. The whole turn of an arm that reaches forward is
        /// mostly roll, as its elbow drops, and part of that stood a shoulder's cap on edge beside the neck (0.20.7).
        /// </summary>
        public static Quaternion Leaning(Vector3 from, Vector3 to, float share)
        {
            share += Reaching * Mathf.Max(0f, to.z) * Mathf.Clamp01(1f - Sinking * Mathf.Max(0f, -to.y)) * (1f - share);
            Vector3 axis = Vector3.Cross(from, to);
            float sine = axis.magnitude;
            return sine < 0.0001f ? Quaternion.identity : Quaternion.AngleAxis(Mathf.Atan2(sine, Vector3.Dot(from, to)) * share * Mathf.Rad2Deg, axis / sine);
        }

        private void Hang(float dt)
        {
            if (chains.Length == 0)
            {
                return;
            }

            for (int i = 0; i < _ends.Length; i++)
            {
                _at[i] = _ends[i].position;
            }

            float size = transform.lossyScale.y, ground = Ground(size);
            int steps = Mathf.Clamp(Mathf.RoundToInt(dt * 60f), 1, 3);
            float pace = dt * 60f / steps, carried = Mathf.Clamp(pace / _pace, 0.25f, 4f);
            foreach (Chain chain in chains)
            {
                Swing(chain, size, ground, steps, pace, carried);
            }

            _pace = pace;
            _placed = true;
        }

        /// <summary>Where the floor is beneath it: under whichever foot is lowest.</summary>
        private float Ground(float size)
        {
            float low = float.MaxValue;
            for (int i = 0; i < feet.Length; i++)
            {
                low = Mathf.Min(low, feet[i].position.y - stands[i] * size);
            }

            return low < float.MaxValue ? low : transform.position.y;
        }

        private void Swing(Chain chain, float size, float ground, int steps, float pace, float carried)
        {
            int last = chain.points.Length - 1;
            Quaternion held = chain.bones[0].parent.rotation, up = Level(held), made = Quaternion.Slerp(up, held, chain.tail ? 0.9f : 0.22f);
            Vector3 root = chain.bones[0].position;
            // Just seen, or moved further than anybody walks: it starts from how it hangs.
            if (!_placed || (root - chain.At[0]).sqrMagnitude > 1f)
            {
                chain.At[0] = chain.Was[0] = root;
                for (int i = 1; i <= last; i++)
                {
                    chain.At[i] = chain.Was[i] = chain.At[i - 1] + chain.bones[i - 1].rotation * (chain.points[i] - chain.points[i - 1]) * size;
                }
            }

            // Only what the chain can reach.
            int close = 0;
            for (int i = 0; i < chain.round.Length; i++)
            {
                float reach = (chain.Length + chain.Thickest[i]) * size;
                if ((Nearest(root, _at[chain.Ends[i * 2]], _at[chain.Ends[i * 2 + 1]]) - root).sqrMagnitude < reach * reach)
                {
                    Close[close++] = i;
                }
            }

            float stiff = 1f - Mathf.Pow(1f - Stiff, pace), keep = Mathf.Pow(Keep, pace), fall = chain.tail ? 0f : Fall * pace * pace * size;
            for (int s = 0; s < steps; s++)
            {
                Vector3[] at = chain.At, next = chain.Next;
                next[0] = root;
                for (int i = 1; i <= last; i++)
                {
                    next[i] = at[i] + (at[i] - chain.Was[i]) * (s == 0 ? keep * carried : keep);
                    next[i] += (next[i - 1] + made * (chain.points[i] - chain.points[i - 1]) * size - next[i]) * stiff;
                    next[i].y -= fall;
                }

                for (int n = 0; n < Rounds; n++)
                {
                    for (int c = 0; c < close; c++)
                    {
                        int b = Close[c];
                        float[] thicks = chain.round[b].thick;
                        Vector3 from = _at[chain.Ends[b * 2]], to = _at[chain.Ends[b * 2 + 1]];
                        for (int i = 1; i <= last; i++)
                        {
                            Vector3 middle = Nearest(next[i], from, to), off = next[i] - middle;
                            float far = off.magnitude, thick = thicks[i] * size;
                            if (far < thick)
                            {
                                next[i] = middle + (far > 0.0001f ? off / far : up * Vector3.forward) * thick;
                            }
                        }
                    }

                    for (int i = 1; i <= last; i++)
                    {
                        next[i] = Lay(next[i - 1], next[i], Vector3.Distance(chain.points[i], chain.points[i - 1]) * size, ground + (i == last ? chain.clear : 0.02f) * size, up * chain.outward[i]);
                    }
                }

                (chain.Was, chain.At, chain.Next) = (chain.At, chain.Next, chain.Was);
            }

            // Each piece turns as little as it can from the one above it, so that none of them twists about.
            Quaternion above = held, hangs = held;
            float most = Quickest * steps * pace / 60f;
            for (int i = 0; i < last; i++)
            {
                Vector3 along = chain.At[i + 1] - chain.At[i];
                Quaternion turn = Quaternion.FromToRotation(above * (chain.points[i + 1] - chain.points[i]), along) * above;
                above = Flat(turn, along.normalized, Vector3.Cross(Vector3.up, chain.outward[i]), chain.At[i + 1].y - ground);
                Quaternion now = Quaternion.RotateTowards(chain.bones[i].localRotation, Quaternion.Inverse(hangs) * above, most);
                chain.bones[i].localRotation = now;
                hangs *= now;
            }
        }

        /// <summary>Cloth lying down is rolled about its own length until its width is level, so that no corner digs into the floor.</summary>
        private Quaternion Flat(Quaternion turn, Vector3 along, Vector3 side, float high)
        {
            float lies = Mathf.Clamp01((new Vector2(along.x, along.z).magnitude - 0.35f) / 0.45f) * Mathf.Clamp01((0.35f - high) / 0.2f);
            if (!floor || lies <= 0f)
            {
                return turn;
            }

            Vector3 across = Vector3.ProjectOnPlane(turn * side, along).normalized, level = Vector3.Cross(Vector3.up, along).normalized;
            level = Vector3.Dot(level, across) > 0f ? level : -level;
            return Quaternion.AngleAxis(Vector3.SignedAngle(across, level, along) * lies, along) * turn;
        }

        /// <summary>The next point of a chain, at its right length. Where that would sink into the floor it lies along it instead, away from the body.</summary>
        private Vector3 Lay(Vector3 from, Vector3 to, float length, float lowest, Vector3 outward)
        {
            Vector3 at = from + (to - from).normalized * length;
            if (!floor || at.y >= lowest)
            {
                return at;
            }

            float drop = Mathf.Clamp(from.y - lowest, 0f, length);
            var way = new Vector3(to.x - from.x, 0f, to.z - from.z);
            way += outward * Mathf.Max(0.02f, 0.35f * length - Vector3.Dot(way, outward));
            return from + way.normalized * Mathf.Sqrt(length * length - drop * drop) + Vector3.down * drop;
        }

        /// <summary>Only the turn about the upright of a rotation.</summary>
        private static Quaternion Level(Quaternion turn)
        {
            Vector3 ahead = turn * Vector3.forward, side = turn * Vector3.right;
            return Quaternion.AngleAxis(Mathf.Atan2(ahead.x - side.z, ahead.z + side.x) * Mathf.Rad2Deg, Vector3.up);
        }

        public static Vector3 Nearest(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            return a + along * Mathf.Clamp01(Vector3.Dot(point - a, along) / Mathf.Max(along.sqrMagnitude, 1e-9f));
        }
    }
}
