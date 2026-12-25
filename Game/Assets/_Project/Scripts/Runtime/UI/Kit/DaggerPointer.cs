using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The mouse pointer (0.20.2): a dagger with a waisted blade, silver, and gold over whatever a click would work.
    /// Whoever finds something under the mouse calls <see cref="Lit"/> each frame it is there. It is a picture over everything
    /// else, and Windows' own pointer is made invisible meanwhile: Windows shrinks a pointer of ours to 32 dots on any screen.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DaggerPointer : MonoBehaviour
    {
        public const string Folder = "UI/Pointer/";

        /// <summary>Where the point of the blade is in the pictures, from the top left corner, as a share of their size.</summary>
        public const float Tip = 40f / 296f;

        /// <summary>The pictures there are, and how high a screen each is for: about the same share of any screen.</summary>
        public static readonly (int Screen, int Size)[] Sizes = { (0, 40), (900, 52), (1260, 70), (1800, 104) };

        private static int _litAt = -10;

        private Texture2D _silver;
        private Texture2D _gold;
        private Texture2D _nothing;
        private RawImage _picture;
        private int _size;
        private bool _ours;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            _litAt = -10;
            if (Application.isBatchMode)
            {
                return;
            }

            var pointer = new GameObject("Mouse pointer");
            DontDestroyOnLoad(pointer);
            pointer.AddComponent<DaggerPointer>();
        }

        /// <summary>What is under the mouse this frame can be clicked.</summary>
        public static void Lit() => _litAt = Time.frameCount;

        /// <summary>Whether it shows gold now.</summary>
        public static bool IsLit => Time.frameCount - _litAt <= 1;

        public static int SizeFor(int screenHigh)
        {
            int size = Sizes[0].Size;
            foreach ((int screen, int wide) in Sizes)
            {
                if (screenHigh >= screen)
                {
                    size = wide;
                }
            }

            return size;
        }

        public static Texture2D Picture(int size, bool gold) => Resources.Load<Texture2D>($"{Folder}{(gold ? "Gold" : "Silver")}_{size}");

        private void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            _picture = new GameObject("Dagger").AddComponent<RawImage>();
            _picture.transform.SetParent(transform, false);
            _picture.raycastTarget = false;
            _picture.enabled = false;
            _picture.rectTransform.anchorMin = _picture.rectTransform.anchorMax = Vector2.zero;

            // One dot is not quite clear: Windows shows a pointer with nothing in it at all as a black square.
            _nothing = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var clear = new Color32[32 * 32];
            clear[31].a = 1;
            _nothing.SetPixels32(clear);
            _nothing.Apply();
        }

        private void LateUpdate()
        {
            // While another window is in use, Windows' own arrow comes back.
            bool ours = Application.isFocused || InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus;
            if (ours != _ours)
            {
                _ours = ours;
                Cursor.SetCursor(ours ? _nothing : null, Vector2.zero, CursorMode.Auto);
            }

            Mouse mouse = Mouse.current;
            Vector2 at = mouse != null ? mouse.position.ReadValue() : -Vector2.one;
            bool shows = ours && Cursor.visible && at.x >= 0f && at.y >= 0f && at.x <= Screen.width && at.y <= Screen.height;
            _picture.enabled = shows;
            if (!shows)
            {
                return;
            }

            int size = SizeFor(Screen.height);
            if (size != _size)
            {
                _size = size;
                _silver = Picture(size, false);
                _gold = Picture(size, true);
                float tip = Mathf.Round(size * Tip) / size;
                _picture.rectTransform.pivot = new Vector2(tip, 1f - tip);
                _picture.rectTransform.sizeDelta = Vector2.one * size;
            }

            _picture.texture = IsLit ? _gold : _silver;
            _picture.rectTransform.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
        }

        private void OnDestroy()
        {
            if (_ours)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            }

            Destroy(_nothing);
        }
    }
}
