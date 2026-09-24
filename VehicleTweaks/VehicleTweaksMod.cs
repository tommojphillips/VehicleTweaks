using UnityEngine;
using MSCLoader;

using static UnityEngine.GUI;
using static UnityEngine.GUILayout;
using System.Reflection;

namespace VehicleTweaks;

public class VehicleTweaksMod : Mod {
    public override string ID => "VehicleTweaks";
    public override string Name => "Vehicle Tweaks";
    public override string Author => "tommojphillips";
    public override string Version => "1.0";
    public override string Description => "Tommos Vehicle Tweaks. Adds roll/bump starting, a fully overhauled starter motor, persistent vehicle state saving, and a new push vehicle mode for manual maneuvering.";
    public override Game SupportedGames => Game.MyWinterCar;

    public static VehicleTweaksMod mod;
    public static SettingsSlider player_push_force;
    public static SettingsSlider max_speed_factor;
    public static SettingsCheckBox debug;

    public Corris corris;
    public Sorbet sorbet;
    public Taxi taxi;

    public GameObject debugGo;

    public override void ModSetup() {
        checkAssemblyCSharp();
        SetupFunction(Setup.OnLoad, Mod_OnLoad);
        SetupFunction(Setup.OnSave, Mod_OnSave);
        SetupFunction(Setup.ModSettings, Mod_ModSettings);
        SetupFunction(Setup.ModSettingsLoaded, Mod_ModSettingsLoaded);
    }

    private void Mod_OnLoad() {
        mod = this;

        sorbet = new Sorbet();
        corris = new Corris();
        taxi = new Taxi();

        sorbet.load();
        corris.load();
        taxi.load();

        onPlayerPushForceChanged();
        onPlayerPushSpeedFactorChanged();
        onDebugChanged();
    }
    internal void Mod_OnSave() {
        sorbet.save();
        corris.save();
        taxi.save();
    }
    private void Mod_ModSettings() {
        Settings.AddHeader("Push Vehicle");
        player_push_force = Settings.AddSlider("player_push_force", "Player Push Force", 0f, 5000f, 1500f, onPlayerPushForceChanged, 0);
        max_speed_factor = Settings.AddSlider("player_push_speed_factor", "Player Push Speed Factor", 1f, 10f, 1f, onPlayerPushSpeedFactorChanged, 0);
        
        Settings.AddHeader("Debug", true);
        debug = Settings.AddCheckBox("debug", "Debug", false, onDebugChanged);
        
        Settings.AddHeader("Save", true);
        Settings.AddSaveResetButton(this);
    }
    private void Mod_ModSettingsLoaded() {
        if (ModLoader.CurrentScene != CurrentScene.Game) {
            return;
        }

        onPlayerPushForceChanged();
        onPlayerPushSpeedFactorChanged();
        onDebugChanged();
    }

    private void checkAssemblyCSharp() {
        FieldInfo f0 = typeof(Drivetrain).GetField("ignition", BindingFlags.Instance | BindingFlags.Public);
        FieldInfo f1 = typeof(Drivetrain).GetField("stopStartEngine", BindingFlags.Instance | BindingFlags.Public);
        FieldInfo f2 = typeof(Drivetrain).GetField("startEngineRPM", BindingFlags.Instance | BindingFlags.Public);
        FieldInfo f3 = typeof(Drivetrain).GetField("startEngineTorque", BindingFlags.Instance | BindingFlags.Public);
        bool ok = f0 != null && f1 != null && f2 != null && f3 != null;

        if (!ok) {
            ModUI.ShowMessage(
                "Invalid Assembly-CSharp.dll.\n" +
                "Either the game updated or you installed the mod incorrectly.\n" +
                $"Try Reinstalling <b>{Name} v{Version}</b>", $"{Name} v{Version}");
            throw new System.Exception("Assembly-CSharp.dll invalid. Reinstall Vehicle Tweaks");
        }
    }
    private void onPlayerPushForceChanged() {
        PushVehicle.force = player_push_force.GetValue();
    }
    private void onPlayerPushSpeedFactorChanged() {
        PushVehicle.max_speed_factor = max_speed_factor.GetValue();
    }
    private void onDebugChanged() {
        bool d = debug.GetValue();
        if (d && debugGo == null) {
            debugGo = new GameObject("VehicleTweaksDebug");
            debugGo.AddComponent<Debug>();
            ModConsole.Print("[VehicleTweaks] debug mode on");
        }
        if (!d && debugGo != null) {
            Object.Destroy(debugGo);
            debugGo = null;
            ModConsole.Print("[VehicleTweaks] debug mode off");
        }        
    }
}
