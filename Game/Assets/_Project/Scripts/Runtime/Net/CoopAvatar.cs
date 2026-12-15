using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// A player's figure in a co-op session (5.1). Your own follows you invisibly and tells the others where you
    /// are, where you look, whether you crouch, and your name; everyone else's is a greybox figure in their own
    /// colour, with their name above it. Movement is the owner's to send: each player moves their own figure.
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
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Renderer[] clothes = new Renderer[0];

        private readonly NetworkVariable<FixedString32Bytes> _name =
            new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<float> _pitch =
            new NetworkVariable<float>(0f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
        private readonly NetworkVariable<bool> _crouching =
            new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private Transform _follow;
        private PlayerLook _look;
        private PlayerMotor _motor;
        private GUIStyle _tag;

        /// <summary>Every player's figure in the session, yours included.</summary>
        public static IReadOnlyList<CoopAvatar> All => Avatars;

        public string PlayerName => _name.Value.ToString();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Avatars.Clear();

        /// <summary>The colour for a seat in the session.</summary>
        public static Color ColourFor(ulong clientId) => Colours[(int)(clientId % (ulong)Colours.Length)];

        public override void OnNetworkSpawn()
        {
            Avatars.Add(this);
            Debug.Log($"DEEPFALL: co-op player {OwnerClientId} is here ({Avatars.Count} in the session).");
            Tint(ColourFor(OwnerClientId));
            if (!IsOwner)
            {
                return;
            }

            _name.Value = new FixedString32Bytes(GameSettings.PlayerName);
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                part.enabled = false;
            }

            PlayerPresence local = Players.Local;
            if (local != null)
            {
                _follow = local.transform;
                _look = local.GetComponentInChildren<PlayerLook>();
                _motor = local.GetComponent<PlayerMotor>();
                Follow();
            }
        }

        public override void OnNetworkDespawn() => Avatars.Remove(this);

        public override void OnDestroy()
        {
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
                Follow();
                return;
            }

            if (head != null)
            {
                head.localRotation = Quaternion.Euler(Mathf.Clamp(_pitch.Value, -60f, 60f), 0f, 0f);
            }

            if (body != null)
            {
                float target = _crouching.Value ? 0.72f : 1f;
                Vector3 scale = body.localScale;
                scale.y = Mathf.MoveTowards(scale.y, target, Time.deltaTime * 3f);
                body.localScale = scale;
            }
        }

        private void Follow()
        {
            if (_follow == null)
            {
                return;
            }

            transform.SetPositionAndRotation(_follow.position, Quaternion.Euler(0f, _follow.eulerAngles.y, 0f));
            float pitch = _look != null ? _look.Pitch : 0f;
            if (!Mathf.Approximately(pitch, _pitch.Value))
            {
                _pitch.Value = pitch;
            }

            bool crouching = _motor != null && _motor.IsCrouching;
            if (crouching != _crouching.Value)
            {
                _crouching.Value = crouching;
            }
        }

        private void Tint(Color colour)
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer part in clothes)
            {
                if (part == null)
                {
                    continue;
                }

                part.GetPropertyBlock(block);
                block.SetColor(BaseColour, colour);
                part.SetPropertyBlock(block);
            }
        }

        private void OnGUI()
        {
            if (!IsSpawned || IsOwner || head == null)
            {
                return;
            }

            Camera view = Camera.main;
            if (view == null)
            {
                return;
            }

            Vector3 point = head.position + Vector3.up * 0.55f;
            Vector3 screen = view.WorldToScreenPoint(point);
            if (screen.z <= 0f || screen.z > 25f)
            {
                return;
            }

            _tag ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Color colour = ColourFor(OwnerClientId);
            var rect = new Rect(screen.x - 100f, Screen.height - screen.y - 12f, 200f, 24f);
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), PlayerName, _tag);
            GUI.color = Color.Lerp(colour, Color.white, 0.55f);
            GUI.Label(rect, PlayerName, _tag);
            GUI.color = Color.white;
        }

        /// <summary>Sets the figure's parts; used when the figure is built.</summary>
        public void Configure(Transform body, Transform head, Renderer[] clothes)
        {
            this.body = body;
            this.head = head;
            this.clothes = clothes;
        }
    }
}
