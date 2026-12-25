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
            CoopHooks.PlayerNoise += OnLocalNoise;
            CoopHooks.PlayerStep += OnLocalStep;
            CoopLink.On(CoopMessage.Noise, OnNoise);
            CoopLink.On(CoopMessage.Sound, OnSound);
        }

        private void OnDisable()
        {
            CoopHooks.PlayerSound -= OnLocalSound;
            CoopHooks.PlayerNoise -= OnLocalNoise;
            CoopHooks.PlayerStep -= OnLocalStep;
            CoopLink.Off(CoopMessage.Noise, OnNoise);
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
            var sound = (Sound)reader.ReadUInt16();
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

        /// <summary>The enemies here only follow the host's, which must be told of a shot to hear it.</summary>
        private void OnLocalNoise(Vector3 position, float radius) => Tell(position, radius, step: false);

        /// <summary>A step lost on the way matters little: another follows.</summary>
        private void OnLocalStep(Vector3 position, float radius) => Tell(position, radius, step: true);

        private static void Tell(Vector3 position, float radius, bool step)
        {
            if (radius > 0f && CoopSession.Active && !CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Noise, WriteNoise(position, radius, CoopPlace.Here, step), reliable: !step);
            }
        }

        private void OnNoise(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            Vector3 position = reader.ReadVector();
            float radius = Mathf.Clamp(reader.ReadSingle(), 0f, LoudRange);
            if (!CoopSession.IsHost || reader.ReadInt32() != CoopPlace.Here)
            {
                return;
            }

            bool step = reader.ReadBoolean();
            int heard = step ? Deepfall.Enemies.EnemyHearing.Footstep(position, radius) : Deepfall.Enemies.EnemyHearing.MakeNoise(position, radius);
            if (ThrowTrial.Wanted)
            {
                Debug.Log($"DEEPFALL: co-op: a friend's {(step ? "step" : "shot")}, heard {radius:0} m off, roused {heard}.");
            }
        }

        public static byte[] WriteNoise(Vector3 position, float radius, int place, bool step = false) => CoopCodec.Write(writer =>
        {
            writer.WriteVector(position);
            writer.Write(radius);
            writer.Write(place);
            writer.Write(step);
        });

        public static byte[] Write(Sound sound, Vector3 position, float volume, int place) => CoopCodec.Write(writer =>
        {
            writer.Write((ushort)sound);
            writer.WriteVector(position);
            writer.Write(volume);
            writer.Write(place);
        });
    }
}
