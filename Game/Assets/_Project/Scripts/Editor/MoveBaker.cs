using System.IO;
using Deepfall.Combat;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Puts the movements keyed in Blender (ArtSource/Moves, exported by Tools/moves.ps1) into the game.</summary>
    public static class MoveBaker
    {
        private const string BookPath = "Assets/_Project/Resources/" + MoveBook.ResourcePath + ".asset";

        [MenuItem("DEEPFALL/Art/Bake Moves")]
        public static void Run()
        {
            var book = AssetDatabase.LoadAssetAtPath<MoveBook>(BookPath);
            if (book == null)
            {
                book = ScriptableObject.CreateInstance<MoveBook>();
                AssetDatabase.CreateAsset(book, BookPath);
            }

            JsonUtility.FromJsonOverwrite(File.ReadAllText("ArtSource/Moves/moves.json"), book);
            EditorUtility.SetDirty(book);
            AssetDatabase.SaveAssets();
            MoveBook.Forget();
            Debug.Log($"MOVES baked: {book.Moves.Count}.");
        }

        /// <summary>The blows and the moves in one go.</summary>
        public static void Both()
        {
            BlowBaker.Run();
            Run();
        }
    }
}
