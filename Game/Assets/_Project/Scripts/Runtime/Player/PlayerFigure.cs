using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.World;
using UnityEngine;
using Limb = Deepfall.Enemies.EnemyRig.Limb;

namespace Deepfall.Player
{
    /// <summary>
    /// A player's body as others see it (0.6.10): a person wearing what that player has on, with their weapon in hand,
    /// moved in code from a <see cref="FigureSignal"/>. The body is the game's own person (0.12.3), or a jointed
    /// greybox one with the same bones for tests, and both move alike. It only shows: nothing here can be hit.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class PlayerFigure : MonoBehaviour
    {
        /// <summary>The game's own person, among the resources.</summary>
        public const string ModelPath = "Figures/Adventurer";

        public static GameObject Person => Resources.Load<GameObject>(ModelPath);

        /// <summary>Under the figure's root, facing its way, at its feet.</summary>
        [SerializeField] private Transform body;
        [Tooltip("The jointed greybox person, for tests.")]
        [SerializeField] private Transform greybox;
        [Tooltip("Greybox parts that take the player's colour.")]
        [SerializeField] private Renderer[] clothes = new Renderer[0];
        [Tooltip("Holds the weapons; moved with the right hand.")]
        [SerializeField] private Transform grip;
        [Tooltip("One for each WeaponVisual, in order. Fists have none.")]
        [SerializeField, Optional] private GameObject[] weapons = new GameObject[0];
        [SerializeField] private CapeFigure cape;
        [Tooltip("Where the cape hangs from; follows the chest.")]
        [SerializeField] private Transform capeShoulders;
        [SerializeField] private Material sashMaterial;

        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        private sealed class Bone
        {
            public Transform Joint;
            /// <summary>How it is turned at rest, seen from the body.</summary>
            public Quaternion Rest;
            /// <summary>For fingers: the way it turns as the hand closes, and how it sits when open.</summary>
            public Vector3 CurlAxis;
            /// <summary>The way it turns to lie against its neighbour, and which joint of the finger it is (0.15.1).</summary>
            public Vector3 SideAxis;
            public int Part;
            public Quaternion Local;
            /// <summary>For thumbs: how it sits wrapped round a handle, over the fingers (0.14.8).</summary>
            public Quaternion Closed;
            /// <summary>For thumbs: how it lies across the fingers of an empty fist (0.15.1).</summary>
            public Quaternion Fist;
            /// <summary>For thumbs: what the whole of it swings about, seen from the hand.</summary>
            public Vector3 UpAxis;
            public Vector3 OutAxis;
            public bool Thumb;
        }

        private readonly List<Bone> _spine = new List<Bone>();
        private readonly List<Bone> _fingersL = new List<Bone>();
        private readonly List<Bone> _fingersR = new List<Bone>();
        private readonly Dictionary<string, GameObject> _pieces = new Dictionary<string, GameObject>();
        private readonly List<Renderer> _sash = new List<Renderer>();
        private Bone _hips;
        private Bone _neck;
        private Bone _head;
        private Limb _armL;
        private Limb _armR;
        private Limb _legL;
        private Limb _legR;
        private Vector3 _hipsAt;
        private FigureGear _gear;
        private Color _colour = Color.white;
        private int _face;
        private FigureSkins _skins;

        /// <summary>How many people there are to be (0.12.3).</summary>
        public const int People = 5;
        private bool _bound;

        public Transform Head => _head != null ? _head.Joint : transform;
        public CapeFigure Cape => cape;
        public bool IsBound => _bound;

        /// <summary>True when it has a real body, rather than the greybox one.</summary>
        public bool IsPerson { get; private set; }

        /// <summary>Whether it can be seen.</summary>
        public bool Shown
        {
            get => body.gameObject.activeSelf;
            set
            {
                if (body.gameObject.activeSelf != value)
                {
                    body.gameObject.SetActive(value);
                }
            }
        }

        public void Configure(Transform body, Transform greybox, Renderer[] clothes, Transform grip, GameObject[] weapons, CapeFigure cape, Transform capeShoulders, Material sash)
        {
            this.body = body;
            this.greybox = greybox;
            this.clothes = clothes;
            this.grip = grip;
            this.weapons = weapons;
            this.cape = cape;
            this.capeShoulders = capeShoulders;
            sashMaterial = sash;
        }

        /// <summary>Gives the figure its body: this person (see <see cref="Person"/>), or the greybox one for null.</summary>
        public void Bind(GameObject prefab)
        {
            if (_bound)
            {
                return;
            }

            Transform model = greybox;
            if (prefab != null)
            {
                Transform made = Instantiate(prefab, body, false).transform;
                made.name = "Adventurer";
                if (FindBones(made))
                {
                    model = made;
                    IsPerson = true;
                    _skins = made.GetComponent<FigureSkins>();
                    greybox.gameObject.SetActive(false);
                    foreach (SkinnedMeshRenderer skin in made.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        _pieces[skin.name] = skin.gameObject;
                    }
                }
                else
                {
                    Debug.LogWarning("DEEPFALL: the person has no bones to move; using the greybox one.");
                    made.gameObject.SetActive(false);
                }
            }

            if (!IsPerson && !FindBones(model))
            {
                Debug.LogError("DEEPFALL: the greybox figure is missing bones.");
                return;
            }

            _bound = true;
            HangCape();
            if (IsPerson)
            {
                AddSash();
            }

            ResetMotion();
            Dress();
            Colour(_colour);
        }

        private bool FindBones(Transform model)
        {
            var found = new Dictionary<string, Transform>();
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                found[bone.name] = bone;
            }

            Transform Get(string name) => found.TryGetValue(name, out Transform bone) ? bone : null;
            Transform hips = Get("spine_01"), neck = Get("neck"), head = Get("head");
            Transform upperL = Get("upperarm_l"), upperR = Get("upperarm_r"), legL = Get("upperleg_l"), legR = Get("upperleg_r");
            if (hips == null || neck == null || head == null || upperL == null || upperR == null || legL == null || legR == null)
            {
                return false;
            }

            Limb armL = EnemyRig.Chain(upperL, "forearm", "hand");
            Limb armR = EnemyRig.Chain(upperR, "forearm", "hand");
            Limb thighL = EnemyRig.Chain(legL, "shin", "foot");
            Limb thighR = EnemyRig.Chain(legR, "shin", "foot");
            if (armL == null || armR == null || thighL == null || thighR == null)
            {
                return false;
            }

            _armL = armL;
            _armR = armR;
            _shoulderL = _armL.Upper.localPosition;
            _shoulderR = _armR.Upper.localPosition;
            _legL = thighL;
            _legR = thighR;
            _hips = Remember(hips);
            _neck = Remember(neck);
            _head = Remember(head);
            _hipsAt = body.InverseTransformPoint(hips.position);
            _spine.Clear();
            foreach (string name in new[] { "spine_02", "spine_03", "spine_04" })
            {
                if (Get(name) != null)
                {
                    _spine.Add(Remember(Get(name)));
                }
            }

            foreach (Limb limb in new[] { _armL, _armR, _legL, _legR })
            {
                limb.EndRestInBody = body.InverseTransformPoint(limb.End.position);
                limb.EndRotationInBody = Quaternion.Inverse(body.rotation) * limb.End.rotation;
                limb.UpperRest = limb.Upper.localRotation;
                limb.LowerRest = limb.Lower.localRotation;
            }

            RememberArm(_armL, _restL, -1f);
            RememberArm(_armR, _restR, 1f);

            FindFingers(_armL.End, _fingersL, new Vector3(0f, 0f, 1f));
            FindFingers(_armR.End, _fingersR, new Vector3(0f, 0f, -1f));
            return true;
        }

        private Bone Remember(Transform joint) => new Bone
        {
            Joint = joint,
            Rest = Quaternion.Inverse(body.rotation) * joint.rotation,
            Local = joint.localRotation,
        };

        /// <summary>The arms are held out at rest, palms down, so every finger closes about the way the body faces.</summary>
        private void FindFingers(Transform hand, List<Bone> fingers, Vector3 axis)
        {
            fingers.Clear();
            Transform before = null;
            Quaternion wrapped = Quaternion.identity;
            Quaternion folded = Quaternion.identity;
            foreach (Transform joint in hand.GetComponentsInChildren<Transform>(true))
            {
                if (joint == hand || !(joint.name.StartsWith("index") || joint.name.StartsWith("middle") || joint.name.StartsWith("ring") ||
                                       joint.name.StartsWith("pinky") || joint.name.StartsWith("thumb")))
                {
                    continue;
                }

                Bone bone = Remember(joint);
                bone.CurlAxis = Quaternion.Inverse(joint.rotation) * (body.rotation * axis);
                bone.SideAxis = Quaternion.Inverse(joint.rotation) * (body.rotation * new Vector3(0f, -axis.z, 0f));
                bone.Part = joint.name.Contains("_01") ? 0 : joint.name.Contains("_02") ? 1 : 2;
                if (joint.name.StartsWith("thumb"))
                {
                    // The thumb goes the other way about: down beside the handle, then forward beneath it, over the fingers.
                    float side = -axis.z;
                    int part = joint.name.Contains("_01") ? 0 : joint.name.Contains("_02") ? 1 : 2;
                    Vector3 rest = joint.childCount > 0 ? Quaternion.Inverse(body.rotation) * (joint.GetChild(0).position - joint.position) : new Vector3(side * 0.024f, -0.007f, 0.011f);
                    Vector3 to = part == 0 ? new Vector3(0.42f, -0.78f, 0.46f) : part == 1 ? new Vector3(0.84f, -0.5f, 0.12f) : new Vector3(0.97f, 0.12f, -0.2f);
                    Vector3 over = part == 0 ? new Vector3(0.7f, -0.67f, 0.3f) : part == 1 ? new Vector3(0.62f, -0.5f, -0.6f) : new Vector3(0.05f, 0.05f, -1f);
                    to.x *= side;
                    over.x *= side;
                    Quaternion own = body.rotation * Quaternion.FromToRotation(rest, to) * Quaternion.Inverse(body.rotation) * joint.rotation;
                    Quaternion across = body.rotation * Quaternion.FromToRotation(rest, over) * Quaternion.Inverse(body.rotation) * joint.rotation;
                    bone.Thumb = true;
                    bone.UpAxis = Quaternion.Inverse(joint.parent.rotation) * (body.rotation * Vector3.left);
                    bone.OutAxis = Quaternion.Inverse(joint.parent.rotation) * (body.rotation * new Vector3(0f, 0f, side));
                    bone.Closed = Quaternion.Inverse(part == 0 || before == null ? joint.parent.rotation : wrapped) * own;
                    bone.Fist = Quaternion.Inverse(part == 0 || before == null ? joint.parent.rotation : folded) * across;
                    folded = across;
                    before = joint;
                    wrapped = own;
                }

                fingers.Add(bone);
            }
        }

        /// <summary>The cape hangs from the chest, wherever the chest goes.</summary>
        private void HangCape()
        {
            Transform chest = _spine.Count > 0 ? _spine[_spine.Count - 1].Joint : _hips.Joint;
            var hook = new GameObject("CapeHook").transform;
            hook.SetPositionAndRotation(body.position, body.rotation);
            hook.SetParent(chest, true);
            capeShoulders.SetParent(hook, true);
            if (IsPerson)
            {
                cape.Fit(0.17f, 0.2f);
                FitCape();
            }
        }

        /// <summary>How far behind the middle each chest piece reaches at its thickest, in metres.</summary>
        private static float BackOf(int chest) => chest switch
        {
            0 => 0.182f,
            4 => 0.213f,
            _ => 0.196f,
        };

        /// <summary>Lays the cape on top of the shoulders and just clear of the back of whatever is worn.</summary>
        private void FitCape() =>
            capeShoulders.localPosition = new Vector3(0f, 1.535f, -0.012f - BackOf(_gear.Chest) * (_skins != null && _skins.IsWoman(_face) ? 0.86f : 1f));

        // ------------------------------------------------------------------ Gear

        /// <summary>
        /// Whether to wear the sash and armbands that tell friends apart. Alone, they only go with armour, so that a player
        /// with nothing on looks it (0.10.4).
        /// </summary>
        public bool Marked
        {
            get => _marked;
            set
            {
                if (_marked != value)
                {
                    _marked = value;
                    if (_bound)
                    {
                        Dress();
                    }
                }
            }
        }

        private bool _marked = true;

        /// <summary>Puts on what the player wears and gives them their weapon.</summary>
        public void Wear(FigureGear gear)
        {
            if (gear.Weapon != _gear.Weapon || gear.Pair != _gear.Pair)
            {
                Rehold();
            }

            _gear = gear;
            if (_bound)
            {
                Dress();
            }
        }

        private void Dress()
        {
            FindGrips();
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] == null)
                {
                    continue;
                }

                bool held = i == _gear.Weapon && !_stowed;
                if (weapons[i].activeSelf != held)
                {
                    weapons[i].SetActive(held);
                }

                if (held)
                {
                    HeldModel.Show(weapons[i], _gear.Model, _gear.Grade);
                }
            }

            ArmLeft();
            if (Paired)
            {
                HeldModel.Show(leftPistol, _gear.LeftModel, _gear.LeftGrade);
            }

            if (!IsPerson)
            {
                return;
            }

            foreach (KeyValuePair<string, GameObject> piece in _pieces)
            {
                if (piece.Key != Cut("Body"))
                {
                    piece.Value.SetActive(false);
                }
            }

            Show("Body");
            if (_skins != null)
            {
                _skins.Show(_face, _pieces[Cut("Body")], _pieces[Cut("Feet")]);
                _skins.ShowHands(_face, _pieces[Cut("Hands")]);
                SetShoulders(_skins.Narrower(_face));
            }

            FitCape();

            // An empty slot shows the rags beneath (0.12.3).
            bool helmed = PutOn(FigurePart.Head, _gear.Head);
            bool armoured = PutOn(FigurePart.Chest, _gear.Chest);
            if (!armoured)
            {
                Show("Shirt");
                Show("Sleeves");
            }

            if (PutOn(FigurePart.Hands, _gear.Hands))
            {
                // The linen goes on up the arm from inside the cuff, so no bare skin shows below a short sleeve (0.15.3).
                Show(WrapsUnder);
                if (_gear.Hands == 1 && _gear.Chest == LongSleeved)
                {
                    // A steel cuff goes inside the coat's sleeve.
                    _pieces[Cut("Hands 1")].SetActive(false);
                    Show(ShortGauntlets);
                    HeldModel.ShowGrade(_pieces[Cut(ShortGauntlets)], _gear.WornGrade(FigurePart.Hands));
                }
            }
            else
            {
                Show("Hands");
                Show(Wraps);
            }

            if (!PutOn(FigurePart.Legs, _gear.Legs))
            {
                Show("Breeches");
            }

            if (!PutOn(FigurePart.Boots, _gear.Boots))
            {
                Show("Feet");
            }

            // A closed helm has only the eyes behind it.
            if (!helmed || !FigureGear.HidesFace(_gear.Head))
            {
                Show($"Face {_face + 1}");
                Show($"Beard {_face + 1}");
            }

            if (!helmed)
            {
                Show($"Hair {_face + 1}");
            }

            foreach (Renderer cloth in _sash)
            {
                bool other = cloth.name.StartsWith(armoured ? "Belt 0" : "Belt 1") ||
                             (cloth.name.StartsWith("Belt") && cloth.name != Cut(cloth.name.Substring(0, 6)));
                cloth.gameObject.SetActive((_marked || armoured) && !other);
            }
        }

        /// <summary>Strips of linen round the forearms, worn when there are no gloves (0.12.1).</summary>
        public const string Wraps = "Wraps";
        public const string WrapsUnder = "Wraps Under";
        public const string ShortGauntlets = "Hands 1 Short";
        /// <summary>The coat, whose sleeves reach the wrist.</summary>
        private const byte LongSleeved = 3;

        /// <summary>Puts on a piece of armour as well made as it is, and says whether there is one to show.</summary>
        private bool PutOn(FigurePart part, byte look)
        {
            string piece = FigureGear.PieceOf(part, look);
            if (look == 0 || !Show(piece))
            {
                return false;
            }

            HeldModel.ShowGrade(_pieces[Cut(piece)], _gear.WornGrade(part));
            return true;
        }

        /// <summary>The piece as it is cut for whoever this is: a woman's are made to her own shape.</summary>
        private string Cut(string piece)
        {
            string hers = piece + " F";
            return _skins != null && _skins.IsWoman(_face) && _pieces.ContainsKey(hers) ? hers : piece;
        }

        /// <summary>Brings the arms in to suit a narrower build.</summary>
        private void SetShoulders(float narrower)
        {
            if (Mathf.Approximately(narrower, _narrower))
            {
                return;
            }

            Vector3 closer = Vector3.right * (narrower - _narrower);
            _narrower = narrower;
            _shoulderL += closer;
            _shoulderR -= closer;
            _armL.Upper.localPosition += closer;
            _armR.Upper.localPosition -= closer;
        }

        private float _narrower;

        private bool Show(string piece)
        {
            if (!_pieces.TryGetValue(Cut(piece), out GameObject found))
            {
                return false;
            }

            found.SetActive(true);
            return true;
        }

        // ------------------------------------------------------------------ Colour

        /// <summary>The player's colour, on their sash and armbands (or the greybox one's clothes), and a face to go with it.</summary>
        public void Colour(Color colour, int face)
        {
            _face = Mathf.Abs(face) % People;
            Colour(colour);
            if (_bound)
            {
                Dress();
            }
        }

        private void Colour(Color colour)
        {
            _colour = colour;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColour, colour);
            foreach (Renderer part in clothes)
            {
                part.SetPropertyBlock(block);
            }

            // Plain cloth in the player's colour, whatever the piece's own pattern.
            block.SetTexture(BaseMap, Texture2D.whiteTexture);
            foreach (Renderer part in _sash)
            {
                part.SetPropertyBlock(block);
            }
        }

        private void AddSash()
        {
            foreach (KeyValuePair<string, GameObject> piece in _pieces)
            {
                if (piece.Key.StartsWith("Belt"))
                {
                    _sash.Add(piece.Value.GetComponent<Renderer>());
                }
            }

            foreach (Limb arm in new[] { _armL, _armR })
            {
                GameObject band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                band.name = "Armband";
                Collider solid = band.GetComponent<Collider>();
                if (Application.isPlaying)
                {
                    Destroy(solid);
                }
                else
                {
                    DestroyImmediate(solid);
                }

                Vector3 along = arm.Lower.position - arm.Upper.position;
                band.transform.SetPositionAndRotation(arm.Upper.position + along * 0.66f, Quaternion.FromToRotation(Vector3.up, along));
                band.transform.localScale = new Vector3(0.142f, 0.03f, 0.142f);
                band.transform.SetParent(arm.Upper, true);
                var cloth = band.GetComponent<Renderer>();
                cloth.sharedMaterial = sashMaterial;
                _sash.Add(cloth);
            }
        }
    }
}
