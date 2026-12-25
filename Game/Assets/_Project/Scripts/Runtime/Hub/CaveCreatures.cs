using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The cave's small lives (0.18.7): bats round the hole in the roof, moths about the lanterns, banners that stir, and a
    /// cat by the fire that breathes. All follow from the time alone, so they cost next to nothing. Looks only.
    /// </summary>
    public sealed class CaveCreatures : MonoBehaviour
    {
        [Tooltip("Each has two wings as its children.")]
        [SerializeField] private Transform[] bats = new Transform[0];
        [Tooltip("Each circles where it was put.")]
        [SerializeField] private Transform[] moths = new Transform[0];
        [Tooltip("Hung by their tops.")]
        [SerializeField] private Transform[] banners = new Transform[0];
        [SerializeField, Deepfall.Core.Optional] private Transform cat;

        private Vector3[] _home;
        private Quaternion[] _hung;

        private void Awake()
        {
            _home = System.Array.ConvertAll(moths, moth => moth.localPosition);
            _hung = System.Array.ConvertAll(banners, banner => banner.localRotation);
        }

        private void Update()
        {
            float t = Time.time;
            for (int i = 0; i < bats.Length; i++)
            {
                Vector3 At(float when)
                {
                    float a = when * (0.62f + i * 0.035f) * (i % 3 == 0 ? -1f : 1f) + i * 2.4f, far = 5.2f + i % 4 * 1.3f + Mathf.Sin(when * 0.7f + i * 3f) * 1.5f;
                    return new Vector3(Mathf.Cos(a) * far, 14f + i % 3 * 0.9f + Mathf.Sin(when * 1.3f + i) * 0.9f, Mathf.Sin(a) * far);
                }

                Vector3 at = At(t);
                bats[i].localPosition = at;
                bats[i].localRotation = Quaternion.LookRotation(At(t + 0.08f) - at) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.9f + i) * 24f);
                float beat = Mathf.Sin(t * (17f + i) + i) * 52f * Mathf.Clamp01(0.55f + Mathf.Sin(t * 1.1f + i * 2f));
                bats[i].GetChild(0).localRotation = Quaternion.Euler(0f, 0f, beat);
                bats[i].GetChild(1).localRotation = Quaternion.Euler(0f, 0f, -beat);
            }

            for (int i = 0; i < moths.Length; i++)
            {
                float a = t * (1.7f + i % 3 * 0.6f) + i * 1.9f;
                moths[i].localPosition = _home[i] + new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(t * 2.3f + i * 4f) * 0.17f, Mathf.Sin(a * 1.27f) * 0.3f);
                moths[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 31f + i) * 50f, a * -57f, 0f);
            }

            for (int i = 0; i < banners.Length; i++)
            {
                float stir = Mathf.PerlinNoise(t * 0.22f, i * 7f);
                banners[i].localRotation = _hung[i] * Quaternion.Euler(Mathf.Sin(t * 0.9f + i * 1.7f) * 2.6f * stir, 0f, Mathf.Sin(t * 0.63f + i) * 1.1f * stir);
            }

            if (cat != null)
            {
                float breath = Mathf.Sin(t * 1.25f);
                cat.localScale = new Vector3(1f + breath * 0.008f, 1f + breath * 0.022f, 1f);
            }
        }
    }
}
