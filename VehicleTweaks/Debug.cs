using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MSCLoader;
using UnityEngine;
using static UnityEngine.GUILayout;

namespace VehicleTweaks;

public class Debug : MonoBehaviour {

    public bool debugUI;

    private void Start() {
        debugUI = true;
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.L)) {
            VehicleTweaksMod.mod.corris.instant_start();
        }
        if (Input.GetKeyDown(KeyCode.P)) {
            VehicleTweaksMod.mod.corris.drivetrain.ignition = !VehicleTweaksMod.mod.corris.drivetrain.ignition;
        }
        if (Input.GetKeyDown(KeyCode.Backslash)) {
            VehicleTweaksMod.mod.Mod_OnSave();
            ModConsole.Log("[VehicleTweaks] saved state");
        }
        if (Input.GetKeyDown(KeyCode.U)) {
            debugUI = !debugUI;
        }
    }

    private void OnGUI() {
        if (!debugUI) return;
        using (new AreaScope(new Rect((Screen.width / 2) - (800 / 2), 0, 800, 500), ""))
        using (new HorizontalScope("box")) {
            using (new VerticalScope("box")) {
                Label($"Starter:\t\t{VehicleTweaksMod.mod.corris.starter_fsm.ActiveStateName}");
                Label($"Ignition:\t\t{VehicleTweaksMod.mod.corris.ignition_fsm.ActiveStateName}");
                Label($"Combustion:\t{VehicleTweaksMod.mod.corris.cylinders_fsm.ActiveStateName}");
                Label($"Oil:\t\t{VehicleTweaksMod.mod.corris.oil_fsm.ActiveStateName}");
                Label($"Fuel:\t\t{VehicleTweaksMod.mod.corris.fuel_fsm.ActiveStateName}");
                Label($"Mixture:\t\t{VehicleTweaksMod.mod.corris.mixture_fsm.ActiveStateName}");
                Label($"Exhaust:\t\t{VehicleTweaksMod.mod.corris.exhaust_fsm.ActiveStateName}");
            }
            using (new VerticalScope("box")) {
                Label($"Shut off:\t\t{VehicleTweaksMod.mod.corris.shut_off.Value}");
                Label($"RPM:\t\t{VehicleTweaksMod.mod.corris.drivetrain.rpm}");
                Label($"Torque:\t\t{VehicleTweaksMod.mod.corris.drivetrain.torque}");
                Label($"Net torque:\t{ VehicleTweaksMod.mod.corris.drivetrain.getNetTorque()}");
                Label($"Max Net torque:\t{VehicleTweaksMod.mod.corris.drivetrain.maxNetTorque}");
                Label($"Idle Net torque:\t{VehicleTweaksMod.mod.corris.drivetrain.getIdleNetTorque()}");
                Label($"Friction torque:\t{VehicleTweaksMod.mod.corris.drivetrain.frictionTorque}");
            }
            using (new VerticalScope("box")) {
                Label($"Engine friction factor:\t{VehicleTweaksMod.mod.corris.drivetrain.engineFrictionFactor}");
                Label($"Clutch drag impluse:\t{VehicleTweaksMod.mod.corris.drivetrain.clutchDragImpulse}");
                Label($"Net torque impluse:\t{VehicleTweaksMod.mod.corris.drivetrain.getNetTorqueImpulse()}");
                Label($"Wheel impluse:\t{VehicleTweaksMod.mod.corris.drivetrain.getWheelImpluse()}");
                Label($"Ignition:\t\t{VehicleTweaksMod.mod.corris.drivetrain.ignition}");
                Label($"Start engine:\t{VehicleTweaksMod.mod.corris.drivetrain.startEngine}");
            }
        }
    }
}
