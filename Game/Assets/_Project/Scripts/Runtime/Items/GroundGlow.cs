using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// The soft pool of colour under something lying on the floor (0.12.4). It lights nothing, so the thing itself keeps
    /// its own colours. It stays flat on the floor as the thing tumbles, and breathes gently.
    /// </summary>
    public sealed class GroundGlow : MonoBehaviour
    {
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] private static Material _soft;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] private static Mesh _quad;

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Collider _over;
        private Color _colour;

        public static GroundGlow Under(Collider over, Color colour, float strength)
        {
            if (_soft == null)
            {
                _soft = Resources.Load<Material>("Effects/GroundGlow");
            }

            if (_quad == null)
            {
                _quad = Flat();
            }

            if (_soft == null || over == null)
            {
                return null;
            }

            var pool = new GameObject("RarityGlow", typeof(MeshFilter), typeof(MeshRenderer));
            pool.transform.SetParent(over.transform, false);
            pool.GetComponent<MeshFilter>().sharedMesh = _quad;
            var glow = pool.AddComponent<GroundGlow>();
            glow._renderer = pool.GetComponent<MeshRenderer>();
            glow._renderer.sharedMaterial = _soft;
            glow._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow._renderer.receiveShadows = false;
            glow._block = new MaterialPropertyBlock();
            glow._over = over;
            colour.a = Mathf.Clamp01(strength * 0.3f);
            glow._colour = colour;
            glow.Settle();
            return glow;
        }

        private static Mesh Flat()
        {
            var mesh = new Mesh { name = "GroundGlow" };
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return mesh;
        }

        private void LateUpdate()
        {
            if (_over == null)
            {
                return;
            }

            Settle();
        }

        private void Settle()
        {
            Bounds bounds = _over.bounds;
            transform.SetPositionAndRotation(new Vector3(bounds.center.x, bounds.min.y + 0.012f, bounds.center.z), Quaternion.identity);
            Vector3 parent = transform.parent.lossyScale;
            float size = Mathf.Max(bounds.size.x, bounds.size.z) + 0.38f;
            transform.localScale = new Vector3(size / Mathf.Max(parent.x, 0.001f), 1f, size / Mathf.Max(parent.z, 0.001f));
            Color shown = _colour;
            shown.a *= 0.8f + 0.2f * Mathf.Sin(Time.time * 2.5f);
            _block.SetColor(BaseColour, shown);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
