using System.Collections;
using Deepfall.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Player
{
    /// <summary>
    /// On death, controls stop. In test scenes the scene then restarts after a short delay; in the
    /// dungeon the expedition handles death instead (losing what was carried and returning to the hub).
    /// </summary>
    public sealed class PlayerDeath : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField, Min(0f)] private float restartDelay = 3f;

        /// <summary>Restart the scene after death. Turned off by scenes that handle death themselves.</summary>
        public bool RestartScene { get; set; } = true;

        private void OnEnable()
        {
            health.Model.Died += OnDied;
        }

        private void OnDisable()
        {
            health.Model.Died -= OnDied;
        }

        private void OnDied()
        {
            input.ControlsEnabled = false;
            if (RestartScene)
            {
                StartCoroutine(RestartAfterDelay());
            }
        }

        private IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSeconds(restartDelay);

            int index = SceneManager.GetActiveScene().buildIndex;
            if (index < 0)
            {
                Debug.LogWarning("Cannot restart: the current scene is not in the build settings.", this);
                yield break;
            }

            SceneManager.LoadScene(index);
        }
    }
}
