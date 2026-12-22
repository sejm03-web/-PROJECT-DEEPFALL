using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Gives a uGUI image one of <see cref="UiTheme"/>'s frames when the game starts (0.6.3). The frames are drawn in
    /// code, so they can't be saved into a scene; the builder adds this instead.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class UiFrame : MonoBehaviour
    {
        [SerializeField] private UiTheme.Frame frame = UiTheme.Frame.Panel;

        public void Set(UiTheme.Frame value)
        {
            frame = value;
            Apply();
        }

        private void Awake() => Apply();

        private void Apply()
        {
            var image = GetComponent<Image>();
            image.sprite = UiTheme.FrameSprite(frame);
            image.type = Image.Type.Sliced;
            if (frame != UiTheme.Frame.SoftFill)
            {
                image.color = Color.white;
            }
        }
    }
}
