using System.Collections.Generic;
using System.IO;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using Unity.AI.Navigation;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// Sparring at the Training Ground (0.11.7). Whoever is in the ring while a bout is on fights for nothing: their gear,
    /// ammunition, wear and health are put aside as they begin and given back as they leave, yield or win. In a group the
    /// host's game runs the foe, as in the dungeon, and everyone in the hub sees the same bout.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SparringRing : HubMenu, ISharedFloor
    {
        private const byte Off = 0, Ready = 1, On = 2, Won = 3;
        private const float ReadyTime = 2f;
        private const float WonTime = 4f;
        private const float EmptyTime = 2f;
        private const float SendEvery = 0.4f;

        private static SparringRing _current;

        [Tooltip("The ring's own space: x runs from the gate to the back wall.")]
        [SerializeField] private Transform frame;
        [SerializeField] private NavMeshSurface navigation;
        [SerializeField] private EnemyController[] foes = new EnemyController[0];
        [SerializeField] private Vector3 inside = new Vector3(8.7f, 0f, -6f);
        [SerializeField] private Vector3 outside = new Vector3(18.9f, 0f, 6f);
        [SerializeField] private Vector3 foeSpot = new Vector3(16f, 0f, 0f);
        [SerializeField] private Vector3 gate = new Vector3(6.6f, 0f, 0f);

        private byte _phase;
        private byte _bout;
        private int _foe = SparringRules.Dummies;
        private float _since;
        private float _empty;
        private float _next;
        private EnemyController _enemy;
        private CoopWorld _world;
        private bool _walkable;
        private byte _sitsOut;
        private bool _satOut;
        private SavedLoadout _held;
        private float _health;
        private bool _bled;
        private PlayerPresence _fighter;

        public static SparringRing Current => _current;

        /// <summary>A bout is on, whoever is in it.</summary>
        public bool IsOn => _phase != Off;

        /// <summary>This player is in it.</summary>
        public bool IsFighting => _held != null;

        public EnemyController Enemy => _enemy;
        public IReadOnlyList<EnemyController> Foes => foes;
        public byte Phase => _phase;

        private static bool Joined => CoopSession.Active && !CoopSession.IsHost;

        protected override string Title => "The Ring";
        protected override Vector2 Board => IsOn ? new Vector2(760f, 400f) : new Vector2(1330f, 900f);
        protected override string Shows => $"{IsOn} {_foe} {Hub.AreaLevel(Area.Training)}";

        public override string GetPrompt(PlayerInteractor interactor) => IsOn ? "The ring: end the bout" : "The ring: practise or spar, at no cost";

        public bool InRing(Vector3 position)
        {
            Vector3 p = frame.InverseTransformPoint(position);
            return p.x > inside.x && p.x < outside.x && p.z > inside.z && p.z < outside.z;
        }

        public Vector3 At(Vector3 local) => frame.TransformPoint(local);

        private void OnEnable()
        {
            _current = this;
            if (SparTrial.Wanted && SaveSystem.UsesTestSave)
            {
                SparTrial.Begin(this, Hub);
            }

            ThrownWeapon.NothingLeft = () => IsFighting;
            CoopLink.On(CoopMessage.Spar, OnSpar);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            CoopLink.Off(CoopMessage.Spar, OnSpar);
            if (_current == this)
            {
                Leave();
                Clear();
                _current = null;
                ThrownWeapon.NothingLeft = null;
            }
        }

        // ------------------------------------------------------------ The menu

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 56f;
            float wide = page.Wide - side * 2f, top = 108f;
            if (IsOn)
            {
                top += UiParts.Lines(body, side, top + 20f, wide, _foe == SparringRules.Dummies ? "Someone is practising." : $"A bout with the {SparringRules.Foes[_foe].Name} is on.", 23, UiTheme.Parchment, TextAnchor.UpperCenter) + 50f;
                page.Button(body, "End it", (page.Wide - 260f) * 0.5f, top, 260f, 54f, () =>
                {
                    Ask(End);
                    Close();
                });
                return;
            }

            top += UiParts.Lines(body, side, top, wide, "Nothing here is lost or gained. Your gear, ammunition and health are given back when you leave the ring, yield or win.", 20, UiKit.Quiet, TextAnchor.UpperCenter) + 16f;
            const int across = 4;
            const float gap = 18f;
            float each = (wide - gap * (across - 1)) / across, high = (page.High - 104f - top - gap) * 0.5f;
            for (int i = 0; i <= SparringRules.Foes.Count; i++)
            {
                Choice(page, body, i - 1, side + i % across * (each + gap), top + i / across * (high + gap), each, high);
            }
        }

        /// <summary>One who can be fought, or the dummies, on a card with their picture.</summary>
        private void Choice(MenuPage page, RectTransform body, int foe, float x, float y, float wide, float high)
        {
            const float inside = 14f, button = 42f;
            bool dummies = foe == SparringRules.Dummies;
            string blocker = SparringRules.Blocker(Hub.Data, foe, Hub.AreaLevel(Area.Training));
            float name = Reading.Of(23) + 8f, picture = high - inside * 2f - name - button - 10f;
            RectTransform card = UiParts.Card(body, x, y, wide, high);
            UnityEngine.UI.RawImage photo = UiParts.Photo(card, dummies ? PlaceArt.Area(Area.Training, Mathf.Clamp(Hub.AreaLevel(Area.Training), 1, AreaRules.MaxLevel)) : PlaceArt.Foe(SparringRules.Foes[foe].Enemy),
                inside, inside, wide - inside * 2f, picture, null, false, true);
            if (blocker != null)
            {
                photo.color = new Color(0.42f, 0.42f, 0.47f);
                UiKit.Sign(card, "Lock", wide * 0.5f, inside + picture * 0.5f, 1.3f);
            }

            UiParts.Line(card, inside, inside + picture + 4f, wide - inside * 2f, name, dummies ? "The dummies" : SparringRules.Foes[foe].Name, 23, blocker == null ? UiKit.Bright : UiKit.Quiet, TextAnchor.MiddleCenter);
            float foot = high - inside - button;
            if (blocker != null)
            {
                UiParts.Line(card, inside, foot, wide - inside * 2f, button, blocker, 19, UiKit.Quiet, TextAnchor.MiddleCenter);
            }
            else
            {
                page.Button(card, dummies ? "Practise" : "Spar", (wide - 180f) * 0.5f, foot, 180f, button, () =>
                {
                    Ask(foe);
                    Close();
                });
            }

            UiParts.Edge(card, blocker != null);
        }

        // ------------------------------------------------------------ Beginning and ending, on the host

        private const int End = -2;

        /// <summary>Asks for a bout, or for its end. The host decides.</summary>
        public void Ask(int foe)
        {
            if (Joined)
            {
                CoopLink.Send(CoopMessage.Spar, new[] { (byte)(foe + 10) });
            }
            else
            {
                Decide(foe);
            }
        }

        private void Decide(int foe)
        {
            if (foe == End)
            {
                Enter(Off);
            }
            else if (_phase == Off && foe >= SparringRules.Dummies && foe < foes.Length)
            {
                _foe = foe;
                _bout++;
                _empty = -8f; // time to walk in
                Enter(foe == SparringRules.Dummies ? On : Ready);
            }
        }

        private void Enter(byte phase)
        {
            byte before = _phase;
            _phase = phase;
            _since = Time.time;
            _next = 0f;
            if (phase == Off)
            {
                Clear();
            }

            if (before == phase)
            {
                return;
            }

            if (phase == Ready)
            {
                Hub.ShowMessage($"A {SparringRules.Foes[_foe].Name} is let into the ring. Ready yourself.");
            }
            else if (phase == Won && IsFighting)
            {
                Hub.ShowMessage($"The {SparringRules.Foes[_foe].Name} is beaten.");
            }
        }

        private void OnSpar(ulong sender, byte[] data)
        {
            if (!Joined)
            {
                if (data.Length == 1)
                {
                    Decide(data[0] - 10);
                }

                return;
            }

            if (data.Length != 3)
            {
                return;
            }

            if (data[0] != _bout)
            {
                Clear();
                _bout = data[0];
            }

            _foe = data[2] - 10;
            if (data[1] != _phase && _foe < foes.Length)
            {
                Enter(data[1]);
            }
        }

        // ------------------------------------------------------------ Each frame

        protected override void EachFrame()
        {
            if (Hub.Data == null)
            {
                return;
            }

            if (Joined)
            {
                if (_phase >= On && _foe >= 0 && _enemy == null && _phase != Won)
                {
                    LetIn();
                }
            }
            else
            {
                Run();
            }

            if (IsOn && _enemy != null && CoopSession.Active && _world == null)
            {
                _world = CoopWorld.Share(this, frame, new[] { _enemy });
            }

            if (!CoopSession.Active && _world != null)
            {
                _world.Release();
                _world = null;
            }

            MindFighter();
        }

        private void Run()
        {
            float now = Time.time - _since;
            if (_phase == Ready && now >= ReadyTime)
            {
                LetIn();
                Enter(On);
            }
            else if (_phase == On)
            {
                if (_enemy != null && _enemy.Health.IsDead)
                {
                    Enter(Won);
                }
                else
                {
                    _empty = AnyoneIn() ? 0f : _empty + Time.deltaTime;
                    if (_empty > EmptyTime)
                    {
                        Enter(Off);
                    }
                }
            }
            else if (_phase == Won && now >= WonTime)
            {
                Enter(Off);
            }

            if (CoopSession.Active && Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + SendEvery;
                CoopLink.Send(CoopMessage.Spar, new[] { _bout, _phase, (byte)(_foe + 10) });
            }
        }

        private bool AnyoneIn()
        {
            foreach (PlayerPresence player in Players.List)
            {
                if (player != null && player.IsAlive && InRing(player.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        private void LetIn()
        {
            if (!_walkable)
            {
                _walkable = true;
                navigation.BuildNavMesh();
            }

            _enemy = Instantiate(foes[_foe], At(foeSpot), Quaternion.LookRotation(frame.TransformDirection(Vector3.left)));
            _enemy.name = $"Sparring_{foes[_foe].name}";
            _enemy.Arena = InRing;
            foreach (LootContainer body in _enemy.GetComponentsInChildren<LootContainer>(true))
            {
                Destroy(body);
            }
        }

        private void Clear()
        {
            if (_world != null)
            {
                _world.Release();
                _world = null;
            }

            if (_enemy != null)
            {
                Destroy(_enemy.gameObject);
                _enemy = null;
            }
        }

        // ------------------------------------------------------------ This player's part

        private void MindFighter()
        {
            PlayerPresence player = Players.Local;
            if (player == null || player.Health == null)
            {
                return;
            }

            if (_satOut && _sitsOut != _bout)
            {
                _satOut = false;
            }

            bool inside = InRing(player.transform.position);
            if (!IsFighting)
            {
                if (IsOn && _phase != Won && inside && !_satOut)
                {
                    Join(player);
                }

                return;
            }

            if (player.Health.Model.Current <= 1f)
            {
                _satOut = true;
                _sitsOut = _bout;
                Leave();
                player.GetComponent<PlayerMotor>().Teleport(At(gate) + Vector3.up * 0.05f, Quaternion.LookRotation(frame.TransformDirection(Vector3.right)));
                Hub.ShowMessage("You yield. Nothing is lost: step up again when you are ready.");
            }
            else if (!IsOn || !inside)
            {
                Leave();
            }
        }

        private void Join(PlayerPresence player)
        {
            _fighter = player;
            _held = InventorySaver.WriteLoadout(player.GetComponent<PlayerInventory>());
            _health = player.Health.Model.Current;
            _bled = player.TryGetComponent(out Bleeding bleeding) && bleeding.Model.IsBleeding;
            player.Health.Model.Least = 1f;
            Hub.PutAside(_held, _health);
        }

        /// <summary>Gives everything back as it was.</summary>
        private void Leave()
        {
            if (_held == null)
            {
                return;
            }

            SavedLoadout held = _held;
            _held = null;
            if (_fighter != null)
            {
                _fighter.Health.Model.Least = 0f;
                Poisoned.Cure(_fighter);
                if (!_bled && _fighter.TryGetComponent(out Bleeding bleeding))
                {
                    bleeding.Stop();
                }

                _fighter.Health.Model.SetCurrent(_health);
                InventorySaver.ReadLoadout(held, _fighter.GetComponent<PlayerInventory>(), Hub.Catalogue);
            }

            Hub.PutAside(null, 0f);
        }

        // ------------------------------------------------------------ As a shared floor: nobody else turns up, and danger never rises

        EnemyController ISharedFloor.SpawnAsHostDid(byte kind, Vector3 position, float yaw, bool roaming, string name) => null;

        void ISharedFloor.FollowDanger(int level, string shrineBy)
        {
        }
    }
}
