using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Net;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// Plays the music (0.13.2), kept between scenes. The menu and the hub have the theme, a place below has one that drifts in now and
    /// then, fights build from three layers that keep time with each other (0.13.3), and the boss has his own. What should
    /// play is worked out from what is on the floor a few times a second (<see cref="MusicRules"/>); it sends nothing to
    /// friends, whose floors hold the same enemies in the same states.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class MusicDirector : MonoBehaviour
    {
        private const float TrackLoudness = 0.34f, HubLoudness = 0.3f, BossLoudness = 0.85f;
        private const float PulseLoudness = 0.5f, TensionLoudness = 0.4f, DrumLoudness = 0.46f;
        private const float LookEvery = 0.25f;

        /// <summary>One source and the muffling on it.</summary>
        private sealed class Voice
        {
            public AudioSource source;
            public AudioLowPassFilter muffle;
            public string track = string.Empty;
            public float level;
            public float cutoff = MusicRules.Open;
            public ResourceRequest loading;
        }

        private readonly List<Foe> _foes = new List<Foe>();
        private readonly HashSet<EnemyController> _ambushers = new HashSet<EnemyController>();
        private Voice[] _tracks;
        private Voice[] _layers;
        private int _front;
        private float _look;
        private float _linger;
        private float _hubClock;
        private bool _fromMenu;
        private DungeonRunner _runner;
        private AmbushRoom[] _ambushes = new AmbushRoom[0];
        private int _floor = -1;
        private QuietSpell _quiet;
        private HubController _hub;
        private bool _layersReady;

        /// <summary>What the fighting calls for now, with its lingering.</summary>
        public static Intensity Now { get; private set; }

        /// <summary>Testing: calls for this much, whatever is about; null to look again.</summary>
        public static void Pretend(Intensity? intensity, int phase) => (_pretend, _phase) = (intensity, phase);

        private static Intensity? _pretend;
        private static int _phase = 1;

        /// <summary>The main menu is open. It plays the theme, which carries on into the hub without starting again.</summary>
        public static bool AtMenu { get; set; }

        /// <summary>The start-up scene is playing, and the theme waits for its place in it (0.20.2).</summary>
        public static bool Waiting { get; set; }

        /// <summary>The piece playing now, for checks; empty when it's quiet.</summary>
        public static string Track { get; private set; } = string.Empty;

        // Before any scene, so that a menu can already have said it's open by the time the music starts.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => AtMenu = Waiting = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            Now = Intensity.None;
            Track = string.Empty;
            _pretend = null;
            var music = new GameObject("MusicDirector");
            DontDestroyOnLoad(music);
            music.AddComponent<MusicDirector>();
        }

        private void Awake()
        {
            _tracks = new[] { NewVoice("Track_A"), NewVoice("Track_B") };
            _layers = new[] { NewVoice("Pulse"), NewVoice("Tension"), NewVoice("Drums") };
            string[] names = { "Fight_Pulse", "Fight_Tension", "Fight_Drums" };
            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i].track = names[i];
                _layers[i].loading = Resources.LoadAsync<AudioClip>("Music/" + names[i]);
            }
        }

        private int BossPhase => _pretend != null ? _phase : _runner != null && _runner.Boss != null ? _runner.Boss.Phase : 1;

        private Voice NewVoice(string title)
        {
            var child = new GameObject(title);
            child.transform.SetParent(transform, false);
            var voice = new Voice { source = child.AddComponent<AudioSource>(), muffle = child.AddComponent<AudioLowPassFilter>() };
            voice.source.playOnAwake = false;
            voice.source.loop = true;
            voice.source.spatialBlend = 0f;
            voice.source.volume = 0f;
            voice.source.priority = 0;
            voice.source.ignoreListenerPause = true;
            voice.source.bypassReverbZones = true;
            voice.muffle.cutoffFrequency = MusicRules.Open;
            voice.muffle.enabled = false;
            return voice;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _look -= dt;
            if (_look <= 0f)
            {
                _look = LookEvery;
                Look();
            }

            bool down = PlayerDowned.Local != null && PlayerDowned.Local.IsDown;
            float cutoff = down ? MusicRules.DownedCutoff : MusicRules.Open;
            string want = Choose(dt, out float loud, out float fade);
            if (want == "Boss_1" && !down)
            {
                cutoff = MusicRules.BossCutoff(BossPhase);
            }

            PlayTrack(want, loud, fade, cutoff, dt);
            PlayLayers(down ? MusicRules.DownedCutoff : MusicRules.Open, dt);
        }

        /// <summary>Works out where we are and what is after us.</summary>
        private void Look()
        {
            if (_runner == null)
            {
                _runner = FindAnyObjectByType<DungeonRunner>();
                _floor = -1;
            }

            if (_hub == null)
            {
                _hub = _runner == null ? FindAnyObjectByType<HubController>() : null;
            }

            var heard = Intensity.None;
            Camera ear = Camera.main;
            if (_runner != null && ear != null && _runner.Foes.Count > 0)
            {
                if (_floor != _runner.Floor)
                {
                    _floor = _runner.Floor;
                    _quiet = new QuietSpell(_floor * 31 + System.Environment.TickCount);
                    _ambushes = FindObjectsByType<AmbushRoom>();
                }

                heard = _pretend ?? MusicRules.Of(Foes(ear.transform.position));
            }

            // Rises at once; holds on a little before it dies away.
            if (heard >= Now && heard != Intensity.None)
            {
                Now = heard;
                _linger = MusicRules.Linger;
            }
            else
            {
                _linger -= LookEvery;
                if (_linger <= 0f || _runner == null)
                {
                    Now = heard;
                    _linger = heard == Intensity.None ? 0f : MusicRules.Linger;
                }
            }
        }

        private List<Foe> Foes(Vector3 ear)
        {
            _ambushers.Clear();
            foreach (AmbushRoom room in _ambushes)
            {
                if (room != null && room.Current == AmbushRoom.Stage.Sprung)
                {
                    foreach (EnemyController enemy in room.Ambushers)
                    {
                        _ambushers.Add(enemy);
                    }
                }
            }

            _foes.Clear();
            EnemyController boss = _runner.Boss != null ? _runner.Boss.Controller : null;
            foreach (EnemyController enemy in _runner.Foes)
            {
                if (enemy == null || !enemy.isActiveAndEnabled)
                {
                    continue;
                }

                _foes.Add(new Foe
                {
                    distance = Vector3.Distance(ear, enemy.transform.position),
                    roused = Embers.HeatIn(enemy.State) >= Embers.Roused,
                    elite = enemy.Definition != null && enemy.Definition.isElite,
                    boss = enemy == boss,
                    ambush = _ambushers.Contains(enemy),
                });
            }

            return _foes;
        }

        /// <summary>The piece that should be playing, how loud, and how quickly to change to it.</summary>
        private string Choose(float dt, out float loud, out float fade)
        {
            loud = 0f;
            fade = 4f;
            if (Waiting)
            {
                return string.Empty;
            }

            if (AtMenu)
            {
                (_fromMenu, _hubClock) = (true, 0f);
                loud = HubLoudness;
                return MusicRules.Theme;
            }

            if (_runner != null)
            {
                _fromMenu = false;
                bool lost = Deepfall.Player.Players.Local != null && Deepfall.Player.Players.Local.Health.IsDead && !PlayerDowned.FriendStanding();
                if (lost || _runner.IsRunOver)
                {
                    // The bells for a death or a homecoming have the floor.
                    fade = 1.2f;
                    Now = Intensity.None;
                    return string.Empty;
                }

                if (Now == Intensity.Boss)
                {
                    loud = BossLoudness * MusicRules.BossLoudness(BossPhase);
                    fade = 1.6f;
                    return "Boss_1";
                }

                if (_quiet == null)
                {
                    return string.Empty;
                }

                _quiet.Step(dt, Now != Intensity.None);
                if (!_quiet.Playing)
                {
                    fade = Now == Intensity.None ? 9f : 2.5f;
                    return string.Empty;
                }

                loud = TrackLoudness;
                fade = 7f;
                return MusicRules.TrackFor(_runner.Place);
            }

            if (_hub == null)
            {
                // Between the menu and the hub, the theme plays on.
                loud = _fromMenu ? HubLoudness : 0f;
                return _fromMenu ? MusicRules.Theme : string.Empty;
            }

            _fromMenu = false;
            _hubClock += dt;
            if (_hubClock > MusicRules.HubPiece + MusicRules.HubPause)
            {
                _hubClock = 0f;
            }

            loud = HubLoudness;
            return _hubClock > MusicRules.HubPiece ? string.Empty : MusicRules.Theme;
        }

        private void PlayTrack(string want, float loud, float fade, float cutoff, float dt)
        {
            Voice front = _tracks[_front];
            if (want.Length > 0 && front.track != want)
            {
                // The other source takes over, while this one fades.
                _front = 1 - _front;
                front = _tracks[_front];
                front.source.Stop();
                front.level = 0f;
                front.track = want;
                front.cutoff = cutoff;
                front.loading = Resources.LoadAsync<AudioClip>("Music/" + want);
            }

            if (front.loading != null && front.loading.isDone)
            {
                front.source.clip = front.loading.asset as AudioClip;
                front.loading = null;
            }

            // While a piece is still being fetched it isn't playing yet, but it has been asked to, and once is enough.
            if (front.track == want && want.Length > 0 && front.source.clip != null && front.loading == null && !front.source.isPlaying
                && front.source.clip.loadState != AudioDataLoadState.Loading)
            {
                front.source.Play();
                Debug.Log($"DEEPFALL: music: {want} begins, at {Time.unscaledTime:0.00} s");
            }

            for (int i = 0; i < _tracks.Length; i++)
            {
                bool wanted = i == _front && want.Length > 0;
                Shape(_tracks[i], wanted && _tracks[i].source.isPlaying ? loud : 0f, 0.5f / fade, i == _front ? cutoff : _tracks[i].cutoff, dt);
                if (!wanted && _tracks[i].level <= 0f && _tracks[i].source.isPlaying)
                {
                    _tracks[i].source.Stop();
                    _tracks[i].source.clip = null;
                    _tracks[i].track = string.Empty;
                }
            }

            Track = _tracks[_front].source.isPlaying && want.Length > 0 ? want : string.Empty;
        }

        private void PlayLayers(float cutoff, float dt)
        {
            if (!_layersReady)
            {
                foreach (Voice layer in _layers)
                {
                    if (!layer.loading.isDone)
                    {
                        return;
                    }

                    layer.source.clip = layer.loading.asset as AudioClip;
                    if (layer.source.clip == null)
                    {
                        return;
                    }

                    layer.source.clip.LoadAudioData();
                }

                _layersReady = true;
            }

            MusicRules.Layers(Now, out float pulse, out float tension, out float drums);
            if (Now != Intensity.None && pulse > 0f && !_layers[0].source.isPlaying)
            {
                // All three start on the same instant, so they stay in time however they come and go.
                double at = AudioSettings.dspTime + 0.08;
                foreach (Voice layer in _layers)
                {
                    layer.source.PlayScheduled(at);
                }
            }

            Shape(_layers[0], pulse * PulseLoudness, pulse > 0f ? 0.6f : 0.14f, cutoff, dt);
            Shape(_layers[1], tension * TensionLoudness, tension > 0f ? 0.25f : 0.12f, cutoff, dt);
            Shape(_layers[2], drums * DrumLoudness, drums > 0f ? 0.7f : 0.16f, cutoff, dt);
            if (Now == Intensity.None || Now == Intensity.Boss)
            {
                if (_layers[0].source.isPlaying && _layers[0].level + _layers[1].level + _layers[2].level <= 0f)
                {
                    foreach (Voice layer in _layers)
                    {
                        layer.source.Stop();
                    }
                }
            }
        }

        /// <summary>Eases a voice's loudness and muffling.</summary>
        private static void Shape(Voice voice, float level, float speed, float cutoff, float dt)
        {
            voice.level = Mathf.MoveTowards(voice.level, level, speed * dt);
            voice.cutoff = Mathf.Exp(Mathf.MoveTowards(Mathf.Log(voice.cutoff), Mathf.Log(cutoff), dt * 2.4f));
            bool muffled = voice.cutoff < MusicRules.Open * 0.95f;
            voice.muffle.enabled = muffled;
            if (muffled)
            {
                voice.muffle.cutoffFrequency = voice.cutoff;
            }

            float hush = Deepfall.Core.GameClock.WorldStopped ? 0.5f : 1f;
            voice.source.volume = voice.level * hush * GameSettings.MusicVolume;
        }
    }
}
