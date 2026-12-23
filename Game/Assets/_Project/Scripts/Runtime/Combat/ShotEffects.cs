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

        public static void Impact(Vector3 point, Vector3 normal, Material material, int puffs = 5)
        {
            for (int i = 0; i < puffs; i++)
            {
                Vector3 drift = (normal + Random.insideUnitSphere * 0.8f) * Random.Range(0.5f, 1.5f);
                Spawn("Dust", point + normal * 0.05f, Vector3.one * 0.05f, Vector3.one * Random.Range(0.15f, 0.3f), drift, Random.Range(0.4f, 0.8f), new Color(0.55f, 0.5f, 0.45f), material, false);
            }
        }

        /// <summary>A powder blast: a flash, a rolling fireball, flung grit and a pall of smoke.</summary>
        public static void Explosion(Vector3 point, float radius, Material material)
        {
            SoftPuff.Make("Flash", point, 1f, new Color(1f, 0.85f, 0.55f), 4f).Drift(Vector3.zero, radius * 0.8f, radius * 1.6f, 0.14f);
            for (int i = 0; i < 24; i++)
            {
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y) * 0.8f + 0.1f;
                bool fire = i < 10;
                SoftPuff puff = SoftPuff.Make(fire ? "Fireball" : "Smoke", point + way * 0.2f, 1f, fire ? new Color(1f, 0.42f, 0.1f, 0.9f) : new Color(0.2f, 0.19f, 0.18f, 0.75f), fire ? 2.5f : 0f);
                puff.Drift(way * radius * Random.Range(0.9f, 2.2f), radius * 0.15f, radius * Random.Range(0.5f, 0.85f), fire ? Random.Range(0.25f, 0.5f) : Random.Range(1.4f, 2.6f));
            }

            for (int i = 0; i < 14; i++)
            {
                Vector3 way = Random.onUnitSphere;
                way.y = Mathf.Abs(way.y);
                Spawn("Grit", point, Vector3.one * 0.05f, Vector3.one * Random.Range(0.05f, 0.1f), way * radius * Random.Range(2f, 4.5f), Random.Range(0.4f, 0.8f), new Color(0.35f, 0.31f, 0.27f), material, false);
            }

            Glow(point + Vector3.up * 0.4f, radius * 4f, 14f, new Color(1f, 0.7f, 0.35f), 0.14f);
        }

        /// <summary>Holy water bursting: a ring of pale light and bright drops.</summary>
        public static void Splash(Vector3 point, float radius, Color colour, Material material)
        {
            Spawn("Flash", point, Vector3.one * 0.2f, Vector3.one * radius * 0.6f, Vector3.zero, 0.12f, colour, material, true);
            for (int i = 0; i < 26; i++)
            {
                float angle = i * Mathf.PI * 2f / 26f;
                Vector3 way = new Vector3(Mathf.Cos(angle), Random.Range(0.15f, 0.9f), Mathf.Sin(angle));
                Spawn("Drop", point, Vector3.one * 0.05f, Vector3.one * Random.Range(0.06f, 0.15f), way * radius * Random.Range(1.4f, 2.6f), Random.Range(0.4f, 0.9f), colour, material, true);
            }

            Glow(point + Vector3.up * 0.4f, radius * 3f, 6f, colour, 0.35f);
        }

        private static void Glow(Vector3 position, float range, float intensity, Color colour, float seconds)
        {
            var light = new GameObject("BurstLight").AddComponent<Light>();
            light.transform.position = position;
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = colour;
            light.shadows = LightShadows.None;
            Destroy(light.gameObject, seconds);
        }

        /// <summary>Destroys something, in play or in a test.</summary>
        public static void Drop(Object thing)
        {
            if (Application.isPlaying)
            {
                Destroy(thing);
            }
            else
            {
                DestroyImmediate(thing);
            }
        }

        /// <summary>A simple painted shape without a shadow.</summary>
        public static GameObject Shape(PrimitiveType type, string name, Color colour, Material material, float glow, bool solid = false)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            if (!solid)
            {
                shape.GetComponent<Collider>().enabled = false;
                Drop(shape.GetComponent<Collider>());
            }

            var renderer = shape.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", colour);
            block.SetColor("_EmissionColor", colour * glow);
            renderer.SetPropertyBlock(block);
            return shape;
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
