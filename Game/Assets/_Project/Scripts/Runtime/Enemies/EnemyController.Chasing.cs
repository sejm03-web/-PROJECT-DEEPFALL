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
        // ------------------------------------------------------------ Chasing and attacking

        private void UpdateChase(bool targetValid)
        {
            if (!targetValid || _timeSinceSeen > definition.loseInterestTime)
            {
                Enter(EnemyState.Returning);
                return;
            }

            if (TargetBeyondLeash)
            {
                _leashed = true;
                Enter(EnemyState.Returning);
                return;
            }

            // A closed door in the way gets broken down rather than stopping the hunt.
            if (BashDoor())
            {
                return;
            }

            float distance = FlatDistance(_target.position);
            if (definition.hasFirearm && RangedChase(distance))
            {
                return;
            }

            if (StayAtPost())
            {
                return;
            }

            if (definition.cloudRadius > 0f)
            {
                // A crawler has no attack: it closes in, swells, and bursts.
                MoveTo(_lastKnownPosition, definition.chaseSpeed, 0.5f);
                FaceMovement();
                if (CanSeeTarget && StrikingDistance(_target.position) <= definition.burstTriggerRange)
                {
                    Halt();
                    Enter(EnemyState.Bursting);
                    GameAudio.PlayAt(Sound.HollowGrowl, eyes.position, 1f, 20f);
                }

                return;
            }

            if (definition.fearsFire && AvoidFire())
            {
                return;
            }

            if (Pack != null && definition.circleDistance > 0f && CanSeeTarget && distance < definition.circleDistance + 3f && !Pack.HasTurn(this, Time.time))
            {
                Circle();
                return;
            }

            MoveTo(_lastKnownPosition, definition.chaseSpeed * SpeedFactor, ChaseStoppingDistance);

            if (CanSeeTarget && distance < 4f)
            {
                TurnTowards(_target.position, definition.turnSpeed);
            }
            else
            {
                FaceMovement();
            }

            if (!CanSeeTarget || _cooldown > 0f || FacingAngle(_target.position) > AttackFacingAngle || (definition.ghostly && InsideWall))
            {
                return;
            }

            EnemyAttack attack = definition.ChooseAttack(StrikingDistance(_target.position), Random.value, _enraged);
            if (attack != null)
            {
                StartAttack(attack);
            }
        }
    }
}
