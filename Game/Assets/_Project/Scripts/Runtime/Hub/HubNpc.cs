using Deepfall.Interaction;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// A person minding a station in the hub (the merchant, blacksmith, armourer and trainer), so it is
    /// obvious who you can deal with. Their name floats above their head when you are near, their head turns
    /// to watch you, and using them is the same as using their station: talking to the blacksmith opens
    /// the blacksmith's counter.
    /// </summary>
    public sealed class HubNpc : MonoBehaviour, IInteractable
    {
        private const float LabelRange = 8f;
        private const float WatchRange = 6f;

        [SerializeField] private string displayName = "Merchant";
        [Tooltip("What they deal in, shown under the name.")]
        [SerializeField] private string role = "";
        [Tooltip("The station they mind: using them uses it.")]
        [SerializeField] private MonoBehaviour station;
        [Tooltip("Turns to watch the player.")]
        [Deepfall.Core.Optional]
        [SerializeField] private Transform head;

        private Quaternion _headRest;
        private GUIStyle _name;
        private GUIStyle _role;

        public string DisplayName => displayName;

        public IInteractable Station => station as IInteractable;

        public void Configure(string name, string what, MonoBehaviour minds, Transform headBone)
        {
            displayName = name;
            role = what;
            station = minds;
            head = headBone;
        }

        private void Awake()
        {
            if (head != null)
            {
                _headRest = head.localRotation;
            }
        }

        public string GetPrompt(PlayerInteractor interactor) => Station != null ? Station.GetPrompt(interactor) : $"Talk to {displayName}";

        public bool CanInteract(PlayerInteractor interactor) => Station != null && Station.CanInteract(interactor);

        public void Interact(PlayerInteractor interactor) => Station?.Interact(interactor);

        private void LateUpdate()
        {
            if (head == null)
            {
                return;
            }

            Camera view = Camera.main;
            Quaternion target = _headRest;
            if (view != null)
            {
                Vector3 to = view.transform.position - head.position;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                if (flat.magnitude < WatchRange && flat.sqrMagnitude > 0.01f)
                {
                    Vector3 local = transform.InverseTransformDirection(flat.normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70f, 70f);
                    target = _headRest * Quaternion.Euler(0f, yaw, 0f);
                }
            }

            head.localRotation = Quaternion.Slerp(head.localRotation, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        private void OnGUI()
        {
            Camera view = Camera.main;
            if (view == null || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            Vector3 top = transform.position + Vector3.up * 2.15f;
            float distance = Vector3.Distance(view.transform.position, top);
            if (distance > LabelRange)
            {
                return;
            }

            Vector3 screen = view.WorldToScreenPoint(top);
            if (screen.z <= 0f)
            {
                return;
            }

            float unit = Screen.height / 1080f;
            if (_name == null)
            {
                _name = new GUIStyle(UiTheme.Body) { alignment = TextAnchor.LowerCenter, fontStyle = FontStyle.Bold };
                _role = new GUIStyle(UiTheme.Body) { alignment = TextAnchor.UpperCenter };
            }

            _name.fontSize = Mathf.RoundToInt(22f * unit);
            _role.fontSize = Mathf.RoundToInt(16f * unit);
            float alpha = Mathf.Clamp01((LabelRange - distance) / 2f);
            float x = screen.x, y = Screen.height - screen.y;

            DrawShadowed(new Rect(x - 150f, y - 30f * unit, 300f, 30f * unit), displayName, _name, new Color(0.95f, 0.85f, 0.6f, alpha));
            var reputed = station != null ? station.GetComponent<Deepfall.Items.IReputed>() : null;
            string under = reputed != null ? $"{role}  -  reputation {reputed.StandingLevel}" : role;
            if (!string.IsNullOrEmpty(under))
            {
                DrawShadowed(new Rect(x - 150f, y, 300f, 24f * unit), under, _role, new Color(0.85f, 0.8f, 0.7f, alpha * 0.85f));
            }

            GUI.color = Color.white;
        }

        private static void DrawShadowed(Rect rect, string text, GUIStyle style, Color colour)
        {
            style.normal.textColor = Color.white;
            GUI.color = new Color(0f, 0f, 0f, colour.a * 0.8f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = colour;
            GUI.Label(rect, text, style);
        }
    }
}
