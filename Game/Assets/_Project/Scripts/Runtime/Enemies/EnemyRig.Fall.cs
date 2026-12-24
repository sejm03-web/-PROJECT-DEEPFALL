using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Death (0.6.9): the body goes limp from the pose it was in, carried by its own movement and the killing blow,
    /// and folds onto the floor. What it held falls beside it. Each player's game works this out for itself; the
    /// searchable corpse follows the body wherever it settles.
    /// </summary>
    public sealed partial class EnemyRig
    {
        private LimpFigure _figure;
        private LimpBody _dropped;
        private Quaternion _hipsHold;
        private Quaternion _chestHold;
        private Vector3 _crown;
        private Quaternion _weaponHold;
        private bool _thudded;
        private bool _clattered;
        private bool _laid;

        /// <summary>Told when the weapon and the tilting of the body are no longer its to move.</summary>
        public EnemyVisuals Visuals { get; set; }

        /// <summary>True once the body has gone limp.</summary>
        public bool IsLimp => _figure != null;

        /// <summary>True once the body has come to rest.</summary>
        public bool HasSettled => _figure != null && _figure.AtRest;

        /// <summary>Where the fallen body is.</summary>
        public Vector3 Resting => _figure != null ? _figure[LimpFigure.Hips] : _hips.position;

        private void Fall(float dt)
        {
            if (_figure == null)
            {
                GoLimp(_controller.KillingBlow);
            }

            if (!_figure.AtRest)
            {
                StepFall(dt);
                _controller.LayCorpse(_figure[LimpFigure.Head], (_figure[LimpFigure.FootL] + _figure[LimpFigure.FootR]) * 0.5f, _figure[LimpFigure.Hips]);
            }
            else if (!_laid)
            {
                _laid = true;
                if (!_controller.Definition.ghostly)
                {
                    float across = Random.Range(0.6f, 0.9f) * Size * (_controller.Definition.bony ? 0.7f : 1f);
                    BloodDrips.Splash(_figure[LimpFigure.Chest], across, _controller.Definition.undead ? BloodKind.Dry : BloodKind.Wet);
                }
            }

            StepDropped(dt);
        }

        /// <summary>The floor under the body has gone: it falls again, with what lies beside it.</summary>
        public void WakeBody()
        {
            _figure?.Wake();
            _dropped?.Wake();
        }

        /// <summary>Lets go of the body, thrown by a blow.</summary>
        public void GoLimp(DamageInfo blow)
        {
            if (Visuals != null)
            {
                Visuals.Released = true;
            }

            if (_grip != null && !Prowl)
            {
                // It falls from the hand, not from where the last blow was traced.
                _grip.position = Palm;
            }

            float size = Size;
            Vector3 up = _body.up;
            _crown = _head.InverseTransformPoint(_head.position + (_head.position - _chest.position).normalized * (0.13f * size));
            var points = new Vector3[LimpFigure.Points];
            points[LimpFigure.Hips] = _hips.position;
            points[LimpFigure.Chest] = _chest.position;
            points[LimpFigure.Head] = _head.TransformPoint(_crown);
            Read(_armL, points, LimpFigure.ShoulderL);
            Read(_armR, points, LimpFigure.ShoulderR);
            Read(_legL, points, LimpFigure.HipL);
            Read(_legR, points, LimpFigure.HipR);

            // The blow: the whole body is carried, the part it struck most. Big bodies barely move.
            Vector3 way = blow.IsDirectional ? blow.Thrown : -_body.forward;
            way.y = 0f;
            way = way.normalized;
            float heft = Mathf.Max(size, 0.9f);
            float speed = blow.IsDirectional ? Mathf.Clamp(0.7f + blow.Impact * 1.3f, 0.7f, 2.5f) / (heft * heft) : 0.4f;
            Vector3 carried = Vector3.ClampMagnitude(_velocity * 0.6f, 1.6f);
            Vector3 struck = blow.Point != Vector3.zero ? blow.Point : _chest.position;
            var velocities = new Vector3[LimpFigure.Points];
            for (int i = 0; i < points.Length; i++)
            {
                float near = Mathf.Exp(-(points[i] - struck).sqrMagnitude / (0.2f * size * size));
                float high = Mathf.InverseLerp(0f, 1.6f * size, points[i].y - _body.position.y);
                velocities[i] = carried + way * (speed * (0.3f + 0.5f * high + 0.8f * near)) + Vector3.up * (speed * 0.15f * near) + Random.insideUnitSphere * 0.15f;
            }

            // The knees give way.
            velocities[LimpFigure.KneeL] += _body.forward * Random.Range(0.4f, 1.1f);
            velocities[LimpFigure.KneeR] += _body.forward * Random.Range(0.4f, 1.1f);

            _figure = new LimpFigure(points, velocities, _body.position.y, size);
            _hipsHold = Quaternion.Inverse(Frame(LimpFigure.HipL, LimpFigure.HipR)) * _hips.rotation;
            _chestHold = Quaternion.Inverse(Frame(LimpFigure.ShoulderL, LimpFigure.ShoulderR)) * _chest.rotation;
            DropWeapon(way * (speed * 0.6f) + carried + up * 0.3f);
        }

        /// <summary>Moves the fall on, for the game and for pictures and tests in the editor.</summary>
        public void StepFall(float dt)
        {
            _figure.Step(dt);
            if (!_thudded && _figure.HardestLanding > 1.6f && _figure[LimpFigure.Chest].y - _body.position.y < 0.45f * Size)
            {
                _thudded = true;
                if (_controller != null)
                {
                    GameAudio.PlayAt(SoundChoice.Fall(Deepfall.Combat.Struck.Of(_controller.Definition)), _figure[LimpFigure.Chest], 0.7f, 18f);
                }
            }

            _hips.rotation = Frame(LimpFigure.HipL, LimpFigure.HipR) * _hipsHold;
            _hips.position = _figure[LimpFigure.Hips];
            if (_waist != null && _waist != _chest)
            {
                Aim(_waist, _chest.position, _figure[LimpFigure.Chest]);
            }

            _chest.rotation = Frame(LimpFigure.ShoulderL, LimpFigure.ShoulderR) * _chestHold;
            Transform neck = _neck != null ? _neck : _head;
            Aim(neck, _head.TransformPoint(_crown), _figure[LimpFigure.Head]);
            Write(_armL, LimpFigure.ShoulderL);
            Write(_armR, LimpFigure.ShoulderR);
            Write(_legL, LimpFigure.HipL);
            Write(_legR, LimpFigure.HipR);
        }

        private static void Read(Limb limb, Vector3[] points, int first)
        {
            points[first] = limb.Upper.position;
            points[first + 1] = limb.Lower.position;
            points[first + 2] = limb.End.position;
        }

        private void Write(Limb limb, int first)
        {
            Aim(limb.Upper, limb.Lower.position, limb.Upper.position + _figure[first + 1] - _figure[first]);
            Aim(limb.Lower, limb.End.position, limb.Lower.position + _figure[first + 2] - _figure[first + 1]);
        }

        private Quaternion Frame(int left, int right)
        {
            Vector3 up = _figure[LimpFigure.Chest] - _figure[LimpFigure.Hips];
            return Quaternion.LookRotation(_figure.Front(left, right), up);
        }

        // ------------------------------------------------------------------ What it held

        private void DropWeapon(Vector3 velocity)
        {
            if (_grip == null || Prowl)
            {
                return;
            }

            Vector3 along = _grip.forward;
            float tip = 0f;
            float butt = 0f;
            foreach (Renderer part in _grip.GetComponentsInChildren<Renderer>())
            {
                if (!part.enabled)
                {
                    continue;
                }

                Bounds bounds = part.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    float at = Vector3.Dot(part.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, corner)) - _grip.position, along);
                    tip = Mathf.Max(tip, at);
                    butt = Mathf.Min(butt, at);
                }
            }

            if (tip - butt < 0.1f)
            {
                return;
            }

            _dropped = new LimpBody(_body.position.y) { MuscleTime = 0f };
            _dropped.Add(_grip.position, 0.035f, velocity);
            _dropped.Add(_grip.position + along * Mathf.Clamp(tip, 0.2f, 1.8f), 0.035f, velocity + Random.insideUnitSphere * 1.5f);
            _dropped.Join(0, 1);
            _weaponHold = Quaternion.Inverse(Quaternion.LookRotation(along)) * _grip.rotation;
        }

        /// <summary>Moves the dropped weapon on.</summary>
        public void StepDropped(float dt)
        {
            if (_dropped == null || _dropped.AtRest)
            {
                return;
            }

            _dropped.Step(dt);
            if (!_clattered && _dropped.HardestLanding > 1.5f)
            {
                _clattered = true;
                GameAudio.PlayAt(Sound.HitWall, _dropped[1], 0.35f, 16f);
            }

            _grip.SetPositionAndRotation(_dropped[0], Quaternion.LookRotation(_dropped[1] - _dropped[0]) * _weaponHold);
        }
    }
}
