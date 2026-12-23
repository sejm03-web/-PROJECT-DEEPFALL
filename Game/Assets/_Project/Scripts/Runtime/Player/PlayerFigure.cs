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
    /// moved in code from a <see cref="FigureSignal"/>. The body is the character pack's if it is there, or a jointed
    /// greybox one with the same bones if not, so both move alike. It only shows: nothing here can be hit.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class PlayerFigure : MonoBehaviour
    {
        /// <summary>The character in the dressing catalogue.</summary>
        public const string ModelKey = "Figure/Adventurer";

        /// <summary>Under the figure's root, facing its way, at its feet.</summary>
        [SerializeField] private Transform body;
        [Tooltip("The jointed greybox person, used when the character pack is missing.")]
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
            public Quaternion Local;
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
        private bool _bound;

        public Transform Head => _head != null ? _head.Joint : transform;
        public CapeFigure Cape => cape;
        public bool IsBound => _bound;

        /// <summary>True when the character pack's body is used, rather than the greybox one.</summary>
        public bool UsesPack { get; private set; }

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

        /// <summary>Gives the figure its body: the pack's character if the catalogue has it, else the greybox one.</summary>
        public void Bind(DressingCatalogue catalogue)
        {
            if (_bound)
            {
                return;
            }

            GameObject prefab = catalogue != null ? catalogue.Find(ModelKey) : null;
            Transform model = greybox;
            if (prefab != null)
            {
                Transform made = Instantiate(prefab, body, false).transform;
                made.name = "Adventurer";
                if (FindBones(made))
                {
                    model = made;
                    UsesPack = true;
                    greybox.gameObject.SetActive(false);
                    foreach (SkinnedMeshRenderer skin in made.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        _pieces[skin.name] = skin.gameObject;
                    }
                }
                else
                {
                    Debug.LogWarning("DEEPFALL: the character pack's body has no bones to move; using the greybox one.");
                    made.gameObject.SetActive(false);
                }
            }

            if (!UsesPack && !FindBones(model))
            {
                Debug.LogError("DEEPFALL: the greybox figure is missing bones.");
                return;
            }

            _bound = true;
            HangCape();
            if (UsesPack)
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
            foreach (Transform joint in hand.GetComponentsInChildren<Transform>(true))
            {
                if (joint == hand || !(joint.name.StartsWith("index") || joint.name.StartsWith("middle") || joint.name.StartsWith("ring") ||
                                       joint.name.StartsWith("pinky") || joint.name.StartsWith("thumb")))
                {
                    continue;
                }

                Bone bone = Remember(joint);
                // The thumb folds down across the palm instead.
                Vector3 about = joint.name.StartsWith("thumb") ? Vector3.right : axis;
                bone.CurlAxis = Quaternion.Inverse(joint.rotation) * (body.rotation * about);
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
            if (UsesPack)
            {
                cape.Fit(0.17f, 0.2f);
                FitCape();
            }
        }

        /// <summary>How far behind the spine each kind of chest armour reaches at its thickest, in metres (measured from the pack).</summary>
        private static float BackOf(int chest) => chest switch
        {
            0 => 0.165f,
            3 => 0.265f,
            6 => 0.255f,
            2 => 0.215f,
            _ => 0.205f,
        };

        /// <summary>Lays the cape on top of the shoulders and just clear of the back of whatever is worn.</summary>
        private void FitCape() =>
            capeShoulders.localPosition = new Vector3(0f, 1.562f, -0.012f - BackOf(_gear.Chest == 0 ? 0 : FigureGear.TypeOf(_gear.Chest)));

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

                if (held && weapons[i].TryGetComponent(out Dressing dressing))
                {
                    HeldModel.Show(weapons[i], (WeaponVisual)i, _gear.Fine != 0);
                    dressing.Tint(_gear.Tint);
                }
            }

            ArmLeft();
            if (Paired && leftPistol.TryGetComponent(out Dressing second))
            {
                second.Tint(_gear.LeftTint);
            }

            if (!UsesPack)
            {
                return;
            }

            foreach (KeyValuePair<string, GameObject> piece in _pieces)
            {
                bool on = piece.Key == "Base Character Mesh" || piece.Key.StartsWith("Eyes") || piece.Key.StartsWith("Eyebrow") ||
                          piece.Key.StartsWith("Nose") || piece.Key.StartsWith("Ears");
                piece.Value.SetActive(on);
            }

            FitCape();

            foreach (Renderer cloth in _sash)
            {
                cloth.gameObject.SetActive(_marked || _gear.Chest != 0);
            }

            // An empty slot is bare: under it all is a body in short breeches (0.10.4).
            PutOn("Head", _gear.Head);
            PutOn("Chest", _gear.Chest);
            PutOn("Arm", _gear.Hands);
            PutOn("Legs", _gear.Legs);
            PutOn("Feet", _gear.Boots);
            if (_gear.Head == 0)
            {
                Show($"Hair Type {_face + 1} Color 1");
            }

            // The great helm has a guard where a beard would be.
            if (_gear.Head == 0 || FigureGear.TypeOf(_gear.Head) != 2)
            {
                Show($"Face Hair Type {_face + 1} Color 1");
            }
        }

        private void PutOn(string part, byte look)
        {
            if (look != 0)
            {
                Show($"{part} Armor Type {FigureGear.TypeOf(look)} Color {FigureGear.ColourOf(look)}");
            }
        }

        private void Show(string piece)
        {
            if (_pieces.TryGetValue(piece, out GameObject found))
            {
                found.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ Colour

        /// <summary>The player's colour, on their sash and armbands (or the greybox one's clothes), and a face to go with it.</summary>
        public void Colour(Color colour, int face)
        {
            _face = Mathf.Abs(face) % 5;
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
                band.transform.SetPositionAndRotation(arm.Upper.position + along * 0.52f, Quaternion.FromToRotation(Vector3.up, along));
                band.transform.localScale = new Vector3(0.155f, 0.035f, 0.155f);
                band.transform.SetParent(arm.Upper, true);
                var cloth = band.GetComponent<Renderer>();
                cloth.sharedMaterial = sashMaterial;
                _sash.Add(cloth);
            }
        }
    }
}
