using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>Creates enemies at a spawn point on request, up to a limit alive at once. Used for testing.</summary>
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private EnemyController prefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField, Min(1)] private int maxAlive = 3;

        private readonly List<EnemyController> _spawned = new List<EnemyController>();

        public EnemyDefinition Definition => prefab.Definition;
        public int MaxAlive => maxAlive;

        public int AliveCount
        {
            get
            {
                _spawned.RemoveAll(enemy => enemy == null || enemy.State == EnemyState.Dead);
                return _spawned.Count;
            }
        }

        public bool CanSpawn => AliveCount < maxAlive;

        public EnemyController Spawn()
        {
            if (!CanSpawn)
            {
                return null;
            }

            EnemyController enemy = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
            _spawned.Add(enemy);
            return enemy;
        }
    }
}
