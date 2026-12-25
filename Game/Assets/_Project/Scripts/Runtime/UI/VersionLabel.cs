using UnityEngine;
using UnityEngine.UI;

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


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var label = new GameObject("VersionLabel");
            label.AddComponent<VersionLabel>();
            DontDestroyOnLoad(label);
        }
        private void Awake()
        {
            // Small and grey in the bottom-left corner, under the health and stamina, and over everything else (0.6.3).
            Text words = UiKit.Shaded(UiKit.Words(UiKit.Layer(gameObject, 120).transform, "Version", 15, TextAnchor.LowerLeft, new Color(0.78f, 0.74f, 0.68f, 0.9f)));
            words.text = Describe(Application.version);
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            RectTransform rect = words.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(UiTheme.EdgeMargin, 6f);
            rect.sizeDelta = new Vector2(420f, 24f);
        }
    }
}
