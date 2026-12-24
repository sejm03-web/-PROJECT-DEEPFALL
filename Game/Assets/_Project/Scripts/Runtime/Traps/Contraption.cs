using Deepfall.Core;
using Deepfall.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Traps
{
    /// <summary>
    /// Something in a room that changes where people can walk: a floor that gives way, a grate that drops open, a
    /// portcullis (0.8.4). Unlike darts and spikes, everyone in co-op must agree on it, so whoever sets it off tells
    /// the others.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public abstract class Contraption : TrapEffect, Deepfall.Core.IMoves
    {
        [Tooltip("Cuts the hole or the gate out of where enemies can walk.")]
        [SerializeField, Optional] protected NavMeshObstacle block;

        private static readonly Collider[] Overlaps = new Collider[24];

        /// <summary>Set off: cracking or gone, open, or raised.</summary>
        public bool Sprung { get; private set; }

        /// <summary>Set off here, by someone or something in this player's game.</summary>
        public override void Fire()
        {
            if (Sprung)
            {
                return;
            }

            Sprung = true;
            OnSprung();
            Deepfall.Net.CoopHooks.ContraptionSprung?.Invoke(this);
        }

        /// <summary>Set off in another player's game: the same happens here, and isn't passed on again.</summary>
        public void SpringAsOthersDid()
        {
            if (!Sprung)
            {
                Sprung = true;
                OnSprung();
            }
        }

        protected abstract void OnSprung();

        /// <summary>Ready to be set off again.</summary>
        protected void Rearm() => Sprung = false;

        /// <summary>Whether anyone alive stands in a box, in this object's own space.</summary>
        protected bool SomeoneIn(Vector3 centre, Vector3 size)
        {
            int count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(centre), size * 0.5f, Overlaps, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = Overlaps[i].GetComponentInParent<IDamageable>();
                if (target != null && !target.IsDead && !(target is IIgnoredByTraps) && !(target is Deepfall.Interaction.Door) && TrapSense.Speaks(target))
                {
                    return true;
                }
            }

            return false;
        }

        private readonly System.Collections.Generic.List<Transform> _items = new System.Collections.Generic.List<Transform>();

        private void LateUpdate()
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Transform item = _items[i];
                float step = 7f * Time.deltaTime;
                if (item == null)
                {
                    _items.RemoveAt(i);
                }
                else if (Physics.Raycast(item.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit floor, 0.25f + step, 1, QueryTriggerInteraction.Ignore) &&
                    !floor.collider.transform.IsChildOf(item))
                {
                    item.position = floor.point + Vector3.up * 0.05f;
                    _items.RemoveAt(i);
                }
                else if (item.position.y < transform.position.y - 8f)
                {
                    _items.RemoveAt(i);
                }
                else
                {
                    item.position += Vector3.down * step;
                }
            }
        }

        /// <summary>Drops every enemy and item in a box. The host's enemies fall, and the others see it.</summary>
        protected void DropEnemies(Vector3 centre, Vector3 size)
        {
            int count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(centre), size * 0.5f, Overlaps, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var enemy = Overlaps[i].GetComponentInParent<EnemyController>();
                if (enemy != null)
                {
                    enemy.LoseFooting();
                }

                var item = Overlaps[i].GetComponentInParent<Deepfall.Items.WorldItem>();
                var friend = Overlaps[i].GetComponentInParent<Deepfall.Net.FallenPlayer>();
                Transform thing = item != null ? item.transform : friend != null ? friend.transform : null;
                if (thing != null && !_items.Contains(thing))
                {
                    _items.Add(thing);
                }
            }
        }
    }
}
