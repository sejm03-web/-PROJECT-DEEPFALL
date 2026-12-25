using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.Hub;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>Everything about a hub that others see: its areas, who is home, portals, trophies and the weapon rack.</summary>
    public sealed class HideoutState
    {
        public int[] Areas;
        public int[] Found;
        public int[] Portals;
        public int[] Trophies;
        public int[] Decor;
        public int[] Gate = new int[1];
        public List<SavedItem> Rack;

        public static HideoutState Of(SaveData save) => new HideoutState
        {
            Areas = save.areas, Found = save.areaFound, Portals = save.portals, Trophies = TrophyRules.Grades(save), Decor = save.decor, Gate = new[] { save.gateOpen }, Rack = save.weaponRack,
        };

        public byte[] Pack()
        {
            using var memory = new MemoryStream();
            using (var writer = new BinaryWriter(memory))
            {
                foreach (int[] part in new[] { Areas, Found, Portals, Trophies, Decor, Gate })
                {
                    writer.Write((byte)part.Length);
                    writer.Write(part.Select(value => (byte)Mathf.Clamp(value, 0, 255)).ToArray());
                }

                writer.WriteItems(Rack);
            }

            return memory.ToArray();
        }

        /// <summary>Reads a message, bringing everything into range; null if it isn't one.</summary>
        public static HideoutState Unpack(byte[] data)
        {
            if (data == null)
            {
                return null;
            }

            try
            {
                using var reader = new BinaryReader(new MemoryStream(data));
                int[] Next() => reader.ReadBytes(reader.ReadByte()).Select(value => (int)value).ToArray();
                return new HideoutState
                {
                    Areas = AreaRules.Mend(Next()),
                    Found = TrophyRules.Mend(Next(), AreaRules.Count),
                    Portals = ExpeditionRules.Mend(Next()),
                    Trophies = TrophyRules.Mend(Next(), TrophyRules.Count),
                    Decor = DecorRules.Mend(Next()),
                    Gate = TrophyRules.Mend(Next(), 1),
                    Rack = TrophyRules.MendRack(reader.ReadItems()),
                };
            }
            catch (EndOfStreamException)
            {
                return null;
            }
        }
    }

    /// <summary>
    /// The hideout in co-op (0.10.3): everyone sees the host's, while each player's own levels, stash and unlocks are what
    /// they use. The host's areas also decide what is open (0.11.2). The host repeats them while it is home, so whoever joins or comes back hears them.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HideoutShare : MonoBehaviour
    {
        private const float Every = 0.5f;

        /// <summary>What the host last said. Kept between scenes, for those home before the host is.</summary>
        private static HideoutState _host;

        [SerializeField] private HubController hub;

        private float _next;
        private string _logged;

        private static bool Joined => CoopSession.Active && !CoopSession.IsHost;

        /// <summary>Whether what is shown is this player's own.</summary>
        public bool IsOwn => !Joined || _host == null;

        /// <summary>The levels to show: the host's for someone who has joined, or their own.</summary>
        public static int[] Shown(int[] own, int[] hosts, bool joined) => joined && hosts != null ? hosts : own;

        /// <summary>The level at which this player can use an area here: 0 if it is shut.</summary>
        public static int UsableLevel(int[] own, Area area) => AreaRules.Usable(own, _host?.Areas, Joined, area);

        public int ShownLevel(Area area) => AreaRules.Level(Shown(hub.Data.areas, _host?.Areas, Joined), area);

        public int[] ShownPortals => Shown(hub.Data.portals, _host?.Portals, Joined);

        public int[] ShownTrophies => IsOwn ? TrophyRules.Grades(hub.Data) : _host.Trophies;

        public int[] ShownDecor => IsOwn ? hub.Data.decor : _host.Decor;

        /// <summary>Whether the iron gate stands open here (0.18.6).</summary>
        public bool GateOpen => IsOwn ? hub.Data.gateOpen > 0 : _host.Gate[0] > 0;

        public IReadOnlyList<SavedItem> ShownRack => IsOwn ? hub.Data.weaponRack : _host.Rack;

        /// <summary>Whether whoever keeps an area has been brought home.</summary>
        public bool IsHome(Area area) => Shown(hub.Data.areaFound, _host?.Found, Joined)[(int)area] > 0;

        private void OnEnable() => CoopLink.On(CoopMessage.Hideout, OnHideout);

        private void OnDisable() => CoopLink.Off(CoopMessage.Hideout, OnHideout);

        private void OnHideout(ulong sender, byte[] data)
        {
            if (!CoopSession.IsHost)
            {
                _host = HideoutState.Unpack(data) ?? _host;
            }
        }

        private void Update()
        {
            if (!CoopSession.Active)
            {
                _host = null;
                return;
            }

            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + Every;
            if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Hideout, HideoutState.Of(hub.Data).Pack());
            }

            if (SaveSystem.UsesTestSave)
            {
                string line = $"shows {string.Join(",", hub.Data.areas.Select((_, i) => ShownLevel((Area)i)))}, own {string.Join(",", hub.Data.areas)}, uses {string.Join(",", hub.Data.areas.Select((_, i) => UsableLevel(hub.Data.areas, (Area)i)))}, "
                    + $"trophies {string.Join(",", ShownTrophies)}, rack {string.Join("/", ShownRack.Select(place => place.id + place.grade))}, decor {string.Join("", ShownDecor)}";
                if (line != _logged)
                {
                    _logged = line;
                    Debug.Log($"DEEPFALL: hideout {line}");
                }
            }
        }
    }
}
