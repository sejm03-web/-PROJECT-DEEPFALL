using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// Art laid over greybox. When the game starts, it places its pieces from the <see cref="DressingCatalogue"/>
    /// and hides the greybox renderers it replaces; the greybox keeps its colliders, so gameplay, navigation
    /// and doorways are unchanged. If the catalogue or any piece is missing, nothing changes and the greybox
    /// stays visible.
    /// </summary>
    public sealed class Dressing : MonoBehaviour
    {
        [Serializable]
        public struct Placement
        {
            public string key;
            public Vector3 position;
            public float yaw;
            public Vector3 scale;

            [Tooltip("Keep the piece's own colliders. Off for pieces that only cover greybox, which does the colliding.")]
            public bool solid;

            [Tooltip("Keep the piece's own lights (without shadows).")]
            public bool lit;
            [Tooltip("Tilt forward (degrees), applied with the yaw. For pieces that do not stand upright, such as a held weapon.")]
            public float pitch;
            [Tooltip("Roll (degrees), applied with the yaw and pitch.")]
            public float roll;
            [Tooltip("Cast and receive no shadows, as for things held in front of the camera.")]
            public bool noShadows;

            public Placement(string key, Vector3 position, float yaw, Vector3 scale, bool solid = false, bool lit = false)
            {
                this.key = key;
                this.position = position;
                this.yaw = yaw;
                this.scale = scale;
                this.solid = solid;
                this.lit = lit;
                pitch = 0f;
                roll = 0f;
                noShadows = false;
            }
        }

        [Tooltip("Where pieces are placed, in this transform's space. Empty means this object. A piece placed elsewhere still shows and hides with this object.")]
        [Deepfall.Core.Optional, SerializeField] private Transform anchor;
        [SerializeField] private List<Placement> placements = new List<Placement>();
        [SerializeField] private List<Renderer> hideWhenDressed = new List<Renderer>();

        private readonly List<GameObject> _pieces = new List<GameObject>();

        public bool Applied { get; private set; }
        public IReadOnlyList<Placement> Placements => placements;
        public IReadOnlyList<Renderer> Hidden => hideWhenDressed;
        public IReadOnlyList<GameObject> Pieces => _pieces;
        public Transform Anchor => anchor != null ? anchor : transform;

        public void SetAnchor(Transform value) => anchor = value;
        public void Add(Placement placement) => placements.Add(placement);

        public void Hide(Renderer renderer)
        {
            if (renderer != null && !hideWhenDressed.Contains(renderer))
            {
                hideWhenDressed.Add(renderer);
            }
        }

        private void Awake() => Apply(DressingCatalogue.Active);

        private void OnEnable() => SetPiecesActive(true);

        private void OnDisable() => SetPiecesActive(false);

        /// <summary>Places the pieces and hides the greybox. All or nothing: false (and no change) if anything is missing.</summary>
        public bool Apply(DressingCatalogue catalogue)
        {
            if (Applied || catalogue == null || placements.Count == 0)
            {
                return false;
            }

            var prefabs = new GameObject[placements.Count];
            for (int i = 0; i < placements.Count; i++)
            {
                prefabs[i] = catalogue.Find(placements[i].key, Deepfall.Dungeon.PlaceLook.Style);
                if (prefabs[i] == null)
                {
                    return false;
                }
            }

            Transform parent = Anchor;
            for (int i = 0; i < placements.Count; i++)
            {
                Placement p = placements[i];
                GameObject piece = Instantiate(prefabs[i], parent, false);
                piece.name = "Dressing_" + p.key;
                piece.transform.SetLocalPositionAndRotation(p.position, Quaternion.Euler(p.pitch, p.yaw, p.roll));
                piece.transform.localScale = p.scale;

                if (!p.solid)
                {
                    foreach (Collider collider in piece.GetComponentsInChildren<Collider>(true))
                    {
                        collider.enabled = false;
                    }
                }

                if (p.noShadows)
                {
                    foreach (Renderer pieceRenderer in piece.GetComponentsInChildren<Renderer>(true))
                    {
                        pieceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        pieceRenderer.receiveShadows = false;
                    }
                }

                foreach (Light light in piece.GetComponentsInChildren<Light>(true))
                {
                    light.shadows = LightShadows.None;
                    light.enabled = p.lit;
                }

                if (p.lit)
                {
                    Deepfall.Audio.FireSound.Light(piece, p.key);
                }

                _pieces.Add(piece);
            }

            foreach (Renderer renderer in hideWhenDressed)
            {
                if (renderer != null)
                {
                    renderer.enabled = false;
                }
            }

            Applied = true;
            SetPiecesActive(isActiveAndEnabled);
            return true;
        }

        /// <summary>Replaces one placed piece with another model in the same place (such as an opened barrel). Its colliders and lights are off.</summary>
        public void Swap(int index, GameObject prefab)
        {
            if (index < 0 || index >= _pieces.Count || _pieces[index] == null || prefab == null)
            {
                return;
            }

            GameObject old = _pieces[index];
            GameObject piece = Instantiate(prefab, old.transform.parent, false);
            piece.name = old.name;
            piece.transform.SetLocalPositionAndRotation(old.transform.localPosition, old.transform.localRotation);
            piece.transform.localScale = old.transform.localScale;
            foreach (Collider collider in piece.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }

            foreach (Light light in piece.GetComponentsInChildren<Light>(true))
            {
                light.enabled = false;
            }

            piece.SetActive(old.activeSelf);
            _pieces[index] = piece;
            if (Application.isPlaying)
            {
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>Changes which model a placed piece is, by key. Nothing happens if it is already that, or there is no such model.</summary>
        public void Show(int index, string key, DressingCatalogue catalogue)
        {
            string pieceName = "Dressing_" + key;
            if (index < 0 || index >= _pieces.Count || _pieces[index] == null || _pieces[index].name == pieceName || catalogue == null)
            {
                return;
            }

            GameObject prefab = catalogue.Find(key);
            if (prefab == null)
            {
                return;
            }

            Swap(index, prefab);
            _pieces[index].name = pieceName;
            if (placements[index].noShadows)
            {
                foreach (Renderer pieceRenderer in _pieces[index].GetComponentsInChildren<Renderer>(true))
                {
                    pieceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    pieceRenderer.receiveShadows = false;
                }
            }
        }

        /// <summary>Tints the placed pieces (white clears it), for variants of one model such as a darker pistol.</summary>
        public void Tint(Color colour)
        {
            var block = new MaterialPropertyBlock();
            foreach (GameObject piece in _pieces)
            {
                if (piece == null)
                {
                    continue;
                }

                foreach (Renderer pieceRenderer in piece.GetComponentsInChildren<Renderer>(true))
                {
                    if (colour == Color.white)
                    {
                        pieceRenderer.SetPropertyBlock(null);
                    }
                    else
                    {
                        block.SetColor("_BaseColor", colour);
                        pieceRenderer.SetPropertyBlock(block);
                    }
                }
            }
        }

        /// <summary>Pieces placed under another anchor follow this object's active state.</summary>
        public void SetPiecesActive(bool active)
        {
            if (anchor == null || anchor == transform)
            {
                return;
            }

            foreach (GameObject piece in _pieces)
            {
                if (piece != null)
                {
                    piece.SetActive(active);
                }
            }
        }
    }
}
