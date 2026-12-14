using Deepfall.Audio;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>An item lying in the world. Look at it and press interact to put it in your backpack.</summary>
    public sealed class WorldItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemStack stack;

        public ItemStack Stack => stack;

        private void Awake()
        {
            ApplyColour();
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
        }

        public string GetPrompt(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            string name = stack.ToString();
            return inventory != null && !inventory.HasRoomFor(stack) ? $"{name} (no room)" : $"Pick up {name}";
        }

        public bool CanInteract(PlayerInteractor interactor) => stack != null && stack.Count > 0;

        public void Interact(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory != null && inventory.TryPickUp(stack) && stack.Count == 0)
            {
                GameAudio.Play2D(Sound.Pickup, 0.6f);
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Creates a placeholder shape for an item (a box sized by its grid size, in its colour)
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
            return item;
        }
    }
}
