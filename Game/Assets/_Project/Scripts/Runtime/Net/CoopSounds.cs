using System.IO;
using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Teammates' sounds (0.5.7): your swings, shots, reloads and throws play where you stand for the others in the
    /// same place. A joined player's sound goes to the host, which plays it and passes it on to everyone else.
    /// </summary>
    public sealed class CoopSounds : MonoBehaviour
    {
        /// <summary>How far a gunshot carries, in metres; everything else carries <see cref="QuietRange"/>.</summary>
        public const float LoudRange = 70f;
        public const float QuietRange = 25f;

        private void OnEnable()
        {
            CoopHooks.PlayerSound += OnLocalSound;
            CoopLink.On(CoopMessage.Sound, OnSound);
        }

        private void OnDisable()
        {
            CoopHooks.PlayerSound -= OnLocalSound;
            CoopLink.Off(CoopMessage.Sound, OnSound);
        }

        /// <summary>How far a sound carries for teammates.</summary>
        public static float RangeOf(Sound sound) => SoundChoice.IsGunshot(sound) ? LoudRange : QuietRange;

        private void OnLocalSound(Sound sound, Vector3 position, float volume)
        {
            if (!CoopSession.Active)
            {
                return;
            }

            CoopLink.Send(CoopMessage.Sound, Write(sound, position, volume, CoopPlace.Here), reliable: false);
        }

        private void OnSound(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            var sound = (Sound)reader.ReadByte();
            Vector3 position = reader.ReadVector();
            float volume = reader.ReadSingle();
            int place = reader.ReadInt32();
            if (CoopSession.IsHost)
            {
                // Pass it on to everyone but the player who made it.
                CoopLink.Send(CoopMessage.Sound, data, reliable: false, except: sender);
            }

            if (place == CoopPlace.Here)
            {
                GameAudio.PlayAt(sound, position, volume, RangeOf(sound));
            }
        }

        public static byte[] Write(Sound sound, Vector3 position, float volume, int place) => CoopCodec.Write(writer =>
        {
            writer.Write((byte)sound);
            writer.WriteVector(position);
            writer.Write(volume);
            writer.Write(place);
        });
    }
}
