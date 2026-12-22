using System.Collections;
using System.Collections.Generic;

namespace Keel.RelayNet
{
    /// <summary>
    /// A read-only view of a dictionary. <c>foreach</c> over it, its <see cref="Keys"/> or its <see cref="Values"/>
    /// doesn't allocate, while <c>foreach</c> over <see cref="IReadOnlyDictionary{TKey,TValue}"/> boxes the enumerator.
    /// Used as the interface, it boxes like before.
    /// </summary>
    public readonly struct ReadOnlyDictionaryView<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>
    {
        private static readonly Dictionary<TKey, TValue> s_empty = new();

        /// <summary>
        /// An empty view. Every one shares the same dictionary: nothing can add to it through a view.
        /// </summary>
        internal static ReadOnlyDictionaryView<TKey, TValue> Empty => new(s_empty);

        private readonly Dictionary<TKey, TValue> _dictionary;

        internal ReadOnlyDictionaryView(Dictionary<TKey, TValue> dictionary) =>
            _dictionary = dictionary;

        public int Count => _dictionary.Count;

        public TValue this[TKey key] => _dictionary[key];

        public Dictionary<TKey, TValue>.KeyCollection Keys => _dictionary.Keys;

        public Dictionary<TKey, TValue>.ValueCollection Values => _dictionary.Values;

        public bool ContainsKey(TKey key) =>
            _dictionary.ContainsKey(key);

        public bool TryGetValue(TKey key, out TValue value) =>
            _dictionary.TryGetValue(key, out value);

        public Dictionary<TKey, TValue>.Enumerator GetEnumerator() =>
            _dictionary.GetEnumerator();

        IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => _dictionary.Keys;

        IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => _dictionary.Values;

        IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() =>
            _dictionary.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            _dictionary.GetEnumerator();
    }
}
