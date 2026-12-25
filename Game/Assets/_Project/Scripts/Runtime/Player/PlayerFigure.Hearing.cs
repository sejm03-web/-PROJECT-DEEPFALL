using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// What is heard of the hands as they drink, bind and light. It follows the movement itself, on the player's own arms and on
    /// friends' figures alike, so it keeps step, falls silent when the hands are called away, and nothing need be sent.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>How far off a friend can be heard at it, in metres.</summary>
        private const float HandsCarry = 14f;

        private static readonly (Sound What, float At)[] Nothing = new (Sound, float)[0];
        private (Sound What, float At)[] _heard = Nothing;

        /// <summary>Plays whatever the hands have come to in the last <paramref name="dt"/> seconds.</summary>
        private void Hear(float dt)
        {
            if (!Application.isPlaying)
            {
                return;
            }

            float from = _actTime - dt;
            if (from <= 0f)
            {
                DressingCatalogue catalogue = DressingCatalogue.Active;
                string item = Handles && _signal.Item != 0 && catalogue != null ? catalogue.KeyOf(_signal.Item) : null;
                _heard = string.IsNullOrEmpty(item) ? Nothing : SoundChoice.Heard(_signal.Act, item, _signal.Seconds);
            }

            if (!Handles)
            {
                return;
            }

            foreach ((Sound what, float at) in _heard)
            {
                if (at <= from || at > _actTime)
                {
                    continue;
                }

                if (_own)
                {
                    GameAudio.Play2D(what);
                }
                else if (SoundChoice.Carries(what))
                {
                    GameAudio.PlayAt(what, Head.position, 1f, HandsCarry);
                }
            }
        }
    }
}
