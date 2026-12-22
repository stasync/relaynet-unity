using System.Collections;
using System.Collections.Generic;

namespace Keel.RelayNet
{
    /// <summary>
    /// A read-only view of a list. <c>foreach</c> over it doesn't allocate, while <c>foreach</c> over
    /// <see cref="IReadOnlyList{T}"/> boxes the list's enumerator. Used as the interface, it boxes like before.
    /// </summary>
    public readonly struct ReadOnlyListView<T> : IReadOnlyList<T>
    {
        private static readonly List<T> s_empty = new();

        /// <summary>
        /// An empty view. Every one shares the same list: nothing can add to it through a view.
        /// </summary>
        internal static ReadOnlyListView<T> Empty => new(s_empty);

        private readonly List<T> _list;

        internal ReadOnlyListView(List<T> list) =>
            _list = list;

        public int Count => _list.Count;

        public T this[int index] => _list[index];

        public List<T>.Enumerator GetEnumerator() =>
            _list.GetEnumerator();

        IEnumerator<T> IEnumerable<T>.GetEnumerator() =>
            _list.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() =>
            _list.GetEnumerator();
    }
}
