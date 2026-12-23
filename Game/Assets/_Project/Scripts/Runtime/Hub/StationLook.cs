using Deepfall.Net;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// How a station looks at its level (0.10.2). The first stage is for level 0 alone; after it, each level adds its
    /// stage to those before (0.10.3). In a group it shows the host's level.
    /// </summary>
    public sealed class StationLook : MonoBehaviour
    {
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private Station station;
        [SerializeField] private GameObject[] stages = new GameObject[0];

        private int _shown = -1;

        public Station Station => station;
        public GameObject[] Stages => stages;

        private void Update()
        {
            if (hideout != null)
            {
                Show(hideout.ShownLevel(Deepfall.Progression.StationRules.AreaOf(station)));
            }
        }

        public void Show(int level)
        {
            if (level == _shown)
            {
                return;
            }

            _shown = level;
            for (int i = 0; i < stages.Length; i++)
            {
                stages[i].SetActive(i == 0 ? level <= 0 : i <= level);
            }
        }
    }
}
