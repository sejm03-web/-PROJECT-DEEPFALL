using Deepfall.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Enemies
{
    /// <summary>
    /// An enemy that has just killed the player (0.4.6): it stops, turns to the body and rears up three times with a
    /// cry. Its behaviour is switched off while it gloats; the scene ends soon after.
    /// </summary>
    public sealed class Gloating : MonoBehaviour
    {
        private const float Duration = 3f;

        private Vector3 _body;
        private float _age;
        private Vector3 _base;
        private bool _cried;

        public static void Begin(EnemyController enemy, Vector3 body, NavMeshAgent agent)
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }

            enemy.enabled = false;
            var gloat = enemy.gameObject.AddComponent<Gloating>();
            gloat._body = body;
            gloat._base = enemy.transform.position;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            Vector3 to = _body - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360f * Time.deltaTime);
            }

            if (!_cried && _age > 0.35f)
            {
                _cried = true;
                GameAudio.PlayAt(Sound.HollowShriek, transform.position + Vector3.up * 1.5f, 1f, 25f);
            }

            // Three rearing hops, settling as it finishes.
            float hop = _age < Duration ? Mathf.Abs(Mathf.Sin(_age * Mathf.PI * 2f)) * 0.25f * (1f - _age / Duration) : 0f;
            transform.position = new Vector3(transform.position.x, _base.y + hop, transform.position.z);
        }
    }
}
