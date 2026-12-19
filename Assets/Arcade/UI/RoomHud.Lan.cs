using System;
using Arcade.Multiplayer;
using Arcade.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace Arcade.UI
{
    public sealed partial class RoomHud
    {
        enum Dialog { None, Menu, Browse, Invite, Info, Challenge }
        Dialog dialog;
        LanHub lan;
        RectTransform lanButton, strip, overlay, window;
        Text lanCaption, names, details, playCaption, feedback, action;
        InputField nickname, address, port;
        readonly Text[] found = new Text[3];
        int revision, appleRevision, page;
        float browsing;
        string selectedId, machineInfo, machineRecord;
        Text alternatePlay;
        public bool LanModal => overlay && overlay.gameObject.activeSelf;

        void BuildLan()
        {
            lanButton = ButtonAt(home, Bottom, 84, 65, 190, OpenLan, true);
            lanCaption = Label(lanButton, LanText.Title, 0, 0, 175, 34, 17, White);
            strip = Rect(safe, "Network", Top, 0, -138, 370, 74);
            Art(strip, Panel, 20, ray: true);
            names = Label(strip, "", -52, 14, 256, 27, 15, Cyan);
            details = Label(strip, "", -51, -14, 256, 26, 14, White);
            Label(ButtonAt(strip, Middle, 130, 0, 92, () => lan.Close()), LanText.Exit, 0, 0, 88, 30, 15, White);
            strip.gameObject.SetActive(false);
            overlay = Rect(safe, "Local Wi-Fi", Middle, 0, 0, 0, 0);
            Stretch(overlay);
            Art(overlay, new Color(.02f, .01f, .08f, .82f), ray: true);
            overlay.gameObject.SetActive(false);
            if (!Application.isPlaying) return;
            lan = LanHub.Ensure();
            lan.Changed += ChangeLan;
            if (lan.Session?.Away == true) lan.Session.Act(Op.Present);
            RefreshLan();
            if (lan.OpenMenu) { lan.OpenMenu = false; OpenLan(); }
            else if (lan.Notice != null) Info();
        }

        void OnDestroy()
        {
            if (lan) lan.Changed -= ChangeLan;
        }

        void RefreshLan()
        {
            if (!lan) return;
            bool shared = lan.State >= LinkState.Hosting;
            lanCaption.text = shared ? LanText.Diagnostics : LanText.Title;
            strip.gameObject.SetActive(shared && !LanModal);
            if (playCaption && selectedId != null)
            {
                bool solo = selectedId == "SausageSlide" && shared;
                string caption = solo ? Copy.Solo : shared ? (lan.Host ? LanText.Invite : LanText.Guest) : Copy.Play;
                bool canInvite = !shared || !solo && lan.State == LinkState.Room && lan.Host && !lan.Session.PeerAway;
                playCaption.text = alternatePlay.text = caption;
                play.GetComponent<Button>().interactable = canInvite;
                alternatePlay.GetComponentInParent<Button>(true).interactable = canInvite;
                description.text = solo ? LanText.SlideOffline : !shared ? machineInfo : !lan.Host ? LanText.Wait :
                    lan.Peer == null ? LanText.Waiting : lan.Session.PeerAway ? LanText.Busy :
                    selectedId == "Pinball" ? LanText.ThreeBalls : selectedId is "Basketball" or "NeonReflex" ? LanText.ChooseMode : LanText.Network;
                if (actions.gameObject.activeSelf) status.text = shared && !solo ? LanText.Together : machineRecord;
            }
            if (!shared) return;
            string owner = lan.Host ? lan.Name : lan.Peer;
            string guest = lan.Host ? lan.Peer : lan.Name;
            names.text = LanText.Hosting + " · " + owner + (guest == null ? "" : "   /   " + guest);
            names.resizeTextForBestFit = true;
            names.resizeTextMinSize = 11;
            names.resizeTextMaxSize = 15;
            details.text = guest == null ? $"1/2   {lan.Address}:{lan.Port}" :
                "2/2  ·  " + (lan.Session.PeerAway ? LanText.Busy : LanText.Online);
        }

        public void InviteMachine()
        {
            if (!lan.Host || lan.State != LinkState.Room || lan.Session.PeerAway) return;
            if (selectedId is "Basketball" or "NeonReflex") Challenges(selectedId == "NeonReflex");
            else if (selectedId == "Pinball") lan.Session.Invite(Duel.Pinball);
            else if (selectedId == "AirHockey") lan.Session.Invite(Duel.Hockey);
        }

        void Challenges(bool reflex = false)
        {
            Card(Dialog.Challenge, reflex ? Copy.Reflex : Copy.Hoops, 382);
            Label(window, LanText.Together, 0, 89, 332, 36, 18, Cyan);
            Choice(Copy.TimeTrial, 24, () => lan.Session?.Invite(reflex ? Duel.ReflexTime : Duel.TimeTrial), true);
            Choice(reflex ? Copy.Survival : Copy.Endless, -42, () => lan.Session?.Invite(reflex ? Duel.ReflexSurvival : Duel.Endless));
            Choice(Copy.Cancel, -122, HideLan);
        }

        void ChangeLan(Op op)
        {
            if (!this || op == Op.Focus) return;
            HideLan();
            if (op == Op.Invite)
            {
                CloseRules();
                ShowSettings(false);
                var contest = lan.Session.Contest;
                string title = contest == Duel.Hockey ? Copy.Hockey : contest == Duel.Pinball ? Copy.Pinball :
                    contest is Duel.ReflexTime or Duel.ReflexSurvival ? Copy.Reflex : Copy.Hoops;
                Card(Dialog.Invite, title, 370);
                Label(window, DuelPanel.Title(contest), 0, 87, 332, 36, 19, Cyan);
                Label(window, lan.Host ? LanText.Pending + lan.Peer : lan.Peer + LanText.Offer, 0, 29, 326, 68, 19, White);
                if (lan.Host) Choice(Copy.Cancel, -91, () => lan.Session?.Act(Op.Cancel));
                else
                {
                    Choice(LanText.Accept, -34, () => lan.Session?.Act(Op.Accept), true);
                    Choice(LanText.Decline, -100, () => lan.Session?.Act(Op.Decline));
                }
            }
            else if (lan.Notice != null) Info();
            else if (lan.State == LinkState.Connecting)
            {
                Card(Dialog.Info, LanText.Connecting, 292);
                Choice(LanText.Diagnostics, 0, OpenDiagnostic);
                Choice(Copy.Cancel, -68, () => lan.Close());
            }
            else if (lan.State == LinkState.Hosting)
            {
                Card(Dialog.Info, LanText.Waiting, 430);
                Label(window, lan.Name, 0, 86, 320, 38, 23, Cyan);
                Label(window, lan.Address == null ? "IPv4 Wi-Fi indisponible" : $"{lan.Address}:{lan.Port}", 0, 42, 320, 36, 22, White);
                feedback = Label(window, LanText.Choose, 0, -23, 320, 82, 16, Dim);
                Choice(LanText.Diagnostics, -88, OpenDiagnostic);
                Choice(LanText.Exit, -150, () => lan.Close());
            }
            RefreshLan();
        }

        void Info()
        {
            Card(Dialog.Info, LanText.Title, 396);
            Label(window, lan.Notice, 0, 43, 316, 128, 18, White);
            lan.Notice = null;
            Choice(LanText.Diagnostics, -65, OpenDiagnostic);
            Choice(Copy.Done, -128, HideLan, true);
        }

        void HideLan()
        {
            CloseDiagnostic();
            if (dialog == Dialog.Browse) lan.StopBrowsing();
            dialog = Dialog.None;
            overlay.gameObject.SetActive(false);
            if (window) { window.gameObject.SetActive(false); Destroy(window.gameObject); }
            window = null;
            RefreshLan();
        }

        public bool CloseLan()
        {
            if (!LanModal) return false;
            if (diagnostic) { CloseDiagnostic(); return true; }
            if (dialog == Dialog.Invite) lan.Session?.Act(lan.Host ? Op.Cancel : Op.Decline);
            else if (lan.State == LinkState.Connecting) lan.Close();
            else HideLan();
            return true;
        }

        void Card(Dialog kind, string title, float height)
        {
            if (window) HideLan();
            dialog = kind;
            overlay.gameObject.SetActive(true);
            overlay.SetAsLastSibling();
            window = Rect(overlay, title, Middle, 0, 0, 380, height);
            Art(window, Edge, 26);
            Art(Rect(window, "Card", Middle, 0, 0, 377, height - 3), Panel, 25);
            Label(window, title, 0, height / 2 - 49, 346, 48, 26, Gold);
            strip.gameObject.SetActive(false);
        }

        Text Choice(string text, float y, Action onClick, bool primary = false)
        {
            var b = ButtonAt(window, Middle, 0, y, 324, onClick, primary);
            return Label(b, text, 0, 1, 308, 37, 18, White);
        }

        InputField Field(string value, float x, float y, float width, int length, TouchScreenKeyboardType keyboard, RectTransform parent = null)
        {
            var area = Rect(parent ? parent : window, "Input", Middle, x, y, width, 49);
            var bg = Art(area, Edge, 14, ray: true);
            var field = area.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.textComponent = Label(area, "", 0, 0, width - 12, 39, 18, White);
            field.textComponent.supportRichText = false;
            field.keyboardType = keyboard;
            field.characterLimit = length;
            field.text = value;
            return field;
        }

        public void OpenLan()
        {
            if (!lan) return;
            if (lan.Session != null) { OpenDiagnostic(); return; }
            Menu(lan.Name);
        }

#if UNITY_EDITOR
        public void PreviewChallenges() => Challenges();
        public void PreviewLan() => Menu(LanText.Player);
#endif

        void Menu(string name)
        {
            Card(Dialog.Menu, LanText.Title, 490);
            Label(window, LanText.Alias, 0, 133, 300, 30, 16, Cyan);
            nickname = Field(name, 0, 88, 312, 12, TouchScreenKeyboardType.Default);
            if (lan) nickname.onEndEdit.AddListener(lan.Rename);
            Choice(LanText.Host, 9, () => { lan.Rename(nickname.text); lan.Open(true, null, LanHub.DefaultPort); }, true);
            Choice(LanText.Join, -57, Browse);
            Choice(LanText.Diagnostics, -119, OpenDiagnostic);
            Choice(Copy.Back, -185, HideLan);
        }

        void Browse()
        {
            lan.Rename(nickname.text);
            Card(Dialog.Browse, LanText.Join, 686);
            feedback = Label(window, LanText.Searching, 0, 214, 328, 76, 16, Cyan);
            for (int i = 0; i < found.Length; i++)
            {
                int slot = i;
                found[i] = Choice("", 135 - 58 * i, () =>
                {
                    int n = page * 3 + slot;
                    if (n < lan.Nearby.Names.Length)
                    {
                        lan.JoinNearby(lan.Nearby.Names[n]);
                        return;
                    }
                    n -= lan.Nearby.Names.Length;
                    if (n >= lan.Discovery.Rooms.Count) return;
                    var room = lan.Discovery.Rooms[n];
                    lan.Open(false, room.Address, room.Port);
                }, true);
                found[i].resizeTextForBestFit = true;
                found[i].resizeTextMinSize = 12;
                found[i].resizeTextMaxSize = 18;
            }
            action = Choice("→", -40, () => { page = (page + 1) % Mathf.Max(1, (lan.Discovery.Rooms.Count + lan.Nearby.Names.Length + 2) / 3); revision = -1; });
            Label(window, LanText.Manual, 0, -92, 322, 30, 16, Dim);
            address = Field("192.168.1.", -51, -136, 220, 15, TouchScreenKeyboardType.NumbersAndPunctuation);
            port = Field(LanHub.DefaultPort.ToString(), 115, -136, 94, 5, TouchScreenKeyboardType.NumberPad);
            Choice(LanText.Connect, -201, () =>
            {
                string ip = address.text.Trim();
                if (!BonjourRooms.Local(ip) || !ushort.TryParse(port.text, out ushort number) || number == 0)
                { feedback.text = LanText.Invalid; return; }
                lan.Open(false, ip, number);
            });
            Choice(LanText.Diagnostics, -259, OpenDiagnostic);
            Choice(Copy.Back, -312, OpenLan);
            lan.Browse();
            page = 0;
            revision = -1;
            browsing = Time.unscaledTime;
            UpdateLan();
        }

        void UpdateLan()
        {
            if (!lan || !LanModal) return;
            RefreshDiagnostic();
            var dns = lan.Discovery;
            if (dialog == Dialog.Info && lan.State == LinkState.Hosting && feedback && dns.Error != null) feedback.text = dns.Error;
            if (dialog != Dialog.Browse) return;
            var apple = lan.Nearby;
            if (revision == dns.Revision && appleRevision == apple.Revision)
            {
                if (Time.unscaledTime - browsing > 4 && feedback.text == LanText.Searching) feedback.text = LanText.Empty;
                return;
            }
            revision = dns.Revision;
            appleRevision = apple.Revision;
            int total = dns.Rooms.Count + apple.Names.Length;
            if (page * 3 >= total) page = 0;
            feedback.text = total == 0 ? dns.Error ?? LanText.Searching : LanText.Hosting + " · Wi-Fi";
            for (int i = 0; i < found.Length; i++)
            {
                int n = page * 3 + i;
                found[i].transform.parent.gameObject.SetActive(n < total);
                if (n < apple.Names.Length)
                {
                    found[i].text = LanHub.Clean(apple.Names[n]) + " · " + LanText.Nearby;
                    continue;
                }
                n -= apple.Names.Length;
                if (n < dns.Rooms.Count) found[i].text = LanHub.Clean(dns.Rooms[n].Name) + "   ·   " + dns.Rooms[n].Address;
            }
            action.transform.parent.gameObject.SetActive(total > 3);
        }
    }
}
