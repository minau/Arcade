using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Arcade.Multiplayer
{
    // Bounded, local history survives a failed connection and teardown of the driver.
    public sealed class LanDiagnostics
    {
        readonly Queue<string> events = new();
        readonly Queue<string> errors = new();
        public string Interfaces = "—", Local = "—", Advertised = "—", Destination = "—";
        public string Listener = "—", Endpoint = "—", Server = "Arrêté", Stage = "Hors connexion";
        public string Publication = "Inactive", Search = "Inactive", Rooms = "—";
        public string Probe = "Inactif", Nearby = "Indisponible", AppleRooms = "—";
        public ulong Tx, Rx;
        public int Sent, Received, ProbeTx, ProbeRx;
        public string LastError { get; private set; }

        public void Add(string message, bool error = false)
        {
            string entry = DateTime.Now.ToString("HH:mm:ss.fff") + "  " + message;
            if (events.Count >= 48) events.Dequeue();
            events.Enqueue(entry);
            if (!error) return;
            if (errors.Count >= 8) errors.Dequeue();
            errors.Enqueue(entry);
            LastError = entry;
        }

        public void Step(string message)
        {
            Stage = message;
            Add(message);
        }

        public void Begin(bool host, string ip, ushort port)
        {
            Tx = Rx = 0;
            Sent = Received = 0;
            Endpoint = "—";
            Destination = host ? "—" : ip + ":" + port;
            Listener = host ? "0.0.0.0:" + port : "—";
            Server = host ? "Démarrage" : "Inactif";
            Advertised = "—";
            Step(host ? "Ouverture UDP " + Listener : "Connexion à " + Destination);
        }

        public string Report(LinkState state, bool complete)
        {
            var b = new StringBuilder(800);
            if (complete) b.AppendLine($"Arcade V4.0.1 · protocole {LanSession.Version} · {DateTime.Now:HH:mm:ss}");
            b.AppendLine("IPv4 locale   " + Local);
            b.AppendLine("Interfaces   " + Interfaces);
            b.AppendLine("Écoute demandée   " + Listener);
            b.AppendLine("Socket UTP   " + Endpoint);
            b.AppendLine("Serveur   " + Server);
            b.AppendLine("Annonce   " + Advertised);
            b.AppendLine("Publication   " + Publication);
            b.AppendLine("Recherche   " + Search);
            b.AppendLine("Salles   " + Rooms);
            b.AppendLine("Proximité Apple   " + Nearby);
            b.AppendLine("Salles Apple   " + AppleRooms);
            b.AppendLine("Destination   " + Destination);
            b.AppendLine("Session   " + state + " · " + Stage);
            b.AppendLine($"Paquets UTP   ↑ {Tx}    ↓ {Rx}");
            b.AppendLine($"Messages jeu   ↑ {Sent}    ↓ {Received}");
            b.AppendLine($"Test UDP   ↑ {ProbeTx}    ↓ {ProbeRx}   {Probe}");
            if (!complete) return b.Append(LastError ?? "Aucune erreur").ToString();
            b.AppendLine($"{SystemInfo.operatingSystem} · {DateTime.Now:O}");
            b.AppendLine("Erreurs récentes");
            foreach (var e in errors) b.AppendLine(e);
            b.AppendLine("Journal local");
            foreach (var e in events) b.AppendLine(e);
            return b.ToString();
        }
    }
}
