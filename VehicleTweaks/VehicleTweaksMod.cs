using UnityEngine;
using MSCLoader;

using static UnityEngine.GUI;
using static UnityEngine.GUILayout;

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

    public override void ModSetup() {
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
        player_push_force = Settings.AddSlider("player_push_force", "Player Push Force", 0f, 5000f, 1500f, on_player_push_force_changed, 0);
    }
    private void Mod_ModSettingsLoaded() {
        on_player_push_force_changed();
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
    }
    private void Mod_Gui() {
        using (new AreaScope(new Rect((Screen.width / 2) - (600 / 2), 0, 600, 500), ""))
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
                Label($"Net torque: {corris.drivetrain.getNetTorque()}");
                Label($"Max Net torque:\t{corris.drivetrain.maxNetTorque}");
                Label($"Idle Net torque:\t{corris.drivetrain.getIdleNetTorque()}");
                Label($"Friction torque:\t{corris.drivetrain.frictionTorque}");
                Label($"Engine friction factor:\t{corris.drivetrain.engineFrictionFactor}");
                Label($"Clutch drag impluse:\t{corris.drivetrain.clutchDragImpulse}");
                Label($"Net torque impluse:\t{corris.drivetrain.getNetTorqueImpulse()}");
                Label($"Wheel impluse:\t{corris.drivetrain.getWheelImpluse()}");
                Label($"Ignition:\t\t{corris.drivetrain.ignition}");
                Label($"Start engine:\t{corris.drivetrain.startEngine}");
            }
        }
    }

    private void on_player_push_force_changed() {
        if (corris != null && corris.push_vehicle != null) {
            corris.push_vehicle.force = player_push_force.GetValue();
        }
        if (sorbet != null && sorbet.push_vehicle != null) {
            sorbet.push_vehicle.force = player_push_force.GetValue();
        }
    }
}
