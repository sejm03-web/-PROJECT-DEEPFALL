using Deepfall.World;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Gives an enemy one of several weapons to carry (0.6.16). Looks only: every one is as long as the blow that is
    /// traced. The choice comes from where the enemy first stands, so everyone in a co-op game sees the same one.
    /// </summary>
    public sealed class EnemyArms : MonoBehaviour
    {
        [SerializeField] private EnemyVisuals visuals;
        [SerializeField] private Dressing[] weapons = new Dressing[0];

        private void Awake()
        {
            if (weapons.Length == 0)
            {
                return;
            }

            Dressing chosen = weapons[Choose(transform.position, weapons.Length)];
            chosen.gameObject.SetActive(true);
            foreach (GameObject piece in chosen.Pieces)
            {
                visuals.AlsoWarn(piece.GetComponentsInChildren<Renderer>());
            }
        }

        public static int Choose(Vector3 position, int count)
        {
            int x = Mathf.RoundToInt(position.x * 4f), z = Mathf.RoundToInt(position.z * 4f);
            uint mixed = unchecked((uint)(x * 73856093) ^ (uint)(z * 19349663));
            mixed = unchecked((mixed ^ (mixed >> 13)) * 1274126177u);
            return (int)((mixed ^ (mixed >> 16)) % (uint)Mathf.Max(1, count));
        }
    }
}
