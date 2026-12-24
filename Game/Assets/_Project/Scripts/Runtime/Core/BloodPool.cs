using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>One kind of mark on floors and walls: a fixed number of flat pictures in one mesh, drawn at once (0.17.3).</summary>
    public sealed class BloodPool : MonoBehaviour
    {
        /// <summary>Seconds a mark stays, and how many of those it takes to dry away.</summary>
        public const float Life = 180f;
        private const float Fade = 12f;
        private const float Spread = 0.18f;

        private Vector3[] _points;
        private Vector3[] _normals;
        private Vector2[] _places;
        private Vector3[] _middle;
        private Vector3[] _along;
        private Vector3[] _up;
        private float[] _born;
        private Mesh _mesh;
        private int _next;
        private bool _changed;
        private float _look;

        /// <summary>How many are to be seen now.</summary>
        public int Shown { get; private set; }

        public void Begin(int places, Material look)
        {
            _points = new Vector3[places * 4];
            _normals = new Vector3[places * 4];
            _places = new Vector2[places * 4];
            _middle = new Vector3[places];
            _along = new Vector3[places];
            _up = new Vector3[places];
            _born = new float[places];
            var triangles = new int[places * 6];
            for (int i = 0; i < places; i++)
            {
                _born[i] = float.NegativeInfinity;
                int[] corners = { 0, 1, 2, 0, 2, 3 };
                for (int c = 0; c < 6; c++)
                {
                    triangles[i * 6 + c] = i * 4 + corners[c];
                }
            }

            _mesh = new Mesh { name = "Marks" };
            _mesh.MarkDynamic();
            _mesh.vertices = _points;
            _mesh.normals = _normals;
            _mesh.uv = _places;
            _mesh.triangles = triangles;
            // It covers the whole floor, wherever marks fall.
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var shown = gameObject.AddComponent<MeshRenderer>();
            shown.sharedMaterial = look;
            shown.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Lays a mark on a surface: its middle, the way out, the way its width lies, and how wide it is.</summary>
        public void Add(Vector3 at, Vector3 normal, Vector3 along, float width, BloodMark mark)
        {
            int i = _next;
            _next = (_next + 1) % _born.Length;
            along = along.normalized;
            Vector3 up = Vector3.Cross(along, normal);
            if (mark == BloodMark.Wall)
            {
                // Up the wall, whichever side it is seen from; the splash is near the top of its picture.
                up = Vector3.ProjectOnPlane(Vector3.up, normal).normalized;
                along = Vector3.Cross(normal, up);
                at -= up * (width * 0.22f);
            }

            // Each a little higher than the last, so that they never flicker where they cross.
            _middle[i] = at + normal * (0.006f + i % 8 * 0.0006f);
            _along[i] = along * (width * 0.5f);
            _up[i] = up * (width * 0.5f);
            _born[i] = Time.time;
            Vector2 corner = WoundRules.Corner(mark, Random.Range(0, 4));
            const float Quarter = 1f / WoundRules.Across;
            _places[i * 4] = corner;
            _places[i * 4 + 1] = corner + new Vector2(0f, Quarter);
            _places[i * 4 + 2] = corner + new Vector2(Quarter, Quarter);
            _places[i * 4 + 3] = corner + new Vector2(Quarter, 0f);
            for (int c = 0; c < 4; c++)
            {
                _normals[i * 4 + c] = normal;
            }

            _changed = true;
        }

        private void LateUpdate()
        {
            bool settling = _changed;
            if (!settling && Time.time < _look)
            {
                return;
            }

            Shown = 0;
            _look = Time.time + 0.5f;
            for (int i = 0; i < _born.Length; i++)
            {
                float age = Time.time - _born[i];
                // It spreads as it lands, and dries away at the end.
                float size = age >= Life ? 0f : Mathf.Lerp(0.35f, 1f, age / Spread) * Mathf.Clamp01((Life - age) / Fade);
                Shown += size > 0f ? 1 : 0;
                if (age < Spread)
                {
                    _look = 0f;
                }

                Vector3 along = _along[i] * size;
                Vector3 up = _up[i] * size;
                _points[i * 4] = _middle[i] - along - up;
                _points[i * 4 + 1] = _middle[i] - along + up;
                _points[i * 4 + 2] = _middle[i] + along + up;
                _points[i * 4 + 3] = _middle[i] + along - up;
            }

            _mesh.SetVertices(_points);
            if (_changed)
            {
                _mesh.SetNormals(_normals);
                _mesh.SetUVs(0, _places);
                _changed = false;
            }
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }
    }
}
