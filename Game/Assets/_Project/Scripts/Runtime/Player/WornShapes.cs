using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// How one piece of armour looks when it is close to breaking, and when it has broken (0.20.4). There are as many of these as
    /// there are pieces, and most are never seen, so each is only fetched when somebody's armour has come to that.
    /// </summary>
    [PreferBinarySerialization]
    public sealed class WornShapes : ScriptableObject
    {
        public const string Folder = "Figures/Worn";

        [SerializeField] private Mesh near;
        [SerializeField] private Mesh broken;

        public void Set(Mesh near, Mesh broken)
        {
            this.near = near;
            this.broken = broken;
        }

        /// <summary>1 close to breaking, 2 broken.</summary>
        public Mesh At(int damage) => damage > 1 ? broken : near;

        /// <summary>The shape for a piece by its name on the figure. Null if it is whole, or has none of its own.</summary>
        public static Mesh Of(string piece, int damage)
        {
            var shapes = damage > 0 ? Resources.Load<WornShapes>($"{Folder}/{piece}") : null;
            return shapes == null ? null : shapes.At(damage);
        }
    }
}
