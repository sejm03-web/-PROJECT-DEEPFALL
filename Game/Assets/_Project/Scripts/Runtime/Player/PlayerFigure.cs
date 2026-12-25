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
            /// <summary>For the end of a thumb: where its tip is, from the joint.</summary>
            public Vector3 Tip;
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
        private Deepfall.World.LooseParts _loose;
        private readonly Dictionary<string, Mesh> _whole = new Dictionary<string, Mesh>();
        private readonly Dictionary<string, WornShapes> _damaged = new Dictionary<string, WornShapes>();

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

        public void Configure(Transform body, Transform greybox, Renderer[] clothes, Transform grip, GameObject[] weapons, CapeFigure cape, Transform capeShoulders)
        {
            this.body = body;
            this.greybox = greybox;
            this.clothes = clothes;
            this.grip = grip;
            this.weapons = weapons;
            this.cape = cape;
            this.capeShoulders = capeShoulders;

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
                    _loose = made.GetComponent<Deepfall.World.LooseParts>();
                    greybox.gameObject.SetActive(false);
                    foreach (SkinnedMeshRenderer skin in made.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        _pieces[skin.name] = skin.gameObject;
                        _whole[skin.name] = skin.sharedMesh;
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
                    bone.Tip = Quaternion.Inverse(joint.rotation) * (body.rotation * rest);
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
        private static readonly float[] Back = { 0.196f, 0.212f, 0.200f, 0.176f, 0.204f, 0.204f, 0.204f }, HerBack = { 0.160f, 0.196f, 0.187f, 0.172f, 0.196f, 0.209f, 0.196f };

        private float BackOf(int chest)
        {
            float[] backs = _skins != null && _skins.IsWoman(_face) ? HerBack : Back;
            return backs[chest < backs.Length ? chest : 0];
        }

        /// <summary>Lays the cape on top of the shoulders and just clear of the back of whatever is worn.</summary>
        private void FitCape() =>
            capeShoulders.localPosition = new Vector3(0f, 1.535f, -0.012f - BackOf(_gear.Chest));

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
            // A weapon being drawn is one movement with putting the last one away.
            if (_signal.Act != FigureAct.Draw && (gear.Weapon != _gear.Weapon || gear.Pair != _gear.Pair))
            {
                Rehold();
            }

            _newInHand |= _signal.Act == FigureAct.Draw && gear.Weapon != _gear.Weapon;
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

                bool held = i == _gear.Weapon && !_stowed && !_reaching;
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

            // An empty slot shows the rags beneath (0.12.3), which are each person's own (0.20.4).
            string theirs = $" of {_face + 1}";
            bool helmed = PutOn(FigurePart.Head, _gear.Head);
            bool armoured = PutOn(FigurePart.Chest, _gear.Chest);
            if (_skins != null)
            {
                _pieces[Cut("Body")].GetComponent<SkinnedMeshRenderer>().sharedMesh = armoured ? _skins.Covered(_face) : _whole[Cut("Body")];
            }

            if (!armoured)
            {
                Show("Shirt" + theirs);
                Show("Sleeves" + theirs);
            }
            else if (_gear.Chest <= LastShortSleeved)
            {
                // Linen shows below a short sleeve, on past the elbow, and in under what is wound round the arm (0.16.1).
                Show("Undersleeves");
            }

            if (PutOn(FigurePart.Hands, _gear.Hands))
            {
                // The linen goes on up the arm from inside the cuff, so no bare skin shows below a short sleeve (0.15.3).
                Show($"Wraps under {_gear.Hands}{theirs}");
                if (_gear.Hands == 1 && _gear.Chest == LongSleeved)
                {
                    // A steel cuff goes inside the coat's sleeve.
                    _pieces[Cut("Hands 1")].SetActive(false);
                    PutOn(FigurePart.Hands, ShortGauntlets);
                }
            }
            else
            {
                Show("Hands");
                Show("Wraps" + theirs);
            }

            bool legged = PutOn(FigurePart.Legs, _gear.Legs);
            if (!legged)
            {
                Show("Breeches" + theirs);
            }

            if (!PutOn(FigurePart.Boots, _gear.Boots))
            {
                Show("Feet");
                // Under the hem of armoured legs only what is wound round the foot is left.
                Show((legged ? "Low Footwraps" : "Footwraps") + theirs);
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

            // Each is made to lie on what is under it (0.16.1).
            string sash = armoured ? Cut($"Belt {_gear.Chest}") : "Belt" + theirs, band = armoured ? Cut($"Band {_gear.Chest}") : "Band" + theirs;
            foreach (Renderer cloth in _sash)
            {
                cloth.gameObject.SetActive((_marked || armoured) && (cloth.name == sash || cloth.name == band));
            }
        }

        public const string ShortGauntlets = "Hands 1 Short";
        /// <summary>The coat, whose sleeves reach the wrist.</summary>
        private const byte LongSleeved = 3;
        /// <summary>The jerkin and the mail shirt stop above the elbow.</summary>
        private const byte LastShortSleeved = 2;

        /// <summary>Puts on a piece of armour as well made and as battered as it is, and says whether there is one to show.</summary>
        private bool PutOn(FigurePart part, byte look) => look != 0 && PutOn(part, FigureGear.PieceOf(part, look));

        private bool PutOn(FigurePart part, string piece)
        {
            if (!Show(piece))
            {
                return false;
            }

            string name = Cut(piece);
            HeldModel.ShowGrade(_pieces[name], _gear.WornGrade(part));
            // Close to breaking, or broken, it has another shape on the same bones, so that friends can see it coming (0.20.4).
            int damage = _gear.DamageOf(part);
            WornShapes shapes = damage > 0 ? Damaged(name) : null;
            Mesh shape = shapes != null ? shapes.At(damage) : _whole[name];
            var skin = _pieces[name].GetComponent<SkinnedMeshRenderer>();
            if (skin.sharedMesh != shape)
            {
                skin.sharedMesh = shape;
            }

            return true;
        }

        /// <summary>
        /// The damaged shapes of a piece. It is hit in the middle of a fight, so they are fetched without holding up the game, and put on
        /// a moment later when they have come. Null until then.
        /// </summary>
        private WornShapes Damaged(string piece)
        {
            if (_damaged.TryGetValue(piece, out WornShapes shapes))
            {
                return shapes;
            }

            string path = $"{WornShapes.Folder}/{piece}";
            if (!Application.isPlaying)
            {
                return _damaged[piece] = Resources.Load<WornShapes>(path);
            }

            _damaged[piece] = null;
            ResourceRequest coming = Resources.LoadAsync<WornShapes>(path);
            coming.completed += _ =>
            {
                _damaged[piece] = coming.asset as WornShapes;
                if (this != null && _bound && coming.asset != null)
                {
                    Dress();
                }
            };
            return null;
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

            // Their cloth is painted in greys, from dark folds to bright ridges, for the player's colour to go over (0.20.4). The middle
            // grey is well below white, so the colour is made up for it: that tone is the colour itself.
            block = new MaterialPropertyBlock();
            Color dye = colour.linear * Dye;
            block.SetVector(BaseColour, new Vector4(dye.r, dye.g, dye.b, 1f));
            foreach (Renderer part in _sash)
            {
                part.SetPropertyBlock(block);
            }
        }

        /// <summary>What the middle grey of the dyed cloth is to be multiplied by to be white.</summary>
        private const float Dye = 2.38f;

        private void AddSash()
        {
            foreach (KeyValuePair<string, GameObject> piece in _pieces)
            {
                if (piece.Key.StartsWith("Belt") || piece.Key.StartsWith("Band"))
                {
                    _sash.Add(piece.Value.GetComponent<Renderer>());
                }
            }
        }
    }
}
