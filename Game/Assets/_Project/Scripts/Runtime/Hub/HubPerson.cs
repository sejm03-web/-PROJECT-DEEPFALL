using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>What someone does while nobody is dealing with them.</summary>
    public enum HubHabit { Wait, Hammer, Stitch, Count, Grind, Mix, Watch, Write, Sweep, Warm, Sit }

    /// <summary>
    /// Brings one of the hideout's people to life (0.12.11): they breathe, get on with their work, and look up from it when
    /// someone comes near. Each hand is put where the work is, and the arm follows. Looks only.
    /// </summary>
    public sealed class HubPerson : MonoBehaviour
    {
        private const float Notice = 3.6f, WatchFrom = 7f, StillBeyond = 32f;

        [SerializeField] private HubHabit habit;
        [SerializeField, Optional] private Renderer skin;
        [SerializeField] private HubGrasp rightHolds;
        [SerializeField] private HubGrasp leftHolds;
        [Tooltip("How thick what the right hand holds is, from its middle, in metres.")]
        [SerializeField] private float thick;

        private sealed class Arm
        {
            public Transform Upper, Fore, Hand;
            public HubHand Fingers;
            public HubHand.Shape Easy, Busy;
            public float Side, Long, Short;
        }

        private Transform _low, _middle, _chest, _neck, _head;
        private readonly Transform[] _legs = new Transform[4];
        private Vector3 _from;
        private Quaternion _faces = Quaternion.identity;
        private float _sets, _walks, _gone = -1f, _raised;
        private Arm _left, _right;
        private float _size = 1f, _heed, _yaw, _nod, _phase;
        private bool _ready;

        // Their face, as the players' have (0.14.8).
        private SkinnedMeshRenderer _face;
        private int _blink, _strain, _side, _up;
        private float _nextBlink, _blinkFrom = -9f;

        public HubHabit Habit => habit;

        public void Configure(HubHabit does, Renderer seen)
        {
            habit = does;
            skin = seen;
        }

        /// <summary>What stays in each hand, whatever else they do (0.15.4).</summary>
        public void Holds(HubGrasp right, float radius, HubGrasp left)
        {
            rightHolds = right;
            thick = radius;
            leftHolds = left;
        }

        private void Awake() => Ready();

        private void Ready()
        {
            if (_ready)
            {
                return;
            }

            _ready = true;
            _low = Bone("spine.001");
            _middle = Bone("spine.002");
            _chest = Bone("spine.003");
            _neck = Bone("spine.004");
            _head = Bone("spine.005");
            _legs[0] = Bone("thigh.L");
            _legs[1] = Bone("shin.L");
            _legs[2] = Bone("thigh.R");
            _legs[3] = Bone("shin.R");
            _left = Limb("L", -1f);
            _right = Limb("R", 1f);
            _size = _head != null ? transform.InverseTransformPoint(_head.position).y / 1.54f : 1f;
            foreach (SkinnedMeshRenderer each in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (each.sharedMesh != null && (_blink = each.sharedMesh.GetBlendShapeIndex("Blink")) >= 0)
                {
                    _face = each;
                    _strain = each.sharedMesh.GetBlendShapeIndex("Strain");
                    _side = each.sharedMesh.GetBlendShapeIndex("Side");
                    _up = each.sharedMesh.GetBlendShapeIndex("Up");
                    break;
                }
            }

            _phase = Mathf.Repeat(transform.position.x * 1.7f + transform.position.z * 2.9f, 20f);
        }

        private Transform Bone(string name)
        {
            foreach (Transform each in GetComponentsInChildren<Transform>(true))
            {
                if (each.name == name)
                {
                    return each;
                }
            }

            return null;
        }

        private Arm Limb(string side, float way)
        {
            var arm = new Arm
            {
                Upper = Bone("upper_arm." + side), Fore = Bone("forearm." + side), Hand = Bone("hand." + side), Side = way,
            };
            if (arm.Hand != null)
            {
                arm.Long = Vector3.Distance(arm.Upper.position, arm.Fore.position);
                arm.Short = Vector3.Distance(arm.Fore.position, arm.Hand.position);
                arm.Fingers = new HubHand(arm.Hand, way < 0f);
                HubGrasp holds = way < 0f ? leftHolds : rightHolds;
                arm.Easy = arm.Fingers.Make(holds, thick);
                arm.Busy = holds != HubGrasp.Loose ? arm.Easy : arm.Fingers.Make(way > 0f ? habit == HubHabit.Count ? HubGrasp.Pinch : HubGrasp.Loose : habit switch
                {
                    HubHabit.Hammer => HubGrasp.Flat,
                    HubHabit.Write => HubGrasp.Flat,
                    HubHabit.Sit => HubGrasp.Flat,
                    HubHabit.Warm => HubGrasp.Flat,
                    HubHabit.Grind => HubGrasp.Cupped,
                    HubHabit.Count => HubGrasp.Cupped,
                    _ => HubGrasp.Loose,
                });
            }

            return arm;
        }

        /// <summary>Comes to their place on foot, from this far to their right (0.18.5).</summary>
        public void Arrive(float far, float after, float takes)
        {
            Ready();
            _faces = transform.localRotation;
            _from = _faces * Vector3.right * far;
            _sets = after;
            _walks = takes;
            _gone = 0f;
            transform.localPosition = _from;
        }

        private void OnDisable()
        {
            if (_gone >= 0f)
            {
                Settle();
            }
        }

        private void Settle()
        {
            _gone = -1f;
            transform.SetLocalPositionAndRotation(Vector3.zero, _faces);
            Stride(0f, 0f);
        }

        private void Walk()
        {
            _gone += Time.deltaTime;
            float t = Mathf.Clamp01((_gone - _sets) / _walks), pace = Mathf.Clamp01(t * 6f) * Mathf.Clamp01((1f - t) * 6f);
            if (t >= 1f)
            {
                Settle();
                return;
            }

            transform.localPosition = _from * (1f - t) + Vector3.up * (Mathf.Abs(Mathf.Sin(_gone * 6.4f)) * 0.018f * pace);
            transform.localRotation = _faces * Quaternion.Euler(0f, -90f * (t < 0.82f ? 1f : (1f - t) / 0.18f), 0f);
            Stride(Mathf.Sin(_gone * 6.4f) * 24f * pace, pace);
        }

        private void Stride(float swing, float pace)
        {
            if (_legs[0] == null)
            {
                return;
            }

            Turn(_legs[0], Quaternion.Euler(-swing, 0f, 0f));
            Turn(_legs[1], Quaternion.Euler(-swing + (swing < 0f ? 26f : 8f) * pace, 0f, 0f));
            Turn(_legs[2], Quaternion.Euler(swing, 0f, 0f));
            Turn(_legs[3], Quaternion.Euler(swing + (swing > 0f ? 26f : 8f) * pace, 0f, 0f));
        }

        private void LateUpdate()
        {
            if (_gone >= 0f)
            {
                Walk();
            }

            Camera eye = Camera.main;
            if (eye == null || (skin != null && !skin.isVisible) || Vector3.Distance(eye.transform.position, transform.position) > StillBeyond)
            {
                return;
            }

            Pose(Time.time + _phase, Time.deltaTime, eye.transform.position);
        }

        /// <summary>Stands them as they are at a moment, with someone's eyes at a place. With no time gone by, their clothes come to rest too.</summary>
        public void Pose(float time, float step, Vector3 watcher)
        {
            Ready();
            Stand(time, step, watcher);
            if (step <= 0f && TryGetComponent(out Deepfall.World.LooseParts loose))
            {
                loose.Rehearse();
            }
        }

        private void Stand(float time, float step, Vector3 watcher)
        {
            if (_head == null || _left.Hand == null || _right.Hand == null)
            {
                return;
            }

            Vector3 to = transform.InverseTransformPoint(watcher) - transform.InverseTransformPoint(_head.position);
            float far = new Vector2(to.x, to.z).magnitude, side = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            bool seen = far < WatchFrom && Mathf.Abs(side) < 110f, near = far < Notice && seen;
            float ease = step <= 0f ? 1f : 1f - Mathf.Exp(-4.5f * step);
            _heed = Mathf.Lerp(_heed, near || habit == HubHabit.Wait || habit == HubHabit.Watch ? 1f : 0f, ease);

            if (habit == HubHabit.Sit && _legs[0] != null)
            {
                Turn(_legs[0], Quaternion.Euler(-84f, -9f, 0f));
                Turn(_legs[1], Quaternion.Euler(4f, -9f, 0f));
                Turn(_legs[2], Quaternion.Euler(-84f, 9f, 0f));
                Turn(_legs[3], Quaternion.Euler(-3f, 9f, 0f));
            }

            float busy = 1f - _heed, breath = Mathf.Sin(time * 1.5f), shift = Mathf.Sin(time * 0.37f);
            Work(time, out Vector3 left, out Vector3 right, out float wrist, out float bend);
            Rest(breath, out Vector3 easyLeft, out Vector3 easyRight);
            left = Vector3.Lerp(easyLeft, left, busy);
            right = Vector3.Lerp(easyRight, right, busy);

            bool look = seen && (near || Mathf.PerlinNoise(time * 0.13f, _phase) > 0.55f);
            _yaw = Mathf.Lerp(_yaw, look ? Mathf.Clamp(side, -68f, 68f) : 14f * shift * _heed, ease);
            float up = look ? Mathf.Clamp(-Mathf.Atan2(to.y, Mathf.Max(far, 0.5f)) * Mathf.Rad2Deg, -22f, 24f) : habit == HubHabit.Wait ? 16f : Mathf.Lerp(2f, 24f, busy);
            _nod = Mathf.Lerp(_nod, up, ease);

            float lean = Mathf.Lerp(habit == HubHabit.Wait ? 7f : 1f, bend, busy);
            Turn(_low, Quaternion.Euler(lean * 0.35f, _yaw * 0.06f, shift * 1.3f));
            Turn(_middle, Quaternion.Euler(lean * 0.7f, _yaw * 0.12f, shift * 0.6f));
            Turn(_chest, Quaternion.Euler(lean + breath * 0.9f, _yaw * 0.2f, -shift * 0.8f));
            Turn(_neck, Quaternion.Euler(lean * 0.6f + _nod * 0.4f, _yaw * 0.55f, 0f));
            Turn(_head, Quaternion.Euler(_nod, _yaw, shift * 1.2f));

            Mien(time, busy, look, side, to.y, far);
            Reach(_left, left, 0f);
            Reach(_right, right, wrist * busy);
            _left.Fingers.Pose(_left.Easy, _left.Busy, busy, time, leftHolds == HubGrasp.Loose ? 1f - busy * 0.7f : 0f);
            _right.Fingers.Pose(_right.Easy, _right.Busy, busy, time, rightHolds == HubGrasp.Loose ? 1f - busy * 0.7f : 0f);
        }

        /// <summary>Blinks, watches whoever is near, and frowns a little over the work.</summary>
        private void Mien(float time, float busy, bool look, float side, float up, float far)
        {
            if (_face == null)
            {
                return;
            }

            if (time > _nextBlink || _nextBlink > time + 8f)
            {
                _blinkFrom = time;
                _nextBlink = time + Mathf.Lerp(1.9f, 5.6f, Mathf.PerlinNoise(time * 3.7f, _phase * 5f));
            }

            float shut = Deepfall.Player.PlayerFigure.Lid(time - _blinkFrom);
            // The head has done most of the turning; the eyes do the rest.
            float across = look ? Mathf.Clamp((side - _yaw) / 25f, -1f, 1f) : (Mathf.PerlinNoise(Mathf.Floor(time * 0.7f) * 0.37f, _phase) - 0.5f) * 0.9f * _heed;
            float raise = look ? Mathf.Clamp((_nod + Mathf.Atan2(up, Mathf.Max(far, 0.5f)) * Mathf.Rad2Deg) / 25f, -0.7f, 0.7f) : -0.35f * busy;
            _face.SetBlendShapeWeight(_blink, shut * 100f);
            _face.SetBlendShapeWeight(_strain, busy * 22f * (1f - shut));
            _face.SetBlendShapeWeight(_side, across * 100f);
            _face.SetBlendShapeWeight(_up, raise * (1f - shut) * 100f);
        }

        /// <summary>Hands at ease: by the sides, or wherever suits them.</summary>
        private void Rest(float breath, out Vector3 left, out Vector3 right)
        {
            Vector3 at = habit == HubHabit.Watch ? new Vector3(0.23f, 1.03f, 0.15f) : habit == HubHabit.Wait ? new Vector3(0.05f, 0.98f, 0.235f) : new Vector3(0.31f, 0.86f, 0.1f);
            at = habit == HubHabit.Sit ? new Vector3(0.14f, 1.0f, 0.37f) : at;
            at.y += breath * 0.004f;
            left = new Vector3(-at.x, at.y, at.z);
            right = at;
        }

        /// <summary>Where the hands are in the middle of the work, how far the wrist has turned, and how bent the back is.</summary>
        private void Work(float t, out Vector3 left, out Vector3 right, out float wrist, out float bend)
        {
            left = new Vector3(-0.17f, 1.05f, 0.4f);
            right = new Vector3(0.17f, 1.05f, 0.4f);
            wrist = 0f;
            bend = 6f;
            switch (habit)
            {
                case HubHabit.Hammer:
                {
                    // Three blows, then a look at the work.
                    float at = Mathf.Repeat(t, 5.6f), beat = at / 0.95f;
                    float lift = beat < 3f ? Lift(Mathf.Repeat(beat, 1f)) : 0.12f;
                    if (Application.isPlaying && _raised > 0.5f && lift < 0.2f && beat < 1.2f && _heed < 0.5f)
                    {
                        // The first blow of each three brings the ring of them all.
                        Deepfall.Audio.GameAudio.PlayAt(Deepfall.Audio.Sound.AnvilWork, transform.position + Vector3.up, 0.4f, 24f);
                        _raised = 0f;
                    }

                    _raised = lift < 0.2f ? 0f : Mathf.Max(_raised, lift);
                    right = Vector3.Lerp(new Vector3(0.1f, 1.12f, 0.43f), new Vector3(0.24f, 1.4f, 0.26f), lift);
                    wrist = Mathf.Lerp(62f, -18f, lift);
                    left = new Vector3(-0.12f, 1.05f, 0.42f);
                    bend = 9f - lift * 5f;
                    break;
                }

                case HubHabit.Stitch:
                {
                    float at = Mathf.Repeat(t / 1.9f, 1f), draw = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(at * 2f, 1f));
                    left = new Vector3(-0.09f, 1.08f, 0.37f);
                    right = Vector3.Lerp(new Vector3(0.05f, 1.1f, 0.38f), new Vector3(0.25f, 1.27f, 0.32f), draw);
                    bend = 10f;
                    break;
                }

                case HubHabit.Count:
                {
                    // One coin after another, from one pile to the next.
                    float at = Mathf.Repeat(t / 1.15f, 1f), over = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(at * 2f, 1f));
                    right = new Vector3(Mathf.Lerp(0.24f, 0.03f, over), 1.05f + Mathf.Sin(over * Mathf.PI) * 0.06f, 0.42f);
                    left = new Vector3(-0.14f, 1.05f, 0.41f);
                    break;
                }

                case HubHabit.Grind:
                    left = new Vector3(-0.1f, 1.07f, 0.4f);
                    right = new Vector3(0.02f + Mathf.Cos(t * 3.4f) * 0.035f, 1.2f, 0.4f + Mathf.Sin(t * 3.4f) * 0.03f);
                    wrist = 40f;
                    bend = 9f;
                    break;

                case HubHabit.Mix:
                {
                    // Swirl it, and now and then hold it up to the light.
                    float hold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(t * 0.55f) * 3f - 1f));
                    var swirl = new Vector3(Mathf.Cos(t * 4.6f), 0f, Mathf.Sin(t * 4.6f)) * Mathf.Lerp(0.025f, 0.006f, hold);
                    right = Vector3.Lerp(new Vector3(0.1f, 1.16f, 0.38f), new Vector3(0.13f, 1.46f, 0.37f), hold) + swirl;
                    left = new Vector3(-0.18f, 1.05f, 0.4f);
                    bend = Mathf.Lerp(7f, 0f, hold);
                    break;
                }

                case HubHabit.Sweep:
                {
                    float at = Mathf.Repeat(t / 1.7f, 1f), pull = at < 0.6f ? Mathf.SmoothStep(0f, 1f, at / 0.6f) : 1f - Mathf.SmoothStep(0f, 1f, (at - 0.6f) / 0.4f);
                    right = new Vector3(Mathf.Lerp(0.2f, 0.02f, pull), 1.02f, Mathf.Lerp(0.27f, 0.36f, pull));
                    left = new Vector3(Mathf.Lerp(0.08f, -0.1f, pull), 1.27f, Mathf.Lerp(0.27f, 0.33f, pull));
                    bend = 13f;
                    break;
                }

                case HubHabit.Warm:
                {
                    float rub = Mathf.Sin(t * 5f) * 0.02f * Mathf.Clamp01(Mathf.Sin(t * 0.5f) * 3f);
                    left = new Vector3(-0.1f, 1.08f + rub, 0.44f);
                    right = new Vector3(0.1f, 1.08f - rub, 0.44f);
                    bend = 11f;
                    break;
                }

                case HubHabit.Sit:
                    left = new Vector3(-0.13f, 1.0f, 0.38f);
                    right = new Vector3(0.13f, 1.0f, 0.38f);
                    bend = 15f;
                    break;

                case HubHabit.Write:
                {
                    float line = Mathf.Repeat(t / 6f, 1f), across = line < 0.86f ? line / 0.86f : 1f - (line - 0.86f) / 0.14f;
                    right = new Vector3(Mathf.Lerp(-0.02f, 0.2f, across), 1.045f + (line < 0.86f ? 0.006f * Mathf.Sin(t * 13f) : 0.03f), 0.42f + 0.006f * Mathf.Sin(t * 9f));
                    left = new Vector3(-0.2f, 1.04f, 0.4f);
                    wrist = 20f;
                    bend = 11f;
                    break;
                }
            }
        }

        /// <summary>One blow from 0 to 1: a slow lift, a fast fall, and a moment's rest.</summary>
        private static float Lift(float at) => at < 0.55f ? Mathf.SmoothStep(0f, 1f, at / 0.55f) : at < 0.72f ? 1f - Mathf.Pow((at - 0.55f) / 0.17f, 2f) : 0f;

        private void Turn(Transform bone, Quaternion turn) => bone.rotation = transform.rotation * turn;

        private void Reach(Arm arm, Vector3 target, float wrist)
        {
            Quaternion body = transform.rotation;
            Vector3 from = Quaternion.Inverse(body) * (arm.Upper.position - transform.position), to = target * _size - from;
            float reach = Mathf.Clamp(to.magnitude, Mathf.Abs(arm.Long - arm.Short) + 0.01f, (arm.Long + arm.Short) * 0.995f);
            Vector3 way = to.normalized, elbow = Vector3.ProjectOnPlane(new Vector3(arm.Side * 0.55f, -0.6f, -0.75f), way).normalized;
            float along = (arm.Long * arm.Long - arm.Short * arm.Short + reach * reach) / (2f * reach);
            Vector3 bend = way * along + elbow * Mathf.Sqrt(Mathf.Max(0f, arm.Long * arm.Long - along * along));
            Vector3 first = bend.normalized, second = (way * reach - bend).normalized;

            // From arms held straight out, palms down, to hanging with palms inward; then on from there.
            Quaternion hang = Quaternion.Euler(0f, 0f, arm.Side * -90f);
            Quaternion upper = Quaternion.FromToRotation(Vector3.down, first) * hang;
            Quaternion fore = Quaternion.FromToRotation(first, second) * upper;
            arm.Upper.rotation = body * upper;
            arm.Fore.rotation = body * fore;
            arm.Hand.rotation = body * (Quaternion.AngleAxis(wrist, Vector3.right) * fore);

        }
    }
}
