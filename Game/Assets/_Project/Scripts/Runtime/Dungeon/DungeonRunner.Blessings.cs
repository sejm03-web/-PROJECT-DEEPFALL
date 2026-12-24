using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ Blessings (0.17.7)

        [Tooltip("An altar of blessings, stood where a furnishing might have been.")]
        [SerializeField, Deepfall.Core.Optional] private BlessingAltar altarPrefab;
        [SerializeField, Deepfall.Core.Optional] private Deepfall.Combat.ThrowableDefinition emberFire;

        private Transform _altarSpot;
        private BlessedBody _blessedBody;

        public BlessingAltar Altar { get; private set; }

        /// <summary>Chooses an altar's place from the seed, so it is the same for everyone.</summary>
        private void PlaceAltar(List<RoomTemplate> rooms)
        {
            Altar = null;
            _altarSpot = null;
            var random = new Random(unchecked(Seed * 6421 + 353));
            bool here = random.NextDouble() < BlessingRules.AltarChance || Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallAltar") >= 0;
            int pick = random.Next(1 << 20);
            if (!here || altarPrefab == null)
            {
                return;
            }

            List<RoomMarker> spots = GroundSpots(rooms);
            spots.RemoveAll(spot => spot.transform == _captiveSpot || spot.transform == _shrineSpot);
            if (spots.Count == 0)
            {
                return;
            }

            _altarSpot = spots[pick % spots.Count].transform;
            Altar = Instantiate(altarPrefab, _altarSpot.position, _altarSpot.rotation, _root);
            Altar.Asked += altar => BlessingPanel.Open(altar, this);
        }

        /// <summary>Puts on what the player already carries, as a floor begins.</summary>
        private void WearBlessings()
        {
            Blessed.Held = _save.expedition.blessings;
            Blessed.Ember = emberFire;
            Mastered.Use(_save, dangerLevel);
            Mastered.Ranked -= OnMastered;
            Mastered.Ranked += OnMastered;
            if (_inventory == null)
            {
                return;
            }

            _blessedBody = BlessedBody.On(_inventory.gameObject);
            _blessedBody.Saved += () => ShowNotice("Second Wind: you should be dead, and are not.");
            _inventory.ApplyGear();
        }

        private void OnMastered(MasteryKind kind, int rank)
        {
            if (this == null || _inventory == null)
            {
                Mastered.Ranked -= OnMastered;
                return;
            }

            GameAudio.Play2D(Sound.RewardTaken);
            ShowNotice($"{MasteryRules.Name(kind)} mastery: rank {rank}. {MasteryRules.Perk(kind, rank)}");
        }

        /// <summary>Where the chests nobody has opened lie, within a distance. Sealed ones keep their secret.</summary>
        public IEnumerable<Vector3> ChestsNear(Vector3 from, float reach)
        {
            foreach (Deepfall.Items.LootContainer chest in _chests)
            {
                if (chest != null && !chest.Sealed && !chest.WasSearched && (chest.transform.position - from).sqrMagnitude <= reach * reach)
                {
                    yield return chest.transform.position;
                }
            }
        }

        /// <summary>This player has chosen.</summary>
        public void Bless(BlessingAltar altar, Blessing chosen)
        {
            if (altar == null || altar.IsSpent || _save == null || _dead || !altar.Offer.Contains(chosen))
            {
                return;
            }

            altar.Spend();
            _save.expedition.blessings = BlessingRules.With(_save.expedition.blessings, chosen);
            Blessed.Held = _save.expedition.blessings;
            _inventory.ApplyGear();
            GameAudio.Play2D(Sound.RewardTaken);
            ShowNotice($"{BlessingRules.Of(chosen).Name}. {BlessingRules.Of(chosen).Text}");
        }
    }
}
