using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Eyes that burn like embers deep in their sockets (0.13.1): a small round coal with a soft glow in front of it. Low
    /// while the enemy is calm, bright once it has seen someone, and out when it's dead or lying in wait. The colour tells
    /// the kinds apart. The red flare before a blow still comes from <see cref="EnemyVisuals"/>.
    /// </summary>
    public sealed class Embers
    {
        public const float Calm = 0.4f;
        public const float Roused = 1.5f;

        public static readonly Color Dead = new Color(1f, 0.47f, 0.1f);
        public static readonly Color Drowned = new Color(0.5f, 0.9f, 0.24f);
        public static readonly Color Ghostly = new Color(0.14f, 0.95f, 0.85f);

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] private static Mesh _coal;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] private static Mesh _halo;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] private static Material _soft;

        private readonly Renderer[] _eyes;
        private readonly Renderer[] _halos;
        private readonly Color _colour;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private float _heat;

        /// <summary>Makes round embers of these eyes. <paramref name="kind"/> is the enemy definition's name.</summary>
        public Embers(Renderer[] eyes, string kind)
        {
            _eyes = eyes;
            _halos = new Renderer[eyes.Length];
            _colour = ColourOf(kind);
            for (int i = 0; i < eyes.Length; i++)
            {
                eyes[i].GetComponent<MeshFilter>().sharedMesh = Coal();
                eyes[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _halos[i] = Halo(eyes[i].transform);
            }
        }

        /// <summary>Whether a part is an eye, by its name.</summary>
        public static bool IsEye(Renderer part) => part != null && part.name.StartsWith("Eye_") && part.GetComponent<MeshFilter>() != null;

        public static Color ColourOf(string kind) => kind == "DrownedHollow" ? Drowned : kind == "Wraith" ? Ghostly : Dead;

        /// <summary>How brightly eyes burn in a state: out, low, or bright once someone has been seen.</summary>
        public static float HeatIn(EnemyState state)
        {
            switch (state)
            {
                case EnemyState.Dead:
                case EnemyState.Dormant:
                    return 0f;
                case EnemyState.Idle:
                case EnemyState.Returning:
                    return Calm;
                default:
                    return Roused;
            }
        }

        /// <summary>Eases towards a state's heat, then shows it, given over to <paramref name="flare"/> as that nears 1.</summary>
        public void Burn(EnemyState state, float dt, Color flare, float flaring)
        {
            // Kindles fast, so being seen is plain; dies down slowly.
            float to = HeatIn(state);
            _heat = Mathf.MoveTowards(_heat, to, dt * (to > _heat ? 6f : 2f));
            Show(_heat, flare, flaring);
        }

        public void Show(float heat, Color flare = default, float flaring = 0f)
        {
            Color glow = Color.Lerp(_colour * heat, flare, flaring);
            Color coal = Color.Lerp(_colour * Mathf.Clamp01(heat), flare, flaring);
            coal.a = 1f;
            float peak = Mathf.Max(glow.r, glow.g, glow.b, 0.001f);
            Color soft = glow / Mathf.Max(peak, 1f);
            soft.a = Mathf.Clamp01(peak * 0.2f);
            for (int i = 0; i < _eyes.Length; i++)
            {
                if (_eyes[i] == null)
                {
                    continue;
                }

                _block.Clear();
                _block.SetColor(BaseColour, coal);
                _block.SetColor(Emission, glow);
                _eyes[i].SetPropertyBlock(_block);
                if (_halos[i] != null)
                {
                    _halos[i].enabled = _eyes[i].enabled && peak > 0.02f;
                    _block.Clear();
                    _block.SetColor(BaseColour, soft);
                    _halos[i].SetPropertyBlock(_block);
                }
            }
        }

        private static Renderer Halo(Transform eye)
        {
            if (_soft == null)
            {
                _soft = Resources.Load<Material>("Effects/GroundGlow");
            }

            if (_soft == null)
            {
                return null;
            }

            if (_halo == null)
            {
                // Faces forwards, just ahead of the coal; sizes are in coals across.
                const float half = 1.75f, ahead = 0.62f;
                _halo = new Mesh { name = "EmberHalo" };
                _halo.vertices = new[] { new Vector3(-half, -half, ahead), new Vector3(-half, half, ahead), new Vector3(half, half, ahead), new Vector3(half, -half, ahead) };
                _halo.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
                _halo.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
                _halo.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            }

            var halo = new GameObject("EmberHalo", typeof(MeshFilter), typeof(MeshRenderer));
            halo.transform.SetParent(eye, false);
            halo.GetComponent<MeshFilter>().sharedMesh = _halo;
            var renderer = halo.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _soft;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>A small smooth ball, one unit across.</summary>
        private static Mesh Coal()
        {
            if (_coal != null)
            {
                return _coal;
            }

            const int around = 10, up = 6;
            var points = new Vector3[(around + 1) * (up + 1)];
            var normals = new Vector3[points.Length];
            var faces = new int[around * up * 6];
            for (int y = 0, n = 0; y <= up; y++)
            {
                float tilt = Mathf.PI * y / up;
                for (int x = 0; x <= around; x++, n++)
                {
                    float turn = 2f * Mathf.PI * x / around;
                    normals[n] = new Vector3(Mathf.Sin(tilt) * Mathf.Cos(turn), Mathf.Cos(tilt), Mathf.Sin(tilt) * Mathf.Sin(turn));
                    points[n] = normals[n] * 0.5f;
                }
            }

            for (int y = 0, n = 0; y < up; y++)
            {
                for (int x = 0; x < around; x++, n += 6)
                {
                    int a = y * (around + 1) + x, b = a + around + 1;
                    faces[n] = a;
                    faces[n + 1] = a + 1;
                    faces[n + 2] = b;
                    faces[n + 3] = b;
                    faces[n + 4] = a + 1;
                    faces[n + 5] = b + 1;
                }
            }

            _coal = new Mesh { name = "Ember", vertices = points, normals = normals, triangles = faces };
            _coal.RecalculateBounds();
            return _coal;
        }
    }
}
