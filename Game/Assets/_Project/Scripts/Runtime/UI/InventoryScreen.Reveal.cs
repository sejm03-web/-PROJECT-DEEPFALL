using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>When each thing in a chest comes to light (0.17.4): the plainest first, the best last.</summary>
    public static class RevealRules
    {
        public const float Longest = 1.3f;
        private const float Step = 0.15f;

        /// <summary>The extra wait before something Rare or better.</summary>
        private const float Hush = 0.22f;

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

        /// <summary>When each is shown, in seconds from opening. Never longer than <see cref="Longest"/> in all.</summary>
        public static float[] Times(IReadOnlyList<ItemStack> order)
        {
            var times = new float[order.Count];
            float at = 0f;
            for (int i = 0; i < order.Count; i++)
            {
                at += Step + (order[i].Definition.rarity >= ItemRarity.Rare ? Hush : 0f);
                times[i] = at;
            }

            for (int i = 0; at > Longest && i < times.Length; i++)
            {
                times[i] *= Longest / at;
            }

            return times;
        }
    }

    public sealed partial class InventoryScreen
    {
        private List<ItemStack> _revealing;
        private float[] _revealTimes;
        private float _revealBegan;
        private int _revealed;

        /// <summary>Something in the open chest has yet to come to light.</summary>
        private bool Revealing => _revealing != null;

        private void BeginReveal(LootContainer container)
        {
            EndReveal();
            if (container == null || !container.Reveals)
            {
                return;
            }

            container.Revealed = true;
            List<ItemStack> order = RevealRules.Order(container.Contents.Items);
            if (order.Count == 0)
            {
                return;
            }

            _revealing = order;
            _revealTimes = RevealRules.Times(order);
            _revealBegan = Time.unscaledTime;
            _revealed = 0;
            foreach (ItemStack stack in order)
            {
                _containerView.Hidden.Add(stack);
            }

            _containerView.MarkDirty();
        }

        private void StepReveal()
        {
            if (!Revealing)
            {
                return;
            }

            while (_revealed < _revealing.Count && Time.unscaledTime - _revealBegan >= _revealTimes[_revealed])
            {
                ItemStack stack = _revealing[_revealed++];
                _containerView.Show(stack);
                ItemRarity rarity = stack.Definition.rarity;
                GameAudio.Play2D(SoundChoice.Item(stack.Definition), 0.45f);
                if (rarity >= ItemRarity.Rare)
                {
                    GameAudio.Play2D(rarity >= ItemRarity.Epic ? Sound.RewardTaken : Sound.ItemTrinket, rarity >= ItemRarity.Epic ? 0.7f : 0.6f);
                }
            }

            if (_revealed >= _revealing.Count)
            {
                EndReveal();
            }
        }

        /// <summary>Shows whatever is still hidden, at once.</summary>
        private void EndReveal()
        {
            _revealing = null;
            if (_containerView != null && _containerView.Hidden.Count > 0)
            {
                _containerView.Hidden.Clear();
                _containerView.MarkDirty();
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
