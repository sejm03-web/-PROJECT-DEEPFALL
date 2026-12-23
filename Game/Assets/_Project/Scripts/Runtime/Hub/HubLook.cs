using Deepfall.Dungeon;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>Gives the hideout its own stone and light (0.12.8), whichever place was left last.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class HubLook : MonoBehaviour
    {
        private void Awake() => PlaceLook.ComeHome();

        private void Start() => PlaceLook.Paint(transform);
    }
}
