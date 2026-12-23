using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>A crawler visibly swells while it is about to burst.</summary>
    public sealed class CrawlerSwell : MonoBehaviour
    {
        [SerializeField] private EnemyController controller;
        [SerializeField] private Transform body;
        [SerializeField, Min(0f)] private float swell = 0.4f;

        private void Update()
        {
            float amount = controller.State == EnemyState.Bursting && controller.Definition.burstFuse > 0f
                ? Mathf.Clamp01(controller.StateTime / controller.Definition.burstFuse)
                : 0f;
            // Drawing breath, until it is about to burst.
            float breath = amount > 0f ? 0f : Mathf.Sin(Time.time * 2.2f + transform.position.x) * 0.012f;
            // A shudder on top of the swelling, faster as it gets closer to bursting.
            float shudder = amount > 0f ? Mathf.Sin(Time.time * (20f + 40f * amount)) * 0.04f * amount : 0f;
            body.localScale = Vector3.one * (1f + swell * amount + shudder + breath);
        }
    }
}
