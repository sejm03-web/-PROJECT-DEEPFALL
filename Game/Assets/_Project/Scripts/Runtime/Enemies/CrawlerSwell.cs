using Deepfall.Core;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>A crawler visibly swells while it is about to burst: its sac most of all, as it rears up with its jaws wide (0.20.1).</summary>
    public sealed class CrawlerSwell : MonoBehaviour
    {
        [SerializeField] private EnemyController controller;
        [SerializeField] private Transform body;
        [SerializeField, Min(0f)] private float swell = 0.4f;
        [SerializeField, Optional] private Transform sac;
        [SerializeField, Optional] private Transform fore;
        [SerializeField, Optional] private Transform neck;
        [SerializeField, Optional] private Transform head;
        [SerializeField, Optional] private LooseParts loose;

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
            if (sac == null)
            {
                return;
            }

            float rears = Mathf.SmoothStep(0f, 1f, amount * 2f), sway = Mathf.Sin(Time.time * 1.1f + transform.position.z) * (1f - rears);
            sac.localScale = Vector3.one * (1f + 0.12f * amount + breath * 2f);
            fore.localRotation = Quaternion.Euler(-9f * rears, 2f * sway, 0f);
            neck.localRotation = Quaternion.Euler(-8f * rears, 7f * sway, 3f * sway);
            head.localRotation = Quaternion.Euler(-10f * rears, 5f * sway, shudder * 60f);
            loose.Jaw = Mathf.Lerp(loose.JawAtRest + breath * 8f, 1f, rears);
        }
    }
}
