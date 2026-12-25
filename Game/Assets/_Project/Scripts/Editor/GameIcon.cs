using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The game's icon, the half-cooled dagger and briar (0.20.2), with a picture of its own for each size, made by
    /// ArtSource/mark.py. Every build sets it, and lets the game start on its own scene in place of Unity's logo.
    /// </summary>
    public static class GameIcon
    {
        public const string Folder = "Assets/_Project/Made/Icon";

        private static readonly int[] Made = { 16, 24, 32, 48, 64, 128, 256, 512 };

        [MenuItem("DEEPFALL/Set the game icon")]
        public static void Apply()
        {
            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, sizes.Select(Picture).ToArray(), IconKind.Application);
            PlayerSettings.SplashScreen.show = false;
            AssetDatabase.SaveAssets();
        }

        public static Texture2D Picture(int size)
        {
            int made = Made.Where(wide => wide >= size).DefaultIfEmpty(Made[Made.Length - 1]).First();
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/Icon_{made}.png");
        }
    }
}
