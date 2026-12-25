using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The player seen from outside on the inventory screen (0.7.1), in what they are wearing: the same figure friends see
    /// in co-op. It stands far below the world under its own lamp, and is only drawn while the screen is open.
    /// </summary>
    public sealed class FigurePreview : MonoBehaviour
    {
        private static readonly Vector3 Stage = new Vector3(0f, -400f, 0f);

        [SerializeField] private PlayerFigure figure;
        [SerializeField] private Camera eye;
        [SerializeField] private Light lamp;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Color ownCloth = new Color(0.42f, 0.27f, 0.17f);

        private RenderTexture _picture;
        private FigureGear _worn;
        private bool _dressed;
        private Color _cloth;
        private Deepfall.Progression.Cape _cape;
        // Turned so that what is in the right hand points across the picture, not out of it.
        private float _turn = 162f;
        private int _face = -1;

        /// <summary>Someone else to show for now, while choosing who to play: as CharacterRules counts them, or 0 for yourself.</summary>
        public int Trying { get; set; }

        public Texture Picture => _picture;

        private void Awake()
        {
            transform.SetParent(null);
            transform.SetPositionAndRotation(Stage, Quaternion.identity);
            Frame(520f / Tall);
            Show(false);
        }

        private const int Tall = 900;

        /// <summary>Takes the picture in this shape, as width over height, so that nobody is stretched to fit where it is shown.</summary>
        public void Frame(float shape)
        {
            int wide = Mathf.Clamp(Mathf.RoundToInt(Tall * shape), 200, 1600);
            if (_picture != null && _picture.width == wide)
            {
                return;
            }

            LetGo();
            _picture = new RenderTexture(wide, Tall, 24) { name = "FigurePreview", antiAliasing = 4 };
            eye.targetTexture = _picture;
            eye.ResetAspect();
        }

        private void OnDestroy() => LetGo();

        private void LetGo()
        {
            if (_picture != null)
            {
                eye.targetTexture = null;
                _picture.Release();
                Destroy(_picture);
                _picture = null;
            }
        }

        public void Show(bool shown)
        {
            eye.enabled = shown;
            lamp.enabled = shown;
            figure.gameObject.SetActive(shown);
            if (!shown || figure.IsBound)
            {
                return;
            }

            figure.Bind(PlayerFigure.Person);
        }

        /// <summary>Turns the figure round, in degrees.</summary>
        public void Turn(float degrees) => _turn += degrees;

        private void LateUpdate()
        {
            // The player it belongs to has gone (a new scene): so does this.
            if (inventory == null)
            {
                Destroy(gameObject);
                return;
            }

            if (!eye.enabled || !figure.IsBound || Time.deltaTime <= 0f)
            {
                return;
            }

            FigureGear gear = FigureReader.GearOf(inventory, combat.CurrentWeapon);
            Color cloth = CoopSession.Active ? CoopAvatar.ColourFor(CoopLink.LocalId) : ownCloth;
            int face = CoopAvatar.OwnFace(Trying > 0 ? Trying : inventory.Character);
            if (!_dressed || face != _face || !gear.Equals(_worn) || cloth != _cloth || inventory.Cape != _cape)
            {
                _dressed = true;
                _face = face;
                _worn = gear;
                _cloth = cloth;
                _cape = inventory.Cape;
                figure.Marked = CoopSession.Active;
                figure.Wear(gear);
                figure.Colour(cloth, face);
                figure.Cape.Show(_cape);
            }

            figure.transform.localRotation = Quaternion.Euler(0f, _turn, 0f);
            figure.Signal(default, 0f, false, false);
        }
    }
}
