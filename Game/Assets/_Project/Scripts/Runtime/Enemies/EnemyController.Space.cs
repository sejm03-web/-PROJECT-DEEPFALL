using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        /// <summary>The player's own half-width, in metres.</summary>
        private const float PlayerGirth = 0.35f;

        /// <summary>For testing: whether enemies step back out of a player they have been pressed into (0.8.9).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static bool KeepsOffPlayers = true;

        private const float LungeRise = 0.14f;
        private const float LungeFall = 0.24f;

        /// <summary>
        /// How fast a lunge goes, part way through (0.12.0): gathering speed and pulling up instead of starting and
        /// stopping dead. It averages 1, so it covers the same ground in the same time.
        /// </summary>
        public static float LungePace(float progress)
        {
            float top = 1f / (1f - (LungeRise + LungeFall) * 0.5f);
            return top * Mathf.Min(Mathf.Clamp01(progress / LungeRise), Mathf.Clamp01((1f - progress) / LungeFall));
        }

        /// <summary>How far to step so as not to stand in a player: nothing at arm's length or on another level.</summary>
        public static Vector3 StepOff(Vector3 self, Vector3 player, float girth)
        {
            Vector3 away = self - player;
            if (Mathf.Abs(away.y) > 1.5f)
            {
                return Vector3.zero;
            }

            away.y = 0f;
            float distance = away.magnitude;
            float least = girth + PlayerGirth;
            return distance >= least || distance < 0.001f ? Vector3.zero : away * ((least - distance) / distance);
        }

        /// <summary>
        /// A crowd shoves those at the front into the player, and the player's body is then squeezed out of theirs,
        /// through a wall if need be. So whoever is pressed into a player gives way instead.
        /// </summary>
        private void LateUpdate()
        {
            if (!KeepsOffPlayers || _puppet || _falling || State == EnemyState.Dead || State == EnemyState.Dormant || !agent.isOnNavMesh)
            {
                return;
            }

            foreach (PlayerPresence player in Players.List)
            {
                if (player.IsAlive)
                {
                    Vector3 step = StepOff(transform.position, player.transform.position, agent.radius);
                    if (step != Vector3.zero)
                    {
                        agent.Move(step);
                    }
                }
            }
        }
    }
}
