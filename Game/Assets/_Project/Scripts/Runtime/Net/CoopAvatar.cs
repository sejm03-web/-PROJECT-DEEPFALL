using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Player;
using Unity.Collections;
using Unity.Netcode;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// A player's figure in a co-op session (5.1). Your own follows you invisibly and tells the others where you
    /// are, where you look, what you are doing and wearing, and your name; everyone else's is a
    /// <see cref="PlayerFigure"/> (0.6.10) with a sash in their colour and their name above it. Movement is the owner's to send: each player moves their own figure.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopAvatar : NetworkBehaviour
    {
        /// <summary>Colours told apart at a glance, one per seat in the session.</summary>
        public static readonly Color[] Colours =
        {
            new Color(0.62f, 0.24f, 0.18f),
            new Color(0.18f, 0.46f, 0.48f),
            new Color(0.66f, 0.52f, 0.2f),
            new Color(0.42f, 0.28f, 0.56f),
        };

        private static readonly List<CoopAvatar> Avatars = new List<CoopAvatar>();

        [SerializeField] private PlayerFigure figure;

        private readonly NetworkVariable<FixedString32Bytes> _name =
            new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> _pitch =
            new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // What they are doing and wearing (0.6.10): sent when it changes, played out by each game for itself.
        private readonly NetworkVariable<FigureSignal> _doing =
            new NetworkVariable<FigureSignal>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<FigureGear> _gear =
            new NetworkVariable<FigureGear>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        // Standing, down (waiting to be helped up) or dead (5.4), and where they are.
        private readonly NetworkVariable<byte> _state =
            new NetworkVariable<byte>(StateStanding, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<int> _place =
            new NetworkVariable<int>(CoopPlace.Hub, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<byte> _healthShare =
            new NetworkVariable<byte>(255, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Given by the host: the lowest free one, so no two players share a colour (0.6.6).
        private readonly NetworkVariable<byte> _seat = new NetworkVariable<byte>(NoSeat);

        // The cape they wear (0.6.8), as a number: 0 is none.
        private readonly NetworkVariable<byte> _cape =
            new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // Who they chose to play (0.12.3): 0 is nobody in particular.
        private readonly NetworkVariable<byte> _character =
            new NetworkVariable<byte>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        // The blessings they carry (0.17.7), one bit each.
        private readonly NetworkVariable<int> _blessed =
            new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public int Blessings => IsOwner ? Deepfall.Progression.Blessed.Held : _blessed.Value;

        // Their feats so far in this run (0.17.8): score, foes slain and perfect blocks, packed by RunReport.
        private readonly NetworkVariable<ulong> _feats =
            new NetworkVariable<ulong>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        public ulong Feats => _feats.Value;

        private const byte NoSeat = 255;

        public const byte StateStanding = 0;
        public const byte StateDown = 1;
        public const byte StateDead = 2;

        private ReviveSpot _reviveSpot;

        private Transform _follow;
        private PlayerLook _look;
        private FigureReader _reader;
        private Health _health;
        private Deepfall.Items.PlayerInventory _inventory;
        private GUIStyle _tag;

        // Another player's figure: a body enemies can see and strike, and a place on the list of players.
        private CapsuleCollider _body;
        private PlayerPresence _presence;
        private PlayerPresence _ignoring;

        /// <summary>Every player's figure in the session, yours included.</summary>
        public static IReadOnlyList<CoopAvatar> All => Avatars;

        public string PlayerName => _name.Value.ToString();

        private readonly NetworkVariable<ushort> _ping =
            new NetworkVariable<ushort>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private float _nextPing;

        // Movement (0.15.5): sent by its owner with the time it was true, and played back evenly by everyone else.
        private readonly FriendMotion _motion = new FriendMotion();
        private double _movedAt;
        private Vector3 _sentPosition;
        private float _sentYaw;
        private int _sentStill;

        /// <summary>Standing still, a player's place is still sent this often, in seconds: for those who join, and lost updates.</summary>
        private const double StillEvery = 0.2;

        private void SendMove()
        {
            double now = Time.unscaledTimeAsDouble;
            Vector3 position = transform.position;
            float yaw = transform.eulerAngles.y;
            bool still = position == _sentPosition && Mathf.Abs(Mathf.DeltaAngle(yaw, _sentYaw)) < 0.05f;

            // A few more once they stop, in case the last is lost.
            _sentStill = still ? _sentStill : 0;
            double every = still && _sentStill > 4 ? StillEvery : 1.0 / SessionRules.TickRate - 0.002;
            if (now - _movedAt < every)
            {
                return;
            }

            _sentStill++;
            _movedAt = now;
            _sentPosition = position;
            _sentYaw = yaw;
            MovedRpc(now, position, yaw);
        }

        [Rpc(SendTo.NotOwner, Delivery = RpcDelivery.Unreliable, InvokePermission = RpcInvokePermission.Owner)]
        private void MovedRpc(double sent, Vector3 position, float yaw) => _motion.Receive(sent, position, yaw, Time.unscaledTimeAsDouble);

        /// <summary>Their connection's delay to the host and back, in milliseconds (0.15.5); 0 for the host.</summary>
        public int Ping => _ping.Value;

        /// <summary>The figure of the player with this id, if they are in the session.</summary>
        public static CoopAvatar Of(ulong player)
        {
            foreach (CoopAvatar avatar in Avatars)
            {
                if (avatar != null && avatar.OwnerClientId == player)
                {
                    return avatar;
                }
            }

            return null;
        }

        /// <summary>In the same place as this screen's player (the hub, or the same floor).</summary>
        public bool IsHere => _place.Value == CoopPlace.Here;

        /// <summary>Here and on their feet.</summary>
        public bool IsStanding => IsHere && _state.Value == StateStanding;

        /// <summary>Here and down, waiting for someone to help them up.</summary>
        public bool IsDowned => IsHere && _state.Value == StateDown;

        /// <summary>Not standing here (down, dead or elsewhere): not a target.</summary>
        public bool IsDown => !IsStanding;

        /// <summary>Standing, down or dead (see the State constants).</summary>
        public byte State => _state.Value;

        /// <summary>Where they are: <see cref="CoopPlace.Hub"/>, or a floor.</summary>
        public int Place => _place.Value;

        /// <summary>Their health, from 0 to 1, for the party list.</summary>
        public float HealthShare => _healthShare.Value / 255f;

        /// <summary>Where the head is, for the name above it and for watching them.</summary>
        public Transform Head => figure.IsBound ? figure.Head : transform;

        public PlayerFigure Figure => figure;

        /// <summary>What they are doing, as last heard.</summary>
        public FigureSignal Doing => _doing.Value;

        /// <summary>Your own figure makes a gesture for the others to see.</summary>
        public void Gesture(FigureAct act) => _reader?.Gesture(act);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Avatars.Clear();

        /// <summary>A player's colour, from the seat the host gave them (their id until it has).</summary>
        public static Color ColourFor(ulong clientId)
        {
            CoopAvatar avatar = Of(clientId);
            ulong seat = avatar != null && avatar.IsSpawned && avatar._seat.Value != NoSeat ? avatar._seat.Value : clientId;
            return Colours[(int)(seat % (ulong)Colours.Length)];
        }

        private void GiveSeat()
        {
            var taken = new List<int>();
            foreach (CoopAvatar avatar in Avatars)
            {
                if (avatar != null && avatar != this && avatar.IsSpawned)
                {
                    taken.Add(avatar._seat.Value);
                }
            }

            _seat.Value = (byte)SessionRules.FreeSeat(taken);
        }

        public override void OnNetworkSpawn()
        {
            Avatars.Add(this);
            Debug.Log($"DEEPFALL: co-op player {OwnerClientId} is here ({Avatars.Count} in the session).");
            if (IsServer)
            {
                GiveSeat();
            }

            _seat.OnValueChanged += (_, _) => Tint();
            _character.OnValueChanged += (_, _) => Tint();
            Tint();

            _cape.OnValueChanged += (_, worn) => ShowCape(worn);
            ShowCape(_cape.Value);

            // Figures go with the group from the hub to the dungeon and back (5.2).
            DontDestroyOnLoad(gameObject);
            if (!IsOwner)
            {
                BecomeBody();
                return;
            }

            _name.Value = new FixedString32Bytes(GameSettings.PlayerName);
            figure.Shown = false;
            FindLocalPlayer();
            Follow();
        }

        /// <summary>Another player's figure becomes solid to enemies and joins the list of players, as someone else.</summary>
        private void BecomeBody()
        {
            _body = gameObject.AddComponent<CapsuleCollider>();
            _body.height = 1.8f;
            _body.radius = 0.35f;
            _body.center = new Vector3(0f, 0.9f, 0f);
            gameObject.AddComponent<RemoteBody>().Bind(this);
            _presence = gameObject.AddComponent<PlayerPresence>();
            _presence.IsLocal = false;
            _reviveSpot = gameObject.AddComponent<ReviveSpot>();
            _reviveSpot.Bind(this);
            figure.Bind(PlayerFigure.Person);
            _gear.OnValueChanged += (_, worn) => figure.Wear(worn);
            figure.Wear(_gear.Value);
            FriendSteps.Follow(figure);
        }

        /// <summary>Finds this screen's player again: a new one is made in each scene.</summary>
        private void FindLocalPlayer()
        {
            PlayerPresence local = Players.Local;
            if (local == null)
            {
                return;
            }

            _follow = local.transform;
            _look = local.GetComponentInChildren<PlayerLook>();
            _reader?.Release();
            _reader = new FigureReader(local.gameObject);
            _health = local.Health;
            _inventory = local.GetComponent<Deepfall.Items.PlayerInventory>();
        }

        public override void OnNetworkDespawn() => Avatars.Remove(this);

        public override void OnDestroy()
        {
            _reader?.Release();
            Avatars.Remove(this);
            base.OnDestroy();
        }

        private void Update()
        {
            if (!IsSpawned)
            {
                return;
            }

            if (IsOwner)
            {
                if (_follow == null)
                {
                    FindLocalPlayer();
                }

                Follow();
                SendMove();
                return;
            }

            if (_motion.HasPlace)
            {
                _motion.Show(Time.unscaledTimeAsDouble, out Vector3 place, out float yaw);
                transform.SetPositionAndRotation(place, Quaternion.Euler(0f, yaw, 0f));
            }

            bool here = IsHere;
            bool solid = here && _state.Value != StateDead;
            if (_presence != null)
            {
                _presence.RemoteDown = _state.Value != StateStanding;
                // Only those in the same place are on the list of players (targets, company).
                if (_presence.enabled != here)
                {
                    _presence.enabled = here;
                }
            }

            // The dead lie where they fell: as a body to search, once it has been laid down (0.7.2).
            figure.Shown = here && !(_state.Value == StateDead && FallenPlayer.Lies(OwnerClientId));
            ShowWounds(_doing.Value, here);
            figure.Signal(_doing.Value, _pitch.Value, _state.Value == StateDown, _state.Value == StateDead);

            if (_body != null)
            {
                // Players walk through each other; enemies, traps and gunshots still find the body. A downed one
                // stays solid so a friend can reach them, but no blow lands on it.
                _body.enabled = solid;
                PlayerPresence local = Players.Local;
                if (local != null && local != _ignoring)
                {
                    _ignoring = local;
                    foreach (Collider part in local.GetComponentsInChildren<Collider>())
                    {
                        Physics.IgnoreCollision(_body, part);
                    }
                }
            }

        }

        private byte _struckSeen;
        private bool _struckKnown;
        private float _nextDrop;

        /// <summary>Blows seen landing on other players on this screen, for testing.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static int BlowsSeen { get; private set; }

        /// <summary>A friend who is hit is seen and heard to be hit: blood, or the clang of a block. Wounds leave a trail (0.8.4).</summary>
        private void ShowWounds(in FigureSignal doing, bool here)
        {
            bool struck = _struckKnown && doing.Struck != _struckSeen;
            _struckSeen = doing.Struck;
            _struckKnown = true;
            if (!here || _state.Value == StateDead)
            {
                return;
            }

            if (struck)
            {
                BlowsSeen++;
                Vector3 chest = transform.position + Vector3.up * 1.25f + transform.forward * 0.2f;
                bool blocking = doing.Act == FigureAct.Block;
                GameAudio.PlayAt(blocking ? Sound.BladeBlock : Sound.HitFlesh, chest, 0.8f, 22f);
                if (!blocking)
                {
                    Deepfall.Enemies.ImpactSpray.Burst(new DamageInfo(12f, null, -transform.forward, chest, 0.5f), false, false);
                }
            }

            if (doing.Has(FigureStance.Bleeding) && Time.time >= _nextDrop)
            {
                _nextDrop = Time.time + BloodDrips.Interval;
                BloodDrips.Drop(transform.position);
            }
        }

        private void Follow()
        {
            if (_follow == null)
            {
                return;
            }

            transform.SetPositionAndRotation(LagTrial.Running ? LagTrial.PlayerNow : _follow.position, Quaternion.Euler(0f, _follow.eulerAngles.y, 0f));
            float pitch = _look != null ? _look.Pitch : 0f;
            if (!Mathf.Approximately(pitch, _pitch.Value))
            {
                _pitch.Value = pitch;
            }

            // Unchanged values are not sent again.
            FigureSignal doing = _reader.Read(Time.deltaTime);
            FigureGear gear = _reader.Gear();

            byte worn = _inventory != null ? Deepfall.Progression.CapeRules.Number(_inventory.Cape) : (byte)0;
            if (worn != _cape.Value)
            {
                _cape.Value = worn;
            }

            if (_blessed.Value != Deepfall.Progression.Blessed.Held)
            {
                _blessed.Value = Deepfall.Progression.Blessed.Held;
            }

            if (_feats.Value != Deepfall.Persistence.RunReport.Mine)
            {
                _feats.Value = Deepfall.Persistence.RunReport.Mine;
            }

            byte character = _inventory != null ? (byte)_inventory.Character : (byte)0;
            if (character != _character.Value)
            {
                _character.Value = character;
            }

            byte state = _health != null && _health.IsDead ? StateDead
                : PlayerDowned.Local != null && PlayerDowned.Local.IsDown ? StateDown
                : StateStanding;
            if (FigureTrial.Acting)
            {
                FigureTrial.Act(transform, ref doing, ref gear, ref state);
            }

            _doing.Value = doing;
            _gear.Value = gear;
            if (state != _state.Value)
            {
                _state.Value = state;
            }

            if (Time.unscaledTime >= _nextPing)
            {
                _nextPing = Time.unscaledTime + 1f;
                ushort ping = CoopPing.Measure();
                if (ping != _ping.Value)
                {
                    _ping.Value = ping;
                }
            }

            if (_place.Value != CoopPlace.Here)
            {
                _place.Value = CoopPlace.Here;
            }

            byte share = _health != null ? (byte)Mathf.RoundToInt(Mathf.Clamp01(_health.Model.Normalised) * 255f) : (byte)255;
            if (share != _healthShare.Value)
            {
                _healthShare.Value = share;
            }
        }

        private void ShowCape(byte number)
        {
            Deepfall.Progression.Cape worn = Deepfall.Progression.CapeRules.FromNumber(number);
            figure.Cape.Show(worn);
            if (worn != null)
            {
                Debug.Log($"DEEPFALL: co-op player {OwnerClientId} wears the {worn.Name}.");
            }
        }

        private void Tint()
        {
            int face = Deepfall.Progression.CharacterRules.Face(_character.Value, SeatNumber);
            figure.Colour(ColourFor(OwnerClientId), face);
            Debug.Log($"DEEPFALL: co-op player {OwnerClientId} is {Deepfall.Progression.CharacterRules.All[face].Name}.");
        }

        private int SeatNumber => _seat.Value != NoSeat ? _seat.Value : (int)(OwnerClientId % 5);

        /// <summary>Your own face: the one you chose, or the one friends see for your seat.</summary>
        public static int OwnFace(int character)
        {
            CoopAvatar own = CoopSession.Active ? Of(CoopLink.LocalId) : null;
            return Deepfall.Progression.CharacterRules.Face(character, own != null && own.IsSpawned ? own.SeatNumber : 0);
        }

        private void OnGUI()
        {
            if (!IsSpawned || IsOwner || !figure.IsBound || !IsHere || _state.Value == StateDead)
            {
                return;
            }

            Camera view = Camera.main;
            if (view == null)
            {
                return;
            }

            Vector3 point = figure.Head.position + Vector3.up * 0.5f;
            Vector3 screen = view.WorldToScreenPoint(point);
            if (screen.z <= 0f || screen.z > 25f)
            {
                return;
            }

            _tag ??= new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(16, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Color colour = ColourFor(OwnerClientId);
            string label = _state.Value == StateDown ? $"{PlayerName} is down" : PlayerName;
            var rect = new Rect(screen.x - UiTheme.U(150f), Screen.height - screen.y - UiTheme.U(12f), UiTheme.U(300f), UiTheme.U(24f));
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(rect.x + UiTheme.U(1f), rect.y + UiTheme.U(1f), rect.width, rect.height), label, _tag);
            GUI.color = Color.Lerp(colour, Color.white, 0.55f);
            GUI.Label(rect, label, _tag);
            BlessingMarks(new Vector2(screen.x, rect.y - UiTheme.U(6f)), Blessings, true);
            GUI.color = Color.white;
        }

        /// <summary>A small coloured mark for each blessing, in a row from a point or about it.</summary>
        public static void BlessingMarks(Vector2 at, int held, bool centred)
        {
            if (held == 0 || Event.current.type != EventType.Repaint)
            {
                return;
            }

            float size = UiTheme.U(6f), step = UiTheme.U(9f);
            int count = 0;
            foreach (Deepfall.Progression.Blessing _ in Deepfall.Progression.BlessingRules.Each(held))
            {
                count++;
            }

            float x = centred ? at.x - (count * step - (step - size)) * 0.5f : at.x;
            foreach (Deepfall.Progression.Blessing blessing in Deepfall.Progression.BlessingRules.Each(held))
            {
                GUI.color = new Color(0f, 0f, 0f, 0.7f);
                GUI.DrawTexture(new Rect(x - 1f, at.y - 1f, size + 2f, size + 2f), Texture2D.whiteTexture);
                GUI.color = Deepfall.Progression.BlessingRules.Colour(Deepfall.Progression.BlessingRules.Of(blessing).Kind);
                GUI.DrawTexture(new Rect(x, at.y, size, size), Texture2D.whiteTexture);
                x += step;
            }
        }

        /// <summary>Sets the figure's parts; used when the figure is built.</summary>
        public void Configure(PlayerFigure figure) => this.figure = figure;
    }
}
