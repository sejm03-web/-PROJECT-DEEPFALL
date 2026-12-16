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

        private Light _glow;

        /// <summary>
        /// Everything on the floor gives off a faint glow in its rarity's colour, so it catches the eye: common items a dim
        /// white (0.5.7), the rest brighter.
        /// </summary>
        private void ApplyGlow()
        {
            if (!Application.isPlaying || _glow != null)
            {
                return;
            }

            var glow = new GameObject("RarityGlow");
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = Vector3.zero;
            _glow = glow.AddComponent<Light>();
            _glow.type = LightType.Point;
            _glow.color = GlowColour(stack.Definition.rarity);
            _glow.range = 1.2f + 0.3f * (int)stack.Definition.rarity;
            _glow.intensity = GlowStrength(stack.Definition.rarity);
            _glow.shadows = LightShadows.None;
        }

        private void LateUpdate()
        {
            if (_glow != null)
            {
                // Keeps level as the item tumbles, and pulses gently.
                _glow.transform.position = transform.position + Vector3.up * 0.15f;
                _glow.intensity = GlowStrength(stack.Definition.rarity) * (0.75f + 0.25f * Mathf.Sin(Time.time * 2.5f));
            }
        }

        /// <summary>The glow's colour: white for common, otherwise the rarity's own colour.</summary>
        public static Color GlowColour(ItemRarity rarity) => rarity == ItemRarity.Common ? Color.white : Rarity.Colour(rarity);

        /// <summary>How bright the glow is: dimmest for common, brighter with each rarity.</summary>
        public static float GlowStrength(ItemRarity rarity) => rarity == ItemRarity.Common ? 0.3f : 0.5f + 0.3f * (int)rarity;

        /// <summary>
        /// Shows the item's art model, if it has one and its pack is present, in place of the box: laid flat with its
        /// longest side along the box's, at its own size, with the box's collider resized to fit so it can still be picked up.
        /// </summary>
        private void ApplyModel()
        {
            // Only in play: scenes and prefabs saved by the builder must never hold pack art.
            if (!Application.isPlaying || _modelled || stack?.Definition == null || string.IsNullOrEmpty(stack.Definition.worldModel))
            {
                return;
            }

            DressingCatalogue catalogue = DressingCatalogue.Active;
            GameObject prefab = catalogue != null ? catalogue.Find(stack.Definition.worldModel) : null;
            var box = GetComponent<BoxCollider>();
            if (prefab == null || box == null)
            {
                return;
            }

            _modelled = true;
            Vector3 boxSize = transform.localScale;
            GameObject model = Instantiate(prefab);
            model.name = "Model";
            foreach (Collider collider in model.GetComponentsInChildren<Collider>(true))
            {
                Destroy(collider);
            }

            foreach (Light light in model.GetComponentsInChildren<Light>(true))
            {
                light.enabled = false;
            }

            Bounds local = LocalBounds(model.transform);
            Quaternion lay = LayFlat(local.size, boxSize.x >= boxSize.z);
            transform.localScale = Vector3.one;
            model.transform.SetParent(transform, false);
            model.transform.localRotation = lay;
            model.transform.localPosition = -(lay * local.center);
            box.size = Abs(lay * local.size);
            box.center = Vector3.zero;
            GetComponent<Renderer>().enabled = false;
        }

        /// <summary>The bounds of a model's meshes in its own space.</summary>
        private static Bounds LocalBounds(Transform root)
        {
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                {
                    continue;
                }

                Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? mesh.min.x : mesh.max.x,
                        (i & 2) == 0 ? mesh.min.y : mesh.max.y,
                        (i & 4) == 0 ? mesh.min.z : mesh.max.z);
                    Vector3 point = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (first)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            return bounds;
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

            if (inventory.TryPickUp(stack) && stack.Count == 0)
            {
                GameAudio.Play2D(Sound.Pickup, 0.6f);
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
