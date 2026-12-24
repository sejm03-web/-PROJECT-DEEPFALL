using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>What a hideout hand does with its fingers.</summary>
    public enum HubGrasp { Loose, Flat, Cupped, Round, Pinch, Pen }

    /// <summary>
    /// One hand of someone in the hideout (0.15.4). Each finger closes until it touches what is held, joint by joint, and the
    /// thumb comes round to meet it. Worked out once for each grasp, on the right hand; the left is the same in a mirror.
    /// </summary>
    public sealed class HubHand
    {
        /// <summary>How thick the hand is from its bones to the skin of the palm, and of each part of a finger, in metres.</summary>
        public const float Palm = 0.0175f, Pad = 0.0088f;

        private static readonly string[] Names = { "index", "middle", "ring", "pinky", "thumb" };

        /// <summary>One way of holding the hand: how each joint is turned.</summary>
        public sealed class Shape
        {
            public readonly Quaternion[] Turns = new Quaternion[15];
            /// <summary>Where the tips of the first finger and thumb come together, and the hollow between their roots.</summary>
            public Vector3 Tip, Web;
        }

        private readonly Transform[] _joints = new Transform[15];
        // Knuckle first, seen as a right hand: where each joint is, and the end of the last.
        private readonly Vector3[] _at = new Vector3[20];
        private readonly bool _left;
        private readonly float _phase;

        public bool Ready { get; }

        public HubHand(Transform hand, bool left)
        {
            _left = left;
            _phase = left ? 31f : 0f;
            if (hand == null)
            {
                return;
            }

            string end = left ? ".L" : ".R";
            Transform[] all = hand.GetComponentsInChildren<Transform>(true);
            for (int f = 0; f < 5; f++)
            {
                for (int i = 0; i < 3; i++)
                {
                    _joints[f * 3 + i] = System.Array.Find(all, t => t.name == $"{Names[f]}{(f == 4 ? "." : "_")}0{i + 1}{end}");
                    if (_joints[f * 3 + i] == null)
                    {
                        return;
                    }

                    Vector3 step = _joints[f * 3 + i].localPosition;
                    step.x *= left ? -1f : 1f;
                    _at[f * 4 + i] = i == 0 ? step : _at[f * 4 + i - 1] + step;
                }

                // The last bone goes on as the one before it, a little shorter.
                _at[f * 4 + 3] = _at[f * 4 + 2] + (_at[f * 4 + 2] - _at[f * 4 + 1]) * 0.86f;
            }

            Ready = true;
        }

        /// <summary>Where something round lies in the closed hand, so that it rests on the palm.</summary>
        public Vector3 Seat(float radius) => new Vector3((_at[4].x + _at[8].x) * 0.5f * 0.90f, -Palm - radius, 0f);

        public Shape Make(HubGrasp grasp, float radius = 0f)
        {
            var shape = new Shape { Web = _at[0] * 0.55f + new Vector3(0f, -0.004f, 0.004f) };
            Vector3 seat = Seat(radius);
            Vector3 first = Vector3.zero, under = Vector3.down;
            for (int f = 0; f < 4; f++)
            {
                float last = f / 3f;
                Vector3 bends = grasp switch
                {
                    HubGrasp.Flat => new Vector3(5f, 7f, 4f) * (1f + last * 0.5f),
                    HubGrasp.Cupped => Vector3.Lerp(new Vector3(20f, 26f, 12f), new Vector3(30f, 32f, 16f), last),
                    HubGrasp.Pinch => Vector3.Lerp(new Vector3(47f, 40f, 16f), new Vector3(58f, 60f, 27f), last),
                    HubGrasp.Pen => f == 0 ? new Vector3(44f, 42f, 12f) : Vector3.Lerp(new Vector3(52f, 58f, 24f), new Vector3(66f, 78f, 36f), last),
                    HubGrasp.Round => Around(f, seat, radius),
                    _ => Vector3.Lerp(new Vector3(18f, 23f, 10f), new Vector3(32f, 37f, 18f), last),
                };
                // Closing fingers draw together.
                float closed = Mathf.Clamp01(bends.x / 80f), lean = (f == 0 ? 7f : f == 1 ? 1.5f : f == 2 ? -5f : -13f) * closed;
                shape.Turns[f * 3] = Quaternion.AngleAxis(lean, Vector3.up) * Quaternion.AngleAxis(-bends.x, Vector3.forward);
                shape.Turns[f * 3 + 1] = Quaternion.AngleAxis(-bends.y, Vector3.forward);
                shape.Turns[f * 3 + 2] = Quaternion.AngleAxis(-bends.z, Vector3.forward);
                if (f == 0)
                {
                    Quaternion turn = shape.Turns[0], far = turn * shape.Turns[1], end = far * shape.Turns[2];
                    first = _at[0] + turn * (_at[1] - _at[0]) + far * (_at[2] - _at[1]) + end * (_at[3] - _at[2]) * 0.8f;
                    under = end * Vector3.down;
                }
            }

            shape.Tip = first + under * Pad;
            switch (grasp)
            {
                case HubGrasp.Round:
                    // Over the first two fingers, where they come round.
                    Thumb(shape, seat + new Vector3(-0.004f, -radius - Pad * 3.1f, (_at[0].z + _at[4].z) * 0.5f), new Vector3(0.42f, -0.78f, 0.46f), new Vector3(0.70f, -0.62f, 0.10f), new Vector3(0.90f, -0.10f, -0.35f));
                    break;
                case HubGrasp.Pinch:
                case HubGrasp.Pen:
                    Thumb(shape, first + under * Pad * 2f, new Vector3(0.62f, -0.66f, 0.42f), new Vector3(0.78f, -0.60f, 0.16f), new Vector3(0.90f, -0.42f, -0.05f));
                    break;
                default:
                    Thumb(shape, null, new Vector3(0.78f, -0.42f, 0.46f), new Vector3(0.86f, -0.38f, 0.34f), new Vector3(0.90f, -0.36f, 0.26f));
                    break;
            }

            return shape;
        }

        /// <summary>Bends one finger, knuckle first, until each part of it lies against something round.</summary>
        private Vector3 Around(int f, Vector3 seat, float radius)
        {
            Vector3 bends = Vector3.zero;
            var middle = new Vector2(seat.x, seat.y);
            Vector2 at = _at[f * 4];
            float turned = 0f;
            for (int i = 0; i < 3; i++)
            {
                Vector2 bone = _at[f * 4 + i + 1] - _at[f * 4 + i];
                float most = i == 0 ? 86f : i == 1 ? 104f : Mathf.Min(62f, bends.y * 0.7f + 6f), away = radius + Pad * (i == 0 ? 1.12f : i == 1 ? 1f : 0.88f);
                Vector2 Way(float bend) => Quaternion.Euler(0f, 0f, -turned - bend) * bone;
                float angle = 0f;
                while (angle < most && Apart(middle, at, at + Way(angle + 1f)) >= Mathf.Min(away, Vector2.Distance(middle, at) - 0.0004f))
                {
                    angle += 1f;
                }

                bends[i] = angle;
                at += Way(angle);
                turned += angle;
            }

            return bends;
        }

        private static float Apart(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 along = b - a;
            return Vector2.Distance(p, a + along * Mathf.Clamp01(Vector2.Dot(p - a, along) / along.sqrMagnitude));
        }

        /// <summary>Turns the thumb's three bones these ways, and then on until its tip is where it should be.</summary>
        private void Thumb(Shape shape, Vector3? to, params Vector3[] ways)
        {
            const int from = 16;
            var bones = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                bones[i] = ways[i].normalized * (_at[from + i + 1] - _at[from + i]).magnitude;
            }

            for (int round = 0; to.HasValue && round < 8; round++)
            {
                for (int i = 2; i >= 0; i--)
                {
                    Vector3 joint = _at[from], tip = _at[from] + bones[0] + bones[1] + bones[2];
                    for (int k = 0; k < i; k++)
                    {
                        joint += bones[k];
                    }

                    Quaternion turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(tip - joint, to.Value - joint), i == 0 ? 0.6f : 0.35f);
                    for (int k = i; k < 3; k++)
                    {
                        bones[k] = turn * bones[k];
                    }
                }
            }

            Quaternion before = Quaternion.identity;
            for (int i = 0; i < 3; i++)
            {
                Quaternion whole = Quaternion.FromToRotation(_at[from + i + 1] - _at[from + i], bones[i]);
                shape.Turns[12 + i] = Quaternion.Inverse(before) * whole;
                before = whole;
            }
        }

        /// <summary>Holds the hand between two shapes, never quite still while it is empty.</summary>
        public void Pose(Shape a, Shape b, float t, float time, float idle)
        {
            if (!Ready)
            {
                return;
            }

            for (int i = 0; i < 15; i++)
            {
                Quaternion turn = Quaternion.Slerp(a.Turns[i], b.Turns[i], t);
                if (idle > 0f && i < 12)
                {
                    float drift = (Mathf.PerlinNoise(time * 0.3f + _phase, i / 3 * 0.37f + 5.3f) - 0.5f) * 13f * idle;
                    turn *= Quaternion.AngleAxis(-drift * (i % 3 == 1 ? 1f : 0.6f), Vector3.forward);
                }

                _joints[i].localRotation = _left ? new Quaternion(turn.x, -turn.y, -turn.z, turn.w) : turn;
            }
        }
    }
}
