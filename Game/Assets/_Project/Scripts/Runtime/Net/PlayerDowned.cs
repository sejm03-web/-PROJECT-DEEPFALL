using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Going down instead of dying, in co-op (5.4). A blow that would kill this player while a friend is still on their
    /// feet nearby leaves them down instead: on the floor, unable to act, not a target, bleeding out. A friend who
    /// stays beside them for a few seconds helps them up with some health back. If nobody does in time, or nobody is
    /// left standing, they die as usual. Only added to the local player on a shared floor; solo play is untouched.
    /// </summary>
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class PlayerDowned : MonoBehaviour, IDamageFilter
    {
        /// <summary>Seconds a downed player has before they bleed out.</summary>
        public const float BleedOutTime = 60f;

        /// <summary>The share of their health a player gets back when helped up.</summary>
        public const float ReviveFraction = 0.3f;

        /// <summary>Seconds a downed player lasts once nobody is left standing.</summary>
        public const float AloneGrace = 3f;

        private static PlayerDowned _local;

        private Health _health;
        private PlayerInputHandler _input;
        private PlayerMotor _motor;
        private PlayerPresence _presence;
        private PlayerInventory _inventory;
        private float _left;
        private float _alone;
        private bool _dying;
        private string _helper;
        private float _helped;
        private float _helpTime = CoopReviver.ReviveTime;
        private GUIStyle _big;
        private GUIStyle _small;

        /// <summary>The local player's, on a shared floor (null otherwise).</summary>
        public static PlayerDowned Local => _local;

        public bool IsDown { get; private set; }

        public float TimeLeft => _left;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _input = GetComponent<PlayerInputHandler>();
            _motor = GetComponent<PlayerMotor>();
            _presence = GetComponent<PlayerPresence>();
            _inventory = GetComponent<PlayerInventory>();
        }

        private void OnEnable()
        {
            _local = this;
            CoopLink.On(CoopMessage.Revive, OnRevive);
            CoopLink.On(CoopMessage.Reviving, OnReviving);
        }

        private void OnDisable()
        {
            CoopLink.Off(CoopMessage.Revive, OnRevive);
            CoopLink.Off(CoopMessage.Reviving, OnReviving);
            if (_local == this)
            {
                _local = null;
            }
        }

        /// <summary>A friend standing on this floor, who could help this player up.</summary>
        public static bool FriendStanding()
        {
            foreach (PlayerPresence player in Players.List)
            {
                if (player != null && !player.IsLocal && player.IsAlive)
                {
                    return true;
                }
            }

            return false;
        }

        public void Filter(ref DamageInfo info)
        {
            if (_dying || _health == null || !CoopSession.Active)
            {
                return;
            }

            if (IsDown)
            {
                // Down: blows no longer land; only bleeding out ends it.
                info.Amount = 0f;
                return;
            }

            if (info.Amount >= _health.Model.Current && FriendStanding())
            {
                info.Amount = Mathf.Max(0f, _health.Model.Current - 1f);
                GoDown();
            }
        }

        private void GoDown()
        {
            IsDown = true;
            _left = BleedOutTime;
            _alone = 0f;
            _helper = null;
            if (_presence != null)
            {
                _presence.Downed = true;
            }

            if (_motor != null)
            {
                _motor.Downed = true;
            }

            if (_input != null)
            {
                _input.ControlsEnabled = false;
            }

            if (_inventory != null)
            {
                _inventory.CloseContainer();
            }

            Poisoned.Cure(this);
            if (TryGetComponent(out Bleeding bleeding))
            {
                bleeding.Stop();
            }

            GameAudio.Play2D(Sound.Hurt, 1f);
            Debug.Log("DEEPFALL: co-op: down, waiting for help.");
        }

        private void Update()
        {
            if (!IsDown)
            {
                return;
            }

            _left -= Time.deltaTime;
            _helped += Time.deltaTime;
            _alone = FriendStanding() ? 0f : _alone + Time.deltaTime;
            if (_left <= 0f || _alone >= AloneGrace || !CoopSession.Active)
            {
                Die(_left <= 0f ? "bleeding out" : null);
            }
        }

        private void Die(string cause)
        {
            _dying = true;
            IsDown = false;
            if (_presence != null)
            {
                _presence.Downed = false;
            }

            if (cause != null)
            {
                _health.NoteCause(cause);
            }

            _health.Model.ApplyDamage(_health.Model.Current);
        }

        /// <summary>Runs out the time left to be helped (testing).</summary>
        public void BleedOut() => _left = 0f;

        /// <summary>A friend helped this player up.</summary>
        public void Revive()
        {
            if (!IsDown)
            {
                return;
            }

            IsDown = false;
            if (_presence != null)
            {
                _presence.Downed = false;
            }

            if (_motor != null)
            {
                _motor.Downed = false;
            }

            if (_input != null)
            {
                _input.ControlsEnabled = true;
            }

            _health.Model.SetCurrent(Mathf.Max(25f, _health.Model.Max * ReviveFraction));
            GameAudio.Play2D(Sound.UseItem, 0.9f);
            Debug.Log("DEEPFALL: co-op: helped up.");
        }

        /// <summary>Asks for a downed player to be helped up (sent by the friend who helped).</summary>
        public static void SendRevive(ulong player)
        {
            CoopLink.Send(CoopMessage.Revive, CoopCodec.Write(writer => writer.Write(player)));
        }

        /// <summary>Tells a downed player that this one has begun, or stopped, helping them up (0.6.6).</summary>
        public static void SendReviving(ulong player, bool begun, float seconds = CoopReviver.ReviveTime)
        {
            CoopLink.Send(CoopMessage.Reviving, CoopCodec.Write(writer =>
            {
                writer.Write(player);
                writer.Write(begun);
                writer.Write(seconds);
                writer.Write(GameSettings.PlayerName ?? string.Empty);
            }));
        }

        private void OnReviving(ulong sender, byte[] data)
        {
            using System.IO.BinaryReader reader = CoopCodec.Read(data);
            ulong target = reader.ReadUInt64();
            bool begun = reader.ReadBoolean();
            float seconds = reader.ReadSingle();
            string name = reader.ReadString();
            if (target == CoopLink.LocalId)
            {
                if (begun)
                {
                    _helper = name;
                    _helped = 0f;
                    _helpTime = Mathf.Max(0.1f, seconds);
                }
                else if (_helper == name)
                {
                    _helper = null;
                }
            }
            else if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Reviving, data, except: sender);
            }
        }

        private void OnRevive(ulong sender, byte[] data)
        {
            using System.IO.BinaryReader reader = CoopCodec.Read(data);
            ulong target = reader.ReadUInt64();
            if (target == CoopLink.LocalId)
            {
                Revive();
            }
            else if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Revive, data, except: sender);
            }
        }

        private void OnGUI()
        {
            if (!IsDown)
            {
                return;
            }

            _big ??= new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(34, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _small ??= new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(20, UiTheme.Unit), alignment = TextAnchor.MiddleCenter };

            GUI.color = new Color(0.4f, 0f, 0f, 0.35f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.35f, 0.3f);
            float y = Screen.height * 0.38f;
            GUI.Label(new Rect(0f, y, Screen.width, UiTheme.U(50f)), "YOU ARE DOWN", _big);
            GUI.color = Color.white;
            if (_helper != null)
            {
                float width = UiTheme.U(420f);
                UiTheme.Bar(new Rect((Screen.width - width) / 2f, y + UiTheme.U(120f), width, UiTheme.U(26f)),
                    Mathf.Clamp01(_helped / _helpTime), UiTheme.StaminaGreen, $"{_helper} is helping you up");
            }

            string help = FriendStanding() ? "A friend can help you up: they need to stay beside you." : "Nobody is left standing.";
            GUI.Label(new Rect(0f, y + UiTheme.U(50f), Screen.width, UiTheme.U(30f)), help, _small);
            GUI.Label(new Rect(0f, y + UiTheme.U(80f), Screen.width, UiTheme.U(30f)), $"Bleeding out in {Mathf.CeilToInt(Mathf.Max(0f, _left))}s", _small);
        }
    }
}
