using Deepfall.Combat;
using Deepfall.Net;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The player's own body in first person (0.6.11): arms on the weapon, and chest, legs and feet when looking down,
    /// wearing what is equipped. The same figure friends see in co-op, moved by the same signals.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class OwnBody : MonoBehaviour
    {
        [Tooltip("Cloth on the sash when playing alone.")]
        [SerializeField] private Color ownCloth = new Color(0.42f, 0.27f, 0.17f);
        [SerializeField] private PlayerFigure figure;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private WeaponViewmodel held;

        private FigureReader _reader;
        private PlayerPresence _presence;
        private Deepfall.Audio.PlayerSounds _steps;
        private FigureGear _worn;
        private bool _dressed;
        private Color _cloth;

        public PlayerFigure Figure => figure;

        private void OnEnable() => _reader = new FigureReader(motor.gameObject);

        private void OnDisable()
        {
            _reader?.Release();
            _reader = null;
        }

        private void Start()
        {
            _presence = motor.GetComponent<PlayerPresence>();
            _steps = motor.GetComponentInChildren<Deepfall.Audio.PlayerSounds>();
            Bind(DressingCatalogue.Active);
        }

        public void Bind(DressingCatalogue catalogue)
        {
            figure.Bind(catalogue);
            if (figure.IsBound && !figure.IsOwn)
            {
                figure.BecomeOwn(held.transform, held);
                _cloth = ownCloth;
                figure.Colour(ownCloth, 0);
            }
        }

        private void LateUpdate()
        {
            if (!figure.IsBound)
            {
                return;
            }

            // Once dead, the view leaves the body behind.
            bool dead = _presence != null && _presence.Health != null && _presence.Health.IsDead;
            figure.Shown = !dead;
            if (dead || Time.deltaTime <= 0f)
            {
                return;
            }

            FigureGear gear = _reader.Gear();
            if (!_dressed || !gear.Equals(_worn))
            {
                _dressed = true;
                _worn = gear;
                figure.Wear(gear);
            }

            bool together = CoopSession.Active;
            figure.Marked = together;
            Color cloth = together ? CoopAvatar.ColourFor(CoopLink.LocalId) : ownCloth;
            if (cloth != _cloth)
            {
                _cloth = cloth;
                figure.Colour(cloth, 0);
            }

            if (_steps != null)
            {
                figure.KeepStep(_steps.StepPhase, Time.deltaTime);
            }

            figure.Signal(_reader.Read(Time.deltaTime), Mathf.DeltaAngle(0f, motor.ViewPitch), motor.Downed, false);
        }
    }
}
