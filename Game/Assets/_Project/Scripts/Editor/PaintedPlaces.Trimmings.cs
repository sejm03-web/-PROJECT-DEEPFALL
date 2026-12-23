using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;

namespace Deepfall.EditorTools
{
    /// <summary>What time and cruelty left behind: cages, shackles, bones and fallen stone. Nothing here gets in anyone's way.</summary>
    public static partial class PaintedPlaces
    {
        private static void Chain(PlaceShape s, Vector3 from, Vector3 to, float link = 0.1f)
        {
            int links = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(from, to) / (link * 0.78f)));
            Quaternion way = Quaternion.FromToRotation(Vector3.up, to - from);
            for (int i = 0; i < links; i++)
            {
                s.Block(Iron, Vector3.Lerp(from, to, (i + 0.5f) / links), V(link * 0.5f, link, link * 0.18f), link * 0.06f, 0f, way * Turn(0f, i % 2 * 90f, 0f));
            }
        }

        private static void RibCage(PlaceShape s, Vector3 at, float yaw)
        {
            Matrix4x4 was = s.Space;
            s.Space = was * Matrix4x4.TRS(at, Turn(0f, yaw, 0f), Vector3.one);
            s.Tube(Bone, 5, (V(0f, 0f, -0.08f), 0.024f), (V(0f, 0.2f, -0.12f), 0.02f), (V(0f, 0.46f, -0.07f), 0.018f));
            for (int i = 0; i < 5; i++)
            {
                float y = 0.14f + i * 0.07f, w = 0.1f + 0.035f * Mathf.Sin(i * 0.8f);
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Tube(Bone, 4, (V(0f, y + 0.02f, -0.1f), 0.011f), (V(x * w, y, -0.05f), 0.011f), (V(x * w * 1.05f, y - 0.03f, 0.05f), 0.01f), (V(x * 0.035f, y - 0.04f, 0.1f), 0.008f));
                }
            }

            s.Space = was;
        }

        private static void LongBone(PlaceShape s, Vector3 at, float yaw, float pitch, float size)
        {
            Matrix4x4 was = s.Space;
            s.Space = was * Matrix4x4.TRS(at, Turn(pitch, yaw, 0f), Vector3.one * size);
            s.Tube(Bone, 5, (V(0f, 0f, -0.2f), 0.024f), (V(0.004f, 0f, -0.14f), 0.013f), (V(0.004f, 0f, 0.13f), 0.013f), (V(0f, 0f, 0.2f), 0.026f));
            s.Space = was;
        }

        private static void AddTrimmings(Adding add)
        {
            // Hangs from its pivot.
            add("Trimmings/Cage", s =>
            {
                Chain(s, V(0f, 0f, 0f), V(0f, -0.72f, 0f), 0.12f);
                const float top = -0.92f, low = -2f, r = 0.4f;
                s.Turned(Iron, 8, V(0f, top, 0f), (r, 0f), (r + 0.02f, 0.02f), (r * 0.5f, 0.16f), (0.05f, 0.22f), (0f, 0.22f));
                foreach (float y in new[] { low + 0.03f, (top + low) * 0.5f, top })
                {
                    s.Turned(Iron, 8, V(0f, y, 0f), (r - 0.012f, -0.028f), (r + 0.022f, -0.028f), (r + 0.022f, 0.028f), (r - 0.012f, 0.028f));
                }

                for (int i = 0; i < 8; i++)
                {
                    Quaternion a = Turn(0f, i * 45f, 0f);
                    s.Beam(Iron, a * V(0f, low, r), a * V(0f, top, r), 0.03f, 0.03f, 0.005f);
                }

                s.Turned(DarkTimber, 8, V(0f, low, 0f), (0f, 0f), (r, 0f), (r, 0.03f), (0f, 0.03f));
                RibCage(s, V(0.03f, low + 0.08f, -0.12f), 15f);
                SkullAt(s, V(0.05f, low + 0.52f, -0.13f), 1f, 25f);
                LongBone(s, V(0.12f, low + 0.07f, 0.14f), 70f, 0f, 1f);
                LongBone(s, V(-0.1f, low + 0.08f, 0.12f), 20f, -8f, 1f);
            });
            // On a wall, facing +z.
            add("Trimmings/Shackles", s =>
            {
                foreach (float x in new[] { -0.34f, 0.34f })
                {
                    s.Block(Iron, V(x, 0.62f, 0.02f), V(0.13f, 0.13f, 0.04f), 0.012f, 0.003f);
                    s.Turned(Iron, 7, V(x, 0.58f, 0.05f), Turn(90f, 0f, 0f), (0.03f, 0f), (0.05f, 0.008f), (0.05f, 0.02f), (0.03f, 0.028f));
                    float low = x < 0f ? -0.02f : 0.1f;
                    Chain(s, V(x, 0.55f, 0.06f), V(x * 0.9f, low, 0.05f), 0.075f);
                    s.Turned(Iron, 8, V(x * 0.9f, low - 0.07f, 0.06f), Turn(78f, 0f, 0f), (0.055f, -0.024f), (0.074f, -0.024f), (0.074f, 0.024f), (0.055f, 0.024f), (0.055f, -0.024f));
                }
            });
            add("Trimmings/Bones", s =>
            {
                RibCage(s, V(0.02f, 0.06f, -0.12f), 20f);
                SkullAt(s, V(0.28f, 0f, 0.16f), 1.05f, 60f);
                SkullAt(s, V(-0.24f, 0.02f, 0.1f), 1f, -35f);
                for (int i = 0; i < 9; i++)
                {
                    LongBone(s, V(s.Between(-0.4f, 0.4f), 0.03f + i * 0.007f, s.Between(-0.25f, 0.35f)), s.Between(0f, 180f), s.Between(-6f, 6f), s.Between(0.7f, 1.05f));
                }

                s.Lump(Mortar, V(0f, 0f, 0f), V(0.5f, 0.05f, 0.4f), 0.25f, sides: 9, rows: 4);
            });
            add("Trimmings/Rubble", s =>
            {
                for (int i = 0; i < 15; i++)
                {
                    float far = Mathf.Sqrt(i / 15f) * 0.7f, turn = i * 2.4f, big = Mathf.Lerp(0.36f, 0.12f, i / 14f);
                    s.Block(i % 4 == 1 ? DarkStone : i % 5 == 0 ? Trim : Stone, V(Mathf.Cos(turn) * far, big * 0.34f, Mathf.Sin(turn) * far), V(big * s.Between(0.9f, 1.4f), big * 0.75f, big), 0.03f, big * 0.07f, Turn(s.Between(-20f, 20f), s.Between(0f, 180f), s.Between(-20f, 20f)));
                }

                s.Lump(Mortar, V(0f, 0f, 0f), V(0.75f, 0.07f, 0.7f), 0.25f, sides: 10, rows: 4);
            });
        }
    }
}
