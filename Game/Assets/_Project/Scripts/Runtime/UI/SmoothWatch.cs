using System.Collections.Generic;
using System.Linq;
using System.Text;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.UI
{
    /// <summary>
    /// Testing (-deepfallSmooth): measures how smooth the game is. Frame times, with the slowest ones and what they made;
    /// joints that jump in a single frame; and enemies and friends that move in fits and starts.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SmoothWatch : MonoBehaviour
    {
        /// <summary>A joint turning this far in one frame, and far more than just before and after, is a jump.</summary>
        private const float JumpAngle = 10f;
        private const float JumpRatio = 4f;

        private sealed class Joint
        {
            public Transform Bone;
            public Quaternion Was;
            public float Before, Last;
        }

        private sealed class Body
        {
            public string Name;
            public Transform Root;
            public EnemyController Enemy;
            public List<Joint> Joints = new List<Joint>();
            public Vector3 At;
            public float Pace;
            public int Seen;
            public EnemyState Was;
            public int Uneven;
            public int Told;
            public readonly Queue<string> Steps = new Queue<string>();
        }

        private readonly List<float> _frames = new List<float>();
        private readonly List<(float ms, string what)> _slow = new List<(float, string)>();
        private readonly Dictionary<Transform, Body> _bodies = new Dictionary<Transform, Body>();
        private readonly Dictionary<string, (int count, float most)> _jumps = new Dictionary<string, (int, float)>();
        private readonly Dictionary<string, (int moving, int uneven)> _paces = new Dictionary<string, (int, int)>();
        private long _held;
        private long _madeInAll;
        private float _look;
        private string _changed = string.Empty;
        private int _changedAt;

        /// <summary>What a test has just done, told beside a slow frame.</summary>
        public string Doing { get; set; } = string.Empty;
        private int _collections;

        public static SmoothWatch Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnLaunch()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallSmooth") >= 0)
            {
                Current = new GameObject("SmoothWatch").AddComponent<SmoothWatch>();
                DontDestroyOnLoad(Current.gameObject);
            }
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnScene;
        }

        private void OnDisable()
        {
            Tell("at the end");
            SceneManager.sceneLoaded -= OnScene;
        }

        private void OnScene(Scene scene, LoadSceneMode mode) => _bodies.Clear();

        private void OnApplicationQuit() => Tell("at the end");

        /// <summary>Logs everything since the last time, and starts again.</summary>
        public void Tell(string label)
        {
            if (_frames.Count > 30)
            {
                float[] sorted = _frames.OrderBy(ms => ms).ToArray();
                float At(float share) => sorted[Mathf.Min(sorted.Length - 1, (int)(sorted.Length * share))];
                Debug.Log($"DEEPFALL: smooth {label}: {sorted.Length} frames, half under {At(0.5f):0.0} ms, 95% {At(0.95f):0.0}, 99% {At(0.99f):0.0}, slowest {sorted[sorted.Length - 1]:0.0}; "
                    + $"over 16.7 ms: {sorted.Count(ms => ms > 16.7f)}, over 33 ms: {sorted.Count(ms => ms > 33.3f)}; {_madeInAll / 1024f / sorted.Length:0.0} KB made a frame");
                foreach ((float ms, string what) in _slow.OrderByDescending(slow => slow.ms).Take(8))
                {
                    Debug.Log($"DEEPFALL: smooth {label}: slow {ms:0.0} ms, {what}");
                }

                foreach (KeyValuePair<string, (int count, float most)> jump in _jumps.OrderByDescending(pair => pair.Value.count).Take(14))
                {
                    Debug.Log($"DEEPFALL: smooth {label}: jump {jump.Key}: {jump.Value.count} times, {jump.Value.most:0} degrees at most");
                }

                var paces = new StringBuilder();
                foreach (KeyValuePair<string, (int moving, int uneven)> pace in _paces.Where(pair => pair.Value.moving > 60))
                {
                    paces.Append($"{pace.Key} {pace.Value.uneven * 100f / pace.Value.moving:0.0}% of {pace.Value.moving}; ");
                }

                Debug.Log($"DEEPFALL: smooth {label}: uneven steps: {paces}");
            }

            _frames.Clear();
            _slow.Clear();
            _jumps.Clear();
            _paces.Clear();
            _madeInAll = 0;
        }

        private void LateUpdate()
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            _frames.Add(ms);
            long held = System.GC.GetTotalMemory(false);
            long made = System.Math.Max(0, held - _held);
            _held = held;
            _madeInAll += made;
            int collections = System.GC.CollectionCount(0);
            if (ms > 12f)
            {
                Vector3 at = Players.Local != null ? Players.Local.transform.position : Vector3.zero;
                _slow.Add((ms, $"at {Time.timeSinceLevelLoad:0.0} s, {at.x:0} {at.z:0}, {made / 1024f:0} KB made{(collections != _collections ? ", memory cleared" : string.Empty)}; {Doing}; {(Time.frameCount - _changedAt < 4 ? _changed : string.Empty)}"));
            }

            _collections = collections;
            if (Time.unscaledTime > _look)
            {
                _look = Time.unscaledTime + 1f;
                Find();
            }
        }

        private void Find()
        {
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                Watch(enemy.transform, enemy.Definition != null ? enemy.Definition.name : enemy.name, enemy);
            }

            foreach (PlayerFigure figure in FindObjectsByType<PlayerFigure>())
            {
                bool own = Players.Local != null && figure.transform.root == Players.Local.transform.root;
                Watch(figure.transform, own ? "own body" : "friend", null);
            }
        }

        private void Watch(Transform root, string label, EnemyController enemy)
        {
            if (_bodies.ContainsKey(root))
            {
                return;
            }

            var body = new Body { Name = label, Root = root, Enemy = enemy, At = root.position };
            foreach (Transform bone in root.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(skin => skin.bones).Where(bone => bone != null).Distinct())
            {
                body.Joints.Add(new Joint { Bone = bone, Was = bone.localRotation });
            }

            _bodies.Add(root, body);
        }

        /// <summary>After everything has moved, as it is about to be drawn.</summary>
        private void OnRenderedFrame()
        {
            float now = Time.deltaTime;
            if (now <= 0f)
            {
                return;
            }

            foreach (Body body in _bodies.Values)
            {
                if (body.Root == null || !body.Root.gameObject.activeInHierarchy)
                {
                    continue;
                }

                body.Seen++;
                if (body.Enemy != null && body.Enemy.State != body.Was)
                {
                    _changed = $"{body.Name} from {body.Was} to {body.Enemy.State}";
                    _changedAt = Time.frameCount;
                    body.Was = body.Enemy.State;
                }

                string doing = body.Enemy != null ? body.Enemy.State.ToString() : "-";
                foreach (Joint joint in body.Joints)
                {
                    if (joint.Bone == null)
                    {
                        continue;
                    }

                    Quaternion is_ = joint.Bone.localRotation;
                    float turned = Quaternion.Angle(joint.Was, is_);
                    joint.Was = is_;
                    if (body.Seen > 3 && joint.Last > JumpAngle && joint.Last > JumpRatio * (Mathf.Max(joint.Before, turned) + 1f))
                    {
                        string key = $"{body.Name} {doing} {joint.Bone.name}";
                        _jumps.TryGetValue(key, out (int count, float most) had);
                        _jumps[key] = (had.count + 1, Mathf.Max(had.most, joint.Last));
                    }

                    joint.Before = joint.Last;
                    joint.Last = turned;
                }

                Vector3 step = body.Root.position - body.At;
                body.At = body.Root.position;
                step.y = 0f;
                float speed = step.magnitude / now;
                if (speed < 15f)
                {
                    if (body.Pace > 1f)
                    {
                        bool uneven = speed < body.Pace * 0.4f || speed > body.Pace * 1.8f;
                        string kind = $"{body.Name} {doing}";
                        _paces.TryGetValue(kind, out (int moving, int uneven) pace);
                        _paces[kind] = (pace.moving + 1, pace.uneven + (uneven ? 1 : 0));
                        body.Steps.Enqueue($"{speed:0.0}");
                        if (body.Steps.Count > 24)
                        {
                            body.Steps.Dequeue();
                        }

                        body.Uneven = uneven ? body.Uneven + 1 : Mathf.Max(0, body.Uneven - 1);
                        if (body.Uneven > 8 && body.Told < 3 && body.Enemy != null)
                        {
                            body.Told++;
                            body.Uneven = 0;
                            float apart = Players.Local != null ? Vector3.Distance(body.Root.position, Players.Local.transform.position) : -1f;
                            Debug.Log($"DEEPFALL: smooth steps of {kind}, {apart:0.00} m off: {string.Join(" ", body.Steps)}");
                        }
                    }

                    body.Pace = Mathf.Lerp(body.Pace, speed, 1f - Mathf.Exp(-now * 10f));
                }
            }
        }

        private void Start() => StartCoroutine(EachFrame());

        private System.Collections.IEnumerator EachFrame()
        {
            var end = new WaitForEndOfFrame();
            while (true)
            {
                yield return end;
                OnRenderedFrame();
            }
        }
    }
}
