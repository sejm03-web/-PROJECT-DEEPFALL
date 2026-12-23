namespace Deepfall.UI
{
    /// <summary>
    /// Who made what the game borrows (0.12.12). Keep in step with Resources/Sounds/CREDITS.txt and the fonts' own licences.
    /// </summary>
    public static class Credits
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly (string heading, string words)[] Lines =
        {
            ("PROJECT: DEEPFALL", "Made by batemade. The people, monsters, weapons, armour, items and places were modelled and painted for this game."),
            ("Typefaces", "Cinzel, by The Cinzel Project Authors. EB Garamond, by The EB Garamond Project Authors. Both are used under the SIL Open Font License 1.1."),
            ("Sound recordings, given to everyone (CC0)", "RPG Sound Pack, by artisticdude\n80 CC0 creature SFX and 80 CC0 RPG SFX, by rubberduck\nMonster sound packs, by Ogrebane\nSword swings and sword clashes, by StarNinjas\nDeath and pain grunts, from opengameart.org\nThe Free Firearm Sound Library"),
            ("Music and background recordings, given to everyone (CC0)", "The Old Tower Inn, by RandomMind\nTavern and Dungeon Ambience, by yd\nCathedral in the Forest, by congusbongus\nWhispers in the Fog, by Ruhinre\nBoss Battle Music, by SubspaceAudio (Juhani Junkala)\nDark Cavern Ambient, by Paul Wortmann\nLoopable Dungeon Ambience, by JaggedStone\nDripping Water, by qubodup. Bubbles, by BMacZero. Wind, by SketchMan3\n100 CC0 SFX and 100 CC0 metal and wood SFX, by rubberduck\nThe fight music and the great bell were made for this game."),
            ("Sound packs, from the Unity Asset Store", "RPG Essentials Sound Effects, by leohpaz\nFootsteps - Essentials, by Nox_Sound"),
            ("Made with", "Unity and Blender"),
        };
    }
}
