#if UNITY_IOS
using System.IO;
using Arcade.Multiplayer;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Arcade.Editor
{
    static class LocalNetworkPlist
    {
        [PostProcessBuild(500)]
        static void Apply(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            plist.root.SetString("NSLocalNetworkUsageDescription", "Arcade utilise le réseau local pour trouver une salle et jouer à deux en Wi-Fi.");
            var services = plist.root.values.TryGetValue("NSBonjourServices", out var item)
                ? item.AsArray() : plist.root.CreateArray("NSBonjourServices");
            if (!services.values.Exists(s => s.AsString() == BonjourRooms.Service)) services.AddString(BonjourRooms.Service);
            if (!services.values.Exists(s => s.AsString() == AppleNearby.Service)) services.AddString(AppleNearby.Service);
            plist.WriteToFile(file);
            var project = new PBXProject();
            string pbx = PBXProject.GetPBXProjectPath(path);
            project.ReadFromFile(pbx);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "Network.framework", false);
            project.WriteToFile(pbx);
        }
    }
}
#endif
