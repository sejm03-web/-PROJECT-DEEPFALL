using System;
using System.Threading.Tasks;
using Deepfall.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace Deepfall.Net
{
    public enum CoopState
    {
        Offline,
        Starting,
        Hosting,
        Joined,
    }

    /// <summary>
    /// A co-op session (5.1). One player hosts and is given a join code; up to three others join with it, through
    /// Unity's relay so nobody has to open ports. Each player brings a networked figure (<see cref="CoopAvatar"/>)
    /// that follows them, so the others see them walk the hub. For testing without a Unity Cloud project, a session
    /// can also be hosted on this PC or network and joined by address. Solo play never touches any of this.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopSession : MonoBehaviour
    {
        private const float JoinTimeout = 20f;

        private static CoopSession _instance;

        private NetworkManager _network;
        private ISession _session;
        private float _joinDeadline;

        public static CoopState State { get; private set; }

        /// <summary>True while hosting or joined.</summary>
        public static bool Active => State == CoopState.Hosting || State == CoopState.Joined;

        public static bool IsHost => State == CoopState.Hosting;

        /// <summary>The join code to share, or how to reach a session on this network.</summary>
        public static string Code { get; private set; }

        /// <summary>The latest word on the session, for menus: what is happening, or what went wrong.</summary>
        public static string Status { get; private set; }

        /// <summary>Raised when a session ends, with why (a joined player whose host left, say).</summary>
        public static event Action<string> Ended;

        /// <summary>
        /// Where this player stands among the others (0 for the host), so players starting side by side don't land
        /// on each other.
        /// </summary>
        public static int Seat
        {
            get
            {
                if (!Active)
                {
                    return 0;
                }

                ulong me = CoopLink.LocalId;
                int seat = 0;
                foreach (CoopAvatar avatar in CoopAvatar.All)
                {
                    if (avatar != null && avatar.OwnerClientId < me)
                    {
                        seat++;
                    }
                }

                return seat;
            }
        }

        /// <summary>Players in the session, you included.</summary>
        public static int PlayerCount => Active ? Mathf.Max(1, CoopAvatar.All.Count) : 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _instance = null;
            State = CoopState.Offline;
            Code = null;
            Status = null;
            Ended = null;
        }

        /// <summary>The figure every player is made from, for laying down the body of one who has fallen.</summary>
        public static CoopAvatar AvatarPattern =>
            _instance != null && _instance._network != null && _instance._network.NetworkConfig?.PlayerPrefab != null
                ? _instance._network.NetworkConfig.PlayerPrefab.GetComponent<CoopAvatar>()
                : null;

        /// <summary>Hosts a session through Unity's relay; the join code appears once it is ready.</summary>
        public static void HostOnline(GameObject avatarPrefab) => Begin(avatarPrefab, host: true, online: true, null);

        /// <summary>Joins a session by its code.</summary>
        public static void JoinOnline(GameObject avatarPrefab, string code) => Begin(avatarPrefab, host: false, online: true, code);

        /// <summary>Hosts on this PC or network, for testing without Unity Cloud.</summary>
        public static void HostDirect(GameObject avatarPrefab, bool thisPcOnly = false) =>
            Begin(avatarPrefab, host: true, online: false, thisPcOnly ? "127.0.0.1" : "0.0.0.0");

        /// <summary>Joins a session hosted on this PC (blank address) or another on the network.</summary>
        public static void JoinDirect(GameObject avatarPrefab, string address) => Begin(avatarPrefab, host: false, online: false, address);

        /// <summary>Leaves the session, or ends it for everyone if you host. You carry on alone.</summary>
        public static void Leave(string why = null)
        {
            if (_instance != null)
            {
                _instance.Close(why ?? (IsHost ? "You ended the session." : "You left the session."));
            }
        }

        private static void Begin(GameObject avatarPrefab, bool host, bool online, string target)
        {
            if (State != CoopState.Offline || avatarPrefab == null)
            {
                return;
            }

            var holder = new GameObject("CoopSession");
            DontDestroyOnLoad(holder);
            _instance = holder.AddComponent<CoopSession>();
            Application.wantsToQuit += _instance.LeaveBeforeQuitting;
            _instance.Run(avatarPrefab, host, online, target);
        }

        private async void Run(GameObject avatarPrefab, bool host, bool online, string target)
        {
            State = CoopState.Starting;
            Code = null;
            Status = host ? "Starting a session..." : "Joining...";
            CoopRegion.Forget();
            try
            {
                CreateNetwork(avatarPrefab);
                if (online)
                {
                    await SignIn();
                    if (host)
                    {
                        Status = "Looking for the nearest server...";
                        string server = await CoopRegion.Choose();
                        if (this == null)
                        {
                            return;
                        }

                        Status = "Starting a session...";
                        var options = new SessionOptions { MaxPlayers = SessionRules.MaxPlayers, IsPrivate = true }.WithRelayNetwork(server);
                        options.SessionProperties[CoopRegion.Property] = new SessionProperty(CoopRegion.Tell(), VisibilityPropertyOptions.Member);
                        _session = await MultiplayerService.Instance.CreateSessionAsync(options);
                    }
                    else
                    {
                        string code = SessionRules.NormaliseCode(target);
                        if (code.Length == 0)
                        {
                            throw new ArgumentException("Type in the host's join code first.");
                        }

                        _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(code);
                    }

                    if (this == null)
                    {
                        return;
                    }

                    _session.RemovedFromSession += OnRemovedFromSession;
                    Code = _session.Code;
                    if (!host)
                    {
                        CoopRegion.Hear(_session.Properties.TryGetValue(CoopRegion.Property, out SessionProperty told) ? told.Value : null);
                        Debug.Log($"DEEPFALL: co-op server: {CoopRegion.Id ?? "not told"}, {CoopRegion.HostDelay} ms from the host.");
                    }
                }
                else
                {
                    var transport = _network.GetComponent<UnityTransport>();
                    if (host)
                    {
                        // target is where to listen: every network address, or this PC only.
                        transport.SetConnectionData("127.0.0.1", SessionRules.PortFor(System.Environment.GetCommandLineArgs()), target);
                        if (!_network.StartHost())
                        {
                            throw new InvalidOperationException("couldn't start hosting (is another copy already hosting?)");
                        }

                        Code = $"this PC, port {SessionRules.PortFor(System.Environment.GetCommandLineArgs())}";
                    }
                    else
                    {
                        string address = string.IsNullOrWhiteSpace(target) ? "127.0.0.1" : target.Trim();
                        transport.SetConnectionData(address, SessionRules.PortFor(System.Environment.GetCommandLineArgs()));
                        if (!_network.StartClient())
                        {
                            throw new InvalidOperationException("couldn't start connecting");
                        }

                        Code = address;
                    }
                }

                if (host)
                {
                    Started(CoopState.Hosting, "Hosting. Share the join code with your friends.");
                }
                else if (State == CoopState.Joined)
                {
                    // Joining by code connects before the code is known: just note it now.
                    Debug.Log($"DEEPFALL: co-op joined with code {Code}.");
                }
                else if (_network.IsConnectedClient)
                {
                    Started(CoopState.Joined, "Joined the session.");
                }
                else
                {
                    Status = "Connecting to the host...";
                    _joinDeadline = Time.unscaledTime + JoinTimeout;
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: co-op couldn't start ({exception.Message}).");
                if (this != null)
                {
                    Close(Explain(exception, online));
                }
            }
        }

        private void Update()
        {
            if (State == CoopState.Starting && _joinDeadline > 0f && Time.unscaledTime > _joinDeadline)
            {
                Close("Couldn't reach the host. Check the code or address and try again.");
            }
        }

        private void Started(CoopState state, string status)
        {
            Debug.Log(string.IsNullOrEmpty(Code) ? $"DEEPFALL: co-op {state}: {status}" : $"DEEPFALL: co-op {state}: {status} (code {Code})");
            State = state;
            Status = status;
            _joinDeadline = 0f;
            GameClock.SetOnline(true);
            CoopLink.Attach(_network);
            if (GetComponent<CoopDirector>() == null)
            {
                gameObject.AddComponent<CoopDirector>();
            }

            if (GetComponent<CoopPartyList>() == null)
            {
                gameObject.AddComponent<CoopPartyList>();
            }

            if (GetComponent<CoopSounds>() == null)
            {
                gameObject.AddComponent<CoopSounds>();
            }

            if (GetComponent<CoopPings>() == null)
            {
                gameObject.AddComponent<CoopPings>();
            }

            if (GetComponent<GestureWheel>() == null)
            {
                gameObject.AddComponent<GestureWheel>();
            }

            if (GetComponent<HandGame>() == null)
            {
                gameObject.AddComponent<HandGame>();
            }

            if (FigureTrial.Watching && GetComponent<FigureTrial>() == null)
            {
                gameObject.AddComponent<FigureTrial>();
            }
        }

        private void CreateNetwork(GameObject avatarPrefab)
        {
            var transport = gameObject.AddComponent<UnityTransport>();
            _network = gameObject.AddComponent<NetworkManager>();
            _network.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = avatarPrefab,

                // What friends do, wear and hold is sent at these steps: twice as often as before 0.15.5.
                TickRate = SessionRules.TickRate,
                ConnectionApproval = true,

                // Each player loads the hub and the dungeon themselves; the dungeon is the same for everyone because
                // it is built from the host's seed (5.2).
                EnableSceneManagement = false,
            };
            _network.ConnectionApprovalCallback = Approve;
            _network.OnClientConnectedCallback += OnClientConnected;
            _network.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool room = SessionRules.CanAccept(_network.ConnectedClientsIds.Count);
            bool home = !CoopRun.InGroupRun;
            response.Approved = room && home;
            response.CreatePlayerObject = room && home;
            response.Reason = !room ? "The session is full." : !home ? "The group is on an expedition. Try again when they are back." : null;
        }

        private void OnClientConnected(ulong clientId)
        {
            if (State == CoopState.Starting && !_network.IsServer && clientId == _network.LocalClientId)
            {
                Started(CoopState.Joined, "Joined the session.");
            }
        }

        private void OnClientDisconnected(ulong clientId)
        {
            if (_network == null)
            {
                return;
            }

            if (!_network.IsServer && (clientId == _network.LocalClientId || clientId == NetworkManager.ServerClientId))
            {
                Close(SessionRules.ExplainDisconnect(_network.DisconnectReason));
            }
            else if (_network.IsServer)
            {
                Status = "A player left the session.";
            }
        }

        private void OnDestroy() => Application.wantsToQuit -= LeaveBeforeQuitting;

        /// <summary>
        /// Leaves an online session before the game closes (0.6.12), so friends are told at once. Never holds the game open
        /// for more than two seconds.
        /// </summary>
        private bool LeaveBeforeQuitting()
        {
            if (_session == null)
            {
                return true;
            }

            ISession session = _session;
            _session = null;
            session.RemovedFromSession -= OnRemovedFromSession;
            if (_network != null)
            {
                _network.OnClientConnectedCallback -= OnClientConnected;
                _network.OnClientDisconnectCallback -= OnClientDisconnected;
            }

            LeaveThenQuit(session);
            return false;
        }

        private static async void LeaveThenQuit(ISession session)
        {
            float began = Time.realtimeSinceStartup;
            try
            {
                Task leaving = session.LeaveAsync();
                await Task.WhenAny(leaving, Task.Delay(2000));
                Debug.Log($"DEEPFALL: left the session to close the game, {(leaving.IsCompletedSuccessfully ? "cleanly" : "unfinished")}, in {Time.realtimeSinceStartup - began:0.0}s.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: leaving the session didn't finish cleanly ({exception.Message}).");
            }

            Application.Quit();
        }

        private void OnRemovedFromSession() => Close("You were removed from the session.");

        private async void Close(string why)
        {
            CoopLink.Detach();
            CoopRun.End();
            ISession session = _session;
            _session = null;
            if (session != null)
            {
                session.RemovedFromSession -= OnRemovedFromSession;
            }

            if (_network != null)
            {
                _network.OnClientConnectedCallback -= OnClientConnected;
                _network.OnClientDisconnectCallback -= OnClientDisconnected;
                if (_network.IsListening)
                {
                    _network.Shutdown();
                }
            }

            Debug.Log($"DEEPFALL: co-op ended: {why}");
            State = CoopState.Offline;
            Code = null;
            Status = why;
            GameClock.SetOnline(false);
            if (_instance == this)
            {
                _instance = null;
            }

            Ended?.Invoke(why);
            if (session != null)
            {
                try
                {
                    await session.LeaveAsync();
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"DEEPFALL: leaving the session didn't finish cleanly ({exception.Message}).");
                }
            }

            // Let the network finish shutting down before its object goes: destroying it part-way through made the
            // transport throw (seen when leaving in 0.5.6).
            float deadline = Time.realtimeSinceStartup + 3f;
            while (_network != null && _network.ShutdownInProgress && Time.realtimeSinceStartup < deadline)
            {
                await Task.Yield();
            }

            if (this != null)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Once Unity's online services have been used, the program sits idle for about eleven seconds as it shuts down,
        /// waiting on their web connections. By now everything has been told the game is closing and has saved, so it ends here.
        /// </summary>
        private static void EndAtOnce()
        {
#if !UNITY_EDITOR
            PlayerPrefs.Save();
            Debug.Log("DEEPFALL: closed.");
            System.Diagnostics.Process.GetCurrentProcess().Kill();
#endif
        }

        private static async Task SignIn()
        {
            Application.quitting -= EndAtOnce;
            Application.quitting += EndAtOnce;
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                // Each running copy signs in as its own anonymous player, so two copies on one PC can play together.
                var options = new InitializationOptions().SetProfile($"p{System.Diagnostics.Process.GetCurrentProcess().Id}");
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }

        private static string Explain(Exception exception, bool online)
        {
            if (exception is ArgumentException)
            {
                return exception.Message;
            }

            if (!online)
            {
                return $"Co-op couldn't start: {exception.Message}.";
            }

            return exception is SessionException
                ? $"Couldn't {(exception.Message.IndexOf("join", StringComparison.OrdinalIgnoreCase) >= 0 ? "join" : "start")} the session: {exception.Message}"
                : "Couldn't reach Unity's co-op service. The game must be linked to a Unity Cloud project (see Docs/Technical/COOP_SETUP.md).";
        }
    }
}
