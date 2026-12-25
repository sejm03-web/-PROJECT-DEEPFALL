using System.Collections.Generic;
using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// The wick or fuse of a bomb. In the hand it is dead until it is touched to the match; then it catches, spits and burns,
    /// and goes on burning as it flies.
    /// </summary>
    public sealed class FuseSparks : MonoBehaviour
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Dictionary<Mesh, Mesh> Flames = new Dictionary<Mesh, Mesh>();

        private Transform _flame;
        private SparkTrail _sparks;
        private Material _hot;
        private Light _glow;
        private float _lit = -1f;
        private bool _rag;

        /// <summary>Finds the flame on a bomb's model and puts it out. Null for a thing that doesn't burn.</summary>
        public static FuseSparks On(GameObject model)
        {
            if (model == null || !model.TryGetComponent(out MeshFilter filter) || !model.TryGetComponent(out MeshRenderer renderer))
            {
                return null;
            }

            Mesh mesh = filter.sharedMesh;
            Material[] paints = renderer.sharedMaterials;
            if (mesh == null || mesh.subMeshCount < 2 || paints.Length < 2 || !mesh.isReadable)
            {
                return null;
            }

            Bounds first = mesh.GetSubMesh(1).bounds;
            var tip = new Vector3(first.center.x, first.min.y + first.size.y * 0.12f, first.center.z);
            // Materials are given out in order, so the flames, which come last, are no longer drawn.
            renderer.sharedMaterials = new[] { paints[0] };
            var flame = new GameObject("Flame") { layer = model.layer };
            flame.transform.SetParent(model.transform, false);
            flame.transform.localPosition = tip;
            flame.AddComponent<MeshFilter>().sharedMesh = FlameOf(mesh, tip);
            var shown = flame.AddComponent<MeshRenderer>();
            var hot = new Material[paints.Length - 1];
            System.Array.Copy(paints, 1, hot, 0, hot.Length);
            shown.sharedMaterials = hot;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flame.SetActive(false);

            var fuse = model.AddComponent<FuseSparks>();
            (fuse._flame, fuse._hot, fuse._rag) = (flame.transform, hot[^1], hot.Length > 1);
            return fuse;
        }

        private static Mesh FlameOf(Mesh whole, Vector3 tip)
        {
            if (Flames.TryGetValue(whole, out Mesh known) && known != null)
            {
                return known;
            }

            Vector3[] points = whole.vertices, normals = whole.normals;
            var at = new List<Vector3>();
            var ways = new List<Vector3>();
            var parts = new List<int[]>();
            for (int sub = 1; sub < whole.subMeshCount; sub++)
            {
                int[] from = whole.GetTriangles(sub);
                var to = new int[from.Length];
                for (int i = 0; i < from.Length; i++)
                {
                    to[i] = at.Count;
                    at.Add(points[from[i]] - tip);
                    ways.Add(normals[from[i]]);
                }

                parts.Add(to);
            }

            var flame = new Mesh { name = "Flame", hideFlags = HideFlags.DontSave, subMeshCount = parts.Count };
            flame.SetVertices(at);
            flame.SetNormals(ways);
            for (int i = 0; i < parts.Count; i++)
            {
                flame.SetTriangles(parts[i], i);
            }

            flame.RecalculateBounds();
            Flames[whole] = flame;
            return flame;
        }

        /// <summary>It catches. One already burning just goes on.</summary>
        /// <param name="glow">Whether it lights what is near it. Something thrown may have a light of its own.</param>
        /// <param name="burning">Whether it was lit a while ago.</param>
        public void Light(bool glow = true, bool hiss = true, bool burning = false)
        {
            if (_lit >= 0f)
            {
                return;
            }

            _lit = burning ? 1f : 0f;
            _flame.gameObject.SetActive(true);
            _flame.localScale = Vector3.one * (burning ? 1f : 0.1f);
            if (!Application.isPlaying)
            {
                _flame.localScale = Vector3.one;
                return;
            }

            _sparks = SparkTrail.From(_flame, _hot, gameObject.layer);
            _sparks.Throw(burning ? 0 : 12);
            if (glow)
            {
                _glow = new GameObject("Glow").AddComponent<Light>();
                _glow.transform.SetParent(_flame.parent, false);
                _glow.type = LightType.Point;
                _glow.range = 2.2f;
                _glow.intensity = 0.04f;
                _glow.transform.position = _flame.position + Vector3.up * 0.13f;
                _glow.color = new Color(1f, 0.62f, 0.28f);
                _glow.shadows = LightShadows.None;
            }

            AudioClip sizzle = hiss ? GameAudio.ClipFor(Sound.FuseHiss) : null;
            if (sizzle != null)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.clip = sizzle;
                source.loop = true;
                source.volume = 0.6f;
                GameAudio.ConfigureSpatial(source, 12f);
                source.Play();
            }
        }

        private void Update()
        {
            if (_lit < 0f)
            {
                return;
            }

            _lit += Time.deltaTime;
            float flare = Mathf.Exp(-_lit * 9f), waver = Mathf.PerlinNoise(_lit * 17f, 0.3f);
            float full = Mathf.SmoothStep(0.1f, 1f, _lit / 0.13f) * (0.8f + 0.4f * waver);
            _flame.localScale = new Vector3(full, full * (0.85f + 0.5f * Mathf.PerlinNoise(_lit * 23f, 4f)), full);
            // A flame stands up, however the thing it is on is turned.
            _flame.rotation = Quaternion.Slerp(_flame.parent.rotation, Quaternion.FromToRotation(_flame.parent.up, Vector3.up) * _flame.parent.rotation, 0.7f);
            _sparks.Rate = (_rag ? 14f : 70f) + 90f * flare;
            if (_glow != null)
            {
                // Held off above it, and faint: a hand is only inches away.
                _glow.transform.position = _flame.position + Vector3.up * 0.13f;
                _glow.intensity = Mathf.Lerp(0.035f, 0.06f, waver) + 0.035f * flare;
            }
        }
    }

    /// <summary>Sparks from a fuse. They are left behind in the air, and last a moment longer than what they came from.</summary>
    public sealed class SparkTrail : MonoBehaviour
    {
        private const int Most = 40;

        private readonly Vector3[] _at = new Vector3[Most];
        private readonly Vector3[] _going = new Vector3[Most];
        private readonly float[] _left = new float[Most];
        private readonly Vector3[] _points = new Vector3[Most * 4];
        private Transform _source;
        private Vector3 _was;
        private Mesh _mesh;
        private float _due;
        private int _next;

        /// <summary>How many a second.</summary>
        public float Rate { get; set; }

        public static SparkTrail From(Transform source, Material hot, int layer)
        {
            var trail = new GameObject("Sparks") { layer = layer }.AddComponent<SparkTrail>();
            (trail._source, trail._was) = (source, source.position);
            trail._mesh = new Mesh { name = "Sparks", hideFlags = HideFlags.DontSave };
            trail._mesh.MarkDynamic();
            var order = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                (order[i * 6], order[i * 6 + 1], order[i * 6 + 2]) = (i * 4, i * 4 + 2, i * 4 + 1);
                (order[i * 6 + 3], order[i * 6 + 4], order[i * 6 + 5]) = (i * 4, i * 4 + 3, i * 4 + 2);
            }

            trail._mesh.SetVertices(trail._points);
            trail._mesh.SetTriangles(order, 0);
            trail.gameObject.AddComponent<MeshFilter>().sharedMesh = trail._mesh;
            var shown = trail.gameObject.AddComponent<MeshRenderer>();
            shown.sharedMaterial = hot;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shown.receiveShadows = false;
            return trail;
        }

        /// <summary>A number of them at once.</summary>
        public void Throw(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Spit(_source.position, 1.5f);
            }
        }

        private void Spit(Vector3 from, float hard)
        {
            Vector3 way = (_source.up * 0.7f + Random.insideUnitSphere).normalized;
            _at[_next] = from;
            _going[_next] = way * (Random.Range(0.35f, 1.3f) * hard);
            _left[_next] = Random.Range(0.09f, 0.3f);
            _next = (_next + 1) % Most;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Camera eye = Camera.main;
            if (_source != null)
            {
                Vector3 now = _source.position;
                _due += Rate * dt;
                for (int all = Mathf.Min((int)_due, Most), i = 0; i < all; i++)
                {
                    // Spread along the way it has come, so a fast one leaves a line and not a clump.
                    Spit(Vector3.Lerp(_was, now, (i + Random.value) / all), 1f);
                }

                _due -= (int)_due;
                _was = now;
            }

            bool any = false;
            Vector3 looking = eye != null ? eye.transform.forward : Vector3.forward;
            for (int i = 0; i < Most; i++)
            {
                _left[i] -= dt;
                if (_left[i] <= 0f)
                {
                    _points[i * 4] = _points[i * 4 + 1] = _points[i * 4 + 2] = _points[i * 4 + 3] = _at[i];
                    continue;
                }

                any = true;
                _going[i] += Physics.gravity * (0.45f * dt) - _going[i] * (2.5f * dt);
                _at[i] += _going[i] * dt;
                Vector3 tail = _going[i] * 0.014f, wide = Vector3.Cross(looking, _going[i]).normalized * (0.0009f + 0.0022f * Mathf.Min(_left[i], 0.2f) * 2f);
                (_points[i * 4], _points[i * 4 + 1], _points[i * 4 + 2], _points[i * 4 + 3]) = (_at[i] - wide, _at[i] + wide, _at[i] + wide * 0.3f - tail, _at[i] - wide * 0.3f - tail);
            }

            if (!any && _source == null)
            {
                Destroy(gameObject);
                return;
            }

            _mesh.SetVertices(_points);
            _mesh.RecalculateBounds();
        }

        private void OnDestroy() => Destroy(_mesh);
    }
}
