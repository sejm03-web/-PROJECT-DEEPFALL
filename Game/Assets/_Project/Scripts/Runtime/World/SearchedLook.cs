using Deepfall.Items;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// Makes a chest or crate look searched once the player has opened it, so looted containers can be
    /// told apart at a glance: a chest's lid swings open, a barrel is tipped onto its side, and a
    /// greybox box (no art pack) turns dark.
    /// </summary>
    [RequireComponent(typeof(LootContainer))]
    public sealed class SearchedLook : MonoBehaviour
    {
        [Tooltip("Catalogue piece to swap the dressing for once searched. Empty to keep the piece.")]
        [SerializeField] private string searchedKey;
        [Tooltip("Tip the piece onto its side once searched (a barrel).")]
        [SerializeField] private bool tipOver;
        [Tooltip("Name of a part of the dressing piece that swings open (a chest lid). Empty for none.")]
        [SerializeField] private string lidName;
        [Tooltip("How far the lid swings open, in degrees.")]
        [SerializeField] private float lidAngle = 105f;
        [Tooltip("Optional: the greybox box, darkened when searched without art.")]
        [Deepfall.Core.Optional]
        [SerializeField] private Renderer greybox;

        /// <summary>True if it goes over onto its side when searched.</summary>
        public bool Tips => tipOver;

        private LootContainer _container;
        private bool _tipped;

        public void Configure(string swapTo, string lid, Renderer box, bool tip = false)
        {
            searchedKey = swapTo;
            tipOver = tip;
            lidName = lid;
            greybox = box;
        }

        private void Awake()
        {
            _container = GetComponent<LootContainer>();
            _container.Searched += Show;
        }

        private void OnDestroy()
        {
            if (_container != null)
            {
                _container.Searched -= Show;
            }
        }

        /// <summary>Shows the searched look. Safe to call more than once.</summary>
        public void Show()
        {
            var dressing = GetComponent<Dressing>();
            if (dressing != null && dressing.Applied)
            {
                if (!string.IsNullOrEmpty(searchedKey))
                {
                    GameObject open = DressingCatalogue.Active != null ? DressingCatalogue.Active.Find(searchedKey) : null;
                    if (open != null)
                    {
                        dressing.Swap(0, open);
                    }
                }

                if (tipOver && !_tipped)
                {
                    _tipped = true;
                    foreach (GameObject piece in dressing.Pieces)
                    {
                        if (piece != null)
                        {
                            TipOver(piece.transform);
                        }
                    }
                }

                if (!string.IsNullOrEmpty(lidName))
                {
                    foreach (GameObject piece in dressing.Pieces)
                    {
                        Transform lid = piece != null ? FindPart(piece.transform, lidName) : null;
                        if (lid != null)
                        {
                            lid.localRotation = Quaternion.Euler(-lidAngle, 0f, 0f);
                        }
                    }
                }

                return;
            }

            if (greybox != null)
            {
                var block = new MaterialPropertyBlock();
                greybox.GetPropertyBlock(block);
                block.SetColor("_BaseColor", new Color(0.18f, 0.16f, 0.14f));
                greybox.SetPropertyBlock(block);
            }
        }

        /// <summary>Lays a piece on its side, resting on the floor where it stood.</summary>
        private void TipOver(Transform piece)
        {
            if (!TryBounds(piece, out Bounds before))
            {
                return;
            }

            piece.RotateAround(before.center, transform.forward, 90f);
            if (TryBounds(piece, out Bounds after))
            {
                piece.position += Vector3.up * (before.min.y - after.min.y);
            }
        }

        private static bool TryBounds(Transform piece, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>())
            {
                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return any;
        }

        private static Transform FindPart(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            foreach (Transform child in root)
            {
                Transform found = FindPart(child, name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
