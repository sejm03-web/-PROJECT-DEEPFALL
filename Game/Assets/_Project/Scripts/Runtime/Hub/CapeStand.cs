using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The dressmaker's figure beside the board of records (0.6.8). It wears your cape, and while you choose one its
    /// camera shows the cape you are looking at.
    /// </summary>
    public sealed class CapeStand : MonoBehaviour
    {
        [SerializeField] private CapeFigure figure;
        [SerializeField] private Camera view;

        private RenderTexture _picture;
        private Cape _shown;
        private bool _ready;

        public void Configure(CapeFigure figure, Camera view)
        {
            this.figure = figure;
            this.view = view;
        }

        /// <summary>What the camera sees, while previewing.</summary>
        public Texture Picture => _picture;

        public void Show(Cape cape)
        {
            if (!_ready || cape != _shown)
            {
                _ready = true;
                _shown = cape;
                figure.Show(cape);
            }
        }

        public void Preview(bool on)
        {
            if (on && _picture == null)
            {
                _picture = new RenderTexture(560, 800, 24) { antiAliasing = 4 };
                view.targetTexture = _picture;
            }

            view.enabled = on;
        }

        private void OnDestroy()
        {
            if (_picture != null)
            {
                _picture.Release();
                Destroy(_picture);
            }
        }
    }
}
