using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// Player settings that are kept between sessions (in Unity's PlayerPrefs, separate from the
    /// save file, so starting a new save keeps them).
    /// </summary>
    public static class GameSettings
    {
        public const float MinSensitivity = 0.2f;
        public const float MaxSensitivity = 3f;

        private const string VolumeKey = "deepfall.volume";
        private const string SensitivityKey = "deepfall.sensitivity";
        private const string DamageNumbersKey = "deepfall.damageNumbers";
        private const string PlayerNameKey = "deepfall.playerName";

        /// <summary>Master volume, 0 to 1.</summary>
        public static float Volume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.8f));
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                AudioListener.volume = Mathf.Clamp01(value);
            }
        }

        /// <summary>Mouse sensitivity as a multiple of the default.</summary>
        public static float Sensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinSensitivity, MaxSensitivity);
            set => PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
        }

        /// <summary>Whether damage numbers float up from hits. On unless the player turns them off.</summary>
        public static bool DamageNumbers
        {
            get => PlayerPrefs.GetInt(DamageNumbersKey, 1) != 0;
            set => PlayerPrefs.SetInt(DamageNumbersKey, value ? 1 : 0);
        }

        /// <summary>The name shown above you to other players in co-op.</summary>
        public static string PlayerName
        {
            get => Deepfall.Net.SessionRules.NormaliseName(PlayerPrefs.GetString(PlayerNameKey, string.Empty));
            set => PlayerPrefs.SetString(PlayerNameKey, Deepfall.Net.SessionRules.NormaliseName(value));
        }

        public static void Save() => PlayerPrefs.Save();
    }
}
