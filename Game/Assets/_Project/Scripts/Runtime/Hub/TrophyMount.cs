using Deepfall.Interaction;
using Deepfall.Net;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>One place in the Trophy Hall (0.11.6): bare until earned, then on bronze, silver or gold. In a group it shows the host's.</summary>
    public sealed class TrophyMount : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private Trophy trophy;
        [SerializeField] private GameObject piece;
        [SerializeField] private Renderer plate;
        [Tooltip("The plate's material when bare, then bronze, silver and gold.")]
        [SerializeField] private Material[] metals = new Material[0];

        private int _shown = -1;

        public Trophy Trophy => trophy;
        public int Shown => _shown;

        private void Update()
        {
            if (hub.Data != null)
            {
                Show(hideout.ShownTrophies[(int)trophy]);
            }
        }

        public void Show(int grade)
        {
            if (grade == _shown)
            {
                return;
            }

            _shown = grade;
            piece.SetActive(grade > 0);
            plate.sharedMaterial = metals[Mathf.Clamp(grade, 0, metals.Length - 1)];
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public string GetPrompt(PlayerInteractor interactor)
        {
            if (hideout.IsOwn)
            {
                return TrophyRules.Describe(trophy, TrophyRules.Progress(hub.Data, trophy));
            }

            return _shown > 0 ? $"{TrophyRules.Name(trophy)}, {TrophyRules.Metal(_shown)}" : $"Empty: {TrophyRules.Name(trophy)}";
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (hub.Data != null)
            {
                Deepfall.Audio.GameAudio.PlayAt(Deepfall.Audio.Sound.TrophyTouch, transform.position, 0.8f);
                hub.ShowMessage(GetPrompt(interactor) + ".");
            }
        }
    }
}
