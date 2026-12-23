using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>Water dripping from above into a puddle (0.8.8). Only to be seen and faintly heard.</summary>
    public sealed class Drip : MonoBehaviour
    {
        private const float Gravity = 9.8f;

        [SerializeField] private Transform drop;
        [SerializeField] private Transform ring;
        [SerializeField] private float from = 4f;
        [SerializeField] private float every = 2.5f;

        private float _time;
        private bool _landed;

        public void Configure(Transform drop, Transform ring, float from, float every)
        {
            this.drop = drop;
            this.ring = ring;
            this.from = from;
            this.every = every;
        }

        private void OnEnable()
        {
            _time = Random.value * every;
            _landed = true;
            ring.gameObject.SetActive(false);
            drop.gameObject.SetActive(false);
        }

        private void Update()
        {
            _time += Time.deltaTime;
            float fallen = 0.5f * Gravity * _time * _time;
            if (!_landed)
            {
                drop.localPosition = Vector3.up * Mathf.Max(0f, from - fallen);
                if (fallen >= from)
                {
                    _landed = true;
                    drop.gameObject.SetActive(false);
                    ring.gameObject.SetActive(true);
                    GameAudio.PlayAt(Sound.Splash, transform.position, 0.07f, 7f);
                }
            }

            float since = _time - Mathf.Sqrt(2f * from / Gravity);
            if (_landed && ring.gameObject.activeSelf)
            {
                ring.localScale = Vector3.one * (0.08f + since * 0.9f);
                ring.gameObject.SetActive(since < 0.35f);
            }

            if (_time > every + Mathf.Sqrt(2f * from / Gravity))
            {
                _time = 0f;
                _landed = false;
                drop.gameObject.SetActive(true);
            }
        }
    }
}
