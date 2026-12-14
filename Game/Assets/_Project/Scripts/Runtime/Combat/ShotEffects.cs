using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Placeholder gunshot effects made of greybox shapes: a puff of smoke and a flash at the muzzle,
    /// a brief streak along the shot, and a burst of dust where it lands.
    /// </summary>
    public sealed class ShotEffects : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _life;
        private float _age;
        private Vector3 _startScale;
        private Vector3 _endScale;

        public static void MuzzleBlast(Vector3 position, Vector3 direction, Material material)
        {
            Spawn("Flash", position, Vector3.one * 0.12f, Vector3.one * 0.35f, Vector3.zero, 0.06f, new Color(1f, 0.85f, 0.5f), material, true);
            for (int i = 0; i < 6; i++)
            {
                Vector3 drift = direction * Random.Range(0.6f, 2.2f) + Random.insideUnitSphere * 0.35f + Vector3.up * 0.15f;
                Spawn("Smoke", position + direction * 0.1f, Vector3.one * 0.1f, Vector3.one * Random.Range(0.35f, 0.6f), drift, Random.Range(0.9f, 1.6f), new Color(0.75f, 0.74f, 0.72f), material, false);
            }

            var light = new GameObject("MuzzleLight").AddComponent<Light>();
            light.transform.position = position;
            light.type = LightType.Point;
            light.range = 6f;
            light.intensity = 6f;
            light.color = new Color(1f, 0.75f, 0.4f);
            light.shadows = LightShadows.None;
            Destroy(light.gameObject, 0.06f);
        }

        public static void Tracer(Vector3 from, Vector3 to, Material material)
        {
            Vector3 delta = to - from;
            if (delta.sqrMagnitude < 0.01f)
            {
                return;
            }

            ShotEffects streak = Spawn("Tracer", from + delta * 0.5f, new Vector3(0.012f, 0.012f, delta.magnitude), new Vector3(0.002f, 0.002f, delta.magnitude), Vector3.zero, 0.08f, new Color(1f, 0.9f, 0.7f), material, true);
            streak.transform.rotation = Quaternion.LookRotation(delta);
        }

        public static void Impact(Vector3 point, Vector3 normal, Material material)
        {
            for (int i = 0; i < 5; i++)
            {
                Vector3 drift = (normal + Random.insideUnitSphere * 0.8f) * Random.Range(0.5f, 1.5f);
                Spawn("Dust", point + normal * 0.05f, Vector3.one * 0.05f, Vector3.one * Random.Range(0.15f, 0.3f), drift, Random.Range(0.4f, 0.8f), new Color(0.55f, 0.5f, 0.45f), material, false);
            }
        }

        private static ShotEffects Spawn(string name, Vector3 position, Vector3 startScale, Vector3 endScale, Vector3 velocity, float life, Color colour, Material material, bool glow)
        {
            GameObject shape = GameObject.CreatePrimitive(name == "Tracer" ? PrimitiveType.Cube : PrimitiveType.Sphere);
            shape.name = name;
            Destroy(shape.GetComponent<Collider>());
            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_EmissionColor", glow ? colour * 4f : Color.black);
            renderer.SetPropertyBlock(block);

            shape.transform.position = position;
            shape.transform.localScale = startScale;
            var effect = shape.AddComponent<ShotEffects>();
            effect._velocity = velocity;
            effect._life = life;
            effect._startScale = startScale;
            effect._endScale = endScale;
            return effect;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float t = _life > 0f ? _age / _life : 1f;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += _velocity * Time.deltaTime;
            _velocity *= 1f - Mathf.Min(1f, 2.5f * Time.deltaTime);

            // Grows to full size, then shrinks away over the last part of its life.
            float grow = Mathf.Clamp01(t * 3f);
            float fade = t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f;
            transform.localScale = Vector3.Lerp(_startScale, _endScale, grow) * fade;
        }
    }
}
