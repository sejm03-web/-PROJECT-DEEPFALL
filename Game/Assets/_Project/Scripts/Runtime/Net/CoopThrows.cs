using System.Collections.Generic;
using System.IO;
using Deepfall.Combat;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Throws on a co-op floor (0.7.2). Whoever throws tells the others, and each game flies its own copy from the
    /// same place at the same speed. A copy shows, sounds and distracts, but a blow from it is only counted by the
    /// thrower's game. Fire is counted once for each victim: enemies by the host, each player by their own game, and
    /// doors by whoever lit it.
    /// Smoke, grenades and holy water burst where the thrower's game says (0.7.3); see <see cref="FlaskBurst"/>. A bell rung by a gunshot is passed on too, so the host's Abbot hears it.
    /// </summary>
    public sealed class CoopThrows : MonoBehaviour
    {
        private const byte Flight = 0;
        private const byte Fire = 1;
        private const byte Bell = 2;
        private const byte Burst = 3;

        private readonly Dictionary<string, ThrowableDefinition> _kinds = new Dictionary<string, ThrowableDefinition>();
        private Material _material;

        /// <summary>How many throws and fires of other players have been shown here.</summary>
        public int Seen { get; private set; }

        /// <summary>How many of their smoke bombs, grenades and flasks of holy water have burst here.</summary>
        public int Bursts { get; private set; }

        public Vector3 LastBurst { get; private set; }

        public static CoopThrows Share(DungeonRunner runner, ItemCatalogue catalogue, Material material)
        {
            CoopThrows throws = runner.gameObject.AddComponent<CoopThrows>();
            throws._material = material;
            foreach (ThrowableDefinition kind in Kinds(catalogue))
            {
                throws._kinds[kind.name] = kind;
            }

            return throws;
        }

        /// <summary>Everything that can be thrown, or that a weapon sets alight.</summary>
        public static IEnumerable<ThrowableDefinition> Kinds(ItemCatalogue catalogue)
        {
            if (catalogue == null)
            {
                yield break;
            }

            foreach (ItemDefinition item in catalogue.Items)
            {
                if (item == null)
                {
                    continue;
                }

                if (item.throwable != null)
                {
                    yield return item.throwable;
                }

                if (item.weapon != null && item.weapon.heavyFire != null)
                {
                    yield return item.weapon.heavyFire;
                }
            }
        }

        private void OnEnable()
        {
            CoopHooks.Thrown += OnThrown;
            CoopHooks.FlaskBurst += OnFlaskBurst;
            CoopHooks.FireLit += OnFireLit;
            CoopHooks.BellRung += OnBellRung;
            CoopLink.On(CoopMessage.Throw, OnThrow);
        }

        private void OnDisable()
        {
            CoopHooks.Thrown -= OnThrown;
            CoopHooks.FlaskBurst -= OnFlaskBurst;
            CoopHooks.FireLit -= OnFireLit;
            CoopHooks.BellRung -= OnBellRung;
            CoopLink.Off(CoopMessage.Throw, OnThrow);
        }

        public void Release() => Destroy(this);

        private void OnThrown(ThrowableDefinition kind, Vector3 start, Vector3 velocity) => Send(Flight, kind.name, start, velocity, kind.Power);

        private void OnFireLit(ThrowableDefinition kind, Vector3 ground) => Send(Fire, kind.name, ground, Vector3.zero, kind.Power);

        private void OnFlaskBurst(ThrowableDefinition kind, Vector3 point) => Send(Burst, kind.name, point, Vector3.zero, kind.Power);

        private void OnBellRung(Vector3 position) => Send(Bell, string.Empty, position, Vector3.zero);

        private static void Send(byte what, string kind, Vector3 at, Vector3 velocity, float power = 1f)
        {
            if (CoopSession.Active)
            {
                CoopLink.Send(CoopMessage.Throw, Pack(CoopLink.LocalId, what, kind, at, velocity, power));
            }
        }

        public static byte[] Pack(ulong thrower, byte what, string kind, Vector3 at, Vector3 velocity, float power = 1f) => CoopCodec.Write(writer =>
        {
            writer.Write(thrower);
            writer.Write(what);
            writer.Write(kind);
            writer.WriteVector(at);
            writer.WriteVector(velocity);
            writer.Write(power);
        });

        private void OnThrow(ulong sender, byte[] data)
        {
            if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Throw, data, except: sender);
            }

            using BinaryReader reader = CoopCodec.Read(data);
            ulong thrower = reader.ReadUInt64();
            byte what = reader.ReadByte();
            string name = reader.ReadString();
            Vector3 at = reader.ReadVector();
            Vector3 velocity = reader.ReadVector();
            float power = reader.ReadSingle();
            if (what == Bell)
            {
                foreach (GreatBell bell in FindObjectsByType<GreatBell>(FindObjectsInactive.Exclude))
                {
                    if ((bell.transform.position - at).sqrMagnitude < 1f)
                    {
                        bell.Strike();
                    }
                }

                return;
            }

            if (!_kinds.TryGetValue(name, out ThrowableDefinition kind))
            {
                Debug.LogWarning($"DEEPFALL: another player threw something unknown here: {name}.");
                return;
            }

            // As hard as whoever threw it has trained to, since the host counts the burns their fire gives enemies.
            kind = kind.With(power);
            Seen++;
            if (what == Fire)
            {
                FirePatch.Create(kind, at, _material, copy: true);
                return;
            }

            CoopAvatar avatar = CoopAvatar.Of(thrower);
            if (what == Burst)
            {
                Bursts++;
                LastBurst = at;
                FlaskBurst.At(kind, avatar != null ? avatar.gameObject : null, at, _material, copy: true);
                return;
            }

            Collider[] ignore = avatar != null ? avatar.GetComponentsInChildren<Collider>() : new Collider[0];
            if (kind.kind == ThrowableKind.Firebomb)
            {
                LeavesHand.From(Firebomb.Throw(kind, at, velocity, ignore, _material, copy: true), avatar != null ? avatar.gameObject : null);
            }
            else if (kind.Bursts)
            {
                LeavesHand.From(ThrownFlask.Throw(kind, avatar != null ? avatar.gameObject : null, at, velocity, ignore, _material, copy: true), avatar != null ? avatar.gameObject : null);
            }
            else
            {
                ThrownWeapon.Throw(kind, avatar != null ? avatar.gameObject : null, at, velocity, ignore, _material, copy: true);
            }
        }
    }
}
