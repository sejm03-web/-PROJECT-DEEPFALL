using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>The way through a portal's stones: half its width, and where its sides end and its round top begins.</summary>
        private const float PortalHalf = 1.1f, PortalSpring = 2.2f;

        /// <summary>An arch raised long ago and never mended (0.14.8): uneven stones, split and chipped, with moss, rust and rubble about it.</summary>
        private static Mesh PortalStones(string name) => PaintedPlaces.Model("Portal_" + name, s =>
        {
            PlaceSurface Stone() => s.Chance(0.36f) ? PlaceSurface.DarkStone : s.Chance(0.16f) ? PlaceSurface.Trim : s.Chance(0.2f) ? PlaceSurface.Flag : PlaceSurface.Stone;
            void Crack(Vector3 from, float down, float wander)
            {
                Vector3 at = from;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 next = at + new Vector3(s.Between(-wander, wander), -down / 4f, 0f);
                    s.Beam(PlaceSurface.Soot, at, next, 0.022f - i * 0.004f, 0.05f, 0.001f);
                    at = next;
                }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                s.Block(PlaceSurface.DarkStone, new Vector3(side * 1.45f, 0.24f, 0f), new Vector3(0.84f, 0.48f, 1.14f), 0.04f, 0.018f);
                float y = 0.46f;
                while (y < PortalSpring - 0.01f)
                {
                    float high = PortalSpring - y < 0.62f ? PortalSpring - y : s.Between(0.28f, 0.48f), wide = s.Between(0.54f, 0.68f);
                    // Every course a little out of line with the last, and always up to the light.
                    s.Block(Stone(), new Vector3(side * (PortalHalf + wide * 0.5f + s.Between(-0.015f, 0.01f)), y + high * 0.5f, s.Between(-0.03f, 0.03f)), new Vector3(wide, high - 0.008f, s.Between(0.8f, 0.94f)), 0.034f, 0.014f, Quaternion.Euler(0f, s.Between(-2.5f, 2.5f), 0f));
                    y += high;
                }

                Crack(new Vector3(side * s.Between(1.28f, 1.5f), s.Between(1.7f, 2.05f), -0.44f), s.Between(0.6f, 0.95f), 0.07f);
                // Iron let into the shoulders, rusted, and not all of it whole.
                float whole = s.Chance(0.4f) ? 0.55f : 1f;
                s.Turned(PlaceSurface.Rust, 6, new Vector3(side * 1.5f, 3.02f, 0f), Quaternion.Euler(s.Between(-6f, 6f), 0f, side * -s.Between(10f, 22f)), (0.1f, -0.1f), (0.085f, 0.12f), (0.07f, 0.62f * whole), (whole < 1f ? 0.045f : 0f, 1.05f * whole), (0f, 1.06f * whole));
                for (int i = 0; i < 4; i++)
                {
                    s.Lump(PlaceSurface.Moss, new Vector3(side * s.Between(1.12f, 1.82f), 0.475f, s.Between(-0.52f, -0.3f)), new Vector3(s.Between(0.08f, 0.17f), 0.025f, s.Between(0.05f, 0.1f)), 0.25f);
                }

                // What has come down lies where it fell.
                for (int i = 0; i < 6; i++)
                {
                    float big = s.Between(0.05f, 0.17f);
                    s.Block(Stone(), new Vector3(side * s.Between(1.5f, 2.25f), big * 0.42f, s.Between(-1.05f, -0.62f)), new Vector3(big * 1.5f, big, big * 1.2f), 0.02f, big * 0.12f, Quaternion.Euler(s.Between(-14f, 14f), s.Between(0f, 180f), s.Between(-14f, 14f)));
                }
            }

            // The round top: wedge stones, some broken off short.
            const int stones = 9;
            for (int i = 0; i < stones; i++)
            {
                float angle = 180f * (i + 0.5f) / stones;
                bool key = i == stones / 2;
                float deep = key ? 0.82f : s.Chance(0.25f) ? s.Between(0.4f, 0.5f) : s.Between(0.56f, 0.68f), wide = 2f * PortalHalf * Mathf.Tan(Mathf.PI / stones * 0.5f);
                Vector3 out_ = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
                s.Block(key ? PlaceSurface.Trim : Stone(), Vector3.up * PortalSpring + out_ * (PortalHalf - 0.01f + deep * 0.5f), new Vector3(wide * 0.985f, deep, key ? 1.02f : s.Between(0.78f, 0.92f)), 0.034f, 0.012f, Quaternion.Euler(0f, 0f, angle - 90f + s.Between(-1f, 1f)), top: new Vector3((PortalHalf + deep) / PortalHalf, 1f, 1f));
            }

            float lean = s.Chance(0.5f) ? 1f : -1f;
            Crack(new Vector3(lean * 0.72f, 3.5f, -0.43f), 0.5f, 0.1f);
            for (int i = 0; i < 5; i++)
            {
                float a = (90f + lean * s.Between(18f, 70f)) * Mathf.Deg2Rad;
                s.Lump(PlaceSurface.Moss, new Vector3(Mathf.Cos(a) * 1.72f, PortalSpring + Mathf.Sin(a) * 1.72f, s.Between(-0.35f, 0.3f)), new Vector3(0.13f, 0.045f, 0.14f), 0.25f);
            }

            // A dead root, down one side.
            float z = -0.47f;
            s.Tube(PlaceSurface.Moss, 5, (new Vector3(lean * 1.62f, 3.3f, z + 0.1f), 0.032f), (new Vector3(lean * 1.7f, 2.7f, z), 0.03f), (new Vector3(lean * 1.5f, 2.05f, z - 0.02f), 0.026f), (new Vector3(lean * 1.62f, 1.4f, z), 0.021f), (new Vector3(lean * 1.45f, 0.85f, z - 0.02f), 0.015f), (new Vector3(lean * 1.5f, 0.5f, z - 0.08f), 0.007f));

            // Steps worn hollow and split.
            float x = -1.85f;
            while (x < 1.84f)
            {
                float wide = Mathf.Min(1.85f - x, s.Between(0.55f, 1f));
                wide = 1.85f - x - wide < 0.35f ? 1.85f - x : wide;
                float split = s.Between(-0.25f, 0.25f), sunk = s.Between(0f, 0.018f);
                s.Block(Stone(), new Vector3(x + wide * 0.5f, 0.05f - sunk, (split - 0.86f) * 0.5f), new Vector3(wide - 0.014f, 0.1f, split + 0.86f - 0.012f), 0.026f, 0.01f);
                s.Block(Stone(), new Vector3(x + wide * 0.5f, 0.05f - s.Between(0f, 0.018f), (split + 0.86f) * 0.5f), new Vector3(wide - 0.014f, 0.1f, 0.86f - split - 0.012f), 0.026f, 0.01f);
                x += wide;
            }
        });

        /// <summary>The light in a portal: the whole of the way through, running a little into the stones all round so that no gap can show.</summary>
        private static Mesh PortalOpening()
        {
            const float half = PortalHalf + 0.12f, low = 0.05f, high = PortalSpring + half;
            var ring = new List<Vector2> { new Vector2(half, low) };
            for (int i = 0; i <= 20; i++)
            {
                float a = Mathf.PI * i / 20f;
                ring.Add(new Vector2(Mathf.Cos(a) * half, PortalSpring + Mathf.Sin(a) * half));
            }

            ring.Add(new Vector2(-half, low));
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            foreach (float way in new[] { -1f, 1f })
            {
                int first = points.Count;
                ring.Insert(0, new Vector2(0f, 1.6f));
                foreach (Vector2 p in ring)
                {
                    points.Add(new Vector3(p.x, p.y, way * 0.03f));
                    uvs.Add(new Vector2(p.x / (2f * half) + 0.5f, (p.y - low) / (high - low)));
                    normals.Add(Vector3.forward * way);
                }

                int count = ring.Count - 1;
                for (int i = 0; i < count; i++)
                {
                    int a = first + 1 + i, b = first + 1 + (i + 1) % count;
                    triangles.AddRange(way < 0f ? new[] { first, b, a } : new[] { first, a, b });
                }

                ring.RemoveAt(0);
            }

            return KeepFlat("Portal_Opening", points, uvs, normals, triangles);
        }

        private static Mesh SmokeCard() => KeepFlat("Portal_Smoke",
            new List<Vector3> { new Vector3(-0.5f, 0f), new Vector3(-0.5f, 1f), new Vector3(0.5f, 1f), new Vector3(0.5f, 0f) },
            new List<Vector2> { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
            new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back }, new List<int> { 0, 1, 2, 0, 2, 3 });

        private static Mesh KeepFlat(string name, List<Vector3> points, List<Vector2> uvs, List<Vector3> normals, List<int> triangles)
        {
            string path = $"Assets/_Project/Models/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            mesh = made ? new Mesh { name = name } : mesh;
            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            if (made)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        /// <summary>Light turning slowly in an arch.</summary>
        private static Material PortalLight(string name, Color glow)
        {
            Material material = PortalMaterial($"Portal_{name}", "Portal");
            material.SetColor("_Colour", glow * glow);
            material.SetVector("_Shape", new Vector4(2.44f, 3.37f, 0f, 0f));
            return material;
        }

        private static Material PortalMaterial(string name, string shaderName)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/_Project/Shaders/{shaderName}.shader");
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Smoke in a portal's own colour: a few soft sheets of it before the arch, and one creeping out over the step.</summary>
        private static void PortalSmoke(Transform open, string name, Color glow)
        {
            Material thin = PortalMaterial($"PortalSmoke_{name}", "PortalSmoke");
            thin.SetColor("_Colour", glow);
            thin.SetFloat("_Strength", 0.34f);
            Mesh card = SmokeCard();
            void Sheet(Vector3 at, Vector3 turn, Vector2 size)
            {
                GameObject sheet = Shape("Smoke", open, card, at, Quaternion.Euler(turn), 1f, thin);
                sheet.transform.localScale = new Vector3(size.x, size.y, 1f);
                var renderer = sheet.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            Sheet(new Vector3(0f, 0.05f, -0.3f), new Vector3(-4f, 0f, 0f), new Vector2(3f, 3.9f));
            Sheet(new Vector3(0.15f, 0.02f, -0.62f), new Vector3(-9f, 7f, 0f), new Vector2(3.5f, 3.5f));
            Sheet(new Vector3(-0.1f, 0.02f, -1f), new Vector3(-14f, -9f, 0f), new Vector2(3.7f, 2.6f));
            Sheet(new Vector3(0f, 0.16f, -2.3f), new Vector3(78f, 0f, 0f), new Vector2(3.9f, 2.3f));
        }
    }
}
