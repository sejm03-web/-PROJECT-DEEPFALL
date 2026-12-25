using Deepfall.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Unity.AI.Navigation;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ Building

        public void Generate(int seed)
        {
            ClearPrevious();
            _enemyOrder.Clear();

            // Every player works the place out from the floor and the route, so it needs no message in co-op.
            DungeonPlace place = _forcePlace != DungeonPlace.Any ? _forcePlace : Descent.PlaceFor(_floor, _maxFloors, _save != null ? _save.expedition.route : 0);
            _blueprints.Clear();
            foreach (RoomTemplate template in templates)
            {
                if (PlaceLook.Belongs(template.Place, place))
                {
                    _blueprints.Add(template.ToBlueprint());
                }
            }

            PlaceLook.Apply(place);
            _place = place;

            Seed = seed;
            settings.eliteRoomChance = DungeonPopulation.EliteRoomChance(dangerLevel);
            settings.bossFloor = _forceBoss || Deepfall.Net.MusicSync.WithBoss || Descent.IsBossFloor(_floor, _maxFloors);
            _boss = null;
            _reliquary = null;
            Layout = DungeonGenerator.Generate(_blueprints, settings, seed);
            var random = new Random(seed * 7919 + dangerLevel);
            _faction = _forceFaction >= 0 ? (EnemyFaction)_forceFaction : DungeonPopulation.RollFaction(dangerLevel, random.NextDouble(), place);

            _root = new GameObject($"Dungeon_{seed}").transform;
            _root.SetParent(transform, false);

            if (place == DungeonPlace.Fortress && cavernSky != null)
            {
                Instantiate(cavernSky, _root);
            }

            List<RoomTemplate> rooms = BuildRooms(Layout, _root);
            _rooms.Clear();
            _rooms.AddRange(rooms);
            foreach (RoomTemplate room in rooms)
            {
                PlaceLook.Tint(room, place);
            }

            _secretChests.Clear();
            _chests.Clear();
            PlaceDoors(Layout, random);
            foreach (RoomTemplate room in rooms)
            {
                PlaceContainers(room, random);
            }

            PlaceCaptive(rooms);
            PlaceShrine(rooms);
            PlaceAltar(rooms);
            LootDanger.Current = dangerLevel;
            LootDanger.Fortune = Fortune;
            PlaceVariety(rooms);
            LootContainer falseChest = TakeChestForMimic();

            // Work out where enemies can walk before placing them, loose items and the player.
            navigation.BuildNavMesh();
            PlaceMimic(falseChest);

            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i].Category == RoomCategory.Ambush)
                {
                    SetUpAmbush(Layout.Rooms[i], rooms[i], random);
                }
                else if (rooms[i].Category == RoomCategory.Elite)
                {
                    SetUpElite(rooms[i], random);
                }
                else if (rooms[i].Category == RoomCategory.Boss)
                {
                    SetUpBoss(Layout.Rooms[i], rooms[i], random);
                }
                else
                {
                    PlaceEnemies(rooms[i], random);
                }

                PlaceLooseItems(rooms[i], random);
            }

            PlaceWraiths(rooms);
            PlacePlayer(rooms[Layout.Start.Index]);
            ExitPosition = rooms[Layout.Exit.Index].GetComponentInChildren<ExitPoint>().transform.position;
            Stairwell stairs = rooms[Layout.Exit.Index].GetComponentInChildren<Stairwell>(true);
            if (stairs != null)
            {
                stairs.gameObject.SetActive(HasStairs);
                StairsPosition = stairs.Centre;
            }

            PlaceLook.Paint(_root);
            Map = new FloorMap(Layout);
            Deepfall.Enemies.EnemyHearing.Carries = SoundCarries;
            Minimap.Attach(this);
            PlaceQuestItems(random);
            PlaceGateKey();
            if (_inventory != null && _inventory.Equipment.HasEffect(AccessoryEffect.Pathfinder))
            {
                Map.Find(Layout.Exit);
            }

            Debug.Log($"DEEPFALL: dungeon seed {seed}, danger {dangerLevel}, {Layout.Rooms.Count} rooms, {PlaceLook.Name(place)}.");
            string hint = DungeonPopulation.FactionHint(_faction);
            ShowNotice(place != DungeonPlace.Dungeon ? $"{PlaceLook.Name(place)}. {hint}" : hint);
            Generated?.Invoke();
        }

        /// <summary>
        /// Instantiates every room of a layout under <paramref name="parent"/> and closes the doorways
        /// that aren't used. Returns the rooms in layout order.
        /// </summary>
        public static List<RoomTemplate> BuildRooms(DungeonLayout layout, Transform parent)
        {
            var rooms = new List<RoomTemplate>(layout.Rooms.Count);
            foreach (PlacedRoom placed in layout.Rooms)
            {
                var template = (RoomTemplate)placed.Blueprint.Source;
                Vector3 position = parent.TransformPoint(new Vector3(placed.Origin.x + placed.Blueprint.TurnedCorner.x, 0f, placed.Origin.y + placed.Blueprint.TurnedCorner.y) * RoomTemplate.CellSize);
                RoomTemplate room = Object.Instantiate(template, position, parent.rotation * Quaternion.Euler(0f, 90f * placed.Blueprint.Turns, 0f), parent);
                room.name = $"{placed.Index:00}_{template.name}";
                for (int socket = 0; socket < room.Doorways.Count; socket++)
                {
                    room.SetDoorwayOpen(socket, placed.IsSocketUsed(socket));
                }

                rooms.Add(room);
            }

            return rooms;
        }

        private void ClearPrevious()
        {
            if (_root != null)
            {
                // Take it out of the navigation bake now: Destroy only happens at the end of the frame.
                _root.gameObject.SetActive(false);
                _root.SetParent(null, false);
                Discard(_root.gameObject);
                _root = null;
            }

            // Anything the player dropped in the old dungeon goes with it.
            foreach (WorldItem item in FindObjectsByType<WorldItem>(FindObjectsInactive.Exclude))
            {
                Discard(item.gameObject);
            }
        }

        private void PlaceDoors(DungeonLayout layout, Random random)
        {
            foreach (RoomLink link in layout.Links)
            {
                SocketInfo socket = link.A.Blueprint.Sockets[link.SocketA];
                Vector3 origin = new Vector3(link.A.Origin.x, 0f, link.A.Origin.y) * RoomTemplate.CellSize;
                Vector3 centre = _root.TransformPoint(origin + RoomTemplate.DoorwayCentre(socket));
                Vector3 across = _root.TransformDirection(RoomTemplate.DoorwayAcross(socket.side));

                // A secret room is sealed by a cracked wall; ambush rooms get gates instead of doors.
                bool secret = link.A.Blueprint.Category == RoomCategory.Secret || link.B.Blueprint.Category == RoomCategory.Secret;
                if (secret)
                {
                    if (breakableWallPrefab != null)
                    {
                        Instantiate(breakableWallPrefab, centre, Quaternion.FromToRotation(Vector3.right, across), _root);
                    }

                    continue;
                }

                bool ambush = link.A.Blueprint.Category == RoomCategory.Ambush || link.B.Blueprint.Category == RoomCategory.Ambush;
                if (ambush || random.NextDouble() >= doorChance)
                {
                    continue;
                }

                // The door's panel extends along its local +X from the hinge.
                Vector3 hinge = centre - across * (DoorWidth * 0.5f);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.right, across);
                Instantiate(doorPrefab, hinge, rotation, _root);
            }
        }

        private const float DoorWidth = 2f;

        /// <summary>
        /// What fills a crate spot: a barrel most often, otherwise a sack, an oil barrel or (rarely) a strongbox,
        /// in the order the builder lists them.
        /// </summary>
        private LootContainer PickSmallContainer(Random random)
        {
            int index = DungeonPopulation.PickSmallContainer(random.NextDouble(), smallContainers.Length);
            return index < 0 || smallContainers[index] == null ? cratePrefab : smallContainers[index];
        }

        private void PlaceContainers(RoomTemplate room, Random random)
        {
            float crateChance = DungeonPopulation.CrateChance(room.Category);
            foreach (RoomMarker marker in room.Markers(MarkerKind.Crate))
            {
                if (random.NextDouble() < crateChance)
                {
                    LootContainer kind = PickSmallContainer(random);
                    LootContainer crate = Instantiate(kind, marker.transform.position, marker.transform.rotation, _root);
                    crate.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, chest: false) + Descent.DepthLootRolls(_floor);
                }
                else if (logPilePrefab != null && random.NextDouble() < DungeonPopulation.LogPileChance)
                {
                    Instantiate(logPilePrefab, marker.transform.position, marker.transform.rotation, _root);
                }
            }

            // Chest spots are always filled: they are what treasure rooms are for.
            foreach (RoomMarker marker in room.Markers(MarkerKind.Chest))
            {
                LootContainer chest = Instantiate(chestPrefab, marker.transform.position, marker.transform.rotation, _root);
                chest.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, chest: true) + Descent.DepthLootRolls(_floor);
                _chests.Add(chest);
                chest.BonusItem = relic;
                if (room.Category == RoomCategory.Secret || room.Category == RoomCategory.Elite)
                {
                    chest.ExtraRolls += DungeonPopulation.SecretExtraRolls;
                    _secretChests.Add(chest);
                }

                chest.BonusChance = ChestRelicChance(chest);
                if (room.Category == RoomCategory.Boss)
                {
                    // The reliquary: richer, and sealed until the boss is dead.
                    chest.ExtraRolls += DungeonPopulation.ReliquaryExtraRolls;
                    chest.Sealed = true;
                    _reliquary = chest;
                }
            }
        }

        private void PlaceEnemies(RoomTemplate room, Random random)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            Shuffle(spots, random);
            int count = DungeonPopulation.EnemyCount(room.Category, spots.Count, dangerLevel, random);
            count = DungeonPopulation.GroupEnemyCount(count, spots.Count, Deepfall.Net.CoopRun.GroupSize, random);
            float roamChance = DungeonPopulation.RoamChance(dangerLevel);
            for (int i = 0; i < count; i++)
            {
                EnemyKind kind = DungeonPopulation.PickKind(_faction, dangerLevel, random.NextDouble(), random.NextDouble());
                bool roams = random.NextDouble() < roamChance;
                double watchRoll = random.NextDouble(), guardRoll = random.NextDouble();
                bool raised = room.transform.InverseTransformPoint(spots[i].transform.position).y > 1f;
                if (raised)
                {
                    kind = DungeonPopulation.OnBalcony(kind, dangerLevel, watchRoll);
                }

                EnemyStrain strain = DungeonVariety.PickStrain(kind, dangerLevel, _place, random.NextDouble());
                if (raised && kind == EnemyKind.Brigand)
                {
                    // A balcony is held by someone who can shoot from it.
                    strain = EnemyStrain.Plain;
                }

                bool single = kind == EnemyKind.Hollow || kind == EnemyKind.Brigand;
                EnemyController enemy = SpawnKind(spots[i].transform, $"Enemy_{room.name}_{i}", roams && !single, kind, random, strain);
                if (single && enemy != null)
                {
                    bool post = raised && kind == EnemyKind.Brigand;
                    if (post)
                    {
                        enemy.HoldPost();
                    }

                    GiveWatch(enemy, room, post ? DungeonPopulation.Watch.Guard : DungeonPopulation.PickWatch(dangerLevel, watchRoll, guardRoll));
                }
            }
        }

        /// <summary>
        /// Takes away the ordinary chest a Mimic is to stand in for, if this floor has one. Another chest is always left,
        /// so a quest's item has somewhere to be.
        /// </summary>
        private LootContainer TakeChestForMimic()
        {
            List<LootContainer> ordinary = _chests.FindAll(chest => !chest.Sealed && !_secretChests.Contains(chest));
            int chosen = MimicRules.Choose(Seed, _floor, ordinary.Count);
            if (mimicPrefab == null || chosen < 0 || _chests.FindAll(chest => !chest.Sealed).Count < 2)
            {
                return null;
            }

            LootContainer taken = ordinary[chosen];
            _chests.Remove(taken);
            taken.transform.SetParent(null);
            taken.gameObject.SetActive(false);
            return taken;
        }

        /// <summary>It holds what the chest would have, and more.</summary>
        private void PlaceMimic(LootContainer chest)
        {
            if (chest == null)
            {
                return;
            }

            EnemyController mimic = MakeMimic(chest.transform.position, chest.transform.eulerAngles.y);
            LootContainer inside = mimic.GetComponentInChildren<LootContainer>(true);
            inside.ExtraRolls = chest.ExtraRolls + MimicRules.ExtraRolls;
            inside.BonusItem = chest.BonusItem;
            inside.BonusChance = chest.BonusChance;
            Destroy(chest.gameObject);
        }

        private EnemyController MakeMimic(Vector3 position, float yaw)
        {
            EnemyController mimic = Instantiate(mimicPrefab, position, Quaternion.Euler(0f, yaw, 0f), _root);
            Track(mimic);
            mimic.name = "Mimic";
            mimic.MakeDormant(lying: false);
            return mimic;
        }

        /// <summary>
        /// The Cathedral's Wraiths (0.9.2), each alone in a room nothing else has claimed. They have dice of their own, so
        /// the rest of the floor is as it would have been.
        /// </summary>
        private void PlaceWraiths(List<RoomTemplate> rooms)
        {
            if (_place != DungeonPlace.Cathedral || wraithPrefab == null)
            {
                return;
            }

            var dice = new Random(unchecked(Seed * 40503 + 9176));
            dice.Next();
            int count = WraithRules.Count(dangerLevel, dice.NextDouble());
            var haunts = new List<RoomMarker>();
            foreach (RoomTemplate room in rooms)
            {
                List<RoomMarker> spots = room.Category == RoomCategory.Combat || room.Category == RoomCategory.Corridor || room.Category == RoomCategory.Trap
                    ? room.Markers(MarkerKind.Enemy) : null;
                if (spots != null && spots.Count > 0 && !_enemyOrder.Exists(enemy => enemy != null && room.Contains(enemy.transform.position)))
                {
                    haunts.Add(spots[dice.Next(spots.Count)]);
                }
            }

            for (int i = 0; i < count && haunts.Count > 0; i++)
            {
                int pick = dice.Next(haunts.Count);
                MakeWraith(haunts[pick].transform.position, haunts[pick].transform.eulerAngles.y);
                haunts.RemoveAt(pick);
            }
        }

        private EnemyController MakeWraith(Vector3 position, float yaw)
        {
            EnemyController wraith = Instantiate(wraithPrefab, position, Quaternion.Euler(0f, yaw, 0f), _root);
            Track(wraith);
            wraith.name = "Wraith";
            return wraith;
        }

        /// <summary>Now and then a chest holds the key to the iron gate at home (0.18.6). Nobody is told. Each player looks for their own.</summary>
        private void PlaceGateKey()
        {
            ItemDefinition key = catalogue != null ? catalogue.Find(Deepfall.Progression.GateRules.Key) : null;
            List<LootContainer> chests = _chests.FindAll(c => c != null && !c.Sealed);
            if (_save == null || key == null || chests.Count == 0)
            {
                return;
            }

            // Its own dice: the floor's are shared with everyone in the group.
            bool has = _inventory != null && _inventory.CountCarried(key) > 0 || _save.stash.Exists(kept => kept.id == key.name);
            if (!Deepfall.Progression.GateRules.Holds(_save, _save.expeditions, has, UnityEngine.Random.value))
            {
                return;
            }

            LootContainer chest = chests[UnityEngine.Random.Range(0, chests.Count)];
            if (Deepfall.Net.CoopRun.Following)
            {
                chest.Hide(key);
            }
            else
            {
                chest.AddGuaranteed(key, 1);
            }
        }

        /// <summary>Retrieve quests: puts each wanted item in a chest on its floor of its expedition.</summary>
        private void PlaceQuestItems(Random random)
        {
            if (_save == null || catalogue == null)
            {
                return;
            }

            List<LootContainer> chests = _chests.FindAll(c => c != null && !c.Sealed);
            foreach (string id in Deepfall.Progression.QuestRules.RetrieveItems(_save, _save.expedition.expeditionName, _floor, _place.ToString()))
            {
                ItemDefinition item = catalogue.Find(id);
                if (item == null || chests.Count == 0 || (_inventory != null && _inventory.CountCarried(item) > 0) || _save.stash.Exists(kept => kept.id == id))
                {
                    continue;
                }

                LootContainer chest = chests[random.Next(chests.Count)];
                if (Deepfall.Net.CoopRun.Following)
                {
                    // The host's word replaces what this game put in a chest, so this is brought out once that has come.
                    chest.Hide(item);
                }
                else
                {
                    chest.AddGuaranteed(item, 1);
                }

                ShowNotice($"The {item.displayName} is in a chest on this floor.");
            }
        }

        /// <summary>Counts kills towards Hunt quests.</summary>
        private void Track(EnemyController enemy)
        {
            if (enemy == null || enemy.Health == null)
            {
                return;
            }

            // Tougher for a bigger group (5.6) and at higher danger (0.11.3); the same on every player's game, so health
            // reads alike everywhere. Set as it appears: nobody grows stronger in the middle of a fight.
            float tougher = DungeonPopulation.GroupHealthMultiplier(Deepfall.Net.CoopRun.GroupSize, dangerLevel) * DungeonPopulation.HealthMultiplier(dangerLevel);
            if (!Mathf.Approximately(tougher, 1f))
            {
                Deepfall.Core.HealthModel model = enemy.Health.Model;
                model.SetMax(model.Max * tougher, true);
            }

            enemy.Strength = DungeonPopulation.DamageMultiplier(dangerLevel);
            enemy.Quickness = DungeonPopulation.Quickness(dangerLevel);

            NoteBuilt(enemy);

            string id = enemy.Definition != null ? enemy.Definition.QuestName : null;
            string shown = enemy.Definition != null ? enemy.Definition.displayName : null;
            bool elite = enemy.Definition != null && enemy.Definition.isElite;
            int points = enemy.GetComponent<Deepfall.Enemies.AbbotBoss>() != null ? ScoreRules.Boss
                : enemy.Definition != null && enemy.Definition.isElite ? ScoreRules.Elite
                : ScoreRules.Kill(enemy.Health.Model.Max);
            enemy.Health.Model.Died += () =>
            {
                if (_blessedBody != null && enemy != null)
                {
                    _blessedBody.OnFoeFell(enemy.transform.position);
                }
                if (_save != null && id != null)
                {
                    Deepfall.Progression.QuestRules.RecordKill(_save, id);
                    Deepfall.Progression.TrophyRules.NoteKill(_save.expedition, id);
                    Deepfall.Progression.SparringRules.NoteBeaten(_save, id);
                    _save.enemiesSlain++;
                    if (elite)
                    {
                        _save.elitesDefeated++;
                        if (id == "GraveWarden")
                        {
                            _save.wardensDefeated++;
                        }
                    }

                    _save.expedition.run.AddKill(shown);
                    ScoreEvents.Award(points, shown);
                }
            };
        }

        private void OnScored(int points, string reason)
        {
            if (_save == null || _save.expedition.run == null)
            {
                return;
            }

            // Kills are worth more the higher the danger; other feats are fixed.
            bool kill = reason != "Perfect block" && reason != "Deeper" && reason != "Escaped";
            int earned = kill ? ScoreRules.AtDanger(points, dangerLevel) : points;
            _save.expedition.run.score += earned;
            Scored?.Invoke(earned, reason);
            if (reason == "Perfect block")
            {
                _save.expedition.run.perfectBlocks++;
            }

            _save.bestScore = Math.Max(_save.bestScore, _save.expedition.run.score);
            RunReport.Mine = RunReport.Pack(_save.expedition.run);
        }



        private float ChestRelicChance(LootContainer chest)
        {
            float chance = DungeonPopulation.RelicChance(dangerLevel, chest: true);
            return _secretChests.Contains(chest) ? Mathf.Min(1f, chance * DungeonPopulation.SecretRelicMultiplier) : chance;
        }

        /// <summary>
        /// An elite's chamber: the elite paces it until the player comes close.
        /// It carries its own loot and a good chance of an Ancient Relic.
        /// </summary>
        private void SetUpElite(RoomTemplate room, Random random)
        {
            // Always rolled, whatever comes of it, so every player's dungeon goes on the same from here.
            bool knight = DungeonPopulation.IsKnight(random.NextDouble()) && knightPrefab != null;
            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            if (elitePrefab == null || spots.Count == 0)
            {
                return;
            }

            Transform spot = spots[0].transform;
            EnemyController elite = Instantiate(knight ? knightPrefab : elitePrefab, spot.position, spot.rotation, _root);
            Track(elite);
            elite.name = $"Elite_{room.name}";
            WalkOrWait(elite, room, 6f);
            elite.WakeRange = eliteWakeRange;
            LootContainer body = elite.GetComponentInChildren<LootContainer>(true);
            if (body != null)
            {
                body.AlwaysWorthy = true;
            }

            if (body != null && relic != null)
            {
                body.BonusItem = relic;
                body.BonusChance = DungeonPopulation.EliteRelicChance(dangerLevel);
            }
        }

        /// <summary>
        /// An ambush room: it looks empty until the player is well inside, then gates close every doorway and its
        /// enemies get up out of the dust; the gates lift once they are dead.
        /// </summary>
        private void SetUpAmbush(PlacedRoom placed, RoomTemplate room, Random random)
        {
            var ambush = room.GetComponent<AmbushRoom>();
            if (ambush == null)
            {
                PlaceEnemies(room, random);
                return;
            }

            Vector3 size = new Vector3(room.Width, 0f, room.Depth) * RoomTemplate.CellSize;
            ambush.SetArea(AreaOf(room));
            // The doors seal as soon as you are a couple of metres inside, so the fight can only happen locked in.
            ambush.Configure(new Vector3(size.x - 4f, 3f, size.z - 4f));

            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            Shuffle(spots, random);
            int count = DungeonPopulation.EnemyCount(RoomCategory.Ambush, spots.Count, dangerLevel, random);
            count = DungeonPopulation.GroupEnemyCount(count, spots.Count, Deepfall.Net.CoopRun.GroupSize, random);
            for (int i = 0; i < count; i++)
            {
                bool brigand = random.NextDouble() < DungeonPopulation.BrigandChance(dangerLevel);
                EnemyStrain strain = DungeonVariety.PickStrain(brigand ? EnemyKind.Brigand : EnemyKind.Hollow, dangerLevel, _place, random.NextDouble());
                EnemyController enemy = SpawnEnemy(spots[i].transform, $"Ambusher_{room.name}_{i}", false, brigand, strain);
                enemy.MakeDormant(lying: true);
                enemy.Conceal();
                ambush.AddAmbusher(enemy);
            }

            AddGates(placed, ambush);

            ambush.Changed += sprung => ShowNotice(sprung
                ? "An ambush! The gates have slammed shut behind you."
                : "The gates grind open.");
        }

        /// <summary>Gates over every used doorway of a room, held up until the room locks.</summary>
        private void AddGates(PlacedRoom placed, AmbushRoom ambush)
        {
            for (int socket = 0; socket < placed.Blueprint.Sockets.Count; socket++)
            {
                if (!placed.IsSocketUsed(socket))
                {
                    continue;
                }

                SocketInfo info = placed.Blueprint.Sockets[socket];
                Vector3 origin = new Vector3(placed.Origin.x, 0f, placed.Origin.y) * RoomTemplate.CellSize;
                Vector2Int inward = -info.side.Offset();
                Vector3 centre = _root.TransformPoint(origin + RoomTemplate.DoorwayCentre(info) + new Vector3(inward.x, 0f, inward.y) * 0.5f);
                Vector3 across = _root.TransformDirection(RoomTemplate.DoorwayAcross(info.side));

                GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gate.name = "AmbushGate";
                gate.transform.SetParent(_root, false);
                gate.transform.SetPositionAndRotation(centre + Vector3.up * 1.4f, Quaternion.FromToRotation(Vector3.right, across));
                gate.transform.localScale = new Vector3(DoorWidth + 0.6f, 2.8f, 0.25f);
                if (gateMaterial != null && gateMesh != null)
                {
                    gate.GetComponent<MeshFilter>().sharedMesh = gateMesh;
                    gate.GetComponent<Renderer>().sharedMaterial = gateMaterial;
                }

                ambush.AddGate(gate.transform, 2.6f);
            }
        }

        /// <summary>
        /// The boss chamber: the boss waits in the nave, the doorway seals behind the player once
        /// they are in, and the reliquary, the extraction pad and any stairs stay shut until he dies.
        /// </summary>
        private void SetUpBoss(PlacedRoom placed, RoomTemplate room, Random random)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            var ambush = room.GetComponent<AmbushRoom>();
            if (bossPrefab == null || spots.Count == 0 || ambush == null)
            {
                PlaceEnemies(room, random);
                return;
            }

            ambush.SetArea(AreaOf(room));

            Transform spot = spots[0].transform;
            EnemyController boss = Instantiate(bossPrefab, spot.position, spot.rotation, _root);
            Track(boss);
            boss.name = $"Boss_{room.name}";
            // Always rolled, whoever is playing: skipping it for a player yet to beat a boss gave them different
            // monsters in every room built after this one (0.6.6).
            bool luckyTrophy = random.NextDouble() < 0.1;
            WalkOrWait(boss, room, 7f);
            // Untouchable until the doors seal: no wearing it down from the doorway or the corridor.
            boss.Untouchable = true;
            _boss = boss.GetComponent<AbbotBoss>();
            bool deep = BossRules.IsDeep(_save != null ? _save.expedition.expeditionName : string.Empty, _floor, _maxFloors);
            var coffins = new List<Transform>();
            for (int i = 1; i < spots.Count; i++)
            {
                coffins.Add(spots[i].transform);
            }

            if (_boss != null)
            {
                _boss.Configure(deep);
                int risen = 0;
                _boss.SetSummoner(point => SpawnEnemy(point, $"Risen_{risen++}", false), coffins);
                _boss.Announce += ShowNotice;
                GreatBell bell = room.GetComponentInChildren<GreatBell>(true);
                if (bell != null)
                {
                    bell.Boss = _boss;
                }
            }

            LootContainer body = boss.GetComponentInChildren<LootContainer>(true);
            if (body != null)
            {
                if (relic != null)
                {
                    body.AddGuaranteed(relic, BossRules.RelicCount(deep));
                }

                if (bossTrophy != null && (_save == null || _save.bossesDefeated == 0 || luckyTrophy))
                {
                    body.AddGuaranteed(bossTrophy, 1);
                }
            }

            ambush.AddAmbusher(boss);
            AddGates(placed, ambush);
            ambush.Changed += sprung => boss.Untouchable = false;
            ambush.Changed += sprung => ShowNotice(sprung
                ? $"The doors seal behind you. The {boss.Definition.displayName} turns on you."
                : $"The {boss.Definition.displayName} falls. The doors grind open.");
            boss.Health.Model.Died += OnBossDied;
        }

        private void OnBossDied()
        {
            if (_reliquary != null)
            {
                _reliquary.Sealed = false;
            }

            if (_save != null && !_runOver)
            {
                _save.bossesDefeated++;
                SaveSystem.Save(_save);
            }
        }

        /// <summary>Places one kind of enemy at a spot: a hound pack is two or three hounds around it, hunting together.</summary>
        private EnemyController SpawnKind(Transform spot, string name, bool roaming, EnemyKind kind, Random random, EnemyStrain strain = EnemyStrain.Plain)
        {
            switch (kind)
            {
                case EnemyKind.Brigand:
                    return SpawnEnemy(spot, name, roaming, true, strain);
                case EnemyKind.Crawler:
                    return SpawnPrefab(crawlerPrefab, spot.position, spot.rotation, name, roaming);
                case EnemyKind.HoundPack:
                    var pack = new EnemyPack();
                    int size = DungeonPopulation.PackSize(random.NextDouble());
                    for (int h = 0; h < size; h++)
                    {
                        Vector3 position = spot.position + Quaternion.Euler(0f, h * 120f, 0f) * Vector3.forward * 1.2f;
                        position = UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : spot.position;
                        EnemyController hound = SpawnPrefab(houndPrefab, position, spot.rotation, $"{name}_{h}", false);
                        hound.Pack = pack;
                        pack.Add(hound);
                    }

                    return null;
                default:
                    return SpawnEnemy(spot, name, roaming, false, strain);
            }
        }

        /// <summary>
        /// Sets a Hollow or Brigand to patrol its room (its post, the middle, and just inside each open doorway in
        /// turn) or to stand guard watching the doorways. A room with no open doorway leaves it standing.
        /// </summary>
        private static void GiveWatch(EnemyController enemy, RoomTemplate room, DungeonPopulation.Watch watch)
        {
            if (watch == DungeonPopulation.Watch.Stand)
            {
                return;
            }

            Vector3 centre = room.transform.TransformPoint(new Vector3(room.Width * RoomTemplate.CellSize * 0.5f, 0f, room.Depth * RoomTemplate.CellSize * 0.5f));
            var doors = new List<Vector3>();
            foreach (RoomTemplate.Doorway doorway in room.Doorways)
            {
                if (doorway.plug == null || !doorway.plug.activeSelf)
                {
                    doors.Add(room.transform.TransformPoint(RoomTemplate.DoorwayCentre(doorway.socket)));
                }
            }

            if (doors.Count == 0)
            {
                return;
            }

            if (watch == DungeonPopulation.Watch.Guard)
            {
                var watchPoints = new Vector3[doors.Count];
                for (int i = 0; i < doors.Count; i++)
                {
                    watchPoints[i] = doors[i] + Vector3.up * 1.5f;
                }

                enemy.SetGuard(watchPoints);
                return;
            }

            var route = new List<Vector3> { enemy.transform.position };
            foreach (Vector3 door in doors)
            {
                Vector3 inward = centre - door;
                inward.y = 0f;
                Vector3 inside = door + (inward.sqrMagnitude > 0.01f ? inward.normalized : Vector3.zero) * 1.8f;
                AddOnNavMesh(route, centre);
                AddOnNavMesh(route, inside);
            }

            enemy.SetPatrol(route.ToArray());
        }

        /// <summary>
        /// A boss or an elite walks its room until the fight starts (0.17.13), keeping away from the ways in, so nobody
        /// meets it in the doorway. Where there is no way round, it stands and waits as before.
        /// </summary>
        private static void WalkOrWait(EnemyController enemy, RoomTemplate room, float clearOfDoors)
        {
            Vector3 size = new Vector3(room.Width, 0f, room.Depth) * RoomTemplate.CellSize;
            var doors = new List<Vector3>();
            foreach (RoomTemplate.Doorway doorway in room.Doorways)
            {
                if (doorway.plug == null || !doorway.plug.activeSelf)
                {
                    doors.Add(room.transform.TransformPoint(RoomTemplate.DoorwayCentre(doorway.socket)));
                }
            }

            Vector3 home = enemy.transform.position;
            if (UnityEngine.AI.NavMesh.SamplePosition(home, out UnityEngine.AI.NavMeshHit start, 2f, UnityEngine.AI.NavMesh.AllAreas))
            {
                home = start.position;
            }

            var route = new List<Vector3> { home };
            var way = new UnityEngine.AI.NavMeshPath();
            foreach (Vector2 part in new[] { new Vector2(0.27f, 0.27f), new Vector2(0.27f, 0.5f), new Vector2(0.27f, 0.73f), new Vector2(0.73f, 0.73f), new Vector2(0.73f, 0.5f), new Vector2(0.73f, 0.27f) })
            {
                Vector3 point = room.transform.TransformPoint(new Vector3(size.x * part.x, 0f, size.z * part.y));
                if (!UnityEngine.AI.NavMesh.SamplePosition(point, out UnityEngine.AI.NavMeshHit hit, 1.8f, UnityEngine.AI.NavMesh.AllAreas)
                    || doors.Exists(door => Flat(door - hit.position) < clearOfDoors) || Flat(route[route.Count - 1] - hit.position) < 1.5f
                    || !UnityEngine.AI.NavMesh.CalculatePath(home, hit.position, UnityEngine.AI.NavMesh.AllAreas, way)
                    || way.status != UnityEngine.AI.NavMeshPathStatus.PathComplete || !Within(room, way))
                {
                    continue;
                }

                route.Add(hit.position);
            }

            if (route.Count < 3)
            {
                enemy.MakeDormant(lying: false);
                return;
            }

            enemy.MakePacing(route.ToArray());
        }

        private static float Flat(Vector3 between) => new Vector2(between.x, between.z).magnitude;

        /// <summary>The way there never leaves the room.</summary>
        private static bool Within(RoomTemplate room, UnityEngine.AI.NavMeshPath way)
        {
            Bounds area = AreaOf(room);
            foreach (Vector3 corner in way.corners)
            {
                if (corner.x < area.min.x || corner.x > area.max.x || corner.z < area.min.z || corner.z > area.max.z)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>No noise rouses anyone more than two rooms away, however loud (0.17.13).</summary>
        private bool SoundCarries(Vector3 from, Vector3 to)
        {
            PlacedRoom here = Map != null ? Map.RoomAt(ToMap(from)) : null, there = Map != null ? Map.RoomAt(ToMap(to)) : null;
            return here == null || there == null || Layout.RoomsApart(here, there) <= Deepfall.Enemies.EnemyHearing.RoomsAway;
        }

        private void StopListening()
        {
            System.Func<Vector3, Vector3, bool> carries = Deepfall.Enemies.EnemyHearing.Carries;
            if (carries != null && ReferenceEquals(carries.Target, this))
            {
                Deepfall.Enemies.EnemyHearing.Carries = null;
            }
        }

        private static void AddOnNavMesh(List<Vector3> route, Vector3 point)
        {
            if (UnityEngine.AI.NavMesh.SamplePosition(point, out UnityEngine.AI.NavMeshHit hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                route.Add(hit.position);
            }
        }

        private EnemyController SpawnPrefab(EnemyController prefab, Vector3 position, Quaternion rotation, string name, bool roaming)
        {
            EnemyController enemy = Instantiate(prefab != null ? prefab : enemyPrefab, position, rotation, _root);
            Track(enemy);
            enemy.name = name;
            enemy.Roaming = roaming;
            return enemy;
        }

        private EnemyController SpawnEnemy(Transform spot, string name, bool roaming, bool brigand = false, EnemyStrain strain = EnemyStrain.Plain)
        {
            EnemyController sort = PrefabOf(strain);
            EnemyController prefab = sort != null ? sort : brigand && brigandPrefab != null ? brigandPrefab : enemyPrefab;
            EnemyController enemy = Instantiate(prefab, spot.position, spot.rotation, _root);
            Track(enemy);
            enemy.name = name;
            enemy.Roaming = roaming;
            if (brigand && relic != null)
            {
                LootContainer body = enemy.GetComponentInChildren<LootContainer>(true);
                if (body != null)
                {
                    body.BonusItem = relic;
                    body.BonusChance = DungeonPopulation.RelicChance(dangerLevel, chest: false);
                }
            }

            AnnounceSpawn(enemy, brigand, roaming);

            return enemy;
        }

        private void PlaceLooseItems(RoomTemplate room, Random random)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.LooseItem);
            int first = 0;
            if (room.Category == RoomCategory.Start && starterItem != null && spots.Count > 0)
            {
                SpawnItem(new ItemStack(starterItem), spots[0].transform);
                first = 1;
            }

            float chance = DungeonPopulation.LooseItemChance(room.Category);
            for (int i = first; i < spots.Count; i++)
            {
                if (looseLoot == null || random.NextDouble() >= chance)
                {
                    continue;
                }

                List<ItemStack> rolled = looseLoot.Roll(() => (float)random.NextDouble() * 0.99999f, danger: dangerLevel);
                if (rolled.Count > 0)
                {
                    SpawnItem(rolled[0], spots[i].transform);
                }
            }
        }

        private void SpawnItem(ItemStack stack, Transform spot)
        {
            WorldItem item = WorldItem.Create(stack, spot.position + Vector3.up * 0.2f, spot.rotation, itemMaterial);
            item.transform.SetParent(_root, true);
        }

        private void PlacePlayer(RoomTemplate startRoom)
        {
            List<RoomMarker> starts = startRoom.Markers(MarkerKind.PlayerStart);
            Transform spot = starts.Count > 0 ? starts[0].transform : startRoom.transform;
            StartPosition = spot.position;

            // Every player starts here, side by side: in co-op each game places its own player by their seat.
            int index = StartSeat();
            foreach (PlayerPresence player in Players.List)
            {
                if (player.IsLocal && player.TryGetComponent(out PlayerMotor motor))
                {
                    motor.Teleport(spot.position + spot.right * (1.2f * index) + Vector3.up * 0.05f, spot.rotation);
                    index++;
                }
            }
        }

        // Generating also works outside play mode, for the tests.
        private static void Discard(GameObject target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private static int NewSeed() => UnityEngine.Random.Range(1, 1000000);

        private void ShowNotice(string text)
        {
            _notice = text;
            _noticeTime = Time.time + 5f;
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // The corners (0.6.3): the objective tracker top left, the depth plaque top right (the score sits under it),
        // and the extraction countdown and notices on plates in the middle. The testing keys show in development builds.
        private GUIStyle _plaqueTitle;
        private GUIStyle _plaqueLine;
        private GUIStyle _centre;
        private float _styledFor;

        /// <summary>How many of a quest's items the player carries (for the tracker; the hub also counts the stash).</summary>
        private int QuestOwned(SavedQuest quest)
        {
            ItemDefinition item = catalogue != null ? catalogue.Find(quest.target) : null;
            return item != null && _inventory != null ? _inventory.CountCarried(item) : 0;
        }

        private void OnGUI()
        {
            if (Deepfall.Core.GameClock.IsPaused)
            {
                return;
            }

            float unit = UiTheme.Unit;
            if (_plaqueTitle == null || !Mathf.Approximately(unit, _styledFor))
            {
                _styledFor = unit;
                _plaqueTitle = UiTheme.Variant(UiTheme.Heading, 23, UiTheme.Parchment, TextAnchor.MiddleCenter);
                _plaqueLine = UiTheme.Variant(UiTheme.Small, 16, UiTheme.Hex(0xd8cfc0), TextAnchor.MiddleCenter);
                _centre = UiTheme.Variant(UiTheme.Heading, 24, UiTheme.Parchment, TextAnchor.MiddleCenter);
            }

            float m = UiTheme.SafeMargin;
            bool atMax = dangerLevel >= DangerCeiling;
            if (!InventoryScreen.AnyOpen)
            {
                List<string> quests = ObjectiveTracker.QuestLines(_save, QuestOwned);
                float trackerBottom = ObjectiveTracker.Draw(
                    ObjectiveTracker.DungeonGoals(IsExtracting, IsExtracting ? _extraction.Remaining : 0f, BossAlive, IsBossFloor, HasStairs, dangerLevel >= DungeonPopulation.MaxDanger), quests);

                Color full = GUI.color;
                if (Event.current.type == EventType.Repaint)
                {
                    StepCorner();
                }

                UiTheme.Strength(CornerLevel);
                float w = UiTheme.U(300f);
                var plaque = new Rect(Screen.width - m - w, m, w, UiTheme.U(110f));
                UiTheme.Plate(plaque);
                GUI.Label(new Rect(plaque.x, plaque.y + UiTheme.U(8f), w, UiTheme.U(34f)), Descent.FloorLabel(_floor, _maxFloors), _plaqueTitle);
                UiTheme.Divider(new Rect(plaque.x + w * 0.25f, plaque.y + UiTheme.U(44f), w * 0.5f, UiTheme.U(6f)));
                string rise = atMax ? "as high as it goes here" : $"up to {DangerCeiling} here";
                GUI.Label(new Rect(plaque.x, plaque.y + UiTheme.U(52f), w, UiTheme.U(24f)), $"Danger {dangerLevel}  •  {rise}", _plaqueLine);
                GUI.Label(new Rect(plaque.x, plaque.y + UiTheme.U(76f), w, UiTheme.U(24f)), FortuneLine, _plaqueLine);
                GUI.color = full;

                if (Debug.isDebugBuild)
                {
                    GUI.Label(new Rect(m, trackerBottom + UiTheme.U(8f), UiTheme.U(560f), UiTheme.U(70f)),
                        $"Seed {Seed}   {_faction}\nF5 new dungeon   F6 / F7 danger   F8 raise danger now   F9 descend\nShift + F5 boss floor   Shift + F6 next faction", UiTheme.Small);
                }
            }

            if (IsExtracting)
            {
                CentrePlate(Screen.height * 0.34f, $"Extracting...  {_extraction.Remaining:0.0}", new Color(0.62f, 0.92f, 0.66f));
            }

            if (Deepfall.UI.InventoryScreen.AnyOpen || TryGetComponent(out Deepfall.UI.BlessingPanel choosing) && choosing.IsOpen)
            {
                // It waits until the inventory is shut, not to lie across it (0.17.6).
                _noticeTime += Event.current.type == EventType.Repaint && Time.time < _noticeTime ? Time.deltaTime : 0f;
            }
            else if (!string.IsNullOrEmpty(_notice) && Time.time < _noticeTime)
            {
                CentrePlate(Screen.height * 0.27f, _notice, UiTheme.Parchment);
            }
        }

        /// <summary>How strongly the top-right corner (floor, danger and score) shows (0.6.13).</summary>
        public float CornerLevel => _corner.Level;

        private const float CornerRest = 0.75f;
        private UiFade _corner;
        private (int floor, int danger, int score) _cornerShown = (-1, -1, -1);

        /// <summary>Faint, until the floor, the danger or the score changes.</summary>
        private void StepCorner()
        {
            var now = (_floor, dangerLevel, Score);
            if (now != _cornerShown)
            {
                _cornerShown = now;
                _corner.Wake(5f);
            }

            _corner.Step(false, CornerRest, Time.unscaledDeltaTime);
        }

        private void CentrePlate(float y, string text, Color colour)
        {
            _centre.normal.textColor = colour;
            float width = Mathf.Min(Screen.width - UiTheme.SafeMargin * 2f, _centre.CalcSize(new GUIContent(text)).x + UiTheme.U(60f));
            var rect = new Rect((Screen.width - width) / 2f, y, width, UiTheme.U(50f));
            UiTheme.Plate(rect);
            UiTheme.Shadowed(rect, text, _centre);
        }
    }
}
