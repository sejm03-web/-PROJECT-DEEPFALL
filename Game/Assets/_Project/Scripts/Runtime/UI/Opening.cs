using System;
using System.Collections;
using Deepfall.Audio;
using Deepfall.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Deepfall.UI
{
    /// <summary>
    /// The start-up scene (0.20.2): a long fall down a shaft and through a fire, to a hall where the game's name is struck and forged. It plays once
    /// as the game starts, over the main menu, which waits under it. Any key or click goes straight to the menu, and so does
    /// anything going wrong with the film. The pictures are made by ArtSource/mark.py; the sounds are the game's own, laid on here.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Opening : MonoBehaviour
    {
        public const string Film = "UI/Opening/Opening";

        /// <summary>When the dagger strikes the floor, in seconds.</summary>
        public const float Strike = 4f;

        /// <summary>When the theme may start: under the letters as they cool.</summary>
        public const float MusicAt = 5.6f;

        /// <summary>When the fire closes round the fall, and when it has thinned to show the hall.</summary>
        private const float Into = 2f, Through = 3.2f;

        private const float GiveUp = 5f, SettleMost = 2f, HintAt = 1.2f, Lift = 0.7f;

        /// <summary>What is heard, and when.</summary>
        public static readonly (float At, Sound What, float Loud)[] Cues =
        {
            (Into - 0.15f, Sound.VentBurst, 0.9f),
            (Into + 0.15f, Sound.Explosion, 0.28f),
            (Strike - 0.24f, Sound.SwingHeavy, 0.5f),
            (Strike, Sound.CutlassHitWall, 0.9f),
            (Strike, Sound.GroundSlam, 0.75f),
            (Strike + 0.05f, Sound.StoneCrack, 0.5f),
            (Strike + 0.5f, Sound.StoneFall, 0.35f),
            (Strike + 0.6f, Sound.AnvilWork, 0.4f),
            (Strike + 1.5f, Sound.VentHiss, 0.4f),
            (Strike + 2.2f, Sound.VentHiss, 0.25f),
        };

        private static Opening _up;

        /// <summary>True while it has the screen: the menu under it waits for the keys and the mouse.</summary>
        public static bool Playing => _up != null && !_up._done;

        /// <summary>How far into the film it is, in seconds; for checks.</summary>
        public static float At => _up != null && _up._player != null && _up._picture.enabled ? (float)_up._player.time : 0f;

        /// <summary>Not for automated tests, which go straight to what they test, unless one asks with -deepfallOpening.</summary>
        public static bool Wanted => !Application.isBatchMode
            && (!SaveSystem.UsesTestSave || Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallOpening") >= 0);

        private VideoPlayer _player;
        private RenderTexture _screen;
        private CanvasGroup _all;
        private RawImage _picture;
        private Text _hint;
        private AudioSource _fire;
        private AudioSource _wind;
        private bool _failed;
        private bool _done;

        public static void Play()
        {
            if (_up == null && Wanted)
            {
                _up = new GameObject("Opening").AddComponent<Opening>();
            }
        }

        private void Awake()
        {
            MusicDirector.Waiting = true;
            AudioListener.pause = true;
            Canvas canvas = UiKit.Layer(gameObject, 130);
            _all = gameObject.AddComponent<CanvasGroup>();
            UiKit.Stretch(UiKit.Fill(canvas.transform, "Black", Color.black).rectTransform);
            _picture = UiKit.Stretch(UiKit.Rect("Film", canvas.transform)).gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            _picture.enabled = false;
            _hint = UiKit.Words(UiKit.Page("Page", canvas.transform), "Hint", 20, TextAnchor.LowerRight, UiKit.Quiet);
            _hint.text = "Any key to skip";
            _hint.enabled = false;
            UiKit.At(_hint.rectTransform, 1480f, 1000f, 400f, 40f);
        }

        private IEnumerator Start()
        {
            var clip = Resources.Load<VideoClip>(Film);
            if (clip != null)
            {
                _screen = new RenderTexture((int)clip.width, (int)clip.height, 0);
                _picture.texture = _screen;
                var fit = _picture.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = (float)clip.width / clip.height;
                _player = gameObject.AddComponent<VideoPlayer>();
                _player.playOnAwake = false;
                _player.source = VideoSource.VideoClip;
                _player.clip = clip;
                _player.renderMode = VideoRenderMode.RenderTexture;
                _player.targetTexture = _screen;
                _player.audioOutputMode = VideoAudioOutputMode.None;
                _player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                _player.skipOnDrop = true;
                _player.errorReceived += (_, why) =>
                {
                    Debug.LogWarning("DEEPFALL: the start-up scene can't play here: " + why);
                    _failed = true;
                };
                _player.Prepare();
                yield return Settle();
                if (_player.isPrepared && !_failed)
                {
                    yield return Run((float)clip.length);
                }
            }

            yield return End();
        }

        /// <summary>Waits in the dark for the film, and for the hub's first heavy frames to pass.</summary>
        private IEnumerator Settle()
        {
            int smooth = 0;
            float began = Time.realtimeSinceStartup;
            while (!_failed && Time.realtimeSinceStartup - began < GiveUp)
            {
                yield return null;
                smooth = Time.unscaledDeltaTime < 0.05f ? smooth + 1 : 0;
                if (_player.isPrepared && (smooth >= 5 || Time.realtimeSinceStartup - began > SettleMost))
                {
                    yield break;
                }
            }
        }

        private IEnumerator Run(float length)
        {
            _wind = Loop(Sound.Draught);
            _fire = Loop(Sound.HearthBurn);
            _player.Play();
            int next = 0;
            float began = Time.realtimeSinceStartup;
            while (!_failed)
            {
                float at = (float)_player.time, real = Time.realtimeSinceStartup - began;
                if (_player.frame >= 0)
                {
                    _picture.enabled = true;
                }

                for (; next < Cues.Length && Cues[next].At <= at; next++)
                {
                    GameAudio.Play2D(Cues[next].What, Cues[next].Loud, ignorePause: true);
                }

                // The wind of the fall grows until the fire, and dies away through it. The fire roars, then settles in the hall.
                _wind.volume = GameSettings.EffectsVolume * (at < Into ? 0.15f + 0.85f * at / Into : 1f - Mathf.SmoothStep(0f, 1f, (at - Into) / (Through - Into)));
                _fire.volume = GameSettings.EffectsVolume * Mathf.Clamp01((at - 1.2f) / 0.9f) * Mathf.Lerp(1f, 0.8f, (at - Through) / 0.8f);
                MusicDirector.Waiting = at < MusicAt;
                _hint.enabled = real > HintAt;
                if (Pressed() || at >= length - 0.05f || real > length + 3f)
                {
                    // One frame more, so that the same press does nothing in the menu.
                    yield return null;
                    yield break;
                }

                yield return null;
            }
        }

        private static bool Pressed()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            return keys != null && keys.anyKey.wasPressedThisFrame
                || mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame);
        }

        private AudioSource Loop(Sound sound)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = GameAudio.ClipFor(sound);
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.ignoreListenerPause = true;
            if (source.clip != null)
            {
                source.Play();
            }

            return source;
        }

        /// <summary>Gives the screen, the mouse and the hub's sounds to the menu.</summary>
        private IEnumerator End()
        {
            _done = true;
            _hint.enabled = false;
            Release();
            if (_player != null)
            {
                _player.Pause();
            }

            float fire = _fire != null ? _fire.volume : 0f, wind = _wind != null ? _wind.volume : 0f;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Lift)
            {
                _all.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                if (_fire != null)
                {
                    _fire.volume = fire * (1f - t);
                    _wind.volume = wind * (1f - t);
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private void LateUpdate()
        {
            if (!_done)
            {
                Cursor.visible = false;
            }
        }

        private static void Release()
        {
            MusicDirector.Waiting = false;
            AudioListener.pause = Core.GameClock.WorldStopped;
            Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
        }

        private void OnDestroy()
        {
            if (!_done)
            {
                Release();
            }

            if (_screen != null)
            {
                _screen.Release();
                Destroy(_screen);
            }

            if (_up == this)
            {
                _up = null;
            }
        }
    }
}
