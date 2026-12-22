using System.Collections.Generic;
using Keel.Networking;

namespace Keel.RelayNet.StateManagement.Snapshots
{
    public readonly struct NetObjectRpcBufferSnapshot
    {
        public readonly ReadOnlyListView<NetObjectRpcStateSnapshot> TemporalBuffer;

        internal NetObjectRpcBufferSnapshot(NetObjectRpcBuffer state)
        {
            if (state.TemporalBuffer.Count == 0)
            {
                TemporalBuffer = ReadOnlyListView<NetObjectRpcStateSnapshot>.Empty;
                return;
            }

            var temporalBuffer = new List<NetObjectRpcStateSnapshot>(state.TemporalBuffer.Count);
            foreach (var rpc in state.TemporalBuffer)
                temporalBuffer.Add(rpc.ToSnapshot());

            TemporalBuffer = new(temporalBuffer);
        }

        internal NetObjectRpcBufferSnapshot(NetReader reader)
        {
            var temporalBufferLength = reader.ReadPackedUInt32();
            if (temporalBufferLength == 0)
            {
                TemporalBuffer = ReadOnlyListView<NetObjectRpcStateSnapshot>.Empty;
                return;
            }

            var temporalBuffer = new List<NetObjectRpcStateSnapshot>((int)temporalBufferLength);
            for (var index = 0; index < temporalBufferLength; index++)
                temporalBuffer.Add(new NetObjectRpcStateSnapshot(reader));

            TemporalBuffer = new(temporalBuffer);
        }

        internal void Serialize(NetWriter writer)
        {
            writer.WritePackedUInt32((uint)TemporalBuffer.Count);
            foreach (var rpcStateSnapshot in TemporalBuffer)
                rpcStateSnapshot.Serialize(writer);
        }

        public int GetSize()
        {
            var result = 0;
            foreach (var snapshot in TemporalBuffer)
                result += snapshot.GetSize();

            return result;
        }
    }
}
