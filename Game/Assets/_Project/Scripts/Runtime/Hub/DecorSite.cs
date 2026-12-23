using Deepfall.Net;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>A place that can be decorated (0.11.9): shows the chosen style, or what is there as it comes. In a group, the host's.</summary>
    public sealed class DecorSite : MonoBehaviour
    {
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private int place;
        [SerializeField] private GameObject[] styles = new GameObject[0];
        [Tooltip("What a style takes the place of.")]
        [SerializeField] private GameObject[] usual = new GameObject[0];

        public int Place => place;
        public GameObject[] Styles => styles;
        public GameObject[] Usual => usual;

        private void Start() => Update();

        private void Update()
        {
            if (hideout != null)
            {
                Show(hideout.ShownDecor[place]);
            }
        }

        public void Show(int style)
        {
            for (int i = 0; i < styles.Length; i++)
            {
                Set(styles[i], style == i + 1);
            }

            foreach (GameObject thing in usual)
            {
                Set(thing, style == 0);
            }
        }

        private static void Set(GameObject thing, bool shown)
        {
            if (thing.activeSelf != shown)
            {
                thing.SetActive(shown);
            }
        }
    }
}
