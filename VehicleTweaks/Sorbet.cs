using System.Collections;
using UnityEngine;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MSCLoader;

using static VehicleTweaks.Extentions;
using static VehicleTweaks.Door;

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
    public FsmFloat bootlid_rot;

    public FsmBool bootlid_open;
    public FsmBool door_front_right_open;
    public FsmBool door_front_left_open;
    public FsmBool door_rear_right_open;
    public FsmBool door_rear_left_open;
    public FsmBool acc;

    public FsmState start_help_state;

    public PlayMakerFSM ignition_fsm;
    public PlayMakerFSM starter_fsm;
    public PlayMakerFSM starter_helper_fsm;

    public GameObject engine_go;
    public GameObject gameObject;

    public Transform bootlid;
    public Transform door_rear_left;
    public Transform door_rear_right;
    public Transform door_front_left;
    public Transform door_front_right;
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

        cooling.findVar("Temp", out engine_temp);
        findVar(temp, "Data", "InteriorTemp", out interior_temp);
        frosting.findVar("Frost", out frost);
        frosting.findVar("Temp", out frost_temp);
        freezing.findVar("CutoffDoorleft", out freezing_door_left);
        freezing.findVar("CutoffDoorright", out freezing_door_right);
        freezing.findVar("CutoffRear", out freezing_rear);
        freezing.findVar("CutoffSideLeft", out freezing_side_left);
        freezing.findVar("CutoffSideRight", out freezing_side_right);
        freezing.findVar("CutoffWindshield", out freezing_windshield);
        starter_fsm.findVar("ACC", out acc);
        
        frost.Value = SaveLoad.load("sorbet_frost", 0f, 1f);
        freezing_door_left.Value = SaveLoad.load("sorbet_freezing_door_left", 0f, 1f);
        freezing_door_right.Value = SaveLoad.load("sorbet_freezing_door_right", 0f, 1f);
        freezing_rear.Value = SaveLoad.load("sorbet_freezing_rear", 0f, 1f);
        freezing_side_left.Value = SaveLoad.load("sorbet_freezing_side_left", 0f, 1f);
        freezing_side_right.Value = SaveLoad.load("sorbet_freezing_side_right", 0f, 1f);
        freezing_windshield.Value = SaveLoad.load("sorbet_freezing_windshield", 0f, 1f);
        
        frost_temp.Value = SaveLoad.load("sorbet_frost_temp", -200f, 200f);
        interior_temp.Value = SaveLoad.load("sorbet_interior_temp", -200f, 200f);
        engine_temp.Value = SaveLoad.load("sorbet_engine_temp", -200f, 200f);
        
        bootlid = transform.Find("Hatch/Hatch");
        if (bootlid != null) {
            PlayMakerFSM bootlid_use = bootlid.GetPlayMaker("Use");
            bootlid_use.findVar("Open", out bootlid_open);
            bootlid_use.findVar("Rotation", out bootlid_rot);

            bootlid_open.Value = SaveLoad.load<bool>("sorbet_bootlid_open");
            if (bootlid_open.Value) {
                float f = SaveLoad.load<float>("sorbet_bootlid_rot");
                if (f >= 59f) {
                    bootlid_use.switchState("State 1");
                }
                else {
                    bootlid_use.switchState("Open hood");
                    bootlid.localEulerAngles = new Vector3(bootlid.localEulerAngles.x, f, bootlid.localEulerAngles.z);
                }
            }
        }

        door_front_left = transform.Find("Doors/DoorFront(leftx)");
        if (door_front_left != null) {
            Transform handle = door_front_left.Find("FrontL/PlayerColl/Handle");
            PlayMakerFSM door_front_left_use_fsm = handle.GetPlayMaker("Use");
            door_front_left_use_fsm.findVar("Open", out door_front_left_open);

            door_front_left_open.Value = SaveLoad.load<bool>("sorbet_door_front_left_open");
            if (door_front_left_open.Value) {
                openDoor(door_front_left, 0, 80);
                float f = SaveLoad.load<float>("sorbet_door_front_left_rot");
                door_front_left.localEulerAngles = new Vector3(door_front_left.localEulerAngles.x, f, door_front_left.localEulerAngles.z);
            }
        }

        door_front_right = transform.Find("Doors/DoorFront(right)");
        if (door_front_right != null) {
            Transform handle = door_front_right.Find("FrontR/PlayerColl/Handle");
            PlayMakerFSM door_right_use_fsm = handle.GetPlayMaker("Use");
            door_right_use_fsm.findVar("Open", out door_front_right_open);

            door_front_right_open.Value = SaveLoad.load<bool>("sorbet_door_front_right_open");
            if (door_front_right_open.Value) {
                openDoor(door_front_right, -80, 0);
                float f = SaveLoad.load<float>("sorbet_door_front_right_rot");
                door_front_right.localEulerAngles = new Vector3(door_front_right.localEulerAngles.x, f, door_front_right.localEulerAngles.z);
            }
        }

        door_rear_left = transform.Find("Doors/DoorRear(leftx)");
        if (door_rear_left != null) {
            Transform handle = door_rear_left.Find("RearL/PlayerColl/Handle");
            PlayMakerFSM door_rear_left_use_fsm = handle.GetPlayMaker("Use");
            door_rear_left_use_fsm.findVar("Open", out door_rear_left_open);

            door_rear_left_open.Value = SaveLoad.load<bool>("sorbet_door_rear_left_open");
            if (door_rear_left_open.Value) {
                openDoor(door_rear_left, 0, 80);
                float f = SaveLoad.load<float>("sorbet_door_rear_left_rot");
                door_rear_left.localEulerAngles = new Vector3(door_rear_left.localEulerAngles.x, f, door_rear_left.localEulerAngles.z);
            }
        }

        door_rear_right = transform.Find("Doors/DoorRear(right)");
        if (door_rear_right != null) {
            Transform handle = door_rear_right.Find("RearR/PlayerColl/Handle");
            PlayMakerFSM door_rear_right_use_fsm = handle.GetPlayMaker("Use");
            door_rear_right_use_fsm.findVar("Open", out door_rear_right_open);

            door_rear_right_open.Value = SaveLoad.load<bool>("sorbet_door_rear_right_open");
            if (door_rear_right_open.Value) {
                openDoor(door_rear_right, -80, 0);
                float f = SaveLoad.load<float>("sorbet_door_rear_right_rot");
                door_rear_right.localEulerAngles = new Vector3(door_rear_right.localEulerAngles.x, f, door_rear_right.localEulerAngles.z);
            }
        }

        bool acc_on = SaveLoad.load<bool>("sorbet_acc");
        if (acc_on) {
            ignition_fsm.SendEvent("ACC");
        }

        bool engine_on = SaveLoad.load<bool>("sorbet_engine_on");
        if (engine_on) {
            ignition_fsm.StartCoroutine(instant_start());
        }
    }
    internal void save() {
        SaveLoad.save(0, "sorbet");
        SaveLoad.save(frost, "sorbet_frost");
        SaveLoad.save(frost_temp, "sorbet_frost_temp");
        SaveLoad.save(freezing_door_left, "sorbet_freezing_door_left");
        SaveLoad.save(freezing_door_right, "sorbet_freezing_door_right");
        SaveLoad.save(freezing_rear, "sorbet_freezing_rear");
        SaveLoad.save(freezing_side_left, "sorbet_freezing_side_left");
        SaveLoad.save(freezing_side_right, "sorbet_freezing_side_right");
        SaveLoad.save(freezing_windshield, "sorbet_freezing_windshield");
        SaveLoad.save(engine_temp, "sorbet_engine_temp");
        SaveLoad.save(interior_temp, "sorbet_interior_temp");
        SaveLoad.save(ignitionOn, "sorbet_acc");
        SaveLoad.save(engineOn, "sorbet_engine_on");
        SaveLoad.save(bootlid.localEulerAngles.y, "sorbet_bootlid_rot");
        SaveLoad.save(bootlid_open, "sorbet_bootlid_open");
        SaveLoad.save(door_front_left_open, "sorbet_door_front_left_open");
        SaveLoad.save(door_front_left.localEulerAngles.y, "sorbet_door_front_left_rot");
        SaveLoad.save(door_front_right_open, "sorbet_door_front_right_open");
        SaveLoad.save(door_front_right.localEulerAngles.y, "sorbet_door_front_right_rot");
        SaveLoad.save(door_rear_left_open, "sorbet_door_rear_left_open");
        SaveLoad.save(door_rear_left.localEulerAngles.y, "sorbet_door_rear_left_rot");
        SaveLoad.save(door_rear_right_open, "sorbet_door_rear_right_open");
        SaveLoad.save(door_rear_right.localEulerAngles.y, "sorbet_door_rear_right_rot");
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
