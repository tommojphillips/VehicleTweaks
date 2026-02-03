using System.Collections;
using UnityEngine;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MSCLoader;
using static VehicleTweaks.Extentions;

namespace VehicleTweaks;

public class Sorbet {
    public FsmFloat frost;
    public FsmFloat frost_temp;
    public FsmFloat freezing_door_left;
    public FsmFloat freezing_door_right;
    public FsmFloat freezing_rear;
    public FsmFloat freezing_side_left;
    public FsmFloat freezing_side_right;
    public FsmFloat freezing_windshield;
    public FsmFloat engine_temp;
    public FsmFloat interior_temp;

    public FsmBool acc;

    public FsmState start_help_state;

    public PlayMakerFSM ignition_fsm;
    public PlayMakerFSM starter_fsm;
    public PlayMakerFSM starter_helper_fsm;

    public GameObject engine_go;
    public GameObject gameObject;

    public Transform transform;

    public PushVehicle push_vehicle;

    public bool ignitionOn => acc != null && acc.Value;
    public bool engineOn => engine_go != null && engine_go.activeInHierarchy;

    internal void load() {
        gameObject = GameObject.Find("SORBET(190-200psi)");
        transform = gameObject.transform;

        Transform temp = transform.Find("Simulation/CarTempSorbet");
        Transform starter = transform.Find("Simulation/STARTERxSorbet");
        Transform radiator = temp.transform.Find("Radiator");
        Transform functions = transform.Find("Functions");
        PlayMakerFSM cooling = radiator.GetPlayMaker("Cooling");
        PlayMakerFSM freezing = temp.GetPlayMaker("Freezing");
        PlayMakerFSM frosting = temp.GetPlayMaker("GlassFrosting");
        
        starter_fsm = starter.GetPlayMaker("Starter");
        ignition_fsm = functions.Find("SteeringColumnPivot/SteeringColumn/IGNITIONxSorbet").GetPlayMaker("Use");
        engine_go = transform.Find("Simulation/Engine").gameObject;
        starter_helper_fsm = starter.GetPlayMaker("StartHelp");
        start_help_state = starter_helper_fsm.GetState("State 1");

        setup_push_vehicle(functions);
        disable_start_help();

        cooling.GetState("Init").GetAction<GetFsmFloat>(0).Enabled = false;

        find_var(cooling, "Temp", out engine_temp);
        find_var(temp, "Data", "InteriorTemp", out interior_temp);
        find_var(frosting, "Frost", out frost);
        find_var(frosting, "Temp", out frost_temp);
        find_var(freezing, "CutoffDoorleft", out freezing_door_left);
        find_var(freezing, "CutoffDoorright", out freezing_door_right);
        find_var(freezing, "CutoffRear", out freezing_rear);
        find_var(freezing, "CutoffSideLeft", out freezing_side_left);
        find_var(freezing, "CutoffSideRight", out freezing_side_right);
        find_var(freezing, "CutoffWindshield", out freezing_windshield);
        find_var(starter_fsm, "ACC", out acc);

        frost.load("sorbet_frost");
        frost_temp.load("sorbet_frost_temp");
        freezing_door_left.load("sorbet_freezing_door_left");
        freezing_door_right.load("sorbet_freezing_door_right");
        freezing_rear.load("sorbet_freezing_rear");
        freezing_side_left.load("sorbet_freezing_side_left");
        freezing_side_right.load("sorbet_freezing_side_right");
        freezing_windshield.load("sorbet_freezing_windshield");
        engine_temp.load("sorbet_engine_temp");
        interior_temp.load("sorbet_interior_temp");

        load_or_default("sorbet_acc", out bool acc_on);
        if (acc_on) {
            ignition_fsm.SendEvent("ACC");
        }

        load_or_default("sorbet_engine_on", out bool engine_on);
        if (engine_on) {
            ignition_fsm.StartCoroutine(instant_start());
        }
    }
    internal void save() {
        frost.save("sorbet_frost");
        frost_temp.save("sorbet_frost_temp");
        freezing_door_left.save("sorbet_freezing_door_left");
        freezing_door_right.save("sorbet_freezing_door_right");
        freezing_rear.save("sorbet_freezing_rear");
        freezing_side_left.save("sorbet_freezing_side_left");
        freezing_side_right.save("sorbet_freezing_side_right");
        freezing_windshield.save("sorbet_freezing_windshield");
        engine_temp.save("sorbet_engine_temp");
        interior_temp.save("sorbet_interior_temp");
        ignitionOn.save("sorbet_acc");
        engineOn.save("sorbet_engine_on");
    }

    private void disable_start_help() {
        start_help_state.Actions[0].Enabled = false;
        start_help_state.Actions[0].Active = false;
        start_help_state.Actions[1].Enabled = false;
        start_help_state.Actions[1].Active = false;
    }
    private void enable_start_help() {
        start_help_state.Actions[0].Enabled = true;
        start_help_state.Actions[0].Active = true;
        start_help_state.Actions[1].Enabled = true;
        start_help_state.Actions[1].Active = true;
    }

    internal IEnumerator instant_start() {
        ignition_fsm.SendEvent("ACC");
        yield return null;
        starter_fsm.switchState("Start engine");
    }

    private void setup_push_vehicle(Transform functions) {
        GameObject go = new GameObject("PushVehicle");
        go.transform.SetParent(functions, false);

        push_vehicle = go.AddComponent<PushVehicle>();
        push_vehicle.force = VehicleTweaksMod.player_push_force.GetValue();
        push_vehicle.vehicle_name = "Sorbet";

        /* setup enter driving mode fsm */
        push_vehicle.driving_pivot = functions.Find("PlayerTrigger/DriverHeadPivot/CameraPivotPLR/Pivot");
        push_vehicle.drive_trigger_fsm = functions.Find("PlayerTrigger/DriveTriggerX").GetPlayMaker("PlayerTrigger");
        push_vehicle.drive_trigger_state = "Reset view";

        /* setup player in car fsm */
        push_vehicle.player_in_car = functions.Find("PlayerTrigger").GetPlayMaker("PlayerTrigger").GetVariable<FsmBool>("PlayerInside");
        push_vehicle.player_trigger_fsm = functions.Find("PlayerTrigger").GetPlayMaker("PlayerTrigger");
        push_vehicle.player_trigger_state = "Press return";

        /* setup triggers */
        push_vehicle.set_pushing_collider = PushVehicle.create_interaction_collider(go.transform, new Vector3(-0.34f, 0.45f, 0.3f), 0.05f, "PushTrigger");
        push_vehicle.set_driving_collider = PushVehicle.create_interaction_collider(go.transform, new Vector3(-0.34f, 0.45f, 0f), 0.05f, "DriveTrigger");
    }
}
