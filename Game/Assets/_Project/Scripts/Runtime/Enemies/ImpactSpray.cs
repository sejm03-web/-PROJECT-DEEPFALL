using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// What a blow knocks loose (0.6.9): blood, or chips and dust from bones, thrown the way the blow went and marking
    /// the floor where it lands. All of it is drawn by one object, however many pieces are in the air.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ImpactSpray : MonoBehaviour
    {
        private enum Kind { Blood, Chip, Dust }

        private struct Piece
        {
            public Kind Kind;
            public Vector3 At;
            public Vector3 Velocity;
            public Quaternion Turn;
            public Vector3 Spin;
            public float Size;
            public float Age;
            public float Life;
            public float Floor;
            public bool Marks;
            public bool Landed;
        }

        private const int MaxPieces = 220;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static ImpactSpray _instance;
        private static Material _blood;
        private static Material _bone;
        private static Mesh _shard;

        private readonly List<Piece> _pieces = new List<Piece>();

        /// <summary>How many pieces a blow of this strength throws.</summary>
        public static int PiecesFor(float impact, bool killed) => Mathf.RoundToInt(Mathf.Lerp(7f, 20f, Mathf.Clamp01(impact)) * (killed ? 1.5f : 1f));

        public static void Burst(DamageInfo info, bool bony, bool killed)
        {
            if (!bony && !GameSettings.Blood)
            {
                return;
            }

            if (_instance == null)
            {
                _instance = new GameObject("ImpactSpray").AddComponent<ImpactSpray>();
            }

            _instance.Throw(info, bony, killed);
        }

        private void Throw(DamageInfo info, bool bony, bool killed)
        {
            Vector3 way = info.Direction.normalized;
            float force = Mathf.Lerp(1.6f, 4.2f, Mathf.Clamp01(info.Impact));
            float floor = Physics.Raycast(info.Point + Vector3.up * 0.1f, Vector3.down, out RaycastHit ground, 4f, 1, QueryTriggerInteraction.Ignore)
                ? ground.point.y
                : info.Point.y - 1.5f;
            int count = PiecesFor(info.Impact, killed);
            for (int i = 0; i < count && _pieces.Count < MaxPieces; i++)
            {
                Kind kind = !bony ? Kind.Blood : i % 3 == 0 ? Kind.Dust : Kind.Chip;
                Vector3 velocity = (way + Random.insideUnitSphere * 0.55f + Vector3.up * 0.35f) * (force * Random.Range(0.35f, 1.1f));
                _pieces.Add(new Piece
                {
                    Kind = kind,
                    At = info.Point + Random.insideUnitSphere * (kind == Kind.Dust ? 0.16f : 0.06f),
                    Velocity = kind == Kind.Dust ? velocity * 0.7f : velocity,
                    Turn = Random.rotation,
                    Spin = Random.insideUnitSphere * 720f,
                    Size = kind == Kind.Dust ? Random.Range(0.012f, 0.03f) : kind == Kind.Chip ? Random.Range(0.02f, 0.055f) : Random.Range(0.012f, 0.035f),
                    Life = kind == Kind.Dust ? Random.Range(0.35f, 0.6f) : kind == Kind.Chip ? Random.Range(3f, 6f) : 2f,
                    Floor = floor,
                    Marks = i % 5 == 0,
                });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _pieces.Count - 1; i >= 0; i--)
            {
                Piece piece = _pieces[i];
                piece.Age += dt;
                if (piece.Age >= piece.Life)
                {
                    _pieces.RemoveAt(i);
                    continue;
                }

                if (!piece.Landed)
                {
                    piece.Velocity += new Vector3(0f, piece.Kind == Kind.Dust ? 0.2f : -11f, 0f) * dt;
                    piece.Velocity *= Mathf.Exp((piece.Kind == Kind.Dust ? -4f : -0.6f) * dt);
                    piece.At += piece.Velocity * dt;
                    piece.Turn = Quaternion.Euler(piece.Spin * dt) * piece.Turn;
                    if (piece.Kind != Kind.Dust && piece.At.y <= piece.Floor + 0.01f)
                    {
                        piece.At.y = piece.Floor + 0.01f;
                        if (piece.Marks)
                        {
                            BloodDrips.Splash(piece.At, piece.Kind == Kind.Blood ? Random.Range(0.1f, 0.28f) : Random.Range(0.08f, 0.16f), piece.Kind == Kind.Chip);
                        }

                        if (piece.Kind == Kind.Blood)
                        {
                            _pieces.RemoveAt(i);
                            continue;
                        }

                        piece.Landed = true;
                    }
                }

                _pieces[i] = piece;
                Draw(piece);
            }
        }

        private static void Draw(in Piece piece)
        {
            Quaternion turn = piece.Turn;
            Vector3 scale;
            switch (piece.Kind)
            {
                case Kind.Blood:
                    // Drops stretch along their flight.
                    if (piece.Velocity.sqrMagnitude > 0.01f)
                    {
                        turn = Quaternion.LookRotation(piece.Velocity);
                    }

                    scale = new Vector3(piece.Size, piece.Size, piece.Size * (1f + piece.Velocity.magnitude * 0.6f));
                    break;
                case Kind.Chip:
                    scale = new Vector3(piece.Size, piece.Size * 0.45f, piece.Size * 1.7f) * Mathf.Clamp01((piece.Life - piece.Age) * 2f);
                    break;
                default:
                    float t = piece.Age / piece.Life;
                    scale = Vector3.one * (piece.Size * Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI) * 1.4f);
                    break;
            }

            Graphics.DrawMesh(ShardMesh(), Matrix4x4.TRS(piece.At, turn, scale), piece.Kind == Kind.Blood ? Blood() : Bone(), 0, null, 0, null, false, true);
        }

        private static Material Blood()
        {
            if (_blood == null)
            {
                _blood = Make("BloodSpray", new Color(0.36f, 0.02f, 0.02f), 0.8f);
            }

            return _blood;
        }

        private static Material Bone()
        {
            if (_bone == null)
            {
                _bone = Make("BoneChips", new Color(0.6f, 0.55f, 0.43f), 0.1f);
            }

            return _bone;
        }

        private static Material Make(string name, Color colour, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader) { name = name };
            material.SetColor(BaseColorId, colour);
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }

        /// <summary>An eight-sided splinter, one unit across.</summary>
        private static Mesh ShardMesh()
        {
            if (_shard != null)
            {
                return _shard;
            }

            Vector3[] tips = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int[] corners = { 2, 4, 0, 2, 0, 5, 2, 5, 1, 2, 1, 4, 3, 0, 4, 3, 5, 0, 3, 1, 5, 3, 4, 1 };
            var vertices = new Vector3[corners.Length];
            var triangles = new int[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                vertices[i] = tips[corners[i]] * 0.5f;
                triangles[i] = i;
            }

            _shard = new Mesh { name = "Shard", vertices = vertices, triangles = triangles };
            _shard.RecalculateNormals();
            _shard.RecalculateBounds();
            return _shard;
        }
    }
}
