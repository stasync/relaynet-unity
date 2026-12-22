using System;
using System.Collections.Generic;

namespace Keel.RelayNet.StateManagement
{
    /// <summary>
    /// Lists for copying a dictionary's keys before a loop that changes the dictionary, reused instead of allocated every
    /// time. Main thread only. Rent with <c>using</c>, so the list goes back to the pool when the loop ends, returns early
    /// or throws:
    /// <code>
    /// using (var uids = NetListPool&lt;NetObjectUid&gt;.RentKeys(states))
    /// foreach (var uid in uids) { ... }
    /// </code>
    /// A loop inside another one gets a list of its own.
    /// </summary>
    internal static class NetListPool<T>
    {
        private static readonly Stack<List<T>> s_pool = new();

        internal static PooledList RentKeys<TValue>(IReadOnlyDictionary<T, TValue> source)
        {
            // Every source is a Dictionary (ObjectStates is one behind its interface). Looping over the Dictionary's own Keys
            // uses its struct enumerator; through IReadOnlyDictionary.Keys it would be boxed, one allocation per call.
            var dictionary = (Dictionary<T, TValue>)source;

            var list = s_pool.Count > 0 ? s_pool.Pop() : new List<T>(dictionary.Count);

            // Not AddRange: on Mono it copies an ICollection through a temporary array.
            foreach (var key in dictionary.Keys)
                list.Add(key);

            return new PooledList(list);
        }

        private static void Return(List<T> list)
        {
            list.Clear();
            s_pool.Push(list);
        }

        /// <summary>
        /// Keys rented from <see cref="NetListPool{T}"/>: loop over them, and dispose this to give the list back. A struct,
        /// so neither <c>using</c> nor <c>foreach</c> allocates. Dispose it once, through <c>using</c>: disposing a copy as
        /// well would return the list twice, and two later loops would share it.
        /// </summary>
        internal readonly struct PooledList : IDisposable
        {
            private readonly List<T> _list;

            internal PooledList(List<T> list) =>
                _list = list;

            public List<T>.Enumerator GetEnumerator() =>
                _list.GetEnumerator();

            public void Dispose() =>
                Return(_list);
        }
    }
}
