using System;
using Deepfall.Combat;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Throwing weapons and junk (0.4.6): knives, axes, javelins and spears that strike and can be picked up again,
    /// and rocks and bottles that hit lightly and break with a noise that draws enemies. All go in the throwable
    /// slot and are thrown with G.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void CreateThrowing(ItemSet set)
        {
            set.ThrowingKnife = Throwing(set, "Throwing Knife", "A balanced blade for throwing. Pick it up again where it lands.", 1, 2, 5, ItemRarity.Common, 40,
                new Color(0.6f, 0.6f, 0.64f), ThrowableKind.Weapon, 16f, 0.2f, 22f, 0.6f, new Vector3(0.04f, 0.02f, 0.28f));
            set.ThrowingAxe = Throwing(set, "Throwing Axe", "A small, heavy axe. Staggers what it hits; pick it up again where it lands.", 1, 2, 3, ItemRarity.Uncommon, 110,
                new Color(0.45f, 0.35f, 0.25f), ThrowableKind.Weapon, 28f, 0.6f, 18f, 0.8f, new Vector3(0.18f, 0.05f, 0.32f));
            set.Javelin = Throwing(set, "Javelin", "A light throwing spear. Flies true and far.", 1, 3, 3, ItemRarity.Uncommon, 90,
                new Color(0.5f, 0.38f, 0.22f), ThrowableKind.Weapon, 36f, 0.7f, 22f, 1.1f, new Vector3(0.05f, 0.05f, 1.3f));
            set.HuntingSpear = Throwing(set, "Hunting Spear", "A heavy boar spear. A slow throw that hits like a cart.", 1, 4, 1, ItemRarity.Rare, 340,
                new Color(0.4f, 0.3f, 0.2f), ThrowableKind.Weapon, 55f, 1.2f, 16f, 1.4f, new Vector3(0.07f, 0.07f, 1.7f));
            set.Rock = Throwing(set, "Rock", "A fist-sized stone. Throw it to hit lightly, or to make a noise that draws enemies to look.", 1, 1, 5, ItemRarity.Common, 5,
                new Color(0.42f, 0.4f, 0.38f), ThrowableKind.Junk, 6f, 0.4f, 17f, 0.6f, new Vector3(0.12f, 0.1f, 0.12f), noise: 12f);
            set.Bottle = Throwing(set, "Empty Bottle", "Smashes loudly where it lands, drawing enemies away to look.", 1, 1, 3, ItemRarity.Common, 5,
                new Color(0.25f, 0.4f, 0.3f), ThrowableKind.Junk, 4f, 0.2f, 16f, 0.6f, new Vector3(0.08f, 0.08f, 0.2f), noise: 20f);
        }

        private static ItemDefinition Throwing(ItemSet set, string name, string description, int width, int height, int maxStack, ItemRarity rarity, int value,
            Color colour, ThrowableKind kind, float damage, float impact, float speed, float cooldown, Vector3 size, float noise = 0f)
        {
            EnsureFolder(Root + "/Data", "Throwables");
            string path = $"{ThrowablesFolder}/{name.Replace(" ", string.Empty)}.asset";
            var throwable = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(path);
            if (throwable == null)
            {
                throwable = ScriptableObject.CreateInstance<ThrowableDefinition>();
                AssetDatabase.CreateAsset(throwable, path);
            }

            throwable.displayName = name;
            throwable.kind = kind;
            throwable.impactDamage = damage;
            throwable.impact = impact;
            throwable.throwSpeed = speed;
            throwable.upwardAngle = kind == ThrowableKind.Junk ? 8f : 3f;
            throwable.cooldown = cooldown;
            throwable.size = size;
            throwable.noiseRadius = noise;
            throwable.colour = colour;

            ItemDefinition item = Item(name, description, ItemCategory.Consumable, width, height, maxStack, value, colour,
                d => { d.equipSlot = EquipSlot.Throwable; });
            item.equipSlot = EquipSlot.Throwable;
            item.throwable = throwable;
            throwable.recover = kind == ThrowableKind.Weapon ? item : null;
            // New in 0.4.6, so set here rather than through the once-only economy pass.
            item.rarity = rarity;
            item.value = value;
            item.maxStack = maxStack;
            EditorUtility.SetDirty(item);
            EditorUtility.SetDirty(throwable);
            return item;
        }
    }
}
