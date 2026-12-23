using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>Where a floor is (0.8.3). Each floor is built from the rooms of one place, and those that belong to any.</summary>
    public enum DungeonPlace
    {
        /// <summary>Fits in anywhere: the boss, elite, trap and ambush rooms.</summary>
        Any,
        Dungeon,
        Cathedral,
        /// <summary>A ruined stronghold under a great cavern (0.8.8).</summary>
        Fortress,
    }

    /// <summary>How a place looks beyond its rooms: the colour of its air and of the light from above.</summary>
    // The place is set again with every floor, so there is nothing to reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PlaceLook
    {
        /// <summary>The place of the floor last built: some loot belongs to one place.</summary>
        public static DungeonPlace Current { get; private set; }

        public static readonly Color CathedralLight = new Color(0.34f, 0.78f, 0.8f);
        public static readonly Color FortressLight = new Color(0.66f, 0.7f, 0.74f);

        /// <summary>Rooms belong on a floor if they are of its place, or of any.</summary>
        public static bool Belongs(DungeonPlace room, DungeonPlace floor) => room == DungeonPlace.Any || room == floor;

        public static string Name(DungeonPlace place) => place == DungeonPlace.Cathedral ? "The Sunken Cathedral" : place == DungeonPlace.Fortress ? "The Forgotten Fortress" : "The Dungeon";

        /// <summary>The light from above in a place other than the dungeon.</summary>
        public static Color LightOf(DungeonPlace place) => place == DungeonPlace.Fortress ? FortressLight : CathedralLight;

        public static void Apply(DungeonPlace place)
        {
            Current = place;
            if (place == DungeonPlace.Fortress)
            {
                RenderSettings.ambientLight = new Color(0.09f, 0.088f, 0.084f);
                RenderSettings.fogColor = new Color(0.042f, 0.043f, 0.043f);
                RenderSettings.fogDensity = 0.028f;
                return;
            }

            bool cathedral = place == DungeonPlace.Cathedral;
            RenderSettings.ambientLight = cathedral ? new Color(0.04f, 0.075f, 0.08f) : new Color(0.05f, 0.05f, 0.06f);
            RenderSettings.fogColor = cathedral ? new Color(0.012f, 0.042f, 0.047f) : new Color(0.02f, 0.02f, 0.025f);
            RenderSettings.fogDensity = cathedral ? 0.03f : 0.035f;
        }

        /// <summary>Gives a room that fits anywhere the light of the place it is in. Torches and candles stay warm.</summary>
        public static void Tint(RoomTemplate room, DungeonPlace place)
        {
            if (place == DungeonPlace.Dungeon || room.Place != DungeonPlace.Any)
            {
                return;
            }

            foreach (Light light in room.GetComponentsInChildren<Light>(true))
            {
                if (light.name.StartsWith("Light_"))
                {
                    light.color = LightOf(place);
                }
            }
        }
    }
}
