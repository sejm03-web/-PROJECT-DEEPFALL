using Deepfall.Audio;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>A test lever that summons another enemy from a spawner.</summary>
    public sealed class EnemySpawnLever : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private EnemySpawner spawner;
        [Tooltip("Optional renderer that flashes when used.")]
        [SerializeField] private Renderer indicator;
        [SerializeField] private Color idleColour = new Color(0.45f, 0.12f, 0.1f);
        [SerializeField] private Color flashColour = new Color(1f, 0.25f, 0.1f);

        private MaterialPropertyBlock _block;
        private float _flash;

        public string GetPrompt(PlayerInteractor interactor)
        {
            string name = spawner.Definition.displayName;
            return spawner.CanSpawn
                ? $"Summon a {name}"
                : $"Summon a {name} ({spawner.MaxAlive} already summoned)";
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            GameAudio.PlayAt(Sound.Lever, transform.position, 0.8f);
            if (spawner.Spawn() != null)
            {
                _flash = 1f;
            }
        }

        private void Update()
        {
            if (indicator == null)
            {
                return;
            }

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 2f);
            _block ??= new MaterialPropertyBlock();
            indicator.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, Color.Lerp(idleColour, flashColour, _flash));
            indicator.SetPropertyBlock(_block);
        }
    }
}
