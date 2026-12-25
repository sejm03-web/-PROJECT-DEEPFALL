using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>An item lying in the world. Look at it and press interact to put it in your backpack.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WorldItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemStack stack;

        private bool _modelled;

        public ItemStack Stack => stack;

        private void Awake()
        {
            ApplyColour();
            ApplyModel();
        }

        // Property blocks aren't saved with a scene, so the colour is applied when the item loads.
        private void ApplyColour()
        {
            if (stack?.Definition == null)
            {
                return;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", stack.Definition.colour);
            GetComponent<Renderer>().SetPropertyBlock(block);
            ApplyGlow();
        }

        private GroundGlow _glow;

        /// <summary>
        /// Everything on the floor has a faint pool of its rarity's colour under it, so it catches the eye: common items a
        /// dim white (0.5.7), the rest brighter. It lights nothing, so things keep their own colours (0.12.4).
        /// </summary>
        private void ApplyGlow()
        {
            if (Application.isPlaying && _glow == null && TryGetComponent(out Collider box))
            {
                _glow = GroundGlow.Under(box, GlowColour(stack.Definition.rarity), GlowStrength(stack.Definition.rarity));
            }
        }

        /// <summary>The glow's colour: white for common, otherwise the rarity's own colour.</summary>
        public static Color GlowColour(ItemRarity rarity) => rarity == ItemRarity.Common ? Color.white : Rarity.Colour(rarity);

        /// <summary>How bright the glow is: dimmest for common, brighter with each rarity.</summary>
        public static float GlowStrength(ItemRarity rarity) => rarity == ItemRarity.Common ? 0.3f : 0.5f + 0.3f * (int)rarity;

        /// <summary>
        /// Shows the item's own model, the one worn, held and pictured, in place of the box: its longest side along the
        /// box's, with the box's collider resized to fit so it can still be picked up.
        /// </summary>
        private void ApplyModel()
        {
            // Only in play: scenes and prefabs saved by the builder must never hold pack art.
            if (!Application.isPlaying || _modelled || stack?.Definition == null || !TryGetComponent(out BoxCollider box))
            {
                return;
            }

            bool across = transform.localScale.x >= transform.localScale.z;
            if (ItemModel.Put(gameObject, stack.Definition.worldModel, across ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f), out Vector3 size))
            {
                _modelled = true;
                Deepfall.Combat.HeldModel.ShowGrade(gameObject, stack.Grade);
                // Small things keep room to be looked at.
                box.size = new Vector3(Mathf.Max(size.x, 0.12f), Mathf.Max(size.y, 0.02f), Mathf.Max(size.z, 0.12f));
                box.center = Vector3.zero;
            }
        }

        /// <summary>A quarter-turn rotation that puts a model's thinnest side up and its longest side along x (or z).</summary>
        public static Quaternion LayFlat(Vector3 size, bool longAlongX)
        {
            float thinnest = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    for (int z = 0; z < 4; z++)
                    {
                        Quaternion turn = Quaternion.Euler(x * 90f, y * 90f, z * 90f);
                        Vector3 turned = Abs(turn * size);
                        float along = longAlongX ? turned.x : turned.z;
                        if (Mathf.Abs(turned.y - thinnest) < 1e-4f && Mathf.Abs(along - longest) < 1e-4f)
                        {
                            return turn;
                        }
                    }
                }
            }

            return Quaternion.identity;
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        public string GetPrompt(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            string name = stack.ToString();
            return inventory != null && !inventory.HasRoomFor(stack) ? $"{name} (no room)" : $"Pick up {name}";
        }

        private readonly System.Collections.Generic.List<Renderer> _hidden = new System.Collections.Generic.List<Renderer>();

        private bool _wasStill;

        /// <summary>True while it is out of sight, waiting for the host to say who has it (0.15.5).</summary>
        public bool IsHeldBack { get; private set; }

        /// <summary>Takes it out of sight at once when a joined player picks it up, or puts it back if they didn't get it.</summary>
        public void HoldBack(bool held)
        {
            if (held == IsHeldBack)
            {
                return;
            }

            IsHeldBack = held;
            if (held)
            {
                foreach (Renderer part in GetComponentsInChildren<Renderer>())
                {
                    if (part.enabled)
                    {
                        part.enabled = false;
                        _hidden.Add(part);
                    }
                }
            }
            else
            {
                foreach (Renderer part in _hidden)
                {
                    if (part != null)
                    {
                        part.enabled = true;
                    }
                }

                _hidden.Clear();
            }

            if (TryGetComponent(out Rigidbody body))
            {
                _wasStill = held ? body.isKinematic : _wasStill;
                body.isKinematic = held || _wasStill;
            }

            if (TryGetComponent(out Collider box))
            {
                box.enabled = !held;
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => stack != null && stack.Count > 0;

        /// <summary>Co-op (5.4): when set and it returns true, picking up is handled elsewhere (the host decides who gets it).</summary>
        public static System.Func<WorldItem, PlayerInventory, bool> PickUpShared;

        public void Interact(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory == null || (PickUpShared != null && PickUpShared(this, inventory)))
            {
                return;
            }

            Sound sound = SoundChoice.Item(stack.Definition);
            int before = stack.Count;
            bool some = inventory.TryPickUp(stack);
            Deepfall.UI.Notices.Took(stack, before);
            if (some && stack.Count == 0)
            {
                GameAudio.Play2D(sound, 0.8f);
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Creates a placeholder shape for an item (a box sized by its grid size, in its colour, or its art model)
        /// that can be picked up. Physical, so dropped items fall and settle.
        /// </summary>
        public static WorldItem Create(ItemStack stack, Vector3 position, Quaternion rotation, Material material)
        {
            ItemDefinition definition = stack.Definition;
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shape.name = $"Item_{definition.displayName}";
            shape.transform.SetPositionAndRotation(position, rotation);
            shape.transform.localScale = new Vector3(0.12f * definition.width, 0.08f, 0.12f * definition.height);

            var renderer = shape.GetComponent<Renderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var body = shape.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var item = shape.AddComponent<WorldItem>();
            item.stack = stack;
            item.ApplyColour();
            item.ApplyModel();
            return item;
        }
    }
}
