using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using AOT;

namespace Arcade.Multiplayer
{
    // DNS-SD is driven by non-blocking polling on Unity's main thread.
    public sealed class BonjourRooms : IDisposable
    {
        readonly LanDiagnostics log;
        bool publishing;
        public BonjourRooms(LanDiagnostics report = null) => log = report ?? new LanDiagnostics();
        public const string Service = "_arcade4._udp";
        public readonly struct Room
        {
            public readonly string Name, Address;
            public readonly ushort Port;
            public Room(string name, string address, ushort port) { Name = name; Address = address; Port = port; }
        }
        public readonly List<Room> Rooms = new();
        public string Error { get; private set; }
        public int Revision { get; private set; }

        public static bool Local(string text)
        {
            if (string.IsNullOrEmpty(text) || !IPAddress.TryParse(text, out var ip) ||
                ip.AddressFamily != AddressFamily.InterNetwork || ip.ToString() != text) return false;
            var b = ip.GetAddressBytes();
            return b[0] == 10 || b[0] == 127 || b[0] == 192 && b[1] == 168 ||
                b[0] == 172 && b[1] >= 16 && b[1] <= 31 || b[0] == 169 && b[1] == 254;
        }

#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX || UNITY_IOS
#if UNITY_IOS && !UNITY_EDITOR
        const string SystemLib = "__Internal";
#else
        const string SystemLib = "/usr/lib/libSystem.B.dylib";
#endif
        [StructLayout(LayoutKind.Sequential)]
        struct PollFd { public int fd; public short events, returned; }
        [StructLayout(LayoutKind.Sequential)]
        struct Interface { public IntPtr next, name; public uint flags; public IntPtr address; }

        delegate void Published(IntPtr sd, uint flags, int error, IntPtr name, IntPtr type, IntPtr domain, IntPtr ctx);
        delegate void Found(IntPtr sd, uint flags, uint index, int error, IntPtr name, IntPtr type, IntPtr domain, IntPtr ctx);
        delegate void Resolved(IntPtr sd, uint flags, uint index, int error, IntPtr name, IntPtr host, ushort port, ushort length, IntPtr txt, IntPtr ctx);
        [DllImport(SystemLib)] static extern int getifaddrs(out IntPtr list);
        [DllImport(SystemLib)] static extern void freeifaddrs(IntPtr list);
        [DllImport(SystemLib)] static extern int poll(ref PollFd fds, uint count, int timeout);
        [DllImport(SystemLib)] static extern int DNSServiceRegister(out IntPtr sd, uint flags, uint index, string name, string type, string domain, string host, ushort port, ushort size, byte[] txt, Published callback, IntPtr ctx);
        [DllImport(SystemLib)] static extern int DNSServiceBrowse(out IntPtr sd, uint flags, uint index, string type, string domain, Found callback, IntPtr ctx);
        [DllImport(SystemLib)] static extern int DNSServiceResolve(out IntPtr sd, uint flags, uint index, string name, string type, string domain, Resolved callback, IntPtr ctx);
        [DllImport(SystemLib)] static extern int DNSServiceRefSockFD(IntPtr sd);
        [DllImport(SystemLib)] static extern int DNSServiceProcessResult(IntPtr sd);
        [DllImport(SystemLib)] static extern void DNSServiceRefDeallocate(IntPtr sd);
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Published published = DidPublish;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Found found = DidFind;
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Resolved resolved = DidResolve;
        readonly Dictionary<IntPtr, string> pending = new();
        readonly List<IntPtr> work = new();
        IntPtr service;
        GCHandle handle;
        IntPtr Context
        {
            get
            {
                if (!handle.IsAllocated) handle = GCHandle.Alloc(this);
                return GCHandle.ToIntPtr(handle);
            }
        }
        static BonjourRooms Owner(IntPtr context) => (BonjourRooms)GCHandle.FromIntPtr(context).Target;
        static ushort Swap(ushort port) => (ushort)((port << 8) | (port >> 8));

        public static string Address(LanDiagnostics report = null)
        {
            string best = null;
            int rank = -1;
            var interfaces = new List<string>();
            if (getifaddrs(out var list) != 0)
            {
                report?.Add("getifaddrs a échoué", true);
                return null;
            }
            try
            {
                for (IntPtr p = list; p != IntPtr.Zero;)
                {
                    var item = Marshal.PtrToStructure<Interface>(p);
                    p = item.next;
                    if ((item.flags & 1) == 0 || item.address == IntPtr.Zero || Marshal.ReadByte(item.address, 1) != 2) continue;
                    string nic = Marshal.PtrToStringAnsi(item.name);
                    if (nic == null) continue;
                    byte[] bytes = new byte[4];
                    Marshal.Copy(item.address + 4, bytes, 0, 4);
                    var ip = new IPAddress(bytes).ToString();
                    interfaces.Add(nic + " " + ip);
                    if (!nic.StartsWith("en", StringComparison.Ordinal) || !Local(ip) || bytes[0] == 127) continue;
                    int score = (nic == "en0" ? 2 : 1) + (bytes[0] == 169 ? 0 : 4);
                    if (score <= rank) continue;
                    rank = score;
                    best = ip;
                }
            }
            finally { freeifaddrs(list); }
            if (report != null)
            {
                report.Interfaces = string.Join(", ", interfaces);
                report.Local = best ?? "Aucune IPv4 Wi-Fi";
            }
            return best;
        }

        public void Publish(string name, string address, ushort port)
        {
            Dispose();
            publishing = true;
            if (string.IsNullOrEmpty(address)) { Check(-65566); return; }
            log.Advertised = address + ":" + port;
            log.Publication = "En cours…";
            log.Add("DNSServiceRegister " + Service + " " + log.Advertised);
            var data = Encoding.ASCII.GetBytes(" ip=" + address);
            data[0] = (byte)(data.Length - 1);
            Check(DNSServiceRegister(out service, 0, 0, name, Service, "local.", null,
                Swap(port), (ushort)data.Length, data, published, Context));
        }

        public void Browse()
        {
            Dispose();
            publishing = false;
            log.Search = "Active";
            log.Add("DNSServiceBrowse " + Service);
            Check(DNSServiceBrowse(out service, 0, 0, Service, "local.", found, Context));
        }

        void Check(int error)
        {
            if (error == 0) return;
            Error = error == -65570 || error == -65555 || error == -65571 ? LanText.Denied : LanText.DiscoveryFailed;
            string status = "DNS-SD " + error;
            if (publishing) log.Publication = status; else log.Search = status;
            log.Add(status + " · " + Error, true);
            Revision++;
        }

        [MonoPInvokeCallback(typeof(Published))]
        static void DidPublish(IntPtr sd, uint flags, int error, IntPtr name, IntPtr type, IntPtr domain, IntPtr ctx)
        {
            var self = Owner(ctx);
            if (error != 0) { self.Check(error); return; }
            self.log.Publication = "Publiée";
            self.log.Add("DNS-SD publié · " + Marshal.PtrToStringAnsi(name));
        }

        [MonoPInvokeCallback(typeof(Found))]
        static void DidFind(IntPtr sd, uint flags, uint index, int error, IntPtr name, IntPtr type, IntPtr domain, IntPtr ctx)
        {
            var self = Owner(ctx);
            if (error != 0) { self.Check(error); return; }
            var key = Marshal.PtrToStringAnsi(name);
            if ((flags & 2) == 0)
            {
                self.Rooms.RemoveAll(r => r.Name == key);
                self.UpdateRooms();
                return;
            }
            if (self.pending.Count >= 24) return;
            int err = DNSServiceResolve(out var query, 0, index, key, Service, "local.", resolved, ctx);
            if (err == 0) self.pending[query] = key;
            else self.Check(err);
        }

        [MonoPInvokeCallback(typeof(Resolved))]
        static void DidResolve(IntPtr sd, uint flags, uint index, int error, IntPtr name, IntPtr host, ushort port, ushort length, IntPtr txt, IntPtr ctx)
        {
            var self = Owner(ctx);
            if (error != 0) { self.Check(error); return; }
            if (length < 11 || length > 20 || txt == IntPtr.Zero || Marshal.ReadByte(txt) != length - 1 || port == 0) return;
            string field = Marshal.PtrToStringAnsi(txt + 1, length - 1);
            if (!field.StartsWith("ip=", StringComparison.Ordinal) || !Local(field.Substring(3))) return;
            string key = self.pending[sd];
            self.Rooms.RemoveAll(r => r.Name == key);
            self.Rooms.Add(new Room(key, field.Substring(3), Swap(port)));
            self.UpdateRooms();
        }

        void UpdateRooms()
        {
            log.Rooms = Rooms.Count == 0 ? "—" : string.Join(", ", Rooms.ConvertAll(r => LanHub.Clean(r.Name) + " " + r.Address + ":" + r.Port));
            log.Add("DNS-SD salles · " + log.Rooms);
            Revision++;
        }

        bool Process(IntPtr sd)
        {
            var fd = new PollFd { fd = DNSServiceRefSockFD(sd), events = 1 };
            if (fd.fd < 0) { Check(-65541); return false; }
            int result = poll(ref fd, 1, 0);
            if (result <= 0) return false;
            if ((fd.returned & 1) == 0) { Check(-65563); return false; }
            Check(DNSServiceProcessResult(sd));
            return true;
        }

        public void Tick()
        {
            if (service == IntPtr.Zero || Error != null) return;
            Process(service);
            work.Clear();
            foreach (var sd in pending.Keys) work.Add(sd);
            foreach (var sd in work)
            {
                if (!Process(sd)) continue;
                DNSServiceRefDeallocate(sd);
                pending.Remove(sd);
            }
        }

        public void Dispose()
        {
            if (service != IntPtr.Zero) DNSServiceRefDeallocate(service);
            service = IntPtr.Zero;
            log.Publication = log.Search = "Inactive";
            log.Rooms = "—";
            foreach (var sd in pending.Keys) DNSServiceRefDeallocate(sd);
            pending.Clear();
            if (handle.IsAllocated) handle.Free();
            Rooms.Clear();
            Error = null;
            Revision++;
        }
#else
        public static string Address(LanDiagnostics report = null) => null;
        public void Browse() => Error = LanText.DiscoveryFailed;
        public void Publish(string name, string address, ushort port) => Error = LanText.DiscoveryFailed;
        public void Tick() { }
        public void Dispose() => Rooms.Clear();
#endif
    }
}
