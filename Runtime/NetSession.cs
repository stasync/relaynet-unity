using System;
using System.Collections.Generic;
using System.Net;
using Keel.RelayNet.Compression;
using Keel.RelayNet.StateManagement;

namespace Keel.RelayNet
{
    public sealed class NetSession
    {
        /// <summary>
        /// The opcode of world updates. Sent over the wire - the value must not change.
        /// </summary>
        private const uint NET_WORLD_UPDATE = 2;

        /// <summary>
        /// Every session alive at the moment, in creation order. Kept for the debug tooling - there is no other way to
        /// reach a session from the outside, whoever creates a session holds its own reference.
        /// </summary>
        public static ReadOnlyListView<NetSession> All => new(s_all);
        private static readonly List<NetSession> s_all = new();

        public event Action Disposed = delegate { };

        public ClientUid SessionOwner { get; private set; }
        public NetWorldRuntime MainWorld { get; private set; }

        public bool IsConnected => _clientSession is { IsConnected: true };

        /// <summary>
        /// The traffic of the underlying transport, or an empty one for an already disposed session.
        /// </summary>
        public NetTransferStatistics Statistics => _clientSession?.Statistics ?? default;

        /// <summary>
        /// The messages the session exchanged, before and after compression, or an empty count for an already disposed
        /// session.
        /// </summary>
        public NetPayloadStatistics PayloadStatistics => _clientSession?.PayloadStatistics ?? default;

        /// <summary>
        /// The compressor the session was created with, or null when it sends payloads as they are.
        /// </summary>
        public INetCompressor Compressor { get; }

        private RelaySession _clientSession;

        /// <param name="compressor">
        /// Compresses what the session sends and restores what it receives, or null to send it as is. Every client in
        /// the room must use the same compressor.
        /// </param>
        public NetSession(IPAddress address, ushort port, string connectionData = null, INetCompressor compressor = null)
            : this(new RelayUdpTransport(), new IPEndPoint(address, port), connectionData, compressor)
        {
        }

        /// <summary>
        /// Creates an offline session - the relay server is emulated in-process, so the local client is the only
        /// (and therefore the master) client of the room. Everything above this point behaves exactly as online.
        /// Nothing leaves the process, but <see cref="Statistics"/> still counts the compressed payloads, which shows
        /// what a <paramref name="compressor"/> saves.
        /// </summary>
        public static NetSession CreateOffline(INetCompressor compressor = null) =>
            new(new RelayLoopbackTransport(), new IPEndPoint(IPAddress.Loopback, port: 0), connectionData: null, compressor);

        private NetSession(IRelayTransport transport, IPEndPoint endPoint, string connectionData, INetCompressor compressor)
        {
            Compressor = compressor;
            MainWorld = new NetWorldRuntime(masterClientUidProvider: () => SessionOwner);
            MainWorld.DataSendRequested += OnWorldDataSendRequest;
            MainWorld.Disposed += OnWorldDisposed;

            _clientSession = new RelaySession(transport, endPoint, connectionData, compressor);
            _clientSession.LocalUserDisconnected += OnLocalUserDisconnected;
            _clientSession.DataReceived += OnDataReceived;
            _clientSession.LocalUserConnected += OnLocalUserConnected;
            _clientSession.RemoteUserDisconnected += OnRemoteUserDisconnected;
            _clientSession.RemoteUserConnected += OnRemoteUserConnected;

            s_all.Add(this);
        }

        private void OnWorldDisposed()
        {
            if (MainWorld != null)
            {
                MainWorld.DataSendRequested -= OnWorldDataSendRequest;
                MainWorld.Disposed -= OnWorldDisposed;
            }

            MainWorld = null;

            if (_clientSession != null)
            {
                _clientSession.TryDispose();

                _clientSession.LocalUserDisconnected -= OnLocalUserDisconnected;
                _clientSession.DataReceived -= OnDataReceived;
                _clientSession.LocalUserConnected -= OnLocalUserConnected;
                _clientSession.RemoteUserDisconnected -= OnRemoteUserDisconnected;
                _clientSession.RemoteUserConnected -= OnRemoteUserConnected;
            }

            _clientSession = null;
            s_all.Remove(this);

            Disposed();
        }

        public void Update(float deltaTime)
        {
            _clientSession?.Update(deltaTime);
            MainWorld?.Update(deltaTime);
        }

        public void Dispose() =>
            MainWorld?.Dispose();

        private void OnLocalUserDisconnected() =>
            MainWorld?.Dispose();

        private void OnDataReceived(ClientUid senderConnectionId, uint userDataOpCode, byte[] data, DeliveryMethod deliveryMethod)
        {
            switch (userDataOpCode)
            {
                case NET_WORLD_UPDATE:
                {
                    MainWorld.ScheduleRemoteUpdate(data);
                    break;
                }
            }
        }
        
        private void RecalculateSessionOwner()
        {
            SessionOwner = ClientUid.Invalid;
            foreach (var clientUid in _clientSession.ConnectedClients)
            {
                if (clientUid < SessionOwner || !SessionOwner.IsValid)
                    SessionOwner = clientUid;
            }
        }

        private void OnLocalUserConnected()
        {
            RecalculateSessionOwner();
            MainWorld.RegisterLocalPlayer(_clientSession.ConnectionUid);
        }

        private void OnRemoteUserDisconnected(ClientUid clientUid)
        {
            RecalculateSessionOwner();
            MainWorld.OnDisconnect(clientUid);
        }

        private void OnRemoteUserConnected(ClientUid clientUid) =>
            RecalculateSessionOwner();

        private void OnWorldDataSendRequest(byte[] data, DeliveryMethod deliveryMethod) =>
            _clientSession.SendData(NET_WORLD_UPDATE, data, deliveryMethod);
    }
}