using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// Shows the game's version in the top-left corner of every scene, so playtest notes and
    /// screenshots say which build they came from. The version is the project's Version setting
    /// (Project Settings > Player), kept in step with the newest entry in CHANGELOG.md (tested).
    /// Created automatically when the game starts; nothing needs adding to a scene.
    /// </summary>
    public sealed class VersionLabel : MonoBehaviour
    {
        /// <summary>The stage of development, shown with the version (from 0.5.8).</summary>
        public const string Stage = "Alpha";

        /// <summary>What the corner shows for a version, such as "DEEPFALL Alpha v0.5.8".</summary>
        public static string Describe(string version) => $"DEEPFALL {Stage} v{version}";

        private GUIStyle _style;
        private string _text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var label = new GameObject("VersionLabel");
            label.AddComponent<VersionLabel>();
            DontDestroyOnLoad(label);
        }

        private void OnGUI()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.UpperLeft };
                _style.normal.textColor = new Color(0.85f, 0.8f, 0.7f, 0.6f);
                _text = Describe(Application.version);
            }

            GUI.Label(new Rect(10f, 6f, 300f, 24f), _text, _style);
        }
    }
}
