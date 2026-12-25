using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Small faceted models built in code: loot, supplies, materials and keepsakes (0.6.16), with painted surfaces since
    /// 0.12.4. Each is made facing the camera: x to the right, y up, the viewer on the -z side. Sizes are only relative;
    /// how long each really is comes from the builder's list, so worn edges are as wide on a ring as on a satchel.
    /// </summary>
    public sealed partial class ItemShapes
    {
        private struct Face
        {
            public Vector3 A, B, C, Outward, Along;
            public Surface Surface;
            public int Part;
        }

        private readonly Transform _root;
        private readonly List<Face> _faces = new List<Face>();
        private readonly List<Vector3> _points = new List<Vector3>();
        private int _part;

        private ItemShapes(Transform root) => _root = root;

        /// <summary>Builds the shape for an item (by asset name), or null if there is none.</summary>
        public static GameObject Build(string item)
        {
            var root = new GameObject(item);
            var made = new ItemShapes(root.transform);
            if (made.Make(item))
            {
                made.Paint(PlayerTestLevelBuilder.ShapeLays.TryGetValue(item, out (float length, Quaternion lay) size) ? size.length : PlayerTestLevelBuilder.HeldLengths.TryGetValue(item, out float held) ? held : 0.25f);
                return root;
            }

            Object.DestroyImmediate(root);
            return null;
        }

        private bool Make(string item)
        {
            switch (item)
            {
                case "ThrowingKnife": case "ThrowingAxe": case "Javelin": case "HuntingSpear": case "EmptyBottle":
                    Painted(item, 1f, Quaternion.LookRotation(Vector3.up, Vector3.left));
                    return true;
                case "Rock": Painted(item, 0.07f, Quaternion.Euler(-14f, 20f, 8f)); return true;
                case "SmokeBomb": Painted(item, 0.159f, Tilt * Standing); return true;
                case "HolyWater": Painted(item, 0.152f, Tilt * Standing); return true;
                case "Firebomb": Firebomb(); return true;
                case "PowderGrenade": Grenade(); return true;
                case "Whetstone": Whetstone(); return true;
                case "IronIngot": Ingot(); return true;
                case "ScrapMetal": Scrap(); return true;
                case "CopperCoins": Coins(Surface.Copper, 5); return true;
                case "SilverCoins": Coins(Surface.Silver, 6); return true;
                case "GoldCoins": Coins(Surface.Gold, 9); return true;
                case "GoldRing": JewelRing(Surface.Gold, Surface.RedGem); return true;
                case "Commander'sSignet": JewelRing(Surface.Silver, Surface.BlueGem); return true;
                case "Cat's-eyeStone": Pendant(); return true;
                case "Surveyor'sLantern": Lantern(); return true;
                case "Halloran'sSeal": SealStamp(); return true;
                case "Prospector'sLodestone": Lodestone(); return true;
                case "Wolf's-toothCharm": Tooth(true); return true;
                case "HoundFang": Tooth(false); return true;
                case "Abbot'sHandbell": Bell(); return true;
                case "Grave-saltPouch": Pouch(Surface.Linen, Vector3.zero, 1f); return true;
                case "Bandage": Bandage(); return true;
                case "Cloth": Folded(); return true;
                case "TannedHide": Hide(); return true;
                case "ArmourPatches": Patches(); return true;
                case "CleaningKit": CleaningKit(); return true;
                case "PowderandShot": PowderAndShot(); return true;
                case "Bitterroot": Bitterroot(); return true;
                case "HealthPotion": HealthPotion(false); return true;
                case "StrongPotion": StrongPotion(false); return true;
                case "HeldHealthPotion": HealthPotion(true); return true;
                case "HeldStrongPotion": StrongPotion(true); return true;
                case "HeldBandage": HeldBandage(); return true;
                case "HeldCloth": HeldCloth(); return true;
                case "HeldPatch": HeldPatch(); return true;
                case "HeldRag": HeldRag(); return true;
                case "HeldWhetstone": HeldWhetstone(); return true;
                case "GraveDust": GraveDust(); return true;
                case "Saltpetre": Saltpetre(); return true;
                case "Blackwood": Blackwood(); return true;
                case "AncientRelic": Relic(); return true;
                case "BoneCharm": BoneCharm(); return true;
                case "BrassCandlestick": Candlestick(); return true;
                case "OldIronKey": Key(); return true;
                case "ExpeditionJournal": Book(Surface.Leather, Surface.Brass, 0); return true;
                case "WaterloggedHymnal": Book(Surface.RedWool, Surface.Silver, 1); return true;
                case "DrownedLedger": Book(Surface.Wool, Surface.DarkIron, 2); return true;
                case "GarrisonRoll": Scroll(false); return true;
                case "SmugglersChart": Scroll(true); return true;
                case "PowderHorn": Horn(); return true;
                case "SilverChalice": Chalice(); return true;
                case "SmugglersSatchel": Satchel(); return true;
                default: return false;
            }
        }

        // ------------------------------------------------------------ Building blocks

        private static Quaternion Tilt => Quaternion.Euler(-6f, 0f, -10f);

        /// <summary>Turns a model made pointing ahead to stand up, its front to the viewer.</summary>
        private static Quaternion Standing => Quaternion.LookRotation(Vector3.up, Vector3.forward);

        /// <summary>Joins everything made so far into one painted mesh, painted at its real size.</summary>
        private void Paint(float length)
        {
            if (_faces.Count == 0)
            {
                return;
            }

            var bounds = new Bounds(_faces[0].A, Vector3.zero);
            foreach (Face face in _faces)
            {
                bounds.Encapsulate(face.A);
                bounds.Encapsulate(face.B);
                bounds.Encapsulate(face.C);
            }

            float unit = length / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var shape = new PaintedShape();
            int part = -1;
            foreach (Face face in _faces)
            {
                if (face.Part != part)
                {
                    part = face.Part;
                    shape.Part(face.Along);
                }

                shape.Triangle(face.Surface, face.A * unit, face.B * unit, face.C * unit, face.Outward);
            }

            Mesh mesh = shape.Finish("Painted");
            mesh.hideFlags = HideFlags.DontSave;
            var made = new GameObject("Painted", typeof(MeshFilter), typeof(MeshRenderer));
            made.transform.SetParent(_root, false);
            made.transform.SetAsFirstSibling();
            made.transform.localScale = Vector3.one / unit;
            made.GetComponent<MeshFilter>().sharedMesh = mesh;
            made.GetComponent<MeshRenderer>().sharedMaterial = PaintedSurfaces.Materials()[0];
            _faces.Clear();
        }

        /// <summary>A painted model (0.12.2), made in metres; <paramref name="unit"/> is how many metres one unit of these shapes is.</summary>
        private void Painted(string name, float unit, Quaternion turn)
        {
            var part = new GameObject("Painted", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(_root, false);
            part.transform.localRotation = turn;
            part.transform.localScale = Vector3.one / unit;
            part.GetComponent<MeshFilter>().sharedMesh = PaintedWeapons.Make()[name];
            part.GetComponent<MeshRenderer>().sharedMaterial = PaintedSurfaces.Materials()[0];
        }

        /// <summary>A shape turned on a lathe: (radius, height) from the bottom up.</summary>
        private void Turned(Surface surface, int sides, Vector3 at, params (float r, float y)[] profile) => Turned(surface, sides, at, Quaternion.identity, profile);

        private void Turned(Surface surface, int sides, Vector3 at, Quaternion turn, params (float r, float y)[] profile)
        {
            Lathe(sides, profile, (a, b, c, d, outward) => Quad(surface, at + turn * a, at + turn * b, at + turn * c, at + turn * d, turn * outward, turn * Vector3.up));
            _part++;
        }

        /// <summary>A flame, which gives its own light.</summary>
        private void Flame(Color colour, Vector3 at, Quaternion turn, params (float r, float y)[] profile)
        {
            Lathe(6, profile, (a, b, c, d, outward) =>
            {
                Lit(a, b, c, outward);
                Lit(a, c, d, outward);
            });
            var mesh = new Mesh { name = "Flame", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(_points);
            var order = new int[_points.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            mesh.SetTriangles(order, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            _points.Clear();
            var part = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(_root, false);
            part.transform.SetLocalPositionAndRotation(at, turn);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { hideFlags = HideFlags.DontSave };
            material.SetColor("_BaseColor", colour);
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void Lit(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude > 1e-12f)
            {
                bool turned = Vector3.Dot(normal, outward) < 0f;
                _points.Add(a);
                _points.Add(turned ? c : b);
                _points.Add(turned ? b : c);
            }
        }

        private static void Lathe(int sides, (float r, float y)[] profile, System.Action<Vector3, Vector3, Vector3, Vector3, Vector3> quad)
        {
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                (float r, float y) a = profile[i], b = profile[i + 1];
                for (int s = 0; s < sides; s++)
                {
                    float from = (s + 0.5f) * Mathf.PI * 2f / sides, to = (s + 1.5f) * Mathf.PI * 2f / sides, mid = (from + to) * 0.5f;
                    var out1 = new Vector3(Mathf.Cos(from), 0f, Mathf.Sin(from));
                    var out2 = new Vector3(Mathf.Cos(to), 0f, Mathf.Sin(to));
                    Vector3 outward = new Vector3(Mathf.Cos(mid), 0f, Mathf.Sin(mid)) * (b.y - a.y) + Vector3.up * (a.r - b.r);
                    quad(out1 * a.r + Vector3.up * a.y, out2 * a.r + Vector3.up * a.y, out2 * b.r + Vector3.up * b.y, out1 * b.r + Vector3.up * b.y, outward);
                }
            }
        }

        /// <summary>A block, its top narrower or wider than its foot by <paramref name="taper"/>.</summary>
        private void Brick(Surface surface, Vector3 at, Vector3 size, float taper, Quaternion turn)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(int x, int y, int z) => at + turn * new Vector3(x * h.x * (y > 0 ? taper : 1f), y * h.y, z * h.z * (y > 0 ? taper : 1f));
            Vector3 along = turn * (size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward);
            Quad(surface, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), turn * Vector3.back, along);
            Quad(surface, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), turn * Vector3.forward, along);
            Quad(surface, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), turn * Vector3.left, along);
            Quad(surface, P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), turn * Vector3.right, along);
            Quad(surface, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), turn * Vector3.up, along);
            Quad(surface, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), turn * Vector3.down, along);
            _part++;
        }

        /// <summary>A flat piece with a ridge down its middle: how far it reaches left and right at each height.</summary>
        private void Blade(Surface surface, float thick, Vector3 at, Quaternion turn, params (float y, float left, float right)[] stations)
        {
            for (int i = 0; i + 1 < stations.Length; i++)
            {
                (float y, float left, float right) a = stations[i], b = stations[i + 1];
                foreach (int face in new[] { -1, 1 })
                {
                    float za = a.left + a.right > 0f ? thick * face : 0f, zb = b.left + b.right > 0f ? thick * face : 0f;
                    Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
                    Quad(surface, P(-a.left, a.y, 0f), P(0f, a.y, za), P(0f, b.y, zb), P(-b.left, b.y, 0f), turn * new Vector3(-0.3f, 0f, face), turn * Vector3.up);
                    Quad(surface, P(a.right, a.y, 0f), P(0f, a.y, za), P(0f, b.y, zb), P(b.right, b.y, 0f), turn * new Vector3(0.3f, 0f, face), turn * Vector3.up);
                }
            }

            _part++;
        }

        /// <summary>A ring facing the viewer.</summary>
        private void Ring(Surface surface, Vector3 at, float radius, float thick, Quaternion turn, int segments = 10) => Ring(surface, at, radius, radius, thick, turn, segments);

        private void Ring(Surface surface, Vector3 at, float wide, float tall, float thick, Quaternion turn, int segments)
        {
            const int Around = 6;
            for (int s = 0; s < segments; s++)
            {
                Vector3 Spoke(float segment)
                {
                    float a = segment * Mathf.PI * 2f / segments;
                    return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                }

                Vector3 P(int segment, int step)
                {
                    float b = step * Mathf.PI * 2f / Around;
                    Vector3 spoke = Spoke(segment);
                    return at + turn * (new Vector3(spoke.x * wide, spoke.y * tall, 0f) + spoke * (Mathf.Cos(b) * thick) + Vector3.forward * (Mathf.Sin(b) * thick));
                }

                Vector3 way = turn * new Vector3(-Spoke(s + 0.5f).y, Spoke(s + 0.5f).x, 0f);
                for (int k = 0; k < Around; k++)
                {
                    float bm = (k + 0.5f) * Mathf.PI * 2f / Around;
                    Quad(surface, P(s, k), P(s + 1, k), P(s + 1, k + 1), P(s, k + 1), turn * (Spoke(s + 0.5f) * Mathf.Cos(bm) + Vector3.forward * Mathf.Sin(bm)), way);
                }
            }

            _part++;
        }

        /// <summary>A loop of cord, taller than wide.</summary>
        private void Loop(Vector3 at, float wide, float tall, Surface surface = Surface.Cord) => Ring(surface, at, wide, tall, 0.045f, Quaternion.identity, 16);

        /// <summary>A round length bending through a run of places, as thick as given at each.</summary>
        private void Tube(Surface surface, int sides, params (Vector3 at, float r)[] run)
        {
            var rings = new Vector3[run.Length][];
            Vector3 across = Vector3.zero;
            for (int i = 0; i < run.Length; i++)
            {
                Vector3 way = (run[Mathf.Min(i + 1, run.Length - 1)].at - run[Mathf.Max(i - 1, 0)].at).normalized;
                across = across == Vector3.zero ? Vector3.Cross(way, Mathf.Abs(way.z) < 0.8f ? Vector3.forward : Vector3.up).normalized : Vector3.ProjectOnPlane(across, way).normalized;
                Vector3 up = Vector3.Cross(way, across);
                rings[i] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + 0.5f) * Mathf.PI * 2f / sides;
                    rings[i][s] = run[i].at + (across * Mathf.Cos(a) + up * Mathf.Sin(a)) * run[i].r;
                }
            }

            for (int i = 0; i + 1 < run.Length; i++)
            {
                Vector3 middle = (run[i].at + run[i + 1].at) * 0.5f, along = run[i + 1].at - run[i].at;
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Quad(surface, rings[i][s], rings[i][n], rings[i + 1][n], rings[i + 1][s], (rings[i][s] + rings[i][n] + rings[i + 1][n] + rings[i + 1][s]) * 0.25f - middle, along);
                }
            }

            for (int s = 1; s + 1 < sides; s++)
            {
                Triangle(surface, rings[0][0], rings[0][s], rings[0][s + 1], run[0].at - run[1].at, Vector3.up);
                int last = run.Length - 1;
                Triangle(surface, rings[last][0], rings[last][s], rings[last][s + 1], run[last].at - run[last - 1].at, Vector3.up);
            }

            _part++;
        }

        /// <summary>A sheet as wide as given (along x), following a line of (y, z), its ends ragged by the amounts given.</summary>
        private void Sheet(Surface surface, Vector3 at, Quaternion turn, float wide, float thick, params (float y, float z, float left, float right)[] line)
        {
            Vector3 Out(int i)
            {
                (float y, float z, float, float) a = line[Mathf.Max(i - 1, 0)], b = line[Mathf.Min(i + 1, line.Length - 1)];
                return new Vector3(0f, b.z - a.z, a.y - b.y).normalized;
            }

            Vector3 P(int i, int side, int face)
            {
                (float y, float z, float left, float right) = line[i];
                return at + turn * (new Vector3(side < 0 ? -wide * 0.5f + left : wide * 0.5f - right, y, z) + Out(i) * (thick * 0.5f * face));
            }

            for (int i = 0; i + 1 < line.Length; i++)
            {
                foreach (int face in new[] { -1, 1 })
                {
                    Quad(surface, P(i, -1, face), P(i, 1, face), P(i + 1, 1, face), P(i + 1, -1, face), turn * ((Out(i) + Out(i + 1)) * face), turn * Vector3.right);
                }

                foreach (int side in new[] { -1, 1 })
                {
                    Quad(surface, P(i, side, -1), P(i, side, 1), P(i + 1, side, 1), P(i + 1, side, -1), turn * (Vector3.right * side), turn * Vector3.up);
                }
            }

            foreach (int end in new[] { 0, line.Length - 1 })
            {
                var way = new Vector3(0f, line[end].y - line[end == 0 ? 1 : end - 1].y, line[end].z - line[end == 0 ? 1 : end - 1].z);
                Quad(surface, P(end, -1, -1), P(end, 1, -1), P(end, 1, 1), P(end, -1, 1), turn * way, turn * Vector3.right);
            }

            _part++;
        }

        private void Rock(Surface surface, Vector3 at, Vector3 size, int seed)
        {
            const int Sides = 8;
            const int Rows = 5;
            var random = new System.Random(seed);
            Quaternion turn = Quaternion.Euler(-14f, 20f, 8f);
            var grid = new Vector3[Rows + 1, Sides];
            for (int row = 0; row <= Rows; row++)
            {
                float up = Mathf.PI * (row / (float)Rows - 0.5f);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    float rough = row == 0 || row == Rows ? 0.94f : 0.84f + 0.2f * (float)random.NextDouble();
                    grid[row, s] = Vector3.Scale(new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)) * rough, size);
                }
            }

            for (int row = 0; row < Rows; row++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int n = (s + 1) % Sides;
                    Vector3 middle = (grid[row, s] + grid[row, n] + grid[row + 1, n] + grid[row + 1, s]) * 0.25f;
                    Quad(surface, at + turn * grid[row, s], at + turn * grid[row, n], at + turn * grid[row + 1, n], at + turn * grid[row + 1, s], turn * middle, Vector3.right);
                }
            }

            _part++;
        }

        private void Quad(Surface surface, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Vector3 along)
        {
            Triangle(surface, a, b, c, outward, along);
            Triangle(surface, a, c, d, outward, along);
        }

        private void Triangle(Surface surface, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, Vector3 along)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude > 1e-12f)
            {
                _faces.Add(new Face { A = a, B = b, C = c, Outward = outward, Along = along, Surface = surface, Part = _part });
            }
        }
    }
}
