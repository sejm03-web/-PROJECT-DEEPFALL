using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// Shows the game's version in the bottom-left corner of every scene, so playtest notes and
    /// screenshots say which build they came from. The version is the project's Version setting
    /// (Project Settings > Player), kept in step with the newest entry in CHANGELOG.md (tested).
    /// Created automatically when the game starts; nothing needs adding to a scene.
    /// </summary>
    public sealed class VersionLabel : MonoBehaviour
    {
        /// <summary>The stage of development, shown with the version (from 0.5.8).</summary>
        public const string Stage = "Alpha";

        /// <summary>The kind of build, shown first (from 0.6.3).</summary>
        public const string Build = "Development Build";

        /// <summary>What the corner shows for a version, such as "Development Build   Alpha 0.6.3".</summary>
        public static string Describe(string version) => $"{Build}   {Stage} {version}";

        private GUIStyle _style;
        private string _text;
        private float _styledFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var label = new GameObject("VersionLabel");
            label.AddComponent<VersionLabel>();
            DontDestroyOnLoad(label);
        }

        private void OnGUI()
        {
            // Small and grey in the bottom-left corner, under the health and stamina (0.6.3).
            if (_style == null || !Mathf.Approximately(_styledFor, UiTheme.Unit))
            {
                _styledFor = UiTheme.Unit;
                _style = UiTheme.Variant(UiTheme.Small, 14, new Color(0.78f, 0.74f, 0.68f, 0.9f), TextAnchor.LowerLeft);
                _text = Describe(Application.version);
            }

            float m = UiTheme.SafeMargin;
            GUI.Label(new Rect(m, Screen.height - UiTheme.U(36f), UiTheme.U(300f), UiTheme.U(30f)), _text, _style);
        }
    }
}
