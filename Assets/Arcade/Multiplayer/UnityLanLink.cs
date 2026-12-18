using System;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Arcade.Multiplayer
{
    // One peer and two delivery policies. No network objects or cloud services.
    public sealed class UnityLanLink : ILanLink
    {
        struct Envelope : INetworkSerializeByMemcpy { public Packet value; }
        readonly NetworkManager manager;
        readonly UnityTransport transport;
        readonly string name;
        readonly bool host;
        readonly LanDiagnostics log;
        string guest;
        ulong peer;
        bool online, disposed;
#if DEBUG && UNITY_STANDALONE_OSX
        // Opt-in deterministic impairment of the real sample channel, after delivery by UTP.
        readonly bool impaired = Debug.isDebugBuild && Array.IndexOf(Environment.GetCommandLineArgs(), "-lanImpair") >= 0;
        readonly System.Collections.Generic.Queue<(float due, Packet value)> delayed = new();
        public void FlushSamples()
        {
            while (delayed.Count > 0 && delayed.Peek().due <= Time.unscaledTime)
                Received?.Invoke(delayed.Dequeue().value);
        }
#endif
        public event Action<Packet> Received;
        public event Action<string> Lost;
        public event Action<string> Connected;
        public double Clock => manager.ServerTime.Time;
        public ulong Ping => online && manager.IsListening ? transport.GetCurrentRtt(peer) : 0;

        public UnityLanLink(bool server, string nickname, LanDiagnostics diagnostics)
        {
            log = diagnostics;
            name = nickname;
            host = server;
            var root = new GameObject("Arcade · LAN");
            root.SetActive(false);
            manager = root.AddComponent<NetworkManager>();
            transport = root.AddComponent<UnityTransport>();
            transport.DisconnectTimeoutMS = 5500;
            transport.ConnectTimeoutMS = 750;
            transport.MaxConnectAttempts = 12;
            manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport, EnableSceneManagement = false,
                ConnectionApproval = true, TickRate = LanSession.Frequency,
                ConnectionData = Encoding.UTF8.GetBytes(LanSession.Version + "|" + name)
            };
            manager.RunInBackground = Application.runInBackground;
            root.SetActive(true);
            if (host) manager.ConnectionApprovalCallback = Approve;
            manager.OnClientConnectedCallback += Joined;
            manager.OnClientDisconnectCallback += Left;
            manager.OnTransportFailure += Failed;
            transport.OnTransportEvent += TransportEvent;
            Application.logMessageReceived += TransportLog;
        }

        public bool Open(string address, ushort port)
        {
            transport.SetConnectionData(true, address, port, host ? "0.0.0.0" : null);
            if (!(host ? manager.StartServer() : manager.StartClient()))
            {
                log.Add(host ? "StartServer a échoué sur " + log.Listener : "StartClient a échoué", true);
                return false;
            }
            var bound = transport.GetLocalEndpoint();
            log.Endpoint = bound.ToString();
            if (host)
            {
                if (!Listening || bound.Port != port)
                {
                    log.Add("Échec de vérification de l’écoute " + bound, true);
                    return false;
                }
                log.Server = "Actif";
                log.Step("Écoute confirmée " + bound);
            }
            else log.Step("UTP vers " + address + ":" + port);
            manager.CustomMessagingManager.OnUnnamedMessage += Message;
            return true;
        }

        public bool Listening => host && !disposed && manager && manager.IsServer && manager.IsListening &&
            transport.GetNetworkDriver().Listening;

        public void Sample()
        {
            if (disposed || !transport || !transport.GetNetworkDriver().IsCreated) return;
            var metrics = transport.GetNetworkDriver().GetStatistics();
            log.Tx = metrics.TxTotalPackets;
            log.Rx = metrics.RxTotalPackets;
            if (host) log.Server = Listening ? "Actif" : "Arrêté";
        }

        void TransportEvent(Unity.Netcode.NetworkEvent type, ulong id, ArraySegment<byte> data, float time)
        {
            if (type == Unity.Netcode.NetworkEvent.Data || type == Unity.Netcode.NetworkEvent.Nothing) return;
            Sample();
            log.Step($"UTP {type} · pair {id}");
        }

        void TransportLog(string message, string trace, LogType type)
        {
            if (type == LogType.Log || string.IsNullOrEmpty(message)) return;
            if (trace.Contains("Unity.Netcode") || trace.Contains("Unity.Networking.Transport") ||
                message.Contains("[Netcode]") || message.Contains("UDP socket"))
                log.Add("Transport · " + message, true);
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            string hello = request.Payload is { Length: > 0 and <= 64 } ? Encoding.UTF8.GetString(request.Payload) : "";
            string reason = LanSession.CheckJoin(hello, guest != null, out var nickname);
            if (reason != null) { log.Add(reason, true); response.Reason = reason; return; }
            log.Step("NGO · client approuvé");
            guest = nickname;
            response.Approved = true;
            peer = request.ClientNetworkId;
        }

        void Joined(ulong id)
        {
            log.Step("NGO · connecté " + id);
            if (!host || id != peer) return;
            online = true;
            Send(new Packet { op = Op.Welcome, a = LanSession.Version, b = LanSession.RoomRevision });
            Connected?.Invoke(guest);
        }

        void Left(ulong id)
        {
            if (disposed || host && (guest == null || id != peer)) return;
            online = false;
            Sample();
            string reason = manager.DisconnectReason;
            log.Add($"NGO déconnecté · {reason} · UTP {log.Tx}/{log.Rx}", true);
            Lost?.Invoke(reason == LanText.Version || reason == LanText.Full ? reason : LanText.Lost);
        }

        void Failed()
        {
            log.Add("NGO OnTransportFailure", true);
            Lost?.Invoke(LanText.Failed);
        }

        void Message(ulong sender, FastBufferReader reader)
        {
            if (disposed || sender != peer || reader.Length - reader.Position < FastBufferWriter.GetWriteSize<Envelope>()) return;
            reader.ReadValueSafe(out Envelope envelope);
            log.Received++;
            var p = envelope.value;
            if (p.op == Op.Welcome && !host && !online)
            {
                if (p.a != LanSession.Version || p.b != LanSession.RoomRevision)
                {
                    Lost?.Invoke(LanText.Version);
                    return;
                }
                int n = reader.Length - reader.Position;
                if (n < 1 || n > 64) return;
                var bytes = new byte[n];
                reader.ReadBytesSafe(ref bytes, n);
                online = true;
                Connected?.Invoke(LanHub.Clean(Encoding.UTF8.GetString(bytes)));
            }
            else if (online && p.op == Op.Close) Lost?.Invoke(LanText.Left);
#if DEBUG && UNITY_STANDALONE_OSX
            else if (online && impaired && p.Stream)
            {
                if (p.op == Op.Impact || p.seq % 10 != 0) delayed.Enqueue((Time.unscaledTime + .05f, p));
            }
#endif
            else if (online) Received?.Invoke(p);
        }

        public void Send(Packet p)
        {
            if (disposed || !online || !manager.IsListening) return;
            using var writer = new FastBufferWriter(160, Allocator.Temp);
            writer.WriteValueSafe(new Envelope { value = p });
            if (p.op == Op.Welcome) writer.WriteBytesSafe(Encoding.UTF8.GetBytes(name));
            log.Sent++;
            manager.CustomMessagingManager.SendUnnamedMessage(peer, writer,
                p.Stream ? NetworkDelivery.Unreliable : NetworkDelivery.ReliableSequenced);
        }

        public void Dispose()
        {
            Application.logMessageReceived -= TransportLog;
            if (disposed || !manager) return;
            Sample();
            transport.OnTransportEvent -= TransportEvent;
            Send(new Packet { op = Op.Close });
            disposed = true;
            manager.OnClientConnectedCallback -= Joined;
            manager.OnClientDisconnectCallback -= Left;
            manager.OnTransportFailure -= Failed;
            if (manager.CustomMessagingManager != null) manager.CustomMessagingManager.OnUnnamedMessage -= Message;
            manager.Shutdown();
            Object.Destroy(manager.gameObject, .25f);
        }
    }
}
