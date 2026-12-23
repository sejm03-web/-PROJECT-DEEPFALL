using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>A lever that works something elsewhere in the room, once.</summary>
    public sealed class ContraptionLever : MonoBehaviour, IInteractable
    {
        [SerializeField] private Contraption works;
        [SerializeField] private Transform handle;
        [SerializeField] private string prompt = "Pull lever";

        public Contraption Works => works;

        public void Configure(Contraption works, Transform handle, string prompt)
        {
            this.works = works;
            this.handle = handle;
            this.prompt = prompt;
        }

        public string GetPrompt(PlayerInteractor interactor) => prompt;

        public bool CanInteract(PlayerInteractor interactor) => !works.Sprung;

        public void Interact(PlayerInteractor interactor)
        {
            GameAudio.PlayAt(Sound.DryFire, transform.position, 1f, 15f);
            works.Fire();
        }

        private void Update() =>
            handle.localRotation = Quaternion.RotateTowards(handle.localRotation, Quaternion.Euler(works.Sprung ? 40f : -40f, 0f, 0f), 220f * Time.deltaTime);
    }
}
