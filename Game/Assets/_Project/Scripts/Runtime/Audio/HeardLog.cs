using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// Testing (-deepfallHeard): writes the name of every sound effect to the log as it starts, so what a move really plays can be
    /// checked. With -deepfallFilm it shows the sounds of each filmed action.
    /// </summary>
    public sealed class HeardLog : MonoBehaviour
    {
        private readonly Dictionary<AudioSource, int> _at = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallHeard") >= 0 && FindAnyObjectByType<HeardLog>() == null)
            {
                DontDestroyOnLoad(new GameObject("Heard Log").AddComponent<HeardLog>().gameObject);
            }
        }

        private void LateUpdate()
        {
            GameAudio audio = GameAudio.Find();
            foreach (AudioSource source in audio.GetComponentsInChildren<AudioSource>())
            {
                bool playing = source.isPlaying && source.clip != null;
                int now = playing ? source.timeSamples : int.MaxValue;
                if (playing && (!_at.TryGetValue(source, out int before) || now < before))
                {
                    Debug.Log($"DEEPFALL: heard: {source.clip.name} at {Time.time:0.000} s, volume {source.volume:0.00}");
                }

                _at[source] = now;
            }
        }
    }
}
