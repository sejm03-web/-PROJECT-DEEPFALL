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
        private const string EffectsKey = "deepfall.volume.effects";
        private const string VoiceKey = "deepfall.volume.voices";
        private const string AmbienceKey = "deepfall.volume.ambience";
        private const string QuickHealKey = "deepfall.quickHeal";
        private const string FieldOfViewKey = "deepfall.fieldOfView";
        private const string FrameLimitKey = "deepfall.frameLimit";
        private const string VSyncKey = "deepfall.vSync";
        private const string DetailKey = "deepfall.detail";
        private const string BindingsKey = "deepfall.bindings";

        public const float MinFieldOfView = 65f;
        public const float MaxFieldOfView = 95f;
        public const float UsualFieldOfView = 75f;

        /// <summary>Frame limits offered; 0 is none.</summary>
        public static readonly int[] FrameLimits = { 0, 60, 90, 120, 144, 165, 240 };

        /// <summary>Weapons, footsteps, items and menus, 0 to 1, on top of the master volume (0.7.1).</summary>
        public static float EffectsVolume { get => Share(EffectsKey); set => PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value)); }

        /// <summary>Enemies' cries, 0 to 1.</summary>
        public static float VoiceVolume { get => Share(VoiceKey); set => PlayerPrefs.SetFloat(VoiceKey, Mathf.Clamp01(value)); }

        /// <summary>Torches, candles, draughts and dripping water, 0 to 1.</summary>
        public static float AmbienceVolume { get => Share(AmbienceKey); set => PlayerPrefs.SetFloat(AmbienceKey, Mathf.Clamp01(value)); }

        /// <summary>Music, 0 to 1 (0.13.2).</summary>
        public static float MusicVolume { get => Share(MusicKey); set => PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }

        private const string MusicKey = "deepfall.volume.music";

        private static float Share(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));

        /// <summary>The healing item kept ready on the hotbar, by its asset name; empty to choose for you.</summary>
        public static string QuickHeal { get => PlayerPrefs.GetString(QuickHealKey, string.Empty); set => PlayerPrefs.SetString(QuickHealKey, value ?? string.Empty); }

        public static float FieldOfView
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(FieldOfViewKey, UsualFieldOfView), MinFieldOfView, MaxFieldOfView);
            set => PlayerPrefs.SetFloat(FieldOfViewKey, Mathf.Clamp(value, MinFieldOfView, MaxFieldOfView));
        }

        /// <summary>Frames per second allowed; 0 for no limit.</summary>
        public static int FrameLimit { get => Mathf.Max(0, PlayerPrefs.GetInt(FrameLimitKey, 0)); set => PlayerPrefs.SetInt(FrameLimitKey, Mathf.Max(0, value)); }

        public static bool VSync { get => PlayerPrefs.GetInt(VSyncKey, 0) != 0; set => PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0); }

        /// <summary>Whether frames a second are shown in the corner (0.14.10). Off unless turned on.</summary>
        public static bool ShowFrameRate { get => PlayerPrefs.GetInt(ShowFrameRateKey, 0) != 0; set => PlayerPrefs.SetInt(ShowFrameRateKey, value ? 1 : 0); }

        private const string ShowFrameRateKey = "deepfall.showFrameRate";

        /// <summary>One part of the graphics: 0 low, 1 medium, 2 high. Until chosen, it follows what the detail was before 0.17.12.</summary>
        public static int Graphics(Deepfall.UI.GraphicsPart part) =>
            Mathf.Clamp(PlayerPrefs.GetInt(DetailKey + "." + part, PlayerPrefs.GetInt(DetailKey, 2)), 0, 2);

        public static void SetGraphics(Deepfall.UI.GraphicsPart part, int value) => PlayerPrefs.SetInt(DetailKey + "." + part, Mathf.Clamp(value, 0, 2));

        /// <summary>Graphics detail: 0 low, 1 medium, 2 high (the usual), or -1 where the parts differ. Setting it sets them all.</summary>
        public static int Detail
        {
            get
            {
                int first = Graphics(0);
                for (int i = 1; i < Deepfall.UI.DisplaySettings.Parts; i++)
                {
                    if (Graphics((Deepfall.UI.GraphicsPart)i) != first)
                    {
                        return -1;
                    }
                }

                return first;
            }
            set
            {
                PlayerPrefs.SetInt(DetailKey, Mathf.Clamp(value, 0, 2));
                for (int i = 0; i < Deepfall.UI.DisplaySettings.Parts; i++)
                {
                    SetGraphics((Deepfall.UI.GraphicsPart)i, value);
                }
            }
        }

        /// <summary>Keys the player has changed, as the Input System saves them; empty for the usual ones.</summary>
        public static string Bindings { get => PlayerPrefs.GetString(BindingsKey, string.Empty); set => PlayerPrefs.SetString(BindingsKey, value ?? string.Empty); }

        private const string SensitivityKey = "deepfall.sensitivity";
        private const string DamageNumbersKey = "deepfall.damageNumbers";
        private const string MapSizeKey = "deepfall.mapSize";
        private const string BloodKey = "deepfall.blood";
        private const string ViewMotionKey = "deepfall.viewMotion";
        private const string ToggleSprintKey = "deepfall.toggleSprint";
        private const string ToggleCrouchKey = "deepfall.toggleCrouch";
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

        /// <summary>The corner map: 0 hidden, then small, medium and large.</summary>
        public static int MapSize { get => Mathf.Clamp(PlayerPrefs.GetInt(MapSizeKey, 2), 0, 3); set => PlayerPrefs.SetInt(MapSizeKey, Mathf.Clamp(value, 0, 3)); }

        /// <summary>Whether a line of help appears the first time something matters (0.13.5). On by default.</summary>
        public static bool Hints
        {
            get => PlayerPrefs.GetInt(HintsKey, 1) != 0;
            set => PlayerPrefs.SetInt(HintsKey, value ? 1 : 0);
        }

        private const string HintsKey = "deepfall.hints";

        /// <summary>How large words are: 0 normal, 1 large, 2 largest (0.19.4).</summary>
        public static int TextSize { get => Mathf.Clamp(PlayerPrefs.GetInt(TextSizeKey, 0), 0, 2); set => PlayerPrefs.SetInt(TextSizeKey, Mathf.Clamp(value, 0, 2)); }

        private const string TextSizeKey = "deepfall.textSize";

        /// <summary>Whether words stand on plain dark backs (0.19.4). Off unless turned on.</summary>
        public static bool PlainBacks { get => PlayerPrefs.GetInt(PlainBacksKey, 0) != 0; set => PlayerPrefs.SetInt(PlainBacksKey, value ? 1 : 0); }

        private const string PlainBacksKey = "deepfall.plainBacks";

        /// <summary>Whether damage numbers float up from hits. On unless the player turns them off.</summary>
        public static bool DamageNumbers
        {
            get => PlayerPrefs.GetInt(DamageNumbersKey, 1) != 0;
            set => PlayerPrefs.SetInt(DamageNumbersKey, value ? 1 : 0);
        }

        /// <summary>Whether a blow from out of view glows at the screen's edge, and a failed block says why (0.17.2). On by default.</summary>
        public static bool FightCues
        {
            get => PlayerPrefs.GetInt(FightCuesKey, 1) != 0;
            set => PlayerPrefs.SetInt(FightCuesKey, value ? 1 : 0);
        }

        private const string FightCuesKey = "deepfall.fightcues";

        /// <summary>Whether blood is shown: spray from wounds, and stains on the floor. On by default.</summary>
        public static bool Blood
        {
            get => PlayerPrefs.GetInt(BloodKey, 1) != 0;
            set => PlayerPrefs.SetInt(BloodKey, value ? 1 : 0);
        }

        /// <summary>How much the view and weapon move with the body, 0 (none) to 1; half by default.</summary>
        public static float ViewMotion
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(ViewMotionKey, 0.5f));
            set => PlayerPrefs.SetFloat(ViewMotionKey, Mathf.Clamp01(value));
        }

        /// <summary>Sprint switches on and off with a press instead of being held.</summary>
        public static bool ToggleSprint
        {
            get => PlayerPrefs.GetInt(ToggleSprintKey, 0) != 0;
            set => PlayerPrefs.SetInt(ToggleSprintKey, value ? 1 : 0);
        }

        /// <summary>Crouch switches on and off with a press instead of being held.</summary>
        public static bool ToggleCrouch
        {
            get => PlayerPrefs.GetInt(ToggleCrouchKey, 0) != 0;
            set => PlayerPrefs.SetInt(ToggleCrouchKey, value ? 1 : 0);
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
