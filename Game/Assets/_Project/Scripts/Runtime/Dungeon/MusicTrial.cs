using System.Collections;
using System.Collections.Generic;
using System.IO;
using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Testing (part "music" of -deepfallUiShots): plays through a quiet arrival, a small fight, a crowd, an elite and the
    /// calm afterwards, recording what the game puts out to a WAV beside the pictures so it can be measured.
    /// </summary>
    public static class MusicTrial
    {
        public static IEnumerator Run(string folder)
        {
            var runner = UnityEngine.Object.FindAnyObjectByType<DungeonRunner>();
            PlayerMotor motor = Players.Local != null ? Players.Local.GetComponent<PlayerMotor>() : null;
            if (runner == null || motor == null)
            {
                yield break;
            }

            var tape = UnityEngine.Object.FindAnyObjectByType<AudioListener>().gameObject.AddComponent<Tape>();
            Say("start");
            float until = Time.time + 24f;
            while (Time.time < until)
            {
                yield return null;
            }

            Say("arrival piece");
            var crowd = new List<EnemyController>();
            void Bring(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 at = motor.transform.position + Quaternion.Euler(0f, 50f * crowd.Count, 0f) * Vector3.forward * 2.4f;
                    crowd.Add(runner.SpawnAsHostDid(0, at, 0f, false, "TrialMusic"));
                }
            }

            void Rouse()
            {
                foreach (EnemyController enemy in crowd)
                {
                    enemy.Health.ApplyDamage(new DamageInfo(1f, motor.gameObject, Vector3.right, enemy.transform.position + Vector3.up, 0f));
                }
            }

            IEnumerator Hold(float seconds, string label)
            {
                float end = Time.time + seconds;
                while (Time.time < end)
                {
                    Players.Local.Health.Heal(500f);
                    yield return null;
                }

                Say(label);
            }

            Bring(1);
            yield return Hold(0.6f, "one enemy, before it is struck");
            Rouse();
            yield return Hold(9f, "one enemy");
            Bring(5);
            yield return null;
            Rouse();
            yield return Hold(11f, "a crowd");
            foreach (EnemyController enemy in crowd)
            {
                enemy.Health.ApplyDamage(new DamageInfo(9999f, motor.gameObject, Vector3.right, enemy.transform.position + Vector3.up, 0f));
            }

            yield return Hold(4f, "4 s after the last fell");
            yield return Hold(10f, "14 s after the last fell");
            MusicDirector.Pretend(Intensity.Boss, 1);
            yield return Hold(9f, "boss, first phase");
            MusicDirector.Pretend(Intensity.Boss, 2);
            yield return Hold(9f, "boss, second phase");
            MusicDirector.Pretend(null, 1);
            yield return Hold(12f, "after the boss");
            tape.Save(Path.Combine(folder, "music_trial.wav"));
        }

        private static void Say(string when) =>
            Debug.Log($"DEEPFALL: music: {when}: calls for {MusicDirector.Now}, piece \"{MusicDirector.Track}\", at {Time.unscaledTime:0.0} s, tape {Tape.Seconds:0.0} s.");
    }
}
