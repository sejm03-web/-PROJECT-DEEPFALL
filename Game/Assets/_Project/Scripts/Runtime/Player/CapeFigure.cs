using Deepfall.Core;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// The cape on a figure's back (0.6.8). A sheet of cloth since 0.6.12: gathered close round the neck and over the
    /// shoulders, widening in folds to the hem, each part swinging after the one above as the figure moves.
    /// Each cape has its own cloth, hem and mantle since 0.14.9: see <see cref="CapeLook"/>.
    /// </summary>
    public sealed class CapeFigure : MonoBehaviour
    {
        private const int Columns = 19;
        private const int Rows = 13;
        private const float Length = 1.04f;

        [SerializeField] private Transform shoulders;
        [Tooltip("Shows the cloth.")]
        [SerializeField] private MeshFilter surface;
        [Tooltip("Shows what lies over the shoulders, and the clasp.")]
        [SerializeField] private MeshFilter mantle;
        [Tooltip("The plain cloak shown when no cape is worn.")]
        [SerializeField, Optional] private GameObject plain;
        [Tooltip("Half its width where it is gathered at the shoulders, in metres.")]
        [SerializeField, Min(0.05f)] private float gathered = 0.21f;
        [Tooltip("How far it reaches forward from the back over the shoulders, where it is fastened.")]
        [SerializeField, Min(0f)] private float over = 0.15f;

        private readonly float[] _angle = new float[Rows];
        private readonly float[] _speed = new float[Rows];
        private readonly Vector3[,] _points = new Vector3[Rows, Columns];
        private Mesh _mesh;
        private Mesh _mantle;
        private Cape _shown;
        private Vector3[] _corners;
        private Glide _wind;
        private Vector3 _last;
        private float _lastYaw;
        private bool _placed;
        private float _time;

        public void Configure(Transform shoulders, MeshFilter surface, MeshFilter mantle, GameObject plain)
        {
            this.shoulders = shoulders;
            this.surface = surface;
            this.mantle = mantle;
            this.plain = plain;
        }

        /// <summary>Fits the top of the cape to the body under it.</summary>
        public void Fit(float gathered, float over)
        {
            this.gathered = gathered;
            this.over = over;
            if (_shown != null)
            {
                Dress();
            }
        }

        /// <summary>How far down the cloth a row is, in metres. The first lies over the shoulders, the second just behind them.</summary>
        private static float Down(int row) => row == 0 ? 0f : 0.04f + (row - 1f) / (Rows - 2f) * (Length - 0.04f);

        /// <summary>Puts a cape on, or takes it off (null).</summary>
        public void Show(Cape cape)
        {
            shoulders.gameObject.SetActive(cape != null);
            if (plain != null)
            {
                plain.SetActive(cape == null);
            }

            if (cape != null && cape != _shown)
            {
                _shown = cape;
                Dress();
            }
        }

        /// <summary>Makes the mantle, and finds this cape's part of the sheet.</summary>
        private void Dress()
        {
            if (_mantle != null)
            {
                DestroyImmediate(_mantle);
            }

            int cape = CapeLook.IndexOf(_shown);
            _mantle = CapeLook.MakeMantle(cape, gathered, over);
            _mantle.hideFlags = HideFlags.HideAndDontSave;
            mantle.sharedMesh = _mantle;
            if (_mesh != null)
            {
                _mesh.SetUVs(0, Places(cape));
            }
        }

        private static Vector2[] Places(int cape)
        {
            var places = new Vector2[Columns * Rows * 2];
            Rect face = CapeLook.Face(cape), lining = CapeLook.Lining(cape);
            for (int i = 0; i < Columns * Rows; i++)
            {
                float u = i % Columns / (Columns - 1f), v = 1f - Down(i / Columns) / Length;

                // Seen from behind, its left is the figure's left. The hem's shape is the same from inside.
                places[i] = CapeLook.At(face, u, v);
                places[Columns * Rows + i] = CapeLook.At(lining, u, v);
            }

            return places;
        }

        private void OnEnable() => _placed = false;

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                DestroyImmediate(_mesh);
            }

            if (_mantle != null)
            {
                DestroyImmediate(_mantle);
            }
        }

        private void LateUpdate()
        {
            if (!shoulders.gameObject.activeSelf)
            {
                _placed = false;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 at = transform.position;
            float yaw = transform.eulerAngles.y;
            Vector3 going = Vector3.zero;
            if (_placed && dt > 0f && (at - _last).sqrMagnitude < 4f)
            {
                going = Quaternion.Inverse(transform.rotation) * (at - _last) / dt;
                going.x += Mathf.DeltaAngle(_lastYaw, yaw) / dt * -0.004f;
            }

            bool settled = _placed;
            _placed = true;
            _last = at;
            _lastYaw = yaw;
            _time += dt;
            Hang(going, settled ? dt : 0f);
            Drape();
        }

        /// <summary>Hangs at rest at once, for pictures and tests.</summary>
        public void Settle()
        {
            _wind.Set(Vector3.zero);
            Hang(Vector3.zero, 0f);
            Drape();
        }

        /// <summary>How far each row swings out from the back, one after another down the cloth.</summary>
        private void Hang(Vector3 going, float dt)
        {
            Vector3 wind = _wind.Step(Vector3.ClampMagnitude(going, 7f), 9f, dt);
            Transform back = shoulders.parent;
            float bent = back != null ? Mathf.Atan2(Vector3.Dot(back.up, transform.forward), back.up.y) * Mathf.Rad2Deg : 0f;
            for (int row = 0; row < Rows; row++)
            {
                float down = row / (Rows - 1f);
                float lift = Mathf.Max(0f, wind.z) * (3f + 6.5f * down) + Mathf.Abs(wind.x) * 2f * down - Mathf.Min(0f, wind.y) * 5f * down;
                float flutter = Mathf.Sin(_time * (1.7f + wind.magnitude * 0.9f) - down * 3f) * (0.6f + wind.magnitude * 0.7f) * down;

                // Leaning forward it lies along the back; past the hips it hangs straight down again.
                float least = Mathf.Lerp(2f, -Mathf.Clamp(bent, 0f, 75f), Mathf.InverseLerp(0.5f, 0.75f, down));
                float want = Mathf.Clamp(3f + lift + flutter - bent, least, 74f);
                if (dt <= 0f)
                {
                    _angle[row] = want;
                    _speed[row] = 0f;
                    continue;
                }

                // Looser towards the hem, so a swing runs down it.
                float follow = Mathf.Lerp(16f, 7.5f, down);
                for (float left = dt; left > 0f; left -= 0.01f)
                {
                    float step = Mathf.Min(left, 0.01f);
                    _speed[row] += ((want - _angle[row]) * follow * follow - _speed[row] * 1.3f * follow) * step;
                    _angle[row] = Mathf.Max(least, _angle[row] + _speed[row] * step);
                }
            }
        }

        /// <summary>Lays the cloth out from its rows, from between the shoulders: y up, z the way the figure faces.</summary>
        private void Drape()
        {
            var spine = Vector3.zero;
            for (int row = 0; row < Rows; row++)
            {
                float down = row / (Rows - 1f);
                float radians = _angle[row] * Mathf.Deg2Rad;
                if (row > 0)
                {
                    spine += new Vector3(0f, -Mathf.Cos(radians), -Mathf.Sin(radians)) * (Down(row) - Down(row - 1));
                }

                float half = Mathf.Lerp(gathered, 0.34f, down);
                float fold = 0.026f * Mathf.SmoothStep(0f, 1f, down * 1.6f);
                float aside = -_wind.At.x * 0.035f * down * down;
                for (int column = 0; column < Columns; column++)
                {
                    float across = column / (Columns - 1f) * 2f - 1f;
                    float edge = across * across;
                    _points[row, column] = spine + new Vector3(
                        Mathf.Sin(across * 1.35f) / Mathf.Sin(1.35f) * half + aside,
                        row == Rows - 1 ? 0.012f * Mathf.Cos(across * 9f) : row == 0 ? -0.022f * edge : row == 1 ? -0.012f * edge : 0f,
                        row == 0 ? Mathf.Lerp(over * 0.55f, over * 0.9f, edge) : (row == 1 ? 0.045f : 0f) + 0.03f * edge * Mathf.Abs(across) + fold * (Mathf.Cos(across * 13f + Mathf.Sin(down * 2.4f) * 0.5f) - 1f + 0.35f * Mathf.Sin(across * 23f + 1f)));
                }
            }

            Build();
        }

        private void Build()
        {
            bool fresh = _mesh == null;
            if (fresh)
            {
                _mesh = new Mesh { name = "Cape", hideFlags = HideFlags.HideAndDontSave };
                _mesh.MarkDynamic();
                _corners = new Vector3[Columns * Rows * 2];
            }

            // Each side has its own corners, so both are lit.
            int count = 0;
            for (int side = 0; side < 2; side++)
            {
                for (int row = 0; row < Rows; row++)
                {
                    for (int column = 0; column < Columns; column++)
                    {
                        _corners[count++] = _points[row, column];
                    }
                }
            }

            _mesh.SetVertices(_corners);
            if (fresh)
            {
                Weave();
                surface.sharedMesh = _mesh;
            }

            _mesh.RecalculateNormals();
            _mesh.bounds = new Bounds(new Vector3(0f, -0.4f, -0.3f), new Vector3(2.5f, 2.5f, 2.5f));
        }

        private void Weave()
        {
            var cloth = new System.Collections.Generic.List<int>();
            for (int side = 0; side < 2; side++)
            {
                int first = side * Columns * Rows;
                for (int row = 0; row < Rows - 1; row++)
                {
                    for (int column = 0; column < Columns - 1; column++)
                    {
                        int at = first + row * Columns + column;
                        Quad(cloth, side == 0, at, at + 1, at + Columns + 1, at + Columns);
                    }
                }
            }

            _mesh.SetUVs(0, Places(_shown != null ? CapeLook.IndexOf(_shown) : 0));
            _mesh.SetTriangles(cloth, 0);
        }

        /// <summary>Corners clockwise seen from behind the figure.</summary>
        private static void Quad(System.Collections.Generic.List<int> into, bool outside, int a, int b, int c, int d)
        {
            if (outside)
            {
                into.AddRange(new[] { a, b, c, a, c, d });
            }
            else
            {
                into.AddRange(new[] { a, c, b, a, d, c });
            }
        }
    }
}
