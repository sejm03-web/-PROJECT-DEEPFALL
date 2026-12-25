using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Models cut in facets with a tone for each (0.20.1), and what hangs loose on them.</summary>
    public static partial class OwnPeople
    {
        /// <summary>True if a file's facets carry tones of their own.</summary>
        public static bool IsToned(string source) => File.ReadLines(source).First(l => l.StartsWith("f ")).Split(' ')[1].Contains("@");

        /// <summary>
        /// Paints a part facet by facet: one tone each, and a lighter line along every ridge where two meet sharply. The same sums
        /// as in the pictures the owner approved, so that what stands in the game is what was seen.
        /// </summary>
        private static (string, List<(Corner corner, Vector3 normal, Vector2 uv)>) PaintTones(Part part)
        {
            Vector3Int[] at = part.Points.Select(p => Vector3Int.RoundToInt(p.At * 20000f)).ToArray();
            var beside = new Dictionary<(Vector3Int, Vector3Int), int>();
            var normals = new Vector3[part.Toned.Count];
            var middles = new Vector3[part.Toned.Count];
            for (int f = 0; f < part.Toned.Count; f++)
            {
                int[] corners = part.Toned[f].corners;
                normals[f] = Normal(corners.Select(c => part.Points[c]).ToArray());
                middles[f] = corners.Aggregate(Vector3.zero, (sum, c) => sum + part.Points[c].At) / corners.Length;
                for (int i = 0; i < corners.Length; i++)
                {
                    beside[(at[corners[i]], at[corners[(i + 1) % corners.Length]])] = f;
                }
            }

            var made = new List<(Corner, Vector3, Vector2)>();
            for (int f = 0; f < part.Toned.Count; f++)
            {
                (int[] corners, string surface, float tone) = part.Toned[f];
                Vector3 normal = normals[f];
                if (normal.sqrMagnitude < 0.5f)
                {
                    continue;
                }

                if (!PaintedTones.Tints.TryGetValue(surface, out PaintedTones.Tint tint))
                {
                    throw new InvalidOperationException($"{part.Name}: {PaintedTones.Source} has no colour called {surface}.");
                }

                List<Corner> ring = corners.Select(c => part.Points[c]).ToList();
                var lines = new List<(Vector3 from, Vector3 inward)>();
                for (int i = 0; i < corners.Length && tint.Edge > 0f; i++)
                {
                    int a = corners[i], b = corners[(i + 1) % corners.Length];
                    if (beside.TryGetValue((at[b], at[a]), out int other) &&
                        (Vector3.Angle(normal, normals[other]) < (tint.Skin ? 34f : 27f) || Vector3.Dot(normal, middles[other] - middles[f]) >= 0f))
                    {
                        continue;
                    }

                    Vector3 from = part.Points[a].At, inward = Vector3.Cross(normal, ((part.Points[b].At - from) * 1000f).normalized);
                    lines.Add((from, Vector3.Dot(inward, middles[f] - from) < 0f ? -inward : inward));
                }

                foreach ((Vector3 from, Vector3 inward) in lines)
                {
                    float width = Mathf.Min(tint.Edge, 0.5f * Vector3.Dot(inward, middles[f] - from));
                    if (width <= 0.00001f)
                    {
                        continue;
                    }

                    (List<Corner> strip, List<Corner> left) = Cut(ring, p => Vector3.Dot(p - from, inward) - width);
                    Fan(strip, tone + (tint.Skin ? 0.24f : 0.34f));
                    ring = left;
                    if (ring.Count < 3)
                    {
                        break;
                    }
                }

                Fan(ring, tone);

                void Fan(List<Corner> shape, float shade)
                {
                    for (int i = 1; i < shape.Count - 1; i++)
                    {
                        foreach (Corner c in new[] { shape[0], shape[i], shape[i + 1] })
                        {
                            made.Add((c, normal, PaintedTones.At(tint, shade, c.At)));
                        }
                    }
                }
            }

            return (part.Name, made);
        }

        /// <summary>What is held around: a bone's two ends, and how thick it is there, in metres on somebody 1.8 m tall.</summary>
        private static readonly (string a, string b, float thick)[]
            Legs =
            {
                ("thigh.L", "shin.L", 0.105f), ("thigh.R", "shin.R", 0.105f), ("shin.L", "foot.L", 0.075f), ("shin.R", "foot.R", 0.075f),
                // The players' joints have names of their own.
                ("upperleg_l", "shin_l", 0.105f), ("upperleg_r", "shin_r", 0.105f), ("shin_l", "foot_l", 0.075f), ("shin_r", "foot_r", 0.075f),
            },
            Trunk = { ("spine", "spine.003", 0.17f), ("hind", "fore", 0.30f), ("body", "chest", 0.15f) };

        /// <summary>
        /// Gives a model what moves by itself: cloth on chains of bones, plates that go half way with the arm, and a jaw. They are
        /// written after the shape, as "tip", "half" and "open".
        /// </summary>
        public static LooseParts Loosen(string source, Dictionary<string, Transform> bones, GameObject root)
        {
            float F(string text) => float.Parse(text, CultureInfo.InvariantCulture);
            string[][] lines = File.ReadLines(source).Where(l => l.StartsWith("tip ") || l.StartsWith("half ") || l.StartsWith("open ") || l.StartsWith("height ")).Select(l => l.Split(' ')).ToArray();
            float size = lines.Where(w => w[0] == "height").Select(w => F(w[1]) / 1.8f).DefaultIfEmpty(1f).First();
            bool player = bones.ContainsKey("upperleg_l"), man = player || bones.ContainsKey("thigh.L") && !bones.ContainsKey("tail.1");
            size = man ? size : 1f;
            Vector3 middle = (bones.TryGetValue(player ? "spine_01" : "spine", out Transform hips) ? hips : bones["body"]).position;
            var chains = new List<LooseParts.Chain>();
            foreach (string[] w in lines.Where(w => w[0] == "tip"))
            {
                int dot = w[1].LastIndexOf('.');
                string name = w[1].Substring(0, dot);
                Transform[] links = Enumerable.Range(1, int.Parse(w[1].Substring(dot + 1))).Select(i => bones[$"{name}.{i}"]).ToArray();
                var tip = new Vector3(F(w[2]), F(w[3]), F(w[4]));
                Vector3[] rest = links.Select(l => l.position).Append(tip).ToArray();
                bool wide = name.StartsWith("cape") || name.StartsWith("rag");
                IEnumerable<(string a, string b, float thick)> round = (man ? Legs : Enumerable.Empty<(string, string, float)>()).Concat(wide ? Trunk : Enumerable.Empty<(string, string, float)>());
                chains.Add(new LooseParts.Chain
                {
                    bones = links,
                    points = rest,
                    clear = w.Length > 5 ? F(w[5]) : 0.025f,
                    tail = name == "tail" || name == "tongue",
                    outward = rest.Select(p => Vector3.Scale(p - middle, new Vector3(1f, 0f, 1f)).normalized).ToArray(),
                    round = name == "tail" ? new LooseParts.Bar[0] : round.Where(r => bones.ContainsKey(r.a) && bones.ContainsKey(r.b)).Select(r => new LooseParts.Bar
                    {
                        from = bones[r.a],
                        to = bones[r.b],
                        // No nearer than it was made, or it would be pushed out while standing still.
                        thick = rest.Select(p => Mathf.Min(r.thick * size, 0.97f * Vector3.Distance(p, LooseParts.Nearest(p, bones[r.a].position, bones[r.b].position)))).ToArray(),
                    }).ToArray(),
                });
            }

            var halves = lines.Where(w => w[0] == "half").Select(w => new LooseParts.Half
            {
                bone = bones[w[1]],
                leads = bones[w[2]],
                share = F(w[3]),
                joined = player,
                along = player ? bones[w[2]].Cast<Transform>().First(t => t.name.StartsWith("forearm")).localPosition.normalized : Vector3.zero,
                pinned = w.Length > 4 ? F(w[4]) : 0f,
            }).ToArray();
            string[] open = lines.FirstOrDefault(w => w[0] == "open" && w[1] == "jaw");
            if (chains.Count == 0 && halves.Length == 0 && open == null)
            {
                return null;
            }

            var loose = root.AddComponent<LooseParts>();
            loose.Set(chains.ToArray(), halves, open != null ? bones["jaw"] : null, open != null ? F(open[2]) : 0f, open != null ? F(open[3]) : 0f, !bones.ContainsKey("tail.1") && !bones.ContainsKey("veil.1.1"));
            return loose;
        }
    }
}
