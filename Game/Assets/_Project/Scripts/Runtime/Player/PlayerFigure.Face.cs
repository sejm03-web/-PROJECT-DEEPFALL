using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// A figure's face (0.14.7): it blinks, glances about, tightens with effort or pain, and closes its eyes when it falls.
    /// Every player's game works this out for itself from what the figure is doing, so nothing more is sent.
    /// </summary>
    public partial class PlayerFigure
    {
        private const float BlinkSeconds = 0.17f;

        private SkinnedMeshRenderer _mien;
        private int _mienOf = -1;
        private int _blink, _strain, _side, _up;
        private System.Random _whim;
        private float _nextBlink, _blinkTime = 1f, _nextGlance;
        private float _shut, _effort, _wince;
        private Vector2 _glance, _look;
        private byte _winced;

        /// <summary>How far the eyes are closed, from 0 to 1.</summary>
        public float EyesShut { get; private set; }

        /// <summary>How hard the face is set, from 0 to 1.</summary>
        public float Effort => _effort;

        /// <summary>How hard a face is set by what the hands are doing.</summary>
        public static float EffortOf(FigureAct act)
        {
            switch (act)
            {
                case FigureAct.HeavyStrike: return 1f;
                case FigureAct.LightStrike: return 0.8f;
                case FigureAct.HeavyWindUp: return 0.75f;
                case FigureAct.Fire: case FigureAct.FireLeft: return 0.7f;
                case FigureAct.Block: case FigureAct.ThrowLoose: return 0.6f;
                case FigureAct.LightWindUp: case FigureAct.Aim: return 0.4f;
                case FigureAct.HeavyRecover: case FigureAct.Revive: return 0.3f;
                default: return 0f;
            }
        }

        /// <summary>How far a blink has closed the eyes: down fast, up a little slower.</summary>
        public static float Lid(float time) =>
            time <= 0f || time >= BlinkSeconds ? 0f : Mathf.SmoothStep(0f, 1f, time < BlinkSeconds * 0.4f ? time / (BlinkSeconds * 0.4f) : (BlinkSeconds - time) / (BlinkSeconds * 0.6f));

        private bool FindFace()
        {
            if (_mienOf != _face)
            {
                _mienOf = _face;
                _mien = _pieces.TryGetValue($"Face {_face + 1}", out GameObject piece) ? piece.GetComponent<SkinnedMeshRenderer>() : null;
                Mesh mesh = _mien != null ? _mien.sharedMesh : null;
                if (mesh == null || (_blink = mesh.GetBlendShapeIndex("Blink")) < 0)
                {
                    _mien = null;
                    return false;
                }

                _strain = mesh.GetBlendShapeIndex("Strain");
                _side = mesh.GetBlendShapeIndex("Side");
                _up = mesh.GetBlendShapeIndex("Up");
            }

            return _mien != null;
        }

        private float Whim(float least, float most) => Mathf.Lerp(least, most, (float)_whim.NextDouble());

        private void StepFace(float dt)
        {
            if (_own || !FindFace() || !_mien.gameObject.activeSelf)
            {
                return;
            }

            // No two blink together.
            _whim ??= new System.Random(gameObject.name.GetHashCode() ^ System.Environment.TickCount ^ (int)(transform.position.x * 977f));
            if (_signal.Struck != _winced)
            {
                _winced = _signal.Struck;
                _wince = 1f;
            }

            _wince = Mathf.Max(0f, _wince - dt * 1.8f);
            bool gone = _dead || _down;
            float effort = gone ? 0f : Mathf.Max(EffortOf(_signal.Act), Mathf.Min(1f, _wince * 1.6f));
            _effort = Ease(_effort, effort, effort > _effort ? 24f : 5f, dt);

            _nextBlink -= dt;
            _blinkTime += dt;
            if (_nextBlink <= 0f)
            {
                _blinkTime = 0f;
                // Now and then twice running.
                _nextBlink = Whim(0f, 1f) < 0.15f ? 0.3f : Whim(1.8f, 5.5f);
            }

            _shut = Ease(_shut, gone ? 1f : 0f, 6f, dt);
            EyesShut = Mathf.Max(_shut, Lid(_blinkTime), _wince > 0.75f ? 0.7f : 0f);

            _nextGlance -= dt;
            if (_nextGlance <= 0f)
            {
                // Mostly ahead, and always so with something to do.
                bool wanders = _signal.Act == FigureAct.None && Whim(0f, 1f) < 0.55f;
                _glance = wanders ? new Vector2(Whim(-1f, 1f), Whim(-0.6f, 0.45f)) : new Vector2(Whim(-0.08f, 0.08f), Whim(-0.06f, 0.06f));
                _nextGlance = wanders ? Whim(0.5f, 1.4f) : Whim(0.9f, 3.2f);
            }

            // Eyes jump from one thing to the next.
            _look = Vector2.Lerp(_look, _glance, 1f - Mathf.Exp(-32f * dt));
            // Eyes on the work, and all but closed over a drink.
            ShowFace(Mathf.Max(EyesShut, gone ? 0f : 0.6f * _savours), _effort, Vector2.Lerp(_look, new Vector2(0f, -0.8f), gone ? 0f : _minds));
        }

        /// <summary>Sets the face as asked. For the game each frame, and for pictures.</summary>
        public void ShowFace(float shut, float effort, Vector2 look)
        {
            if (!FindFace())
            {
                return;
            }

            // A closing lid covers what a strained one would have.
            _mien.SetBlendShapeWeight(_blink, shut * 100f);
            _mien.SetBlendShapeWeight(_strain, effort * (1f - shut * 0.6f) * 100f);
            _mien.SetBlendShapeWeight(_side, look.x * 100f);
            _mien.SetBlendShapeWeight(_up, look.y * (1f - shut) * 100f);
        }
    }
}
