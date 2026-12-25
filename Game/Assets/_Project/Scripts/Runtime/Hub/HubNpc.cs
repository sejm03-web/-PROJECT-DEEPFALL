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
    [DefaultExecutionOrder(200)]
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
        private NameSign _sign;
        private Deepfall.Items.IReputed _reputed;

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
            ShowName();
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

        /// <summary>The name and what they deal in, over their head to anyone near who is not reading a menu.</summary>
        private void ShowName()
        {
            Camera view = Camera.main;
            Vector3 top = transform.position + Vector3.up * 2.15f;
            float distance = view != null ? Vector3.Distance(view.transform.position, top) : LabelRange;
            if (distance >= LabelRange || Cursor.lockState != CursorLockMode.Locked || !Screens.Playing)
            {
                _sign?.Hide();
                return;
            }

            if (_sign == null)
            {
                _sign = new NameSign(displayName);
                _reputed = station != null ? station.GetComponent<Deepfall.Items.IReputed>() : null;
            }

            string under = _reputed != null ? $"{role}   •   reputation {_reputed.StandingLevel}" : role;
            _sign.Show(view, top, displayName, under, Mathf.Clamp01((LabelRange - distance) / 2f));
        }

        private void OnDisable() => _sign?.Hide();

        private void OnDestroy() => _sign?.Destroy();
    }
}
