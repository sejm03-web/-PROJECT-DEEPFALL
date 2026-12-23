using System;
using System.Collections.Generic;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    /// <summary>People held in the dungeon (0.11.2): where they are, freeing them, and the credit for getting home.</summary>
    public sealed partial class DungeonRunner
    {
        [Tooltip("A cage with someone in it, stood where a furnishing might have been.")]
        [SerializeField, Deepfall.Core.Optional] private Captive captivePrefab;

        private int _captiveHere;
        private Captive _captive;
        private Transform _captiveSpot;

        public Captive Prisoner => _captive;

        /// <summary>
        /// Who a floor holds, by one player's progress: an area's number and one, or 0. -deepfallCaptive NAME puts someone on
        /// every floor, for testing.
        /// </summary>
        public static int ChooseCaptive(SaveData save, int floor, int expedition, bool freedAlready)
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-deepfallCaptive");
            if (at >= 0 && at + 1 < args.Length && Enum.TryParse(args[at + 1], out Area forced))
            {
                return (int)forced + 1;
            }

            return CaptiveRules.Choose(save, floor, expedition, freedAlready, UnityEngine.Random.value);
        }

        /// <summary>Picks the cage's place before the furnishings, so nothing else is put there. Rooms that matter for other reasons are left alone.</summary>
        private void PlaceCaptive(List<RoomTemplate> rooms)
        {
            _captive = null;
            _captiveSpot = null;
            if (_captiveHere <= 0 || captivePrefab == null)
            {
                return;
            }

            List<RoomMarker> spots = GroundSpots(rooms);
            if (spots.Count == 0)
            {
                Debug.LogWarning($"DEEPFALL: nowhere to hold a captive (seed {Seed}).");
                return;
            }

            _captiveSpot = spots[new Random(unchecked(Seed * 52361 + 77)).Next(spots.Count)].transform;
            _captive = Instantiate(captivePrefab, _captiveSpot.position, _captiveSpot.rotation, _root);
            _captive.Hold((Area)(_captiveHere - 1));
            _captive.Broken += AskToFree;
        }

        /// <summary>Places for furniture on the ground of ordinary rooms, where everyone can get to them.</summary>
        private static List<RoomMarker> GroundSpots(List<RoomTemplate> rooms)
        {
            var spots = new List<RoomMarker>();
            foreach (RoomTemplate room in rooms)
            {
                if (room.Category == RoomCategory.Combat || room.Category == RoomCategory.Treasure || room.Category == RoomCategory.Corridor)
                {
                    spots.AddRange(room.Markers(MarkerKind.Decor).FindAll(m => Mathf.Abs(room.transform.InverseTransformPoint(m.transform.position).y) < 0.3f));
                }
            }

            return spots;
        }

        private void AskToFree()
        {
            if (Following)
            {
                CoopLink.Send(CoopMessage.Freed, new[] { (byte)_captiveHere });
            }
            else
            {
                FreeForAll();
            }
        }

        private void FreeForAll()
        {
            if (Leading)
            {
                CoopLink.Send(CoopMessage.Freed, new[] { (byte)_captiveHere });
            }

            FreeHere();
        }

        private void OnFreed(ulong sender, byte[] data)
        {
            if (_captive == null || _captive.IsFree || data.Length == 0 || data[0] != _captiveHere)
            {
                return;
            }

            if (CoopSession.IsHost)
            {
                FreeForAll();
            }
            else
            {
                FreeHere();
            }
        }

        private void FreeHere()
        {
            if (_captive == null || _captive.IsFree)
            {
                return;
            }

            _captive.Free();
            string who = AreaRules.Person(_captive.Area);
            if (_dead || _runOver)
            {
                ShowNotice($"{who} is free.");
                return;
            }

            _save.expedition.freed = _captiveHere;
            SaveSystem.Save(_save);
            ShowNotice($"{who} is free, and slips away towards the surface. Get home alive to meet them in the hub.");
        }
    }
}
