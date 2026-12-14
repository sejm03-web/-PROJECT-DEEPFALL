using System.Collections.Generic;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Creates throwaway item definitions for tests and cleans them up.</summary>
    internal sealed class ItemTestData
    {
        private readonly List<Object> _created = new List<Object>();

        public ItemDefinition Make(string name, int width = 1, int height = 1, int maxStack = 1, int value = 1,
            EquipSlot slot = EquipSlot.None, float protection = 0f)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.displayName = name;
            item.width = width;
            item.height = height;
            item.maxStack = maxStack;
            item.value = value;
            item.equipSlot = slot;
            item.protection = protection;
            _created.Add(item);
            return item;
        }

        public void Destroy()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }
    }
}
