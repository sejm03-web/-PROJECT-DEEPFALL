using System.Collections;
using Deepfall.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Player
{
    /// <summary>
    /// Temporary death handling for testing: on death, controls stop and the scene restarts
    /// after a short delay. Replaced by the real death and extraction flow (return to hub,
    /// lose carried items) in a later step.
    /// </summary>
    public sealed class PlayerDeath : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField, Min(0f)] private float restartDelay = 3f;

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
            StartCoroutine(RestartAfterDelay());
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
