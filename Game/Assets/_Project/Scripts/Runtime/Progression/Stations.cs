namespace Deepfall.Progression
{
    /// <summary>The hub's stations (0.10.1). Each stands in an area and is as good as that area's level (0.11.2).</summary>
    public enum Station
    {
        Forge,
        ArmourBench,
        Medical,
        Alchemy,
    }

    public static class StationRules
    {
        public const int Count = 4;

        public static Area AreaOf(Station station) => station switch
        {
            Station.Medical => Area.Medical,
            Station.Alchemy => Area.Crafting,
            _ => Area.Blacksmith,
        };

        public static string Name(Station station) => station switch
        {
            Station.Forge => "Forge",
            Station.ArmourBench => "Armour bench",
            Station.Medical => "Medical station",
            _ => "Alchemy station",
        };
    }
}
