using System;
using Deepfall.Core;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Someone held in a cage in the dungeon (0.11.2). Using the lock and staying close breaks it; once free they slip away
    /// by themselves, so there is nobody to lead out.
    /// </summary>
    public sealed class Captive : MonoBehaviour, IInteractable
    {
        public const float BreakTime = 3f;
        private const float Reach = 2.8f;
        private const float LeaveAfter = 6f;

        [Tooltip("Who may be inside, in the order of AreaRules.Captives.")]
        [SerializeField] private GameObject[] people = new GameObject[0];
        [SerializeField] private Transform door;
        [SerializeField, Optional] private GameObject lantern;

        private PlayerPresence _breaker;
        private float _progress;
        private float _leaveIn = -1f;
        private GameObject _person;

        public Area Area { get; private set; }
        public bool IsFree { get; private set; }

        /// <summary>The lock has been broken by the player here.</summary>
        public event Action Broken;

        public void Hold(Area area)
        {
            Area = area;
            for (int i = 0; i < people.Length; i++)
            {
                bool here = i < AreaRules.Captives.Length && AreaRules.Captives[i] == area;
                people[i].SetActive(here);
                _person = here ? people[i] : _person;
            }
        }

        public string GetPrompt(PlayerInteractor interactor) => $"Break the lock and free {AreaRules.Person(Area)}";

        public bool CanInteract(PlayerInteractor interactor) => !IsFree && _breaker == null;

        public void Interact(PlayerInteractor interactor)
        {
            _breaker = interactor.GetComponent<PlayerPresence>();
            _progress = 0f;
            Deepfall.Audio.GameAudio.PlayAt(Deepfall.Audio.Sound.LockWork, transform.position, 0.8f);
        }

        /// <summary>The lock gives way, for the player who broke it.</summary>
        public void Break() => Broken?.Invoke();

        /// <summary>Opens the cage, on every player's screen.</summary>
        public void Free()
        {
            if (IsFree)
            {
                return;
            }

            IsFree = true;
            _breaker = null;
            _leaveIn = LeaveAfter;
            if (door != null)
            {
                door.localRotation = Quaternion.Euler(0f, -110f, 0f);
                foreach (Collider bar in door.GetComponentsInChildren<Collider>())
                {
                    bar.enabled = false;
                }
            }

            Deepfall.Audio.GameAudio.PlayAt(Deepfall.Audio.Sound.CageOpen, transform.position, 1f);
        }

        private void Update()
        {
            if (_leaveIn > 0f)
            {
                _leaveIn -= Time.deltaTime;
                if (_leaveIn <= 0f && _person != null)
                {
                    _person.SetActive(false);
                    if (lantern != null)
                    {
                        lantern.SetActive(false);
                    }
                }
            }

            if (_breaker == null)
            {
                return;
            }

            if (!_breaker.IsAlive || Vector3.Distance(_breaker.transform.position, transform.position) > Reach)
            {
                _breaker = null;
                return;
            }

            _progress += Time.deltaTime;
            if (_progress >= BreakTime)
            {
                _breaker = null;
                Break();
                return;
            }

            Moments.Work("Breaking the lock: stay close", _progress / BreakTime, UiTheme.Gold);
        }
    }
}
