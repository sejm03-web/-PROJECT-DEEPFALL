using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// A loose body made of weighted points held together by links (0.6.9), which falls, folds and slides along the
    /// world. Used for the dead and for what they drop, instead of the engine's own rigid bodies: it has no colliders,
    /// so a corpse never blocks a player, trips a trap or stops a shot.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class LimpBody
    {
        private enum LinkKind { Exact, AtLeast }

        private struct Link
        {
            public int A;
            public int B;
            public float Length;
            public float Stiffness;
            public LinkKind Kind;
            /// <summary>Fades with the last of the strength in the muscles.</summary>
            public bool Muscle;
        }

        private const float Gravity = -14f;
        private const float Skin = 0.006f;
        private const float MaxSpeed = 9f;
        private const float LongestStep = 1f / 60f;
        private const int Rounds = 8;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        protected readonly List<Vector3> P = new List<Vector3>();
        private readonly List<Vector3> _velocity = new List<Vector3>();
        private readonly List<Vector3> _from = new List<Vector3>();
        private readonly List<Vector3> _normal = new List<Vector3>();
        private readonly List<float> _radius = new List<float>();
        private readonly List<float> _lightness = new List<float>();
        private readonly List<Link> _links = new List<Link>();
        private readonly Dictionary<Collider, bool> _world = new Dictionary<Collider, bool>();

        private readonly float _ground;
        private float _age;
        private float _still;

        /// <param name="ground">The height of the floor it stood on: a point that starts inside the floor is lifted to it.</param>
        public LimpBody(float ground) => _ground = ground;

        /// <summary>Seconds of strength left in the muscles after death, so a body crumples instead of dropping like a cloth.</summary>
        public float MuscleTime { get; set; } = 0.4f;

        /// <summary>True once it has come to rest; it no longer moves.</summary>
        public bool AtRest { get; private set; }

        /// <summary>The hardest anything struck the floor or a wall in the last step, in metres per second.</summary>
        public float HardestLanding { get; private set; }

        public int Count => P.Count;

        public Vector3 this[int index] => P[index];

        public int Add(Vector3 position, float radius, Vector3 velocity, float weight = 1f)
        {
            position.y = Mathf.Max(position.y, _ground + radius + Skin);
            P.Add(position);
            _from.Add(position);
            _velocity.Add(Vector3.ClampMagnitude(velocity, MaxSpeed));
            _normal.Add(Vector3.zero);
            _radius.Add(radius);
            _lightness.Add(1f / Mathf.Max(0.1f, weight));
            return P.Count - 1;
        }

        /// <summary>Keeps two points as far apart as they are now.</summary>
        public void Join(int a, int b, float stiffness = 1f, bool muscle = false) =>
            _links.Add(new Link { A = a, B = b, Length = Vector3.Distance(P[a], P[b]), Stiffness = stiffness, Muscle = muscle });

        /// <summary>Keeps two points at least this far apart.</summary>
        public void KeepApart(int a, int b, float distance) =>
            _links.Add(new Link { A = a, B = b, Length = distance, Stiffness = 1f, Kind = LinkKind.AtLeast });

        /// <summary>What it lay on has gone (0.8.5): it moves again until it finds another floor.</summary>
        public void Wake()
        {
            AtRest = false;
            _age = 0f;
            _still = 0f;
            MuscleTime = 0f;
        }

        /// <summary>Moves it on by a frame.</summary>
        public void Step(float dt)
        {
            HardestLanding = 0f;
            if (AtRest || dt < 0.00001f)
            {
                return;
            }

            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / LongestStep), 1, 4);
            float h = Mathf.Min(dt / steps, LongestStep);
            for (int i = 0; i < steps && !AtRest; i++)
            {
                SmallStep(h);
            }
        }

        private void SmallStep(float h)
        {
            _age += h;
            float muscle = MuscleTime > 0f ? Mathf.Clamp01(1f - _age / MuscleTime) : 0f;
            float drag = Mathf.Exp(-0.5f * h);
            for (int i = 0; i < P.Count; i++)
            {
                _from[i] = P[i];
                _normal[i] = Vector3.zero;
                _velocity[i] = Vector3.ClampMagnitude((_velocity[i] + new Vector3(0f, Gravity * h, 0f)) * drag, MaxSpeed);
                P[i] += _velocity[i] * h;
            }

            for (int round = 0; round < Rounds; round++)
            {
                Tighten(muscle, h);
                Bend();
                if (round == Rounds / 2)
                {
                    Collide();
                }
            }

            Collide();

            float fastest = 0f;
            for (int i = 0; i < P.Count; i++)
            {
                Vector3 before = _velocity[i];
                Vector3 velocity = (P[i] - _from[i]) / h;
                Vector3 normal = _normal[i];
                if (normal != Vector3.zero)
                {
                    HardestLanding = Mathf.Max(HardestLanding, -Vector3.Dot(before, normal));
                    // No bounce, and it grips: a body slides a little, then stays.
                    Vector3 along = Vector3.ProjectOnPlane(velocity, normal) * Mathf.Exp(-9f * h);
                    velocity = along.magnitude < 0.06f ? Vector3.zero : along;
                }

                _velocity[i] = velocity;
                fastest = Mathf.Max(fastest, (P[i] - _from[i]).magnitude / h);
            }

            _still = fastest < 0.14f ? _still + h : 0f;
            AtRest = _age > 0.5f && (_still > 0.35f || _age > 7f);
        }

        private void Tighten(float muscle, float h)
        {
            foreach (Link link in _links)
            {
                Vector3 apart = P[link.B] - P[link.A];
                float distance = apart.magnitude;
                if (distance < 0.0001f || (link.Kind == LinkKind.AtLeast && distance >= link.Length))
                {
                    continue;
                }

                float stiffness = link.Stiffness * (link.Muscle ? muscle : 1f);
                if (stiffness < 1f)
                {
                    // Springs pull equally hard at any frame rate.
                    stiffness = 1f - Mathf.Pow(1f - stiffness, h * 60f);
                }

                float a = _lightness[link.A];
                float b = _lightness[link.B];
                Vector3 fix = apart * ((distance - link.Length) / distance * stiffness / (a + b));
                P[link.A] += fix * a;
                P[link.B] -= fix * b;
            }
        }

        /// <summary>Limits on how joints bend, for bodies that have them.</summary>
        protected virtual void Bend()
        {
        }

        private void Collide()
        {
            for (int i = 0; i < P.Count; i++)
            {
                P[i] = Slide(i, _from[i], P[i], _radius[i]);
            }
        }

        /// <summary>Moves a point from where it was (clear of everything) towards where it wants to be, sliding along what is in the way.</summary>
        private Vector3 Slide(int index, Vector3 from, Vector3 to, float radius)
        {
            for (int bounce = 0; bounce < 3; bounce++)
            {
                Vector3 move = to - from;
                float distance = move.magnitude;
                if (distance < 0.00001f)
                {
                    return from;
                }

                Vector3 way = move / distance;
                if (!Cast(from, radius, way, distance + Skin, out RaycastHit hit))
                {
                    return to;
                }

                if (hit.normal.y > 0.5f || _normal[index] == Vector3.zero)
                {
                    _normal[index] = hit.normal;
                }

                from += way * Mathf.Max(0f, hit.distance - Skin);
                to = from + Vector3.ProjectOnPlane(to - from, hit.normal);
            }

            return from;
        }

        private bool Cast(Vector3 from, float radius, Vector3 way, float distance, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(from, radius, way, Hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // A distance of 0 is something it started inside, which it is left to come out of.
                if (Hits[i].distance > 0f && Hits[i].distance < best && IsWorld(Hits[i].collider))
                {
                    best = Hits[i].distance;
                    nearest = Hits[i];
                }
            }

            return best < float.MaxValue;
        }

        /// <summary>Walls, floors, doors and furniture: not people, monsters, corpses or loose things.</summary>
        private bool IsWorld(Collider collider)
        {
            if (!_world.TryGetValue(collider, out bool world))
            {
                world = !(collider is CharacterController) && collider.attachedRigidbody == null &&
                        collider.GetComponentInParent<EnemyController>() == null &&
                        collider.GetComponentInParent<Deepfall.Player.PlayerPresence>() == null;
                _world[collider] = world;
            }

            return world;
        }
    }

    /// <summary>A limp figure (0.6.9): the points of a body, with joints that bend the way joints do.</summary>
    public sealed class LimpFigure : LimpBody
    {
        public const int Hips = 0, Chest = 1, Head = 2, ShoulderL = 3, ElbowL = 4, HandL = 5, ShoulderR = 6, ElbowR = 7, HandR = 8,
            HipL = 9, KneeL = 10, FootL = 11, HipR = 12, KneeR = 13, FootR = 14, Points = 15;

        private static readonly float[] Radii = { 0.13f, 0.14f, 0.11f, 0.08f, 0.05f, 0.045f, 0.08f, 0.05f, 0.045f, 0.09f, 0.065f, 0.06f, 0.09f, 0.065f, 0.06f };
        private static readonly float[] Weights = { 3f, 3f, 1.2f, 1.5f, 0.7f, 0.5f, 1.5f, 0.7f, 0.5f, 1.8f, 1f, 0.7f, 1.8f, 1f, 0.7f };

        private readonly float _size;

        /// <param name="size">1 for a figure of a man's height.</param>
        public LimpFigure(Vector3[] points, Vector3[] velocities, float ground, float size)
            : base(ground)
        {
            _size = size;
            for (int i = 0; i < Points; i++)
            {
                Add(points[i], Radii[i] * size, velocities[i], Weights[i]);
            }

            // The trunk: firm, with a little give at the waist.
            Join(Hips, Chest);
            Join(Hips, HipL);
            Join(Hips, HipR);
            Join(HipL, HipR);
            Join(HipL, Chest, 0.5f);
            Join(HipR, Chest, 0.5f);
            Join(Chest, ShoulderL);
            Join(Chest, ShoulderR);
            Join(ShoulderL, ShoulderR);
            Join(ShoulderL, Hips, 0.35f);
            Join(ShoulderR, Hips, 0.35f);
            Join(ShoulderL, HipR, 0.12f);
            Join(ShoulderR, HipL, 0.12f);
            Join(Chest, Head);
            Join(Head, ShoulderL, 0.25f);
            Join(Head, ShoulderR, 0.25f);
            KeepApart(Head, Hips, Vector3.Distance(P[Head], P[Hips]) * 0.85f);

            Limb(ShoulderL, ElbowL, HandL, 0.35f);
            Limb(ShoulderR, ElbowR, HandR, 0.35f);
            Limb(HipL, KneeL, FootL, 0.4f);
            Limb(HipR, KneeR, FootR, 0.4f);
            KeepApart(KneeL, Chest, 0.34f * size);
            KeepApart(KneeR, Chest, 0.34f * size);
            KeepApart(KneeL, KneeR, 0.15f * size);
            KeepApart(FootL, FootR, 0.13f * size);
            KeepApart(ElbowL, Hips, 0.2f * size);
            KeepApart(ElbowR, Hips, 0.2f * size);
        }

        private void Limb(int top, int middle, int end, float folded)
        {
            Join(top, middle);
            Join(middle, end);
            KeepApart(top, end, (Vector3.Distance(P[top], P[middle]) + Vector3.Distance(P[middle], P[end])) * folded);
            Join(top, end, 0.22f, muscle: true);
        }

        /// <summary>The way the belly faces.</summary>
        public Vector3 Front(int left, int right)
        {
            Vector3 front = Vector3.Cross(P[right] - P[left], P[Chest] - P[Hips]);
            return front.sqrMagnitude > 0.000001f ? front.normalized : Vector3.forward;
        }

        protected override void Bend()
        {
            Vector3 pelvis = Front(HipL, HipR);
            OneWay(HipL, KneeL, FootL, pelvis);
            OneWay(HipR, KneeR, FootR, pelvis);
            Vector3 breast = Front(ShoulderL, ShoulderR);
            OneWay(ShoulderL, ElbowL, HandL, -breast);
            OneWay(ShoulderR, ElbowR, HandR, -breast);
        }

        /// <summary>Knees only fold forwards and elbows only backwards.</summary>
        private void OneWay(int top, int middle, int end, Vector3 way)
        {
            Vector3 line = P[end] - P[top];
            float length = line.sqrMagnitude;
            float along = length > 0.0001f ? Mathf.Clamp01(Vector3.Dot(P[middle] - P[top], line) / length) : 0f;
            float bend = Vector3.Dot(P[middle] - (P[top] + line * along), way);
            float least = 0.012f * _size;
            if (bend < least)
            {
                Vector3 fix = way * ((least - bend) * 0.4f);
                P[middle] += fix;
                P[top] -= fix * 0.25f;
                P[end] -= fix * 0.5f;
            }
        }
    }
}
