using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// An ambush: enemies lie still in the room until the player reaches its middle. Then they rise,
    /// and gates slam down across the doorways until every ambusher inside is dead. As a failsafe,
    /// the gates also lift after a while if somehow the fight can't be finished.
    /// </summary>
    public sealed class AmbushRoom : MonoBehaviour
    {
        [Tooltip("Size of the area in the middle of the room that springs the ambush.")]
        [SerializeField] private Vector3 triggerSize = new Vector3(5f, 3f, 5f);
        [Tooltip("Seconds after which the gates lift whatever happens.")]
        [SerializeField, Min(10f)] private float failsafeTime = 120f;
        [SerializeField, Min(0.1f)] private float gateSpeed = 12f;

        private readonly List<EnemyController> _ambushers = new List<EnemyController>();
        private readonly List<Transform> _gates = new List<Transform>();
        private readonly List<Vector3> _gateDown = new List<Vector3>();
        private readonly List<UnityEngine.AI.NavMeshObstacle> _blocks = new List<UnityEngine.AI.NavMeshObstacle>();
        private float _lockedTime;
        private Bounds _room;
        private float _raise = 4f;

        public enum Stage
        {
            Waiting,
            Sprung,
            Cleared,
        }

        public Stage Current { get; private set; }

        public IReadOnlyList<EnemyController> Ambushers => _ambushers;

        public int GateCount => _gates.Count;

        public bool GatesDown => Current == Stage.Sprung;

        /// <summary>Raised when it springs (true) and when the gates lift again (false).</summary>
        public event Action<bool> Changed;

        public void Configure(Vector3 triggerSize) => this.triggerSize = triggerSize;

        /// <summary>As above, with how long the gates may stay shut (a boss fight is long).</summary>
        public void Configure(Vector3 triggerSize, float failsafeTime)
        {
            this.triggerSize = triggerSize;
            this.failsafeTime = failsafeTime;
        }

        /// <summary>Sets the room's area (for working out who is inside).</summary>
        public void SetArea(Bounds room) => _room = room;

        public void AddAmbusher(EnemyController enemy) => _ambushers.Add(enemy);

        /// <summary>A gate across a doorway: held up out of the way until the ambush springs.</summary>
        public void AddGate(Transform gate, float raise)
        {
            _raise = raise;
            _gateDown.Add(gate.position);
            gate.position += Vector3.up * raise;
            _gates.Add(gate);

            // A shut gate also closes the way for enemies: without this they walked through it (0.6.6).
            var block = gate.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            block.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            block.center = Vector3.zero;
            block.size = Vector3.one;
            block.carving = true;
            block.carveOnlyStationary = false;
            block.enabled = false;
            _blocks.Add(block);
        }

        /// <summary>
        /// Follows the host in co-op (5.2): it springs and clears when the host's game says, not on its own.
        /// </summary>
        public bool Follower { get; set; }

        /// <summary>Springs or clears because the host's ambush did (co-op).</summary>
        public void MatchHost(bool sprung)
        {
            if (sprung && Current == Stage.Waiting)
            {
                Current = Stage.Sprung;
                _lockedTime = 0f;
                GameAudio.PlayAt(Sound.GrateDrop, transform.position + _room.extents.y * Vector3.up, 1f, 40f);
                Changed?.Invoke(true);
            }
            else if (!sprung && Current != Stage.Cleared)
            {
                Clear();
            }
        }

        private void Update()
        {
            if (Follower)
            {
                MoveGates(Current == Stage.Sprung);
                return;
            }

            switch (Current)
            {
                case Stage.Waiting:
                    if (PlayerInTrigger())
                    {
                        Spring();
                    }

                    break;

                case Stage.Sprung:
                    _lockedTime += Time.deltaTime;
                    MoveGates(true);
                    if (LivingInside() == 0 || _lockedTime >= failsafeTime)
                    {
                        Clear();
                    }

                    break;

                case Stage.Cleared:
                    MoveGates(false);
                    break;
            }
        }

        /// <summary>Springs the ambush: wakes everyone, and closes the gates if any of them are inside.</summary>
        public void Spring()
        {
            if (Current != Stage.Waiting)
            {
                return;
            }

            // An ambusher still alive but out of the room (drawn out into the corridor): wait, and spring once it
            // is back inside with you, rather than giving up on the ambush (which would leave a boss untouchable).
            if (LivingInside() == 0 && AnyAlive())
            {
                return;
            }

            foreach (EnemyController enemy in _ambushers)
            {
                if (enemy != null)
                {
                    enemy.Awaken();
                }
            }

            if (LivingInside() == 0)
            {
                Current = Stage.Cleared;
                return;
            }

            Current = Stage.Sprung;
            _lockedTime = 0f;
            GameAudio.PlayAt(Sound.GrateDrop, transform.position + _room.extents.y * Vector3.up, 1f, 40f);
            Changed?.Invoke(true);
        }

        private void Clear()
        {
            Current = Stage.Cleared;
            GameAudio.PlayAt(Sound.GateRise, _room.center, 1f, 40f);
            Changed?.Invoke(false);
        }

        private bool AnyAlive()
        {
            foreach (EnemyController enemy in _ambushers)
            {
                if (enemy != null && enemy.State != EnemyState.Dead)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Ambushers still alive and inside the room.</summary>
        public int LivingInside()
        {
            int living = 0;
            foreach (EnemyController enemy in _ambushers)
            {
                if (enemy != null && enemy.State != EnemyState.Dead && (_room.size == Vector3.zero || _room.Contains(enemy.transform.position + Vector3.up)))
                {
                    living++;
                }
            }

            return living;
        }

        /// <summary>True when any living player is inside the trigger area.</summary>
        private bool PlayerInTrigger()
        {
            Vector3 centre = transform.InverseTransformPoint(_room.center);
            foreach (Deepfall.Player.PlayerPresence player in Deepfall.Player.Players.List)
            {
                if (!player.IsAlive)
                {
                    continue;
                }

                Vector3 offset = transform.InverseTransformPoint(player.transform.position) - centre;
                if (Mathf.Abs(offset.x) <= triggerSize.x * 0.5f && Mathf.Abs(offset.z) <= triggerSize.z * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private void MoveGates(bool down)
        {
            for (int i = 0; i < _gates.Count; i++)
            {
                if (_blocks[i].enabled != down)
                {
                    _blocks[i].enabled = down;
                }

                Vector3 target = down ? _gateDown[i] : _gateDown[i] + Vector3.up * _raise;
                _gates[i].position = Vector3.MoveTowards(_gates[i].position, target, gateSpeed * Time.deltaTime);
            }
        }
    }
}
