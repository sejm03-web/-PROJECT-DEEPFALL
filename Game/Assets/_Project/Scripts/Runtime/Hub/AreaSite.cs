using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Net;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// An area as it stands (0.11.2): its ruin, or the restored place with everyone in it. Whoever has been brought home
    /// waits beside the ruin. In a group it shows the host's. When it is restored while someone watches, what shut it comes
    /// down, the lights come on one after another and whoever keeps it walks in (0.18.5).
    /// </summary>
    // Before anything inside an area starts, so nothing in a ruin ever does.
    [DefaultExecutionOrder(-50)]
    public sealed class AreaSite : MonoBehaviour
    {
        /// <summary>When the last piece has gone, when the first light comes on, and how long all of it takes, in seconds.</summary>
        private const float Shaking = 1.1f, Falling = 1.7f, FirstLight = 2.2f, Whole = 5.2f;

        [SerializeField] private HideoutShare hideout;
        [SerializeField] private Area area;
        [SerializeField] private GameObject restored;
        [SerializeField, Deepfall.Core.Optional] private GameObject ruin;
        [SerializeField, Deepfall.Core.Optional] private GameObject waiting;

        [Tooltip("How it looks at each level (0.11.5). The first shows at level 1 alone; after it, each adds to those before.")]
        [SerializeField] private GameObject[] tiers = new GameObject[0];
        [Tooltip("What shuts it, in pieces that can fall.")]
        [SerializeField, Deepfall.Core.Optional] private Transform seal;
        [SerializeField, Deepfall.Core.Optional] private GameObject dust;

        private readonly List<Light> _dark = new List<Light>();
        private Vector3[] _placed;
        private Quaternion[] _turned;
        private Renderer[] _clouds;
        private MaterialPropertyBlock _thin;
        private int _shown = -1;
        private float _opening = -1f;
        private bool _fell;

        public Area Area => area;
        public GameObject[] Tiers => tiers;
        public GameObject Restored => restored;
        public GameObject Ruin => ruin;
        public GameObject Waiting => waiting;

        /// <summary>Whether it is being opened at this moment.</summary>
        public bool IsOpening => _opening >= 0f;

        private void Start() => Update();

        private void Update()
        {
            if (hideout == null)
            {
                return;
            }

            int level = hideout.ShownLevel(area);
            if (_shown == 0 && level > 0 && seal != null && ruin != null)
            {
                Begin();
            }

            _shown = level;
            if (_opening < 0f)
            {
                Show(level, hideout.IsHome(area));
                return;
            }

            Open(level);
        }

        private void OnDisable()
        {
            if (_opening >= 0f)
            {
                End();
            }
        }

        private void Begin()
        {
            _opening = 0f;
            _fell = false;
            int count = seal.childCount;
            _placed = new Vector3[count];
            _turned = new Quaternion[count];
            for (int i = 0; i < count; i++)
            {
                _placed[i] = seal.GetChild(i).localPosition;
                _turned[i] = seal.GetChild(i).localRotation;
            }

            _clouds = dust != null ? dust.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            _thin ??= new MaterialPropertyBlock();
            Set(dust, true);
            GameAudio.PlayAt(Sound.StoneCrack, seal.TransformPoint(_placed.Length > 1 ? _placed[1] : Vector3.zero), 1f, 30f);
        }

        private void Open(int level)
        {
            _opening += Time.deltaTime;
            float shake = Mathf.Clamp01(_opening / Shaking) * 0.035f;
            for (int i = 0; i < _placed.Length; i++)
            {
                Transform piece = seal.GetChild(i);
                float goes = Shaking + (i == 0 ? 0.55f : i * 0.61803f % 1f * 0.5f), t = _opening - goes;
                Vector3 at = _placed[i];
                if (t < 0f)
                {
                    float beat = Time.time * 47f + i * 11f;
                    at += new Vector3(Mathf.Sin(beat), Mathf.Sin(beat * 1.3f), Mathf.Sin(beat * 0.8f)) * shake;
                    piece.localRotation = _turned[i];
                }
                else
                {
                    // Falls and rolls out of sight below the dust.
                    at += Vector3.down * (4.9f * t * t) + Vector3.forward * (Mathf.Sin(i * 5f) * 0.5f * t);
                    piece.localRotation = Quaternion.AngleAxis(t * 130f, new Vector3(Mathf.Sin(i * 3f), 0.2f, Mathf.Cos(i * 3f))) * _turned[i];
                }

                piece.localPosition = at;
            }

            float thick = Mathf.SmoothStep(0f, 1f, (_opening - 0.7f) / 0.7f) * (1f - Mathf.SmoothStep(0f, 1f, (_opening - 2.2f) / (Whole - 2.2f)));
            foreach (Renderer cloud in _clouds)
            {
                _thin.SetFloat("_Strength", thick * 1.6f);
                cloud.SetPropertyBlock(_thin);
            }

            if (!_fell && _opening > Falling)
            {
                Fell(level);
            }

            for (int i = 0; _fell && i < _dark.Count; i++)
            {
                float comes = FirstLight + i * Mathf.Min(0.3f, 2.2f / _dark.Count);
                if (_dark[i] != null && !_dark[i].enabled && _opening > comes)
                {
                    _dark[i].enabled = true;
                    GameAudio.PlayAt(Sound.Pickup, _dark[i].transform.position, 0.25f, 9f);
                }
            }

            if (_opening > Whole)
            {
                End();
            }
        }

        /// <summary>The dust is thickest: the ruin gives way to what has been made of it.</summary>
        private void Fell(int level)
        {
            _fell = true;
            GameAudio.PlayAt(Sound.StoneFall, seal.position + Vector3.up, 1f, 34f);
            Show(level, true);
            _dark.Clear();
            foreach (Light light in restored.GetComponentsInChildren<Light>())
            {
                if (light.enabled)
                {
                    light.enabled = false;
                    _dark.Add(light);
                }
            }

            Vector3 door = ruin.transform.parent.position;
            _dark.Sort((a, b) => (a.transform.position - door).sqrMagnitude.CompareTo((b.transform.position - door).sqrMagnitude));
            foreach (HubPerson person in restored.GetComponentsInChildren<HubPerson>())
            {
                person.Arrive(1.7f, 1.4f, 2.2f);
            }
        }

        private void End()
        {
            _opening = -1f;
            foreach (Light light in _dark)
            {
                if (light != null)
                {
                    light.enabled = true;
                }
            }

            _dark.Clear();
            for (int i = 0; i < _placed.Length; i++)
            {
                seal.GetChild(i).SetLocalPositionAndRotation(_placed[i], _turned[i]);
            }

            Set(dust, false);
        }

        public void Show(int level, bool home)
        {
            Set(restored, level > 0);
            Set(ruin, level <= 0);
            Set(waiting, level <= 0 && home);
            for (int i = 0; i < tiers.Length; i++)
            {
                Set(tiers[i], i == 0 ? level == 1 : level > i);
            }
        }

        private static void Set(GameObject part, bool shown)
        {
            if (part != null && part.activeSelf != shown)
            {
                part.SetActive(shown);
            }
        }
    }
}
