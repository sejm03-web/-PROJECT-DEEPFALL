using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Interaction
{
    /// <summary>
    /// Lights up the container you are close enough to use (the one the prompt is for) with a soft warm glow,
    /// so it is obvious what E will open. Created automatically; it finds the player in each scene.
    /// </summary>
    public sealed class InteractHighlight : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Glow = new Color(0.55f, 0.42f, 0.2f);

        private PlayerInteractor _interactor;
        private Renderer[] _lit = new Renderer[0];
        private Component _litFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var highlight = new GameObject("InteractHighlight");
            highlight.AddComponent<InteractHighlight>();
            DontDestroyOnLoad(highlight);
        }

        private void LateUpdate()
        {
            if (_interactor == null)
            {
                Deepfall.Player.PlayerPresence local = Deepfall.Player.Players.Local;
                _interactor = local != null ? local.GetComponentInChildren<PlayerInteractor>() : null;
                if (_interactor == null)
                {
                    return;
                }
            }

            var container = _interactor.CurrentTarget as LootContainer;
            if (container != _litFor)
            {
                Light(false);
                _litFor = container;
                _lit = container != null ? container.GetComponentsInChildren<Renderer>() : new Renderer[0];
            }

            Light(container != null);
        }

        private void Light(bool on)
        {
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            foreach (Renderer part in _lit)
            {
                if (part == null || part is ParticleSystemRenderer)
                {
                    continue;
                }

                // Its own copies of the materials, so only this container glows.
                foreach (Material material in part.materials)
                {
                    if (!material.HasProperty(EmissionId))
                    {
                        continue;
                    }

                    material.EnableKeyword("_EMISSION");
                    material.SetColor(EmissionId, on ? Glow * pulse : Color.black);
                }
            }
        }
    }
}
