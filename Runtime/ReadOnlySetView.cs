using System.Collections;
using System.Collections.Generic;

namespace Keel.RelayNet
{
    /// <summary>
    /// A read-only view of a hash set. <c>foreach</c> over it doesn't allocate, while <c>foreach</c> over
    /// <see cref="IReadOnlyCollection{T}"/> boxes the set's enumerator. Used as the interface, it boxes like before.
    /// </summary>
    public readonly struct ReadOnlySetView<T> : IReadOnlyCollection<T>
    {
        private static readonly HashSet<T> s_empty = new();

        /// <summary>
        /// An empty view. Every one shares the same set: nothing can add to it through a view.
        /// </summary>
        internal static ReadOnlySetView<T> Empty => new(s_empty);

        private readonly HashSet<T> _set;

        internal ReadOnlySetView(HashSet<T> set) =>
            _set = set;

        public int Count => _set.Count;

        public bool Contains(T item) =>
            _set.Contains(item);

        public HashSet<T>.Enumerator GetEnumerator() =>
            _set.GetEnumerator();

        IEnumerator<T> IEnumerable<T>.GetEnumerator() =>
            _set.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            _set.GetEnumerator();
    }
}
