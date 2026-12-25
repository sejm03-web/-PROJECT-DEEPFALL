using Deepfall.Net;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// How far the cave has come back to life (0.18.5): its lights, its banners and who lives in it, by how many of the
    /// areas shown are open. In a group it is the host's.
    /// </summary>
    public sealed class CaveStage : MonoBehaviour
    {
        [SerializeField] private HideoutShare hideout;
        [Tooltip("What each stage adds to the one before, from the second.")]
        [SerializeField] private GameObject[] stages = new GameObject[0];
        [Tooltip("In the order they arrive.")]
        [SerializeField] private GameObject[] survivors = new GameObject[0];
        [Tooltip("The cave's own light, dimmer while nobody lives here.")]
        [SerializeField] private Light[] lights = new Light[0];

        private float[] _full;
        private float _bright = -1f;

        private void Update()
        {
            int open = 0;
            for (int i = 0; i < AreaRules.Count; i++)
            {
                open += hideout.ShownLevel((Area)i) > 0 ? 1 : 0;
            }

            Show(open, Time.deltaTime);
        }

        public void Show(int open, float step)
        {
            int stage = CaveRules.Stage(open), living = CaveRules.Survivors(open);
            for (int i = 0; i < stages.Length; i++)
            {
                Set(stages[i], stage > i);
            }

            for (int i = 0; i < survivors.Length; i++)
            {
                Set(survivors[i], living > i);
            }

            if (_full == null)
            {
                _full = System.Array.ConvertAll(lights, light => light.intensity);
            }

            float bright = stage == 0 ? 0.72f : stage == 1 ? 0.88f : 1f;
            if (!Mathf.Approximately(_bright, bright))
            {
                _bright = _bright < 0f || step <= 0f ? bright : Mathf.MoveTowards(_bright, bright, step * 0.1f);
                for (int i = 0; i < lights.Length; i++)
                {
                    lights[i].intensity = _full[i] * _bright;
                }
            }
        }

        private static void Set(GameObject part, bool shown)
        {
            if (part.activeSelf != shown)
            {
                part.SetActive(shown);
            }
        }
    }
}
