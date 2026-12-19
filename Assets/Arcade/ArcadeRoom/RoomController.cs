using Arcade.Controls;
using Arcade.Multiplayer;
using Arcade.Core;
using Arcade.Persistence;
using Arcade.Sound;
using Arcade.UI;
using Arcade.View;
using UnityEngine;

namespace Arcade.Room
{
    public sealed class RoomController : MonoBehaviour
    {
        public RoomCamera view;
        readonly RoomNavigation navigation = new();
        ArcadeMachine selected;
        ArcadeMachine[] machines;
        LanHub lan;

        static int Slot(ArcadeMachine machine) => machine.definition.id switch
        {
            "AirHockey" => 1, "Basketball" => 2, "Pinball" => 3, "NeonReflex" => 4, "SausageSlide" => 5, _ => 0
        };

        void SyncSelection(Op op)
        {
            if (op == Op.Invite && navigation.SettingsOpen)
            {
                preferences.Save();
                navigation.Back();
            }
            if (op != Op.Focus && op != Op.Close && op != Op.Welcome) return;
            if (lan.Host) lan.Session.Select(selected ? Slot(selected) : 0);
            else foreach (var machine in machines)
                machine.SetSelected(selected ? machine == selected : Slot(machine) == lan.Session?.Focus);
        }

        void OnDestroy()
        {
            if (lan) lan.Changed -= SyncSelection;
        }
        ArcadeAudio sound;
        RoomHud hud;
        Preferences preferences;
        Camera lens;

        void Awake()
        {
            Application.targetFrameRate = 60;
#if UNITY_IOS || UNITY_ANDROID
            Screen.orientation = ScreenOrientation.Portrait;
#endif
            lens = view.GetComponent<Camera>();
            view.Initialize(lens);
            machines = FindObjectsByType<ArcadeMachine>();
            foreach (var machine in machines) navigation.Register(machine.definition.id);

            preferences = Preferences.Load();
            sound = GetComponent<ArcadeAudio>();
            sound.Initialize(preferences, machines);
            hud = GetComponent<RoomHud>();
            hud.Build(preferences, Back, OpenSettings, sound.Apply, Launch);
            lan = LanHub.Instance;
            lan.Changed += SyncSelection;
            SyncSelection(Op.Welcome);
            var input = GetComponent<RoomInput>();
            input.Tap += SelectAt;
            input.Navigate += (delta, ratio) =>
            {
                if (!hud.LanModal && !navigation.SettingsOpen && !selected) view.Navigate(delta, ratio);
            };
            input.Back += Back;
        }

        public void SelectAt(Vector2 point)
        {
            if (hud.LanModal || hud.ReadingRules) return;
            if (!Physics.Raycast(lens.ScreenPointToRay(point), out RaycastHit hit)) return;
            var machine = hit.collider.GetComponentInParent<ArcadeMachine>();
            if (!machine || !navigation.Select(machine.definition.id)) return;
            if (selected) selected.SetSelected(false);
            selected = machine;
            selected.SetSelected(true);
            SyncSelection(Op.Focus);
            hud.ShowMachine(machine.definition);
            sound.Cue(machine.definition);
            view.Frame(machine);
        }

        void Launch()
        {
            if (!selected || !selected.definition.available || navigation.SettingsOpen) return;
            sound.Cue();
            var hub = LanHub.Instance;
            if (hub && hub.Session != null)
            {
                if (hub.State != LinkState.Room || hud.LanModal) return;
                if (hub.Host) hud.InviteMachine();
                return;
            }
            SceneTransition.Load(selected.definition.gameScene);
        }

        public void OpenSettings()
        {
            navigation.OpenSettings();
            hud.ShowSettings(true);
            sound.Cue();
        }

        public void Back()
        {
            sound.Cue();
            if (hud.CloseLan()) return;
            if (hud.CloseRules()) return;
            bool wasSettings = navigation.SettingsOpen;
            navigation.Back();
            if (wasSettings)
            {
                preferences.Save();
                hud.ShowSettings(false);
                return;
            }
            if (selected) selected.SetSelected(false);
            selected = null;
            SyncSelection(Op.Focus);
            hud.ShowMachine(null);
            view.Frame(null);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) preferences?.Save();
        }

        void OnApplicationQuit() => preferences?.Save();
    }
}
