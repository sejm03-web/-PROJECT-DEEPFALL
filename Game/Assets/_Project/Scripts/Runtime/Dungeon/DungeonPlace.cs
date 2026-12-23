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

        /// <summary>The hideout is no dungeon at all, but has colours of its own.</summary>
        public static bool AtHome { get; private set; }

        /// <summary>Which place's own pieces to use, by name. Empty for the usual ones.</summary>
        public static string Style => AtHome || Current == DungeonPlace.Dungeon || Current == DungeonPlace.Any ? string.Empty : Current.ToString();

        private static int Colours => AtHome ? 3 : Current == DungeonPlace.Cathedral ? 1 : Current == DungeonPlace.Fortress ? 2 : 0;

        /// <summary>Back in the hideout, before anything in it wakes.</summary>
        public static void ComeHome() => AtHome = true;

        /// <summary>Paints everything under a root in the colours of the place it is in.</summary>
        public static void Paint(Transform root)
        {
            Deepfall.World.DressingCatalogue catalogue = Deepfall.World.DressingCatalogue.Active;
            if (catalogue == null)
            {
                return;
            }

            foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material wanted = catalogue.InPlace(renderer.sharedMaterial, Colours);
                if (wanted != null && wanted != renderer.sharedMaterial)
                {
                    renderer.sharedMaterial = wanted;
                }
            }
        }

        /// <summary>Between the torches: dim and cold, enough to read the stone by.</summary>
        public static readonly Color DungeonLight = new Color(0.52f, 0.64f, 0.86f);
        public static readonly Color CathedralLight = new Color(0.34f, 0.78f, 0.8f);
        public static readonly Color FortressLight = new Color(0.55f, 0.67f, 0.84f);

        /// <summary>Rooms belong on a floor if they are of its place, or of any.</summary>
        public static bool Belongs(DungeonPlace room, DungeonPlace floor) => room == DungeonPlace.Any || room == floor;

        public static string Name(DungeonPlace place) => place == DungeonPlace.Cathedral ? "The Sunken Cathedral" : place == DungeonPlace.Fortress ? "The Forgotten Fortress" : "The Dungeon";

        /// <summary>The light from above in a place other than the dungeon.</summary>
        public static Color LightOf(DungeonPlace place) => place == DungeonPlace.Fortress ? FortressLight : CathedralLight;

        public static void Apply(DungeonPlace place)
        {
            Current = place;
            AtHome = false;
            if (place == DungeonPlace.Fortress)
            {
                Ambient(new Color(0.34f, 0.41f, 0.52f), new Color(0.27f, 0.32f, 0.41f), new Color(0.18f, 0.2f, 0.24f));
                RenderSettings.fogColor = new Color(0.036f, 0.043f, 0.053f);
                RenderSettings.fogDensity = 0.028f;
                return;
            }

            bool cathedral = place == DungeonPlace.Cathedral;
            if (cathedral)
            {
                Ambient(new Color(0.22f, 0.34f, 0.36f), new Color(0.17f, 0.28f, 0.3f), new Color(0.13f, 0.21f, 0.22f));
            }
            else
            {
                Ambient(new Color(0.34f, 0.37f, 0.45f), new Color(0.27f, 0.29f, 0.35f), new Color(0.22f, 0.2f, 0.195f));
            }

            RenderSettings.fogColor = cathedral ? new Color(0.02f, 0.06f, 0.067f) : new Color(0.035f, 0.037f, 0.047f);
            RenderSettings.fogDensity = cathedral ? 0.024f : 0.026f;
        }

        /// <summary>The light that comes from nowhere in particular: from above, from the sides, and back up off the floor.</summary>
        private static void Ambient(Color above, Color around, Color below)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = above;
            RenderSettings.ambientEquatorColor = around;
            RenderSettings.ambientGroundColor = below;
        }

        /// <summary>Gives a room that fits anywhere the light of the place it is in. Torches and candles stay warm.</summary>
        public static void Tint(RoomTemplate room, DungeonPlace place)
        {
            if (place == DungeonPlace.Fortress)
            {
                // Poor, small fires: the cold of the stone wins.
                foreach (Deepfall.World.FireLight fire in room.GetComponentsInChildren<Deepfall.World.FireLight>(true))
                {
                    Light flame = fire.GetComponent<Light>();
                    flame.intensity *= 0.6f;
                    flame.range *= 0.85f;
                }
            }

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
