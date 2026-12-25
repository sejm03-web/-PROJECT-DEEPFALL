using System;
using System.Collections.Generic;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Net
{
    /// <summary>
    /// Watching the group after dying in co-op (5.4). The view follows a friend still on their feet (or down, waiting
    /// for help); a click moves to the next one. Enter goes home; so does nobody being left to watch. The host's game
    /// keeps running the floor while the host watches.
    /// </summary>
    public sealed class CoopSpectator : MonoBehaviour
    {
        /// <summary>Seconds with nobody left to watch before going home.</summary>
        public const float NobodyLeftTime = 4f;

        private readonly List<CoopAvatar> _watchable = new List<CoopAvatar>();
        private Action _goHome;
        private bool _host;
        private Camera _view;
        private CoopAvatar _watching;
        private int _index;
        private float _nobody;
        private bool _leaving;

        public void Begin(Action goHome, bool host)
        {
            _goHome = goHome;
            _host = host;
            _view = GetComponentInChildren<Camera>();
            Deepfall.Player.DeathCamera deathCamera = GetComponentInChildren<Deepfall.Player.DeathCamera>();
            if (deathCamera != null)
            {
                deathCamera.enabled = false;
            }
        }

        private void Gather()
        {
            _watchable.Clear();
            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar != null && !avatar.IsOwner && (avatar.IsStanding || avatar.IsDowned))
                {
                    _watchable.Add(avatar);
                }
            }
        }

        private void Update()
        {
            if (_leaving)
            {
                return;
            }

            Gather();
            if (_watchable.Count == 0)
            {
                _watching = null;
                _nobody += Time.deltaTime;
                if (_nobody >= NobodyLeftTime)
                {
                    Leave();
                }

                return;
            }

            _nobody = 0f;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                _index++;
            }

            _index = (int)Mathf.Repeat(_index, _watchable.Count);
            _watching = _watchable[_index];

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                Leave();
            }
        }

        private void Leave()
        {
            _leaving = true;
            _goHome?.Invoke();
        }

        private void LateUpdate()
        {
            if (!_leaving)
            {
                Moments.Watch(_watching == null ? "Nobody is left standing" : _watching.IsDowned ? $"Watching {_watching.PlayerName} (down)" : $"Watching {_watching.PlayerName}",
                    _host ? "go home (ends the run for everyone)" : "go home");
            }

            if (_view == null || _watching == null)
            {
                return;
            }

            Transform head = _watching.Head;
            Vector3 back = Vector3.ProjectOnPlane(-_watching.transform.forward, Vector3.up).normalized;
            Vector3 eye = head.position + back * 2.4f + Vector3.up * 0.7f;
            if (Physics.Linecast(head.position, eye, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                eye = hit.point + (head.position - eye).normalized * 0.2f;
            }

            _view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(head.position - eye, Vector3.up));
        }
    }
}
