using System;
using System.Net;
using System.Net.Sockets;

namespace Arcade.Multiplayer
{
    // Separate unicast socket. Only the exact Arcade challenge is echoed, with a different tag.
    public sealed class UdpProbe : IDisposable
    {
        public const int Port = 47777;
        readonly LanDiagnostics log;
        readonly byte[] frame = new byte[128];
        Socket socket;
        IPEndPoint remote;
        byte[] challenge;
        double next, started;
        int attempts;
        public bool Active => socket != null;

        public UdpProbe(LanDiagnostics report) => log = report;

        public void Listen() => Open(null);

        public bool Test(string ip, double now)
        {
            if (!BonjourRooms.Local(ip)) return false;
            if (!Open(new IPEndPoint(IPAddress.Parse(ip), Port))) return false;
            challenge = Guid.NewGuid().ToByteArray();
            challenge[0] = 65;
            challenge[1] = 82;
            challenge[2] = 52;
            challenge[3] = 1;
            started = next = now;
            attempts = 0;
            return true;
        }

        bool Open(IPEndPoint target)
        {
            Dispose();
            remote = target;
            log.ProbeRx = log.ProbeTx = 0;
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Bind(new IPEndPoint(IPAddress.Any, target == null ? Port : 0));
                socket.Blocking = false;
                log.Probe = target == null ? "Écoute " + Port : "Vers " + target;
                log.Add("UDP " + log.Probe);
                return true;
            }
            catch (Exception e) { Fail(e); return false; }
        }

        public void Tick(double now)
        {
            if (socket == null) return;
            try
            {
                if (remote != null && now >= next && attempts < 4)
                {
                    socket.SendTo(challenge, remote);
                    log.ProbeTx++;
                    attempts++;
                    next = now + .65;
                }
                for (int i = 0; i < 4 && socket.Poll(0, SelectMode.SelectRead); i++)
                {
                    EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    int n = socket.ReceiveFrom(frame, ref sender);
                    if (n != 16 || frame[0] != 65 || frame[1] != 82 || frame[2] != 52) continue;
                    if (remote == null)
                    {
                        if (frame[3] != 1 || !BonjourRooms.Local(((IPEndPoint)sender).Address.ToString())) continue;
                        log.ProbeRx++;
                        frame[3] = 2;
                        socket.SendTo(frame, 0, n, SocketFlags.None, sender);
                        log.ProbeTx++;
                        log.Probe = "Réponse à " + ((IPEndPoint)sender).Address;
                        if (log.ProbeRx <= 4) log.Add("Écho UDP vers " + sender);
                    }
                    else if (sender.Equals(remote) && frame[3] == 2 && Matches())
                    {
                        log.ProbeRx++;
                        log.Probe = "Réponse reçue";
                        log.Add($"Écho UDP reçu de {sender} après {(now-started)*1000:F0} ms, essai {attempts}");
                        Stop();
                        return;
                    }
                }
                if (remote != null && now - started >= 3)
                {
                    log.Probe = "Sans réponse";
                    log.Add("UDP " + remote + " sans réponse en 3 s", true);
                    Stop();
                }
            }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock) { }
            catch (Exception e) { Fail(e); }
        }

        bool Matches()
        {
            for (int i = 4; i < challenge.Length; i++)
                if (frame[i] != challenge[i]) return false;
            return true;
        }

        void Fail(Exception e)
        {
            log.Probe = "Erreur";
            string code = e is SocketException s ? s.SocketErrorCode + " " + s.ErrorCode : e.GetType().Name;
            log.Add("UDP " + code + " " + e.Message, true);
            Stop();
        }

        void Stop()
        {
            socket?.Close();
            socket = null;
        }

        public void Dispose()
        {
            if (socket != null) log.Probe = "Arrêté";
            Stop();
        }
    }
}
