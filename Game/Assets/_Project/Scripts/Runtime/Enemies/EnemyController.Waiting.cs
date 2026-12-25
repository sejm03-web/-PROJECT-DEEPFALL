using System.Collections.Generic;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>Before the fight (0.17.13): ambushers out of sight, and bosses and elites pacing their rooms.</summary>
    public sealed partial class EnemyController
    {
        private readonly List<Renderer> _veiled = new List<Renderer>();
        private readonly List<Collider> _untouched = new List<Collider>();
        private readonly List<Light> _unlit = new List<Light>();
        /// <summary>One that was out of sight can't strike for this long after it appears.</summary>
        public const float FairWarning = 1.1f;

        private float _veilAge;
        private float _veilAgain;

        /// <summary>Not to be seen, touched or heard until it wakes.</summary>
        public bool Concealed { get; private set; }

        /// <summary>Walks its room, noticing nobody, until it is woken: by its doors sealing, by coming near it or by a blow.</summary>
        public bool Pacing { get; private set; }

        /// <summary>Hides one that lies in wait. It comes into sight as it wakes, on every player's screen.</summary>
        public void Conceal()
        {
            Concealed = true;
            Veil();
        }

        public void MakePacing(Vector3[] route)
        {
            Pacing = true;
            SetPatrol(route);
        }

        private void KeepVeiled(float dt)
        {
            // Parts of a figure are put on in its first moments.
            _veilAge += dt;
            _veilAgain -= dt;
            if (_veilAge < 1f || _veilAgain <= 0f)
            {
                _veilAgain = 1f;
                Veil();
            }
        }

        private void Veil()
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                if (!part.forceRenderingOff)
                {
                    part.forceRenderingOff = true;
                    _veiled.Add(part);
                }
            }

            foreach (Collider part in GetComponentsInChildren<Collider>(true))
            {
                if (part.enabled)
                {
                    part.enabled = false;
                    _untouched.Add(part);
                }
            }

            foreach (Light part in GetComponentsInChildren<Light>(true))
            {
                if (part.enabled)
                {
                    part.enabled = false;
                    _unlit.Add(part);
                }
            }
        }

        /// <summary>Into sight, in a burst of dust.</summary>
        private void Unveil()
        {
            if (!Concealed)
            {
                return;
            }

            Concealed = false;
            foreach (Renderer part in _veiled)
            {
                if (part != null)
                {
                    part.forceRenderingOff = false;
                }
            }

            foreach (Collider part in _untouched)
            {
                if (part != null)
                {
                    part.enabled = true;
                }
            }

            foreach (Light part in _unlit)
            {
                if (part != null)
                {
                    part.enabled = true;
                }
            }

            _veiled.Clear();
            _untouched.Clear();
            _unlit.Clear();
            if (!Application.isPlaying)
            {
                return;
            }

            for (int i = 0; i < 16; i++)
            {
                Vector2 way = Random.insideUnitCircle;
                SoftPuff.Make("Dust", transform.position + new Vector3(way.x * 0.7f, 0.15f + 0.11f * i, way.y * 0.7f), 1f, new Color(0.5f, 0.46f, 0.4f, 0.85f), 0f)
                    .Drift(new Vector3(way.x * 1.6f, 0.5f, way.y * 1.6f), 0.8f, 2.2f, Random.Range(0.9f, 1.7f));
            }
        }
    }
}
