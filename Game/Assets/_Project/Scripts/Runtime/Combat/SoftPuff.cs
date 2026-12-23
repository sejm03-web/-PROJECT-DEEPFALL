using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A soft-edged puff that always faces the camera (0.7.3), for smoke and blasts. Moved and faded by whoever made it,
    /// or left to drift, swell and fade by itself.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SoftPuff : MonoBehaviour
    {
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        private static Material _soft;

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private Color _colour;
        private float _glow;
        private float _turn;
        private float _spin;
        private Vector3 _velocity;
        private float _from;
        private float _to;
        private float _life;
        private float _age;

        public static SoftPuff Make(string name, Vector3 position, float size, Color colour, float glow)
        {
            if (_soft == null)
            {
                _soft = Resources.Load<Material>("Effects/SoftPuff");
            }

            GameObject quad = ShotEffects.Shape(PrimitiveType.Quad, name, colour, _soft, glow);
            quad.transform.position = position;
            quad.transform.localScale = Vector3.one * size;
            var puff = quad.AddComponent<SoftPuff>();
            puff._renderer = quad.GetComponent<MeshRenderer>();
            puff._renderer.receiveShadows = false;
            puff._block = new MaterialPropertyBlock();
            puff._colour = colour;
            puff._glow = glow;
            puff._turn = Random.Range(0f, 360f);
            puff._spin = Random.Range(-14f, 14f);
            puff.Fade(1f);
            return puff;
        }

        /// <summary>Sends it off by itself: it swells from one size to another as it slows and fades.</summary>
        public void Drift(Vector3 velocity, float from, float to, float life)
        {
            _velocity = velocity;
            _from = from;
            _to = to;
            _life = life;
            transform.localScale = Vector3.one * from;
        }

        /// <summary>How thick it is, from 0 (gone) to 1.</summary>
        public void Fade(float thickness)
        {
            Color shown = _colour;
            shown.a *= thickness;
            _block.SetColor(BaseColour, shown);
            _block.SetColor(Emission, _colour * _glow);
            _renderer.SetPropertyBlock(_block);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_life > 0f)
            {
                _age += dt;
                if (_age >= _life)
                {
                    Destroy(gameObject);
                    return;
                }

                float t = _age / _life;
                transform.position += _velocity * dt;
                _velocity *= Mathf.Exp(-3f * dt);
                transform.localScale = Vector3.one * Mathf.Lerp(_from, _to, 1f - (1f - t) * (1f - t));
                Fade((1f - t) * (1f - t * 0.5f));
            }

            Camera view = Camera.main;
            if (view != null)
            {
                _turn += _spin * dt;
                transform.rotation = view.transform.rotation * Quaternion.Euler(0f, 0f, _turn);
            }
        }
    }
}
