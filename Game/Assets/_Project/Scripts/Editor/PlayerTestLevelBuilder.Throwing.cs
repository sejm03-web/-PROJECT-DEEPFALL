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

            // Flasks that burst (0.7.3).
            set.SmokeBomb = Flask(set, "Smoke Bomb", "Breaks into thick smoke. Enemies can't see through it, though they still hear, and notice anyone in arm's reach.", 3, ItemRarity.Uncommon, 60,
                new Color(0.34f, 0.33f, 0.32f), ThrowableKind.Smoke, k => { k.burstRadius = 3.5f; k.burstDuration = 8f; });
            set.Grenade = Flask(set, "Powder Grenade", "An iron ball packed with powder. It bounces, then bursts. Breaks doors and weak walls, and hurts you and your friends too.", 2, ItemRarity.Rare, 320,
                new Color(0.2f, 0.2f, 0.22f), ThrowableKind.Grenade, k => { k.burstRadius = 4f; k.burstDamage = 110f; k.impact = 3f; k.fuse = 2.5f; k.noiseRadius = 50f; k.throwSpeed = 12f; });
            set.HolyWater = Flask(set, "Holy Water", "Sears and stuns the undead. Harmless to the living, so throw it past a friend without fear.", 3, ItemRarity.Uncommon, 90,
                new Color(0.7f, 0.85f, 1f), ThrowableKind.HolyWater, k => { k.burstRadius = 3f; k.burstDamage = 60f; k.impact = 1f; k.stunDuration = 1.5f; });
        }

        private static ItemDefinition Flask(ItemSet set, string name, string description, int maxStack, ItemRarity rarity, int value, Color colour, ThrowableKind kind, Action<ThrowableDefinition> burst)
        {
            ItemDefinition item = Throwing(set, name, description, 1, 1, maxStack, rarity, value, colour, kind, 0f, 0f, 13f, 0.8f, Vector3.one * 0.16f);
            item.throwable.upwardAngle = 8f;
            item.economyVersion = EconomyVersion;
            burst(item.throwable);
            EditorUtility.SetDirty(item.throwable);
            return item;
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
