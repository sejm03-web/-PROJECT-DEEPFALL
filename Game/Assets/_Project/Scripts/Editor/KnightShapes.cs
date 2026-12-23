using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The Barrow Knight's sword and shield, built in code (0.7.4) and kept in the project. The sword points along +z
    /// from the hand; the shield's face looks along +z, its grip at the origin.
    /// </summary>
    public static class KnightShapes
    {
        public const string Store = "Assets/_Project/Models/Knight.asset";

        public static Dictionary<string, Mesh> Make() => CreatureShapes.Keep(Store, new Dictionary<string, Mesh>
        {
            ["SwordBlade"] = new CreatureShapes()
                .Loft((0.13f, 0f, 0.011f, 0.04f), (0.3f, 0f, 0.01f, 0.037f), (0.98f, 0f, 0.008f, 0.029f), (1.1f, 0f, 0.006f, 0.02f), (1.17f, 0f, 0.001f, 0.002f))
                .Finish(),
            ["SwordHilt"] = new CreatureShapes()
                .Loft((-0.15f, 0f, 0.012f, 0.012f), (-0.14f, 0f, 0.026f, 0.026f), (-0.1f, 0f, 0.026f, 0.026f), (-0.09f, 0f, 0.014f, 0.016f), (0.1f, 0f, 0.014f, 0.018f))
                .Loft((0.095f, 0f, 0.018f, 0.06f), (0.105f, 0f, 0.022f, 0.15f), (0.125f, 0f, 0.022f, 0.15f), (0.135f, 0f, 0.016f, 0.06f))
                .Finish(),
            // The Grave Warden's greatsword (0.8.6): its guard in line with its edges, as the sword's above is.
            ["GreatBlade"] = new CreatureShapes()
                .Loft((0.12f, 0f, 0.017f, 0.066f), (0.5f, 0f, 0.015f, 0.06f), (1.28f, 0f, 0.011f, 0.046f), (1.42f, 0f, 0.008f, 0.032f), (1.5f, 0f, 0.001f, 0.003f))
                .Finish(),
            ["GreatHilt"] = new CreatureShapes()
                .Loft((-0.37f, 0f, 0.016f, 0.016f), (-0.355f, 0f, 0.036f, 0.036f), (-0.305f, 0f, 0.036f, 0.036f), (-0.29f, 0f, 0.018f, 0.02f), (0.1f, 0f, 0.018f, 0.022f))
                .Loft((0.095f, 0f, 0.022f, 0.09f), (0.105f, 0f, 0.028f, 0.21f), (0.13f, 0f, 0.028f, 0.21f), (0.14f, 0f, 0.02f, 0.09f))
                .Finish(),
            ["ShieldRim"] = new CreatureShapes()
                .Loft((0.03f, 0f, 0.35f, 0.5f), (0.04f, 0f, 0.37f, 0.52f), (0.07f, 0f, 0.37f, 0.52f), (0.08f, 0f, 0.35f, 0.5f))
                .Finish(),
            ["ShieldFace"] = new CreatureShapes()
                .Loft((0.022f, 0f, 0.325f, 0.475f), (0.092f, 0f, 0.325f, 0.475f), (0.115f, 0f, 0.2f, 0.32f), (0.12f, 0f, 0.05f, 0.08f))
                .Finish(),
            ["ShieldBands"] = Bands(),
        });

        /// <summary>A boss in the middle, a band down and one across, and a stud where each meets the rim.</summary>
        private static Mesh Bands()
        {
            CreatureShapes shape = new CreatureShapes()
                .Loft((0.09f, 0f, 0.03f, 0.47f), (0.124f, 0f, 0.028f, 0.3f), (0.128f, 0f, 0.02f, 0.1f))
                .Loft((0.09f, 0.04f, 0.32f, 0.03f), (0.124f, 0.04f, 0.19f, 0.028f), (0.128f, 0.04f, 0.08f, 0.02f))
                .Loft((0.1f, 0.04f, 0.105f, 0.105f), (0.135f, 0.04f, 0.1f, 0.1f), (0.175f, 0.04f, 0.06f, 0.06f), (0.19f, 0.04f, 0.012f, 0.012f));
            foreach (Vector2 at in new[] { new Vector2(0f, 0.44f), new Vector2(0f, -0.44f), new Vector2(0.3f, 0.04f), new Vector2(-0.3f, 0.04f) })
            {
                shape.Loft2(at, 0.085f, 0.115f, 0.026f);
            }

            return shape.Finish();
        }

        private static void Loft2(this CreatureShapes shape, Vector2 at, float from, float to, float size)
        {
            shape.At(new Vector3(at.x, at.y, 0f)).Loft((from, 0f, size, size), (to - 0.01f, 0f, size * 0.9f, size * 0.9f), (to, 0f, size * 0.4f, size * 0.4f));
            shape.At(Vector3.zero);
        }
    }
}
