using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>Testing: keeps everything heard, for saving as a WAV.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Tape : MonoBehaviour
    {
        private readonly List<float[]> _heard = new List<float[]>();
        private int _channels = 2;
        private int _rate;
        private static long _samples;

        /// <summary>How much has been recorded.</summary>
        public static float Seconds { get; private set; }

        private void Awake()
        {
            _rate = AudioSettings.outputSampleRate;
            _samples = 0;
        }

        private void Update() => Seconds = _samples / (float)_rate;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            _channels = channels;
            lock (_heard)
            {
                _heard.Add((float[])data.Clone());
                _samples += data.Length / channels;
            }
        }

        public void Save(string path)
        {
            enabled = false;
            lock (_heard)
            {
                int count = 0;
                foreach (float[] each in _heard)
                {
                    count += each.Length;
                }

                using (var file = new BinaryWriter(File.Create(path)))
                {
                    file.Write(Encoding.ASCII.GetBytes("RIFF"));
                    file.Write(36 + count * 2);
                    file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                    file.Write(16);
                    file.Write((short)1);
                    file.Write((short)_channels);
                    file.Write(_rate);
                    file.Write(_rate * _channels * 2);
                    file.Write((short)(_channels * 2));
                    file.Write((short)16);
                    file.Write(Encoding.ASCII.GetBytes("data"));
                    file.Write(count * 2);
                    foreach (float[] each in _heard)
                    {
                        foreach (float sample in each)
                        {
                            file.Write((short)(Mathf.Clamp(sample, -1f, 1f) * 32767f));
                        }
                    }
                }

                Debug.Log($"DEEPFALL: music: recorded {count / _channels / (float)_rate:0.0} s to {path}.");
            }
        }
    }
}
