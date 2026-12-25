using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// How the things in a chest come to light (0.17.4): one at a time, the plainest first and the best last, and the rarer
    /// a thing is the longer it takes (0.17.13).
    /// </summary>
    public static class RevealRules
    {
        /// <summary>Seconds to uncover one thing.</summary>
        public static float Seconds(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Common => 0.6f,
            ItemRarity.Uncommon => 0.9f,
            ItemRarity.Rare => 1.5f,
            ItemRarity.Epic => 2.3f,
            _ => 3.2f,
        };

        /// <summary>
        /// What is still to be uncovered on looking again: the same things, or, where a friend's game has told this one
        /// afresh what is there, as many of the best.
        /// </summary>
        public static List<ItemStack> Left(List<ItemStack> order, ICollection<ItemStack> covered)
        {
            List<ItemStack> left = order.FindAll(covered.Contains);
            return left.Count > 0 || covered.Count == 0 ? left : order.GetRange(Mathf.Max(0, order.Count - covered.Count), Mathf.Min(order.Count, covered.Count));
        }

        /// <summary>The order things are shown in.</summary>
        public static List<ItemStack> Order(IEnumerable<GridItem> items)
        {
            var order = new List<ItemStack>();
            foreach (GridItem item in items)
            {
                order.Add(item.Stack);
            }

            order.Sort((a, b) =>
            {
                int rarity = a.Definition.rarity.CompareTo(b.Definition.rarity);
                int grade = rarity != 0 ? rarity : a.Grade.CompareTo(b.Grade);
                return grade != 0 ? grade : a.Definition.value.CompareTo(b.Definition.value);
            });
            return order;
        }
    }

    public sealed partial class InventoryScreen
    {
        private List<ItemStack> _revealing;
        private LootContainer _revealingIn;
        private float _revealBegan;

        /// <summary>Something in the open chest has yet to come to light.</summary>
        private bool Revealing => _revealing != null;

        private void BeginReveal(LootContainer container)
        {
            EndReveal();
            if (container == null || !container.Reveals)
            {
                return;
            }

            List<ItemStack> order = RevealRules.Order(container.Contents.Items);
            _revealing = container.Uncovered ? RevealRules.Left(order, container.Covered) : order;
            _revealingIn = container;
            container.Uncovered = true;
            container.Covered.Clear();
            foreach (ItemStack stack in _revealing)
            {
                container.Covered.Add(stack);
                _containerView.Hidden.Add(stack);
            }

            UncoverNext();
        }

        private void UncoverNext()
        {
            // Anything no longer there needs no uncovering.
            while (_revealing.Count > 0 && !Holds(_containerView.Grid, _revealing[0]))
            {
                Bare(_revealing[0]);
            }

            if (_revealing.Count == 0)
            {
                _revealingIn.Revealed = true;
                EndReveal();
                return;
            }

            _revealBegan = Time.unscaledTime;
            _containerView.Uncover(_revealing[0]);
        }

        private static bool Holds(InventoryGrid grid, ItemStack stack)
        {
            foreach (GridItem item in grid.Items)
            {
                if (item.Stack == stack)
                {
                    return true;
                }
            }

            return false;
        }

        private void Bare(ItemStack stack)
        {
            _revealing.Remove(stack);
            _revealingIn.Covered.Remove(stack);
            _containerView.Show(stack);
        }

        private void StepReveal()
        {
            if (!Revealing || _revealingIn == null || _containerView.Grid == null)
            {
                return;
            }

            ItemStack stack = _revealing[0];
            ItemRarity rarity = stack.Definition.rarity;
            float done = (Time.unscaledTime - _revealBegan) / RevealRules.Seconds(rarity);
            _containerView.Sweep(Mathf.Clamp01(done));
            if (done < 1f)
            {
                return;
            }

            Bare(stack);
            GameAudio.Play2D(SoundChoice.Item(stack.Definition), 0.45f);
            if (rarity >= ItemRarity.Rare)
            {
                GameAudio.Play2D(rarity >= ItemRarity.Epic ? Sound.RewardTaken : Sound.ItemTrinket, rarity >= ItemRarity.Epic ? 0.7f : 0.6f);
            }

            UncoverNext();
        }

        /// <summary>Stops looking. What is still covered stays so on the container, for the next time it is opened.</summary>
        private void EndReveal()
        {
            _revealing = null;
            _revealingIn = null;
            if (_containerView != null)
            {
                _containerView.Hidden.Clear();
                _containerView.Uncover(null);
            }
        }

        /// <summary>A light behind something as it comes to light, brighter the rarer it is, that fades.</summary>
        private sealed class RevealFlash : MonoBehaviour
        {
            private const float Length = 0.45f;
            private Image _light;
            private float _began;
            private float _strength;

            public static void On(RectTransform item, ItemRarity rarity)
            {
                RectTransform rect = NewRect("Reveal", item);
                Stretch(rect, 0f);
                var flash = rect.gameObject.AddComponent<RevealFlash>();
                flash._light = rect.gameObject.AddComponent<Image>();
                flash._light.raycastTarget = false;
                flash._light.color = rarity == ItemRarity.Common ? new Color(0.8f, 0.78f, 0.72f) : Rarity.Colour(rarity);
                flash._strength = 0.25f + 0.13f * (int)rarity;
                flash._began = Time.unscaledTime;
                flash.Step();
            }

            private void Update() => Step();

            private void Step()
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _began) / Length);
                Color colour = _light.color;
                colour.a = _strength * (1f - t) * (1f - t);
                _light.color = colour;
                float grown = 1f + 0.08f * (1f - t) * (1f - t);
                transform.parent.localScale = new Vector3(grown, grown, 1f);
                if (t >= 1f)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
