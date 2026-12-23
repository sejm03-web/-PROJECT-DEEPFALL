using Deepfall.Audio;
using System;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ Being hit

        private void OnDamageTaken(DamageInfo info)
        {
            Feel(info);
            if (_puppet || State == EnemyState.Dead)
            {
                return;
            }

            // Whoever hurts it draws it: it turns on them at the next look round.
            if (Deepfall.Player.Players.IsPlayer(info.Source) && info.Source.transform.root.gameObject != _lastAttacker)
            {
                _lastAttacker = info.Source.transform.root.gameObject;
                _findTargetTimer = 0f;
            }

            // Fire and traps burst a crawler where it stands.
            if (definition.cloudRadius > 0f && info.Amount > 0f && info.Source == null && !info.IsDirectional)
            {
                Burst();
                return;
            }

            CheckEnrage();

            // An untouchable enemy (the boss before its doors seal) ignores a hit from outside entirely: it neither
            // wakes nor staggers, but waits for the doors to seal.
            if (Untouchable)
            {
                return;
            }

            if (State == EnemyState.Dormant)
            {
                Awaken();
            }

            // Being hit always gets its attention, and skips the noticing pause.
            if (State == EnemyState.Idle || State == EnemyState.Noticing || State == EnemyState.Returning)
            {
                if (info.Source != null)
                {
                    _lastKnownPosition = info.Source.transform.position;
                }

                _timeSinceSeen = 0f;
                Enter(EnemyState.Chasing);
            }

            if (_guardBroken)
            {
                BreakGuard(info);
                return;
            }

            if (Poise.ApplyImpact(info.Impact))
            {
                Stagger(info);
            }
        }
    }
}
