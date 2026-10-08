using System.Collections.Generic;
using Souls.Data;
using UnityEngine;

namespace Souls.Items
{
    /// <summary>
    /// Maps the ids stored in a save file back to item assets. Saves store ids rather than references because
    /// a reference would silently break the moment an item is moved or reimported.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ItemDatabase : MonoBehaviour
    {
        [SerializeField] ItemDef[] items;

        readonly Dictionary<string, ItemDef> byId = new Dictionary<string, ItemDef>();

        public static ItemDatabase Instance { get; private set; }

        public IReadOnlyList<ItemDef> Items => items;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) byId[items[i].Id] = items[i];
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static ItemDef Find(string id)
        {
            if (Instance == null || string.IsNullOrEmpty(id)) return null;
            return Instance.byId.TryGetValue(id, out ItemDef item) ? item : null;
        }
    }
}
