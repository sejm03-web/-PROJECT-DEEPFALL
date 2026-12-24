using System.Collections.Generic;
using System.IO;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// One floor of the dungeon shared in co-op (5.2). Every player's game builds the floor from the same seed, so
    /// its doors, walls, ambush rooms and enemies come out the same, and are numbered in the order they were made.
    /// The host's game runs the enemies and sends what each is doing many times a second; on everyone else's they
    /// only follow. Doors and walls are passed on by whoever changes them; ambushes and rising danger by the host;
    /// and an enemy's blow on another player is passed to that player's game to land.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopWorld : MonoBehaviour
    {
        /// <summary>How often the host sends where the enemies are.</summary>
        public const float SendInterval = 1f / 30f;

        /// <summary>An enemy that has done nothing new for a few updates is only sent this often, in updates (0.15.5).</summary>
        private const int RestingEvery = 6;

        /// <summary>Seconds a dead enemy is still sent, so everyone sees it die.</summary>
        private const float DeadSendTime = 2f;

        private static CoopWorld _current;

        private readonly List<EnemyController> _enemies = new List<EnemyController>();

        /// <summary>Every enemy on the shared floor, those that came later included.</summary>
        public IReadOnlyList<EnemyController> Enemies => _enemies;
        private readonly Dictionary<EnemyController, ushort> _ids = new Dictionary<EnemyController, ushort>();
        private readonly Dictionary<EnemyController, float> _deadSince = new Dictionary<EnemyController, float>();
        private readonly List<EnemySnapshot> _snapshots = new List<EnemySnapshot>();
        private Door[] _doors = new Door[0];
        private BreakableWall[] _walls = new BreakableWall[0];
        private AmbushRoom[] _ambushes = new AmbushRoom[0];
        private ISharedFloor _runner;
        private bool _host;
        private float _sendTimer;
        private bool _heardEnemies;

        /// <summary>The floor being shared now, or null when not in co-op.</summary>
        public static CoopWorld Current => _current;

        public bool IsHost => _host;

        /// <summary>
        /// Shares a floor that has just been built. <paramref name="enemies"/> are its enemies in the order they
        /// were made, the same on every player's game.
        /// </summary>
        public static CoopWorld Share(ISharedFloor runner, Transform root, IReadOnlyList<EnemyController> enemies)
        {
            if (_current != null)
            {
                Destroy(_current);
            }

            CoopWorld world = runner.gameObject.AddComponent<CoopWorld>();
            world.Begin(runner, root, enemies);
            return world;
        }

        private void Begin(ISharedFloor runner, Transform root, IReadOnlyList<EnemyController> enemies)
        {
            _current = this;
            _runner = runner;
            _host = CoopSession.IsHost;
            foreach (EnemyController enemy in enemies)
            {
                Add(enemy);
            }

            _doors = root.GetComponentsInChildren<Door>(true);
            _walls = root.GetComponentsInChildren<BreakableWall>(true);
            _ambushes = root.GetComponentsInChildren<AmbushRoom>(true);
            for (int i = 0; i < _ambushes.Length; i++)
            {
                int index = i;
                if (_host)
                {
                    _ambushes[i].Changed += sprung => SendAmbush(index, sprung);
                }
                else
                {
                    _ambushes[i].Follower = true;
                }
            }

            if (!_host)
            {
                foreach (EnemyController enemy in _enemies)
                {
                    if (enemy != null)
                    {
                        enemy.BecomePuppet();
                    }
                }
            }

            Debug.Log($"DEEPFALL: co-op floor shared as {(_host ? "host" : "follower")}: {_enemies.Count} enemies, {_doors.Length} doors, {_walls.Length} walls, {_ambushes.Length} ambush rooms, roster {Roster()}.");
        }

        /// <summary>A number made from the kinds of enemy in order: the same on every player's game if the floors match.</summary>
        private int Roster()
        {
            int sum = 17;
            foreach (EnemyController enemy in _enemies)
            {
                string kind = enemy != null && enemy.Definition != null ? enemy.Definition.name : "-";
                foreach (char c in kind)
                {
                    sum = unchecked(sum * 31 + c);
                }
            }

            return sum;
        }

        private ushort Add(EnemyController enemy)
        {
            var id = (ushort)_enemies.Count;
            _enemies.Add(enemy);
            if (enemy != null)
            {
                _ids[enemy] = id;
            }

            return id;
        }

        public bool TryGetId(EnemyController enemy, out ushort id) => _ids.TryGetValue(enemy, out id);

        private EnemyController Enemy(ushort id) => id < _enemies.Count ? _enemies[id] : null;

        /// <summary>The enemy with this id on this floor, if there is one.</summary>
        public EnemyController EnemyById(ushort id) => Enemy(id);

        private void OnEnable()
        {
            CoopHooks.DoorChanged += OnDoorChanged;
            CoopHooks.WallBroken += OnWallBroken;
            CoopHooks.EnemyShot += OnEnemyShot;
            CoopHooks.IncenseThrown += OnIncenseThrown;
            CoopHooks.PlayerStruck += OnPlayerStruck;
            CoopLink.On(CoopMessage.Strike, OnStrike);
            CoopLink.On(CoopMessage.Enemies, OnEnemies);
            CoopLink.On(CoopMessage.Spawn, OnSpawn);
            CoopLink.On(CoopMessage.Hit, OnHit);
            CoopLink.On(CoopMessage.Door, OnDoor);
            CoopLink.On(CoopMessage.Wall, OnWall);
            CoopLink.On(CoopMessage.Ambush, OnAmbush);
            CoopLink.On(CoopMessage.Effect, OnEffect);
            CoopLink.On(CoopMessage.Danger, OnDanger);
            CoopLink.On(CoopMessage.Hurt, OnHurt);
            CoopLink.On(CoopMessage.Mimic, OnMimic);
            CoopHooks.MimicTouched += OnMimicTouched;
            DamageEvents.AnyHit += OnAnyHit;
        }

        private void OnDisable()
        {
            CoopHooks.DoorChanged -= OnDoorChanged;
            CoopHooks.WallBroken -= OnWallBroken;
            CoopHooks.EnemyShot -= OnEnemyShot;
            CoopHooks.IncenseThrown -= OnIncenseThrown;
            CoopHooks.PlayerStruck -= OnPlayerStruck;
            CoopLink.Off(CoopMessage.Strike, OnStrike);
            CoopLink.Off(CoopMessage.Enemies, OnEnemies);
            CoopLink.Off(CoopMessage.Spawn, OnSpawn);
            CoopLink.Off(CoopMessage.Hit, OnHit);
            CoopLink.Off(CoopMessage.Door, OnDoor);
            CoopLink.Off(CoopMessage.Wall, OnWall);
            CoopLink.Off(CoopMessage.Ambush, OnAmbush);
            CoopLink.Off(CoopMessage.Effect, OnEffect);
            CoopLink.Off(CoopMessage.Danger, OnDanger);
            CoopLink.Off(CoopMessage.Hurt, OnHurt);
            CoopLink.Off(CoopMessage.Mimic, OnMimic);
            CoopHooks.MimicTouched -= OnMimicTouched;
            DamageEvents.AnyHit -= OnAnyHit;
            if (_current == this)
            {
                _current = null;
            }
        }

        /// <summary>
        /// Stops sharing the floor (the group has gone, or the session ended): every enemy here thinks for itself
        /// again, and ambushes spring on their own.
        /// </summary>
        public void Release()
        {
            foreach (EnemyController enemy in _enemies)
            {
                if (enemy != null)
                {
                    enemy.StopBeingPuppet();
                }
            }

            foreach (AmbushRoom ambush in _ambushes)
            {
                if (ambush != null)
                {
                    ambush.Follower = false;
                }
            }

            Destroy(this);
        }

        // ------------------------------------------------------------ Enemies

        private void Update()
        {
            if (!_host || !CoopSession.Active)
            {
                return;
            }

            _sendTimer -= Time.unscaledDeltaTime;
            if (_sendTimer > 0f)
            {
                return;
            }

            // Kept to its rhythm: starting afresh from each late frame sent fewer than meant.
            _sendTimer = Mathf.Max(_sendTimer + SendInterval, 0f);
            _round++;
            _snapshots.Clear();
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyController enemy = _enemies[i];
                if (enemy == null)
                {
                    continue;
                }

                if (enemy.State == EnemyState.Dead)
                {
                    if (!_deadSince.TryGetValue(enemy, out float since))
                    {
                        _deadSince[enemy] = Time.time;
                    }
                    else if (Time.time - since > DeadSendTime)
                    {
                        continue;
                    }
                }

                EnemySnapshot now = enemy.TakeSnapshot((ushort)i);
                _resting.TryGetValue(i, out (EnemySnapshot last, int same) before);
                int same = Same(before.last, now) ? before.same + 1 : 0;
                _resting[i] = (now, same);
                if (same < RestingEvery || (_round + i) % RestingEvery == 0)
                {
                    _snapshots.Add(now);
                }
            }

            var sent = (ushort)((long)(Time.unscaledTimeAsDouble * 1000.0) & 0xFFFF);
            for (int start = 0; start < _snapshots.Count; start += CoopCodec.EnemiesPerPacket)
            {
                int count = Mathf.Min(CoopCodec.EnemiesPerPacket, _snapshots.Count - start);
                CoopLink.Send(CoopMessage.Enemies, CoopCodec.WriteEnemies(_snapshots, start, count, sent), reliable: false);
            }
        }

        private readonly Dictionary<int, (EnemySnapshot last, int same)> _resting = new Dictionary<int, (EnemySnapshot last, int same)>();
        private int _round;

        /// <summary>True if nothing worth sending has changed.</summary>
        public static bool Same(in EnemySnapshot a, in EnemySnapshot b) =>
            a.Position == b.Position && Mathf.Abs(Mathf.DeltaAngle(a.Yaw, b.Yaw)) < 0.05f && a.State == b.State && a.Attack == b.Attack &&
            a.Phase == b.Phase && Mathf.Approximately(a.Progress, b.Progress) && Mathf.Approximately(a.Health, b.Health) && a.Flags == b.Flags;

        private void OnEnemies(ulong sender, byte[] data)
        {
            if (_host)
            {
                return;
            }

            List<EnemySnapshot> snapshots = CoopCodec.ReadEnemies(data);
            if (!_heardEnemies)
            {
                _heardEnemies = true;
                Debug.Log($"DEEPFALL: co-op first enemy update from the host ({snapshots.Count} enemies).");
            }

            foreach (EnemySnapshot snapshot in snapshots)
            {
                EnemyController enemy = Enemy(snapshot.Id);
                if (enemy != null)
                {
                    enemy.ApplySnapshot(snapshot);
                }
            }
        }

        /// <summary>The host made an enemy after the floor was built (reinforcements, the Abbot's risen dead).</summary>
        public void Spawned(EnemyController enemy, byte kind, bool roaming)
        {
            ushort id = Add(enemy);
            if (!_host)
            {
                return;
            }

            Transform t = enemy.transform;
            CoopLink.Send(CoopMessage.Spawn, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.Write(kind);
                writer.WriteVector(t.position);
                writer.Write(t.eulerAngles.y);
                writer.Write(roaming);
                writer.Write(enemy.name);
            }));
        }

        private void OnSpawn(ulong sender, byte[] data)
        {
            if (_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            ushort id = reader.ReadUInt16();
            byte kind = reader.ReadByte();
            Vector3 position = reader.ReadVector();
            float yaw = reader.ReadSingle();
            bool roaming = reader.ReadBoolean();
            string name = reader.ReadString();
            EnemyController enemy = _runner.SpawnAsHostDid(kind, position, yaw, roaming, name);
            while (_enemies.Count < id)
            {
                _enemies.Add(null);
            }

            if (_enemies.Count == id)
            {
                Add(enemy);
            }
            else
            {
                _enemies[id] = enemy;
                if (enemy != null)
                {
                    _ids[enemy] = id;
                }
            }

            if (enemy != null)
            {
                enemy.BecomePuppet();
            }
        }

        // ------------------------------------------------------------ Blows on other players

        /// <summary>From the host: an enemy struck another player's figure; tell that player's game.</summary>
        public void SendHit(ulong player, ushort enemy, in DamageInfo info)
        {
            DamageInfo hit = info;
            CoopLink.SendTo(player, CoopMessage.Hit, CoopCodec.Write(writer =>
            {
                writer.Write(enemy);
                writer.Write(hit.Amount);
                writer.Write(hit.Impact);
                writer.WriteVector(hit.Direction);
                writer.WriteVector(hit.Point);
                writer.Write(hit.BleedChance);
                writer.Write(hit.Unblockable);
                writer.Write(hit.GuardDrain);
            }));
        }

        /// <summary>Blows the host counted that did not reach this player on their own screen, for testing.</summary>
        public int BlowsDodged { get; private set; }

        private void OnHit(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            EnemyController enemy = Enemy(reader.ReadUInt16());
            float amount = reader.ReadSingle();
            float impact = reader.ReadSingle();
            Vector3 direction = reader.ReadVector();
            Vector3 point = reader.ReadVector();
            float bleed = reader.ReadSingle();
            bool unblockable = reader.ReadBoolean();
            float drain = reader.ReadSingle();
            PlayerPresence local = Players.Local;
            if (local == null || local.Health == null || local.Health.IsDead)
            {
                return;
            }

            // The host struck where it last saw this player. If the blow doesn't reach them here, they dodged it (0.15.5).
            if (enemy != null && !enemy.BlowReaches(local, point, unblockable))
            {
                BlowsDodged++;
                Debug.Log($"DEEPFALL: a blow from {enemy.name} missed here.");
                return;
            }

            // Lands as if struck here: blocking, bleeding and who did it all work as usual.
            GameObject source = enemy != null ? enemy.gameObject : null;
            local.Health.ApplyDamage(new DamageInfo(amount, source, direction, point, impact)
            {
                BleedChance = bleed,
                Unblockable = unblockable,
                GuardDrain = drain,
            });
        }

        // ------------------------------------------------------------ The Mimic (0.9.1)

        private static byte[] PackBite(ushort id, ulong victim) => CoopCodec.Write(writer =>
        {
            writer.Write(id);
            writer.Write(victim);
        });

        private void OnMimicTouched(Mimic mimic)
        {
            if (!TryGetId(mimic.Controller, out ushort id))
            {
                return;
            }

            if (_host)
            {
                DecideBite(id, CoopLink.LocalId);
            }
            else
            {
                CoopLink.Send(CoopMessage.Mimic, PackBite(id, CoopLink.LocalId));
            }
        }

        private void OnMimic(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            ushort id = reader.ReadUInt16();
            ulong victim = reader.ReadUInt64();
            if (_host)
            {
                DecideBite(id, sender);
            }
            else
            {
                ShowBite(id, victim);
            }
        }

        /// <summary>The first to open it is bitten. Anyone a moment later finds it awake.</summary>
        private void DecideBite(ushort id, ulong victim)
        {
            EnemyController enemy = Enemy(id);
            if (enemy == null || !enemy.TryGetComponent(out Mimic mimic) || !mimic.Disguised)
            {
                return;
            }

            mimic.Wake();
            CoopLink.Send(CoopMessage.Mimic, PackBite(id, victim));
            ShowBite(id, victim);
        }

        private void ShowBite(ushort id, ulong victim)
        {
            EnemyController enemy = Enemy(id);
            if (enemy != null && enemy.TryGetComponent(out Mimic mimic))
            {
                mimic.Snap();
                if (victim == CoopLink.LocalId)
                {
                    mimic.Seize(Players.Local);
                }
            }
        }

        // ------------------------------------------------------------ Damage numbers for everyone (0.5.7)

        /// <summary>On the host: an enemy was hurt; every other player sees the number, apart from the striker, who saw it at once.</summary>
        private void OnAnyHit(Health target, in DamageInfo incoming, in DamageInfo applied)
        {
            if (!_host || target == null || applied.Amount <= 0f)
            {
                return;
            }

            EnemyController enemy = target.GetComponent<EnemyController>();
            if (enemy == null || !TryGetId(enemy, out ushort id))
            {
                return;
            }

            ulong striker = ulong.MaxValue;
            if (incoming.Source != null)
            {
                CoopAvatar figure = incoming.Source.GetComponentInParent<CoopAvatar>();
                if (figure != null)
                {
                    striker = figure.OwnerClientId;
                }
            }

            Vector3 at = incoming.Point != Vector3.zero ? incoming.Point : target.transform.position + Vector3.up * 1.6f;
            float before = incoming.Amount;
            float after = applied.Amount;
            Vector3 way = incoming.Direction;
            float impact = incoming.Impact;
            Vector3 swing = incoming.Swing;
            float edge = incoming.BleedChance;
            bool shot = incoming.Unblockable;
            bool blocked = applied.Blocked;
            CoopLink.Send(CoopMessage.Hurt, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.WriteVector(at);
                writer.Write(before);
                writer.Write(after);
                writer.WriteVector(way);
                writer.Write(impact);
                writer.Write(blocked);
                writer.WriteVector(swing);
                writer.Write(edge);
                writer.Write(shot);
            }), reliable: false, except: striker);
        }

        private void OnHurt(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            EnemyController enemy = Enemy(reader.ReadUInt16());
            Vector3 at = reader.ReadVector();
            float before = reader.ReadSingle();
            float after = reader.ReadSingle();
            Vector3 way = reader.ReadVector();
            float impact = reader.ReadSingle();
            bool blocked = reader.ReadBoolean();
            Vector3 swing = reader.ReadVector();
            float edge = reader.ReadSingle();
            bool shot = reader.ReadBoolean();
            if (enemy != null)
            {
                enemy.FeelShared(new DamageInfo(after, null, way, at, impact) { Blocked = blocked, Swing = swing, BleedChance = edge, Unblockable = shot });
                Deepfall.UI.HitFeedback.ShowCounted(at, before, after);
            }
        }

        // ------------------------------------------------------------ Every player's blows (5.3)

        private void OnPlayerStruck(EnemyController enemy, DamageInfo info, bool heavy, bool open)
        {
            if (_host || !TryGetId(enemy, out ushort id))
            {
                return;
            }

            CoopLink.Send(CoopMessage.Strike, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.Write(info.Amount);
                writer.Write(info.Impact);
                writer.WriteVector(info.Direction);
                writer.WriteVector(info.Point);
                writer.Write(info.ArmourPiercing);
                writer.Write(info.BleedChance);
                writer.Write(info.Unblockable);
                writer.Write(heavy);
                writer.Write(open);
                writer.WriteVector(info.Swing);
            }));
        }

        /// <summary>On the host: another player struck an enemy; it lands on the real one, as if they stood here.</summary>
        private void OnStrike(ulong sender, byte[] data)
        {
            if (!_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            EnemyController enemy = Enemy(reader.ReadUInt16());
            float amount = reader.ReadSingle();
            float impact = reader.ReadSingle();
            Vector3 direction = reader.ReadVector();
            Vector3 point = reader.ReadVector();
            bool piercing = reader.ReadBoolean();
            float bleed = reader.ReadSingle();
            bool unblockable = reader.ReadBoolean();
            bool heavy = reader.ReadBoolean();
            bool open = reader.ReadBoolean();
            Vector3 swing = reader.ReadVector();
            CoopAvatar striker = CoopAvatar.Of(sender);
            if (enemy == null || striker == null)
            {
                return;
            }

            // The striker's figure is the source, so the enemy turns on them and the kill is theirs.
            enemy.TakeStrikeFromOther(new DamageInfo(amount, striker.gameObject, direction, point, impact)
            {
                ArmourPiercing = piercing,
                BleedChance = bleed,
                Unblockable = unblockable,
                Swing = swing,
            }, heavy, open);
        }

        // ------------------------------------------------------------ Doors, walls and ambushes

        private bool _matching;

        private void OnDoorChanged(Door door)
        {
            if (_matching)
            {
                return;
            }

            int index = System.Array.IndexOf(_doors, door);
            if (index >= 0)
            {
                CoopLink.Send(CoopMessage.Door, WriteDoor(index, door));
            }
        }

        private static byte[] WriteDoor(int index, Door door) => CoopCodec.Write(writer =>
        {
            writer.Write((ushort)index);
            writer.Write(door.IsOpen);
            writer.Write(door.TargetAngle);
            writer.Write(door.Damage);
            writer.Write(door.IsBroken);
        });

        private void OnDoor(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int index = reader.ReadUInt16();
            bool open = reader.ReadBoolean();
            float angle = reader.ReadSingle();
            float damage = reader.ReadSingle();
            bool broken = reader.ReadBoolean();
            if (index >= _doors.Length || _doors[index] == null)
            {
                return;
            }

            _matching = true;
            _doors[index].MatchOthers(open, angle, damage, broken);
            _matching = false;

            // The host passes a player's change on to everyone else.
            if (_host)
            {
                CoopLink.Send(CoopMessage.Door, data, except: sender);
            }
        }

        private void OnWallBroken(BreakableWall wall)
        {
            int index = System.Array.IndexOf(_walls, wall);
            if (index >= 0)
            {
                CoopLink.Send(CoopMessage.Wall, CoopCodec.Write(writer => writer.Write((ushort)index)));
            }
        }

        private void OnWall(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int index = reader.ReadUInt16();
            if (index < _walls.Length && _walls[index] != null)
            {
                _walls[index].BreakAsOthersDid();
            }

            if (_host)
            {
                CoopLink.Send(CoopMessage.Wall, data, except: sender);
            }
        }

        private static void SendAmbush(int index, bool sprung)
        {
            CoopLink.Send(CoopMessage.Ambush, CoopCodec.Write(writer =>
            {
                writer.Write((ushort)index);
                writer.Write(sprung);
            }));
        }

        private void OnAmbush(ulong sender, byte[] data)
        {
            if (_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            int index = reader.ReadUInt16();
            bool sprung = reader.ReadBoolean();
            if (index < _ambushes.Length && _ambushes[index] != null)
            {
                _ambushes[index].MatchHost(sprung);
            }
        }

        // ------------------------------------------------------------ Danger and what enemies do

        /// <summary>From the host: the danger rose.</summary>
        public void SendDanger(int level, bool shrine, string by)
        {
            if (_host)
            {
                CoopLink.Send(CoopMessage.Danger, CoopCodec.Write(writer =>
                {
                    writer.Write(level);
                    writer.Write(shrine);
                    writer.Write(by);
                }));
            }
        }

        private void OnDanger(ulong sender, byte[] data)
        {
            if (_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            int level = reader.ReadInt32();
            bool shrine = reader.ReadBoolean();
            string by = reader.ReadString();
            _runner.FollowDanger(level, shrine ? by : null);
        }

        private void OnEnemyShot(EnemyController enemy, Vector3 origin, Vector3 end, bool struck, Vector3 point, Vector3 normal)
        {
            if (!_host || !TryGetId(enemy, out ushort id))
            {
                return;
            }

            CoopLink.Send(CoopMessage.Effect, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.Write((byte)EnemyEffect.Shot);
                writer.WriteVector(origin);
                writer.WriteVector(end);
                writer.Write(struck);
                writer.WriteVector(point);
                writer.WriteVector(normal);
            }));
        }

        private void OnIncenseThrown(AbbotBoss boss, Vector3 origin, Vector3 velocity)
        {
            if (!_host || !boss.TryGetComponent(out EnemyController enemy) || !TryGetId(enemy, out ushort id))
            {
                return;
            }

            CoopLink.Send(CoopMessage.Effect, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.Write((byte)EnemyEffect.Incense);
                writer.WriteVector(origin);
                writer.WriteVector(velocity);
            }));
        }

        private void OnEffect(ulong sender, byte[] data)
        {
            if (_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            EnemyController enemy = Enemy(reader.ReadUInt16());
            var effect = (EnemyEffect)reader.ReadByte();
            if (enemy == null)
            {
                return;
            }

            if (effect == EnemyEffect.Shot)
            {
                Vector3 origin = reader.ReadVector();
                Vector3 end = reader.ReadVector();
                bool struck = reader.ReadBoolean();
                Vector3 point = reader.ReadVector();
                Vector3 normal = reader.ReadVector();
                enemy.PlayShot(origin, end, struck, point, normal);
            }
            else if (effect == EnemyEffect.Incense && enemy.TryGetComponent(out AbbotBoss boss))
            {
                Vector3 origin = reader.ReadVector();
                Vector3 velocity = reader.ReadVector();
                boss.ThrowAsHostDid(origin, velocity);
            }
        }
    }
}
