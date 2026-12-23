using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// Another player's footsteps (0.14.1), as each foot of their figure comes down: by the floor, how they're moving and
    /// what they wear. Nothing is sent for it.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FriendSteps : MonoBehaviour
    {
        private readonly ArmourWeight[] _worn = new ArmourWeight[5];
        private PlayerFigure _figure;
        private float _phase;
        private bool _airborne;

        public static int Heard { get; private set; }

        public static void Follow(PlayerFigure figure) => figure.gameObject.AddComponent<FriendSteps>()._figure = figure;

        private void LateUpdate()
        {
            float before = _phase;
            _phase = _figure.FootPhase;
            FigureStance stance = _figure.Stance;
            bool airborne = (stance & FigureStance.Airborne) != 0;
            bool landed = _airborne && !airborne;
            _airborne = airborne;
            if (landed)
            {
                GameAudio.Step(FloorSurface.At(transform.position) == Ground.Water ? Sound.Splash : Sound.Land, transform.position, 0.6f, 18f);
                return;
            }

            if (airborne || _figure.IsDown || (stance & FigureStance.Sliding) != 0 || _figure.FootSpeed < 0.3f || !StepRules.Landed(before, _phase))
            {
                return;
            }

            (float volume, float range) = StepRules.Friend((stance & FigureStance.Crouching) != 0, (stance & FigureStance.Sprinting) != 0);
            if (!GameAudio.InEarshot(transform.position, range))
            {
                return;
            }

            Heard++;
            FigureGear gear = _figure.Gear;
            _worn[0] = StepRules.WeightOf(FigurePart.Head, gear.Head);
            _worn[1] = StepRules.WeightOf(FigurePart.Chest, gear.Chest);
            _worn[2] = StepRules.WeightOf(FigurePart.Hands, gear.Hands);
            _worn[3] = StepRules.WeightOf(FigurePart.Legs, gear.Legs);
            _worn[4] = StepRules.WeightOf(FigurePart.Boots, gear.Boots);
            GameAudio.Step(StepRules.Of(FloorSurface.At(transform.position)), transform.position, volume * (_worn[4] == ArmourWeight.None ? 0.6f : 1f), range);
            if (StepRules.Suit(_worn, out Sound suit, out float share))
            {
                GameAudio.Step(suit, transform.position, volume * share, range);
            }
        }
    }
}
