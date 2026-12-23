using Deepfall.Net;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// An area as it stands (0.11.2): its ruin, or the restored place with everyone in it. Whoever has been brought home
    /// waits beside the ruin. In a group it shows the host's.
    /// </summary>
    // Before anything inside an area starts, so nothing in a ruin ever does.
    [DefaultExecutionOrder(-50)]
    public sealed class AreaSite : MonoBehaviour
    {
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private Area area;
        [SerializeField] private GameObject restored;
        [SerializeField, Deepfall.Core.Optional] private GameObject ruin;
        [SerializeField, Deepfall.Core.Optional] private GameObject waiting;

        [Tooltip("How it looks at each level (0.11.5). The first shows at level 1 alone; after it, each adds to those before.")]
        [SerializeField] private GameObject[] tiers = new GameObject[0];

        public Area Area => area;
        public GameObject[] Tiers => tiers;
        public GameObject Restored => restored;
        public GameObject Ruin => ruin;
        public GameObject Waiting => waiting;

        private void Start() => Update();

        private void Update()
        {
            if (hideout != null)
            {
                Show(hideout.ShownLevel(area), hideout.IsHome(area));
            }
        }

        public void Show(int level, bool home)
        {
            Set(restored, level > 0);
            Set(ruin, level <= 0);
            Set(waiting, level <= 0 && home);
            for (int i = 0; i < tiers.Length; i++)
            {
                Set(tiers[i], i == 0 ? level == 1 : level > i);
            }
        }

        private static void Set(GameObject part, bool shown)
        {
            if (part != null && part.activeSelf != shown)
            {
                part.SetActive(shown);
            }
        }
    }
}
