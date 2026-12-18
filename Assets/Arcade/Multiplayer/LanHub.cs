using System;
using Arcade.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Arcade.Multiplayer
{
    public sealed class LanHub : MonoBehaviour
    {
        public const ushort DefaultPort = 47774;
        const string NameKey = "arcade.lan.nickname";
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // Cleared by OnDestroy.
        public static LanHub Instance { get; private set; }
        public static LanHub Ensure()
        {
            if (!Instance)
            {
                Instance = new GameObject("Local multiplayer").AddComponent<LanHub>();
                DontDestroyOnLoad(Instance.gameObject);
            }
            return Instance;
        }

        public readonly LanDiagnostics Report = new();
        public BonjourRooms Discovery { get; private set; }
        public AppleNearby Nearby { get; private set; }
        public UdpProbe Probe { get; private set; }
        float nextSample;
        bool browsing;
        public LanSession Session { get; private set; }
        public string Name { get; private set; }
        public string Peer { get; private set; }
        public string Address { get; private set; }
        public ushort Port { get; private set; }
        public string Notice { get; set; }
        public bool OpenMenu { get; set; }
        public LinkState State => Session?.State ?? LinkState.Offline;
        public bool Host => Session?.Host == true;
        public ulong Ping => link?.Ping ?? 0;
        public double Clock => link?.Clock ?? 0;
        public event Action<Op> Changed;
        ILanLink link;
        string failure, destination;
        float timeout;
        bool quitting;

        public static string Clean(string value)
        {
            var s = (value ?? "").Trim();
            string clean = "";
            foreach (char ch in s)
            {
                if (clean.Length == 12) break;
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' || ch == ' ') clean += ch;
            }
            return string.IsNullOrWhiteSpace(clean) ? LanText.Player : clean.Trim();
        }

        void Awake()
        {
            Discovery = new BonjourRooms(Report);
            Nearby = new AppleNearby(Report);
            Probe = new UdpProbe(Report);
            Name = Clean(PlayerPrefs.GetString(NameKey, LanText.Player));
        }

        public void Browse()
        {
            if (Session != null) return;
            BonjourRooms.Address(Report);
            browsing = true;
            Nearby.Browse();
            try { Discovery.Browse(); }
            catch (Exception e) { Report.Add("Bonjour · " + e.Message, true); }
        }

        public void StopBrowsing()
        {
            if (!browsing) return;
            browsing = false;
            Discovery.Dispose();
            Nearby.Stop();
            Probe.Dispose();
        }

        public void JoinNearby(string name)
        {
            if (!browsing || Session != null) return;
            ushort port = Nearby.Connect(name);
            browsing = false;
            if (port == 0) { Close(LanText.Failed); return; }
            StartLink(false, "127.0.0.1", port, name);
        }

        public void Rename(string text)
        {
            Name = Clean(text);
            PlayerPrefs.SetString(NameKey, Name);
            PlayerPrefs.Save();
        }

        public void Open(bool host, string ip, ushort port)
        {
            if (Session != null) return;
            if (port == 0 || !host && !BonjourRooms.Local(ip))
            {
                Notice = LanText.Invalid;
                Report.Add(Notice, true);
                return;
            }
            StopBrowsing();
            StartLink(host, ip, port, null);
        }

        void StartLink(bool host, string ip, ushort port, string appleName)
        {
            Discovery.Dispose();
            Probe.Dispose();
            Report.Begin(host, ip, port);
            if (appleName != null) Report.Destination = "Apple · " + Clean(appleName);
            failure = Notice = Peer = null;
            Port = port;
            string local = BonjourRooms.Address(Report);
            Address = host ? local : ip;
            timeout = Time.realtimeSinceStartup + 12;
            try
            {
                var socket = new UnityLanLink(host, Name, Report);
                link = socket;
                Session = new LanSession(link, host);
                Session.Changed += OnChange;
                link.Connected += Connected;
                link.Lost += Lost;
                if (!socket.Open(host ? local ?? "0.0.0.0" : ip, port)) { Close(LanText.Failed); return; }
                if (host)
                {
                    Probe.Listen();
                    Nearby.Host(Name, Port);
                    try { Discovery.Publish(Name, Address, Port); }
                    catch (Exception e) { Report.Add("Bonjour · " + e.Message, true); }
                }
                Changed?.Invoke(Op.Present);
            }
            catch (Exception e)
            {
                Report.Add(e.GetType().Name + " · " + e.Message, true);
                Debug.LogWarning(e.Message);
                Close(LanText.Failed);
            }
        }

        void Connected(string peer)
        {
            Discovery.Dispose();
            Nearby.Accepted();
            Probe.Dispose();
            Report.Step("Bienvenue reçue · " + peer);
            Peer = peer;
            Session.Join();
        }

        void Lost(string reason) => failure ??= State == LinkState.Connecting && reason == LanText.Lost ? LanText.Failed : reason;
        void OnChange(Op action)
        {
            if (action == Op.Load && SceneManager.GetActiveScene().name != Session.Scene) destination = Session.Scene;
            if (action == Op.Return) destination = "ArcadeRoom";
            if (action == Op.Decline) Notice = LanText.Refused;
            if (action == Op.Cancel) Notice = LanText.Cancelled;
            if (action == Op.Invite) Notice = null;
            Changed?.Invoke(action);
        }

        public void Close(string message = null)
        {
            if (Session?.InGame == true || Session?.Away == true && !Host) destination = "ArcadeRoom";
            browsing = false;
            Nearby?.Stop();
            Probe?.Dispose();
            Discovery?.Dispose();
            if (message != null) Report.Add(message, true);
            Report.Step("Déconnecté");
            if (link != null)
            {
                Session.Changed -= OnChange;
                link.Lost -= Lost;
                link.Connected -= Connected;
                link.Dispose();
            }
            Report.Server = "Arrêté";
            link = null;
            Session = null;
            Notice = message;
            Peer = failure = null;
            if (!quitting) Changed?.Invoke(Op.Close);
        }

        void Update()
        {
            Discovery.Tick();
            Nearby.Tick();
            Probe.Tick(Time.realtimeSinceStartupAsDouble);
            if (link is UnityLanLink driver && Time.unscaledTime >= nextSample)
            {
                nextSample = Time.unscaledTime + .25f;
                driver.Sample();
                if (Host && !driver.Listening) failure = LanText.Failed;
            }
#if DEBUG && UNITY_STANDALONE_OSX
            if (link is UnityLanLink debug) debug.FlushSamples();
#endif
            if (State == LinkState.Connecting && Time.realtimeSinceStartup > timeout)
            {
                Report.Add($"Expiration 12 s · {Report.Destination} · UTP {Report.Tx}/{Report.Rx}", true);
                failure = LanText.Failed;
            }
            if (failure != null) Close(failure);
            Session?.Tick();
            if (destination == null || FindAnyObjectByType<SceneTransition>()) return;
            string scene = destination;
            destination = null;
            if (SceneManager.GetActiveScene().name != scene) SceneTransition.Load(scene);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && Session != null)
            {
                Report.Add("Application en arrière-plan", true);
                Close(LanText.Lost);
            }
        }

        void OnApplicationQuit() => quitting = true;
        void OnDestroy()
        {
            quitting = true;
            Close();
            if (Instance == this) Instance = null;
        }
    }
}
