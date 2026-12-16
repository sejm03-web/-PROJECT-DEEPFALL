using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The players in the world (5.0). Everything that used to look for "the" player asks here instead: for every
    /// player, the nearest one, the local one, or whether something belongs to a player.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Players
    {
        private const string Tag = "Player";

        private static readonly List<PlayerPresence> All = new List<PlayerPresence>();

        /// <summary>Every player in the world.</summary>
        public static IReadOnlyList<PlayerPresence> List
        {
            get
            {
                Tidy();
                return All;
            }
        }

        /// <summary>The player controlled at this screen, or null.</summary>
        public static PlayerPresence Local
        {
            get
            {
                Tidy();
                foreach (PlayerPresence player in All)
                {
                    if (player.IsLocal)
                    {
                        return player;
                    }
                }

                return null;
            }
        }

        /// <summary>The nearest living player to a point, or null.</summary>
        public static PlayerPresence Nearest(Vector3 position)
        {
            PlayerPresence best = null;
            float bestDistance = float.MaxValue;
            foreach (PlayerPresence player in List)
            {
                if (!player.IsAlive)
                {
                    continue;
                }

                float distance = (player.transform.position - position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = player;
                }
            }

            return best;
        }

        /// <summary>True if the object is, or belongs to, a player (a player's weapon, say).</summary>
        public static bool IsPlayer(GameObject thing) =>
            thing != null && (thing.transform.root.CompareTag(Tag) || thing.transform.root.GetComponent<PlayerPresence>() != null);

        /// <summary>True if the object is, or belongs to, the player at this screen.</summary>
        public static bool IsLocalPlayer(GameObject thing)
        {
            if (!IsPlayer(thing))
            {
                return false;
            }

            PlayerPresence presence = thing.transform.root.GetComponent<PlayerPresence>();
            return presence == null || presence.IsLocal;
        }

        internal static void Register(PlayerPresence player)
        {
            if (!All.Contains(player))
            {
                All.Add(player);
            }
        }

        internal static void Unregister(PlayerPresence player) => All.Remove(player);

        /// <summary>
        /// Drops players that are gone, and adopts a tagged player that has no presence yet (one built before 5.0,
        /// or in a test), so nothing is ever missed.
        /// </summary>
        private static void Tidy()
        {
            All.RemoveAll(player => player == null);
            if (All.Count > 0)
            {
                return;
            }

            GameObject tagged = GameObject.FindWithTag(Tag);
            if (tagged != null && !tagged.TryGetComponent(out PlayerPresence _))
            {
                tagged.AddComponent<PlayerPresence>();
            }
        }
    }
}

namespace Deepfall.Player
{
    /// <summary>Fires and other places that look after every player standing close by.</summary>
    public static class Warmth
    {
        /// <summary>
        /// Heals every living player within the radius by up to the amount, stopping their bleeding; returns the
        /// health actually restored in all.
        /// </summary>
        public static float Tend(Vector3 centre, float radius, float amountEach)
        {
            float restored = 0f;
            foreach (PlayerPresence player in Players.List)
            {
                Vector3 offset = player.transform.position - centre;
                offset.y = 0f;
                if (!player.IsAlive || offset.sqrMagnitude > radius * radius)
                {
                    continue;
                }

                if (player.TryGetComponent(out Bleeding bleeding) && bleeding.IsBleeding)
                {
                    bleeding.Stop();
                }

                if (player.Health != null && amountEach > 0f)
                {
                    restored += player.Health.Heal(amountEach);
                }
            }

            return restored;
        }
    }
}
