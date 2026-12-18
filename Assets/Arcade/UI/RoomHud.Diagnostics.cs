using Arcade.Multiplayer;
using Arcade.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace Arcade.UI
{
    public sealed partial class RoomHud
    {
        RectTransform diagnostic;
        Text reportBody;
        float refreshReport;

        void CloseDiagnostic()
        {
            if (!diagnostic) return;
            diagnostic.gameObject.SetActive(false);
            Destroy(diagnostic.gameObject);
            diagnostic = null;
            if (window) window.gameObject.SetActive(true);
            else { overlay.gameObject.SetActive(false); RefreshLan(); }
        }

        void OpenDiagnostic()
        {
            if (diagnostic) return;
            BonjourRooms.Address(lan.Report);
            if (window) window.gameObject.SetActive(false);
            overlay.gameObject.SetActive(true);
            overlay.SetAsLastSibling();
            diagnostic = Rect(overlay, "Diagnostic", Middle, 0, 0, 390, 682);
            Art(diagnostic, Edge, 26, ray: true);
            Art(Rect(diagnostic, "Panel", Middle, 0, 0, 387, 679), Panel, 25);
            Label(diagnostic, LanText.Diagnostics, 0, 303, 360, 42, 24, Gold);
            var view = Rect(diagnostic, "History", Middle, 0, 61, 352, 414);
            Art(view, new Color(.06f,.04f,.16f), 12, ray: true);
            view.gameObject.AddComponent<RectMask2D>();
            reportBody = Label(view, "", 0, 0, 332, 414, 15, White, false, TextAnchor.UpperLeft);
            reportBody.supportRichText = false;
            var content = reportBody.rectTransform;
            content.anchorMin = content.anchorMax = content.pivot = Top;
            content.anchoredPosition = new Vector2(0, -6);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = view;
            scroll.content = content;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            if (!lan.Host)
            {
                string ip = address && dialog == Dialog.Browse ? address.text : lan.Address;
                var field = Field(string.IsNullOrEmpty(ip) || ip == "127.0.0.1" ? "192.168.1." : ip,
                    -76, -184, 194, 15, TouchScreenKeyboardType.NumbersAndPunctuation, diagnostic);
                Label(ButtonAt(diagnostic, Middle, 102, -184, 144, () =>
                {
                    if (!lan.Probe.Test(field.text.Trim(), Time.realtimeSinceStartupAsDouble))
                        lan.Report.Add("Test UDP · vérifier l’IPv4 de l’hôte", true);
                    scroll.verticalNormalizedPosition = 1;
                    refreshReport = 0;
                }), LanText.Probe, 0, 0, 140, 38, 17, Cyan);
            }
            else Label(diagnostic, lan.Probe.Active ? LanText.Listening + " · " + UdpProbe.Port : lan.Report.Probe,
                0, -184, 344, 38, 17, Cyan);

            Text copy = null;
            copy = Label(ButtonAt(diagnostic, Middle, 0, -243, 344, () =>
            {
                GUIUtility.systemCopyBuffer = lan.Report.Report(lan.State, true);
                copy.text = LanText.Copied;
            }, true), LanText.CopyReport, 0, 0, 330, 38, 18, White);
            Label(ButtonAt(diagnostic, Middle, 0, -302, 344, CloseDiagnostic), Copy.Back, 0, 0, 330, 38, 18, White);
            refreshReport = 0;
            RefreshDiagnostic();
        }

        void RefreshDiagnostic()
        {
            if (!diagnostic || Time.unscaledTime < refreshReport) return;
            refreshReport = Time.unscaledTime + .5f;
            reportBody.text = lan.Report.Report(lan.State, true);
            reportBody.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, reportBody.preferredHeight + 14);
        }
    }
}
