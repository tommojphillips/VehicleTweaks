using UnityEngine;
using MSCLoader;

using static UnityEngine.GUI;
using static UnityEngine.GUILayout;
using System.Reflection;

namespace VehicleTweaks;

public class VehicleTweaksMod : Mod {
    public override string ID => "Mo_Save"; //"VehicleTweaks";
    public override string Name => "Vehicle Tweaks";
    public override string Author => "tommojphillips";
    public override string Version => "1.0";
    public override string Description => "Vehicle Tweaks";
    public override Game SupportedGames => Game.MyWinterCar;

    public static Mod mod;
    public static SettingsSlider player_push_force;

    public Corris corris;
    public Sorbet sorbet;
    public Taxi taxi;

    public bool debugUI;

    public override void ModSetup() {
        if (!checkAssemblyCSharp()) {
            throw new System.Exception("Assembly-CSharp.dll unmodified. Reinstall VehicleTweaks");
        }

        SetupFunction(Setup.OnLoad, Mod_OnLoad);
        SetupFunction(Setup.OnSave, Mod_OnSave);
        SetupFunction(Setup.Update, Mod_Update);
        SetupFunction(Setup.OnGUI, Mod_Gui);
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
    }
    private void Mod_OnSave() {
        sorbet.save();
        corris.save();
        taxi.save();
    }
    private void Mod_ModSettings() {
        player_push_force = Settings.AddSlider("player_push_force", "Player Push Force", 0f, 5000f, 1500f, onPlayerPushForceChanged, 0);
    }
    private void Mod_ModSettingsLoaded() {
        onPlayerPushForceChanged();
    }
    private void Mod_Update() {
        if (Input.GetKeyDown(KeyCode.L)) {
            corris.instant_start();
        }
        if (Input.GetKeyDown(KeyCode.P)) {
            corris.drivetrain.ignition = !corris.drivetrain.ignition;
        }
        if (Input.GetKeyDown(KeyCode.Backslash)) {
            Mod_OnSave();
            ModConsole.Log("[VehicleTweaks] saved state");
        }
        if (Input.GetKeyDown(KeyCode.U)) {
            debugUI = !debugUI;
        }
    }
    private void Mod_Gui() {
        if (!debugUI) return;
        using (new AreaScope(new Rect((Screen.width / 2) - (800 / 2), 0, 800, 500), ""))
        using (new HorizontalScope("box")) {
            using (new VerticalScope("box")) {
                Label($"Starter:\t\t{corris.starter_fsm.ActiveStateName}");
                Label($"Ignition:\t\t{corris.ignition_fsm.ActiveStateName}");
                Label($"Combustion:\t{corris.cylinders_fsm.ActiveStateName}");
                Label($"Oil:\t\t{corris.oil_fsm.ActiveStateName}");
                Label($"Fuel:\t\t{corris.fuel_fsm.ActiveStateName}");
                Label($"Mixture:\t\t{corris.mixture_fsm.ActiveStateName}");
                Label($"Exhaust:\t\t{corris.exhaust_fsm.ActiveStateName}");
            }
            using (new VerticalScope("box")) {
                Label($"Shut off:\t\t{corris.shut_off.Value}");
                Label($"RPM:\t\t{corris.drivetrain.rpm}");
                Label($"Torque:\t\t{corris.drivetrain.torque}");
                Label($"Net torque:\t{corris.drivetrain.getNetTorque()}");
                Label($"Max Net torque:\t{corris.drivetrain.maxNetTorque}");
                Label($"Idle Net torque:\t{corris.drivetrain.getIdleNetTorque()}");
                Label($"Friction torque:\t{corris.drivetrain.frictionTorque}");
            }
            using (new VerticalScope("box")) {
                Label($"Engine friction factor:\t{corris.drivetrain.engineFrictionFactor}");
                Label($"Clutch drag impluse:\t{corris.drivetrain.clutchDragImpulse}");
                Label($"Net torque impluse:\t{corris.drivetrain.getNetTorqueImpulse()}");
                Label($"Wheel impluse:\t{corris.drivetrain.getWheelImpluse()}");
                Label($"Ignition:\t\t{corris.drivetrain.ignition}");
                Label($"Start engine:\t{corris.drivetrain.startEngine}");
            }
        }
    }

    private bool checkAssemblyCSharp() {
        try {
            FieldInfo f0 = typeof(Drivetrain).GetField("ignition", BindingFlags.Instance | BindingFlags.Public);
            FieldInfo f1 = typeof(Drivetrain).GetField("stopStartEngine", BindingFlags.Instance | BindingFlags.Public);
            FieldInfo f2 = typeof(Drivetrain).GetField("startEngineRPM", BindingFlags.Instance | BindingFlags.Public);
            FieldInfo f3 = typeof(Drivetrain).GetField("startEngineTorque", BindingFlags.Instance | BindingFlags.Public);
            return f0 != null && f1 != null && f2 != null && f3 != null;
        }
        catch {
            return false;
        }
    }
    private void onPlayerPushForceChanged() {
        PushVehicle.force = player_push_force.GetValue();
    }
}
