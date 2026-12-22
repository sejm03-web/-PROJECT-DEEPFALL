using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Drops of blood on the floor under anything that is bleeding, so you can see a wound you opened and
    /// follow a bleeding enemy. Each drop is a small flat dark-red disc that fades after a while; only a
    /// limited number exist at once, the oldest going first.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BloodDrips
    {
        /// <summary>Seconds between drops while bleeding.</summary>
        public const float Interval = 0.45f;

        private const int MaxDrops = 80;
        private const float Life = 25f;
        private const float FadeTime = 5f;

        private static readonly Queue<(Transform drop, float born)> Drops = new Queue<(Transform, float)>();
        private static Material _material;
        private static Material _dust;
        private static readonly RaycastHit[] Below = new RaycastHit[8];
        private static Mesh _mesh;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>Drops one splash of blood on the ground below a point. Returns false if there is no ground close below.</summary>
        public static bool Drop(Vector3 from) => Splash(from, Random.Range(0.12f, 0.3f), false);

        /// <summary>
        /// A mark on the ground below a point: blood, or the dust of old bones. Returns false if there is no ground
        /// close below, or blood is turned off.
        /// </summary>
        public static bool Splash(Vector3 from, float size, bool dust)
        {
            if (!dust && !Deepfall.Audio.GameSettings.Blood)
            {
                return false;
            }

            if (!FindGround(from + Vector3.up * 0.3f, out RaycastHit hit))
            {
                return false;
            }

            Prune();
            if (Drops.Count >= MaxDrops)
            {
                Transform oldest = Drops.Dequeue().drop;
                if (oldest != null)
                {
                    Object.Destroy(oldest.gameObject);
                }
            }

            var drop = new GameObject("BloodDrop");
            drop.AddComponent<MeshFilter>().sharedMesh = DiscMesh();
            var renderer = drop.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = dust ? DustMaterial() : BloodMaterial();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;

            drop.transform.SetPositionAndRotation(hit.point + hit.normal * 0.01f, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            drop.transform.localScale = new Vector3(size, 1f, size * Random.Range(0.7f, 1.1f));
            drop.AddComponent<BloodDropFade>().Begin(Life, FadeTime);
            Drops.Enqueue((drop.transform, Time.time));
            return true;
        }

        /// <summary>The floor below, seen past anyone standing or lying on it.</summary>
        private static bool FindGround(Vector3 from, out RaycastHit ground)
        {
            ground = default;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(from, Vector3.down, Below, 3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Below[i].distance < best && Below[i].collider.GetComponentInParent<Health>() == null)
                {
                    best = Below[i].distance;
                    ground = Below[i];
                }
            }

            return best < float.MaxValue;
        }

        private static void Prune()
        {
            while (Drops.Count > 0 && Drops.Peek().drop == null)
            {
                Drops.Dequeue();
            }
        }

        private static Material BloodMaterial()
        {
            if (_material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }
                _material = new Material(shader) { name = "Blood" };
                _material.SetColor(BaseColorId, new Color(0.28f, 0.02f, 0.02f));
                _material.SetFloat("_Smoothness", 0.3f);
            }

            return _material;
        }

        private static Material DustMaterial()
        {
            if (_dust == null)
            {
                _dust = new Material(BloodMaterial()) { name = "BoneDust" };
                _dust.SetColor(BaseColorId, new Color(0.5f, 0.47f, 0.4f));
                _dust.SetFloat("_Smoothness", 0.05f);
            }

            return _dust;
        }

        /// <summary>A flat disc, one unit across, facing up.</summary>
        private static Mesh DiscMesh()
        {
            if (_mesh != null)
            {
                return _mesh;
            }

            const int sides = 12;
            var vertices = new Vector3[sides + 1];
            var triangles = new int[sides * 3];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                float wobble = 0.4f + 0.1f * Mathf.Sin(i * 2.7f);
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * wobble, 0f, Mathf.Sin(angle) * wobble);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i == sides - 1 ? 1 : i + 2;
                triangles[i * 3 + 2] = i + 1;
            }

            _mesh = new Mesh { name = "BloodDisc", vertices = vertices, triangles = triangles };
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            return _mesh;
        }
    }

    /// <summary>Shrinks a blood drop away at the end of its life, then removes it.</summary>
    public sealed class BloodDropFade : MonoBehaviour
    {
        private float _dieAt;
        private float _fade;
        private Vector3 _scale;

        public void Begin(float life, float fade)
        {
            _dieAt = Time.time + life;
            _fade = fade;
            _scale = transform.localScale;
        }

        private void Update()
        {
            float left = _dieAt - Time.time;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (left < _fade)
            {
                transform.localScale = _scale * (left / _fade);
            }
        }
    }
}
