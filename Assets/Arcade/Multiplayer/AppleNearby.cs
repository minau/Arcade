using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Arcade.Multiplayer
{
    // Native Bonjour service for the optional, local Apple peer path.
    public sealed class AppleNearby
    {
        public const string Service = "_arcade-p2p._udp";
        public string[] Names { get; private set; } = Array.Empty<string>();
        public int Revision { get; private set; }
        readonly LanDiagnostics log;
        public AppleNearby(LanDiagnostics report) => log = report;
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ArcadeNearbyHost(string name, ushort port);
        [DllImport("__Internal")] static extern void ArcadeNearbyBrowse();
        [DllImport("__Internal")] static extern ushort ArcadeNearbyConnect(string name);
        [DllImport("__Internal")] static extern void ArcadeNearbyAccepted();
        [DllImport("__Internal")] static extern void ArcadeNearbyStop();
        [DllImport("__Internal")] static extern void ArcadeNearbyRead([Out] byte[] buffer, int length);
        readonly byte[] buffer = new byte[8192];
        string last = "", lastError = "";
        bool active;
        float next;

        public void Host(string name, ushort port)
        {
            ArcadeNearbyHost(name, port);
            active = true;
            log.Add("Publication " + Service);
        }

        public void Browse()
        {
            ArcadeNearbyBrowse();
            active = true;
            log.Add("Recherche " + Service);
        }

        public ushort Connect(string name)
        {
            ushort port = ArcadeNearbyConnect(name);
            log.Add("Lien Apple · " + LanHub.Clean(name) + " · port interne " + port, port == 0);
            Read();
            return port;
        }

        public void Accepted() { if (active) ArcadeNearbyAccepted(); }

        public void Tick()
        {
            if (!active || Time.unscaledTime < next) return;
            next = Time.unscaledTime + .5f;
            Read();
        }

        void Read()
        {
            buffer[0] = 0;
            ArcadeNearbyRead(buffer, buffer.Length);
            int length = Array.IndexOf(buffer, (byte)0);
            if (length <= 0) return;
            string[] lines = Encoding.UTF8.GetString(buffer, 0, length).Split('\n', 3);
            if (lines.Length != 3) return;
            log.Nearby = lines[0];
            if (lines[1] != lastError && lines[1].Length > 0) log.Add("Apple " + lines[1], true);
            lastError = lines[1];
            if (last == lines[2]) return;
            last = lines[2];
            Names = last.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            log.AppleRooms = Names.Length == 0 ? "—" : string.Join(", ", Names);
            log.Add("Salles Apple · " + log.AppleRooms);
            Revision++;
        }

        public void Stop()
        {
            if (!active) return;
            Read();
            ArcadeNearbyStop();
            active = false;
            last = lastError = "";
            Names = Array.Empty<string>();
            log.Nearby = "Inactif";
            log.AppleRooms = "—";
            Revision++;
        }
#else
        public void Host(string name, ushort port) { }
        public void Browse() { }
        public ushort Connect(string name) => 0;
        public void Accepted() { }
        public void Tick() { }
        public void Stop() { }
#endif
    }
}
