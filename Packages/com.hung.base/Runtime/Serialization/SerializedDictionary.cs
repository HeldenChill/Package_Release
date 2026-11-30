using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hung.Base
{
    /// <summary>Dictionary that Unity serializes as a list of key/value entries.</summary>
    [Serializable]
    public sealed class SerializedDictionary<TKey, TValue> : ISerializationCallbackReceiver
    {
        [Serializable]
        private struct Entry
        {
            public TKey key;
            public TValue value;
        }

        [SerializeField] private List<Entry> entries = new();

        private Dictionary<TKey, TValue> map = new();

        // ponytail: while the inspector holds duplicate or null keys, runtime edits to Value are not
        // written back, otherwise the row being authored would vanish.
        private bool hasInvalidEntries;

        /// <summary>Gets or sets the live dictionary. Never null.</summary>
        public Dictionary<TKey, TValue> Value
        {
            get => map;
            set => map = value ?? new Dictionary<TKey, TValue>();
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            if (hasInvalidEntries) return;

            entries.Clear();
            foreach (KeyValuePair<TKey, TValue> pair in map)
                entries.Add(new Entry { key = pair.Key, value = pair.Value });
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            map.Clear();
            hasInvalidEntries = false;
            foreach (Entry entry in entries)
                if (entry.key is null || !map.TryAdd(entry.key, entry.value)) hasInvalidEntries = true;
        }
    }
}
