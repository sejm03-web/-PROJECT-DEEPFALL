using System.Collections.Generic;
using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A bank of smoke from a smoke bomb (0.7.3). Enemies can't see through it, though they still notice anyone within
    /// arm's reach, and still hear. It hides them from you just as well.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SmokeCloud : MonoBehaviour
    {
        /// <summary>Closer than this, smoke hides nobody.</summary>
        public const float SeenAnyway = 2f;

        /// <summary>Smoke hides what is behind at least this much of it, so its wispy edge doesn't count.</summary>
        private const float Thick = 0.8f;
        private const float Spread = 0.6f;
        private const float Thin = 1.5f;
        private const int Puffs = 44;

        private static readonly List<SmokeCloud> Clouds = new List<SmokeCloud>();

        private readonly List<SoftPuff> _puffs = new List<SoftPuff>();
        private readonly List<Vector4> _places = new List<Vector4>();
        private float _radius;
        private float _duration;
        private float _age;

        /// <summary>How wide it is now: it billows out, hangs, then thins.</summary>
        public float Radius => _radius * Mathf.SmoothStep(0.25f, 1f, _age / Spread) * Mathf.Clamp01((_duration - _age) / Thin);

        public Vector3 Middle => transform.position + Vector3.up * 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Clouds.Clear();

        public static SmokeCloud Create(Vector3 ground, float radius, float duration)
        {
            var cloud = new GameObject("SmokeCloud").AddComponent<SmokeCloud>();
            cloud.transform.position = ground;
            cloud._radius = radius;
            cloud._duration = duration;
            var random = new System.Random(17);
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < Puffs; i++)
            {
                // Evenly about, low and wide: thick enough together that nothing shows through.
                float angle = i * 2.39996f, away = Mathf.Sqrt((i + 0.5f) / Puffs) * 0.8f;
                float grey = 0.62f + Next() * 0.2f;
                SoftPuff puff = SoftPuff.Make("Puff", ground, 1f, new Color(grey, grey * 0.98f, grey * 0.95f, 0.8f), 0.09f);
                puff.transform.SetParent(cloud.transform, false);
                cloud._puffs.Add(puff);
                cloud._places.Add(new Vector4(Mathf.Cos(angle) * away, 0.08f + Next() * 0.62f, Mathf.Sin(angle) * away, 0.75f + Next() * 0.35f));
            }

            Clouds.RemoveAll(gone => gone == null);
            Clouds.Add(cloud);
            cloud.Billow();
            return cloud;
        }

        /// <summary>Whether smoke hides one point from another.</summary>
        public static bool Hides(Vector3 eye, Vector3 point)
        {
            if ((point - eye).sqrMagnitude <= SeenAnyway * SeenAnyway)
            {
                return false;
            }

            foreach (SmokeCloud cloud in Clouds)
            {
                if (cloud != null && Depth(eye, point, cloud.Middle, cloud.Radius) >= Thick)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>How many metres of the way between two points lie inside a ball.</summary>
        public static float Depth(Vector3 from, Vector3 to, Vector3 middle, float radius)
        {
            float length = Vector3.Distance(from, to);
            if (length < 0.0001f || radius <= 0f)
            {
                return 0f;
            }

            Vector3 along = (to - from) / length;
            float nearest = Vector3.Dot(middle - from, along);
            float gap = (middle - from).sqrMagnitude - nearest * nearest;
            float half = radius * radius - gap;
            if (half <= 0f)
            {
                return 0f;
            }

            half = Mathf.Sqrt(half);
            return Mathf.Max(0f, Mathf.Min(length, nearest + half) - Mathf.Max(0f, nearest - half));
        }

        private void OnDisable() => Clouds.Remove(this);

        private void Update() => Pass(Time.deltaTime);

        /// <summary>Time passes for it.</summary>
        public void Pass(float dt)
        {
            _age += dt;
            if (_age >= _duration)
            {
                Clouds.Remove(this);
                ShotEffects.Drop(gameObject);
                return;
            }

            Billow();
        }

        private void Billow()
        {
            float wide = _radius * Mathf.SmoothStep(0.25f, 1f, _age / Spread) * (1f + _age * 0.015f);
            float thickness = Mathf.Clamp01((_duration - _age) / Thin);
            for (int i = 0; i < _puffs.Count; i++)
            {
                Vector4 place = _places[i];
                float roll = Mathf.Sin(_age * 0.7f + i * 1.7f) * 0.06f;
                Vector3 at = Quaternion.Euler(0f, _age * (i % 2 == 0 ? 7f : -5f), 0f) * new Vector3(place.x, 0f, place.z);
                _puffs[i].transform.localPosition = new Vector3(at.x * wide, (place.y + roll) * Mathf.Min(wide, 2.6f), at.z * wide);
                _puffs[i].transform.localScale = Vector3.one * (place.w * wide);
                _puffs[i].Fade(thickness);
            }
        }
    }
}
