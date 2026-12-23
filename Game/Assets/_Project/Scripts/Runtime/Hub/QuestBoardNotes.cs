using System.Linq;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// Paper notes pinned to the quest board: one for each quest on offer or taken, so an empty board means there is
    /// nothing to do. A taken quest that is ready to hand in shows as a gold-edged note.
    /// </summary>
    public sealed class QuestBoardNotes : MonoBehaviour
    {
        private static readonly int BaseColourId = Shader.PropertyToID("_BaseColor");
        private static readonly Color Offer = new Color(0.86f, 0.8f, 0.64f);
        private static readonly Color Taken = new Color(0.7f, 0.64f, 0.5f);
        private static readonly Color Ready = new Color(1f, 0.82f, 0.35f);

        [SerializeField] private HubController hub;
        [SerializeField] private Renderer[] notes = new Renderer[0];

        private MaterialPropertyBlock _block;
        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next || hub == null)
            {
                return;
            }

            _next = Time.unscaledTime + 0.5f;
            _block ??= new MaterialPropertyBlock();
            var taken = QuestRules.Requests(hub.Data).ToList();
            int offers = QuestRules.Offers(hub.Data).Count();
            for (int i = 0; i < notes.Length; i++)
            {
                if (notes[i] == null)
                {
                    continue;
                }

                bool shown = i < taken.Count + offers;
                notes[i].gameObject.SetActive(shown);
                if (!shown)
                {
                    continue;
                }

                Color colour = i < taken.Count
                    ? (QuestRules.IsReady(taken[i], hub.OwnedFor(taken[i])) ? Ready : Taken)
                    : Offer;
                notes[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColourId, colour);
                notes[i].SetPropertyBlock(_block);
            }
        }
    }
}
