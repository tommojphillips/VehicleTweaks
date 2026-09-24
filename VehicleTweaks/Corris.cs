using System.Collections;
using UnityEngine;
using HutongGames.PlayMaker;
using MSCLoader;

using static VehicleTweaks.Extentions;
using static VehicleTweaks.Door;

namespace VehicleTweaks;

public class Corris {
    internal FsmFloat friction_stop;
    internal FsmFloat carb_reserve;
    internal FsmFloat coolant_temp;
    internal FsmFloat frost;
    internal FsmFloat frost_temp;
    internal FsmFloat freezing_door_left;
    internal FsmFloat freezing_door_right;
    internal FsmFloat freezing_rear;
    internal FsmFloat freezing_side_left;
    internal FsmFloat freezing_side_right;
    internal FsmFloat freezing_windshield;
    internal FsmFloat engine_temp;
    internal FsmFloat interior_temp;
    internal FsmFloat starter_speed;
    internal FsmFloat fuel_tank_cap_rot;
    internal FsmFloat fuel_cell_cap_rot;
    internal FsmFloat bootlid_rot;

    internal FsmBool shut_off;
    internal FsmBool acc;
    internal FsmBool fuel_door_open;
    internal FsmBool hood_open;
    internal FsmBool hood_latch;
    internal FsmBool bootlid_open;
    internal FsmBool door_left_open;
    internal FsmBool door_right_open;
    internal FsmBool starter_motor_installed;
    internal FsmBool motor_installed;
    internal FsmBool starter_combustion_ok;
    internal FsmBool combustion_ok;
    internal FsmBool starter_fuel_ok;
    internal FsmBool fuel_ok;
    internal FsmBool engine_running;

    internal FsmState start_help_state;

    internal PlayMakerFSM cylinders_fsm;
    internal PlayMakerFSM oil_fsm;
    internal PlayMakerFSM fuel_fsm;
    internal PlayMakerFSM mixture_fsm;
    internal PlayMakerFSM exhaust_fsm;
    internal PlayMakerFSM starter_helper_fsm;
    internal PlayMakerFSM ignition_fsm;
    internal PlayMakerFSM starter_fsm;

    internal GameObject gameObject;
    internal GameObject exhaust_go;
    internal GameObject dash_light_oil_go;
    internal GameObject engine_go;

    internal Drivetrain drivetrain;
    internal CarController controller;

    internal Rigidbody rb;
    internal Transform transform;

    internal bool combustion_failed;
    internal bool fuel_failed;

    internal float min_rpm = 750;
    internal float starter_torque = 56;

    internal bool ignitionOn => acc != null && acc.Value;
    internal bool engineOn => engine_go != null && engine_go.activeInHierarchy;

    internal Coroutine instant_start_routine;
    internal Coroutine push_start_routine;

    internal PushVehicle push_vehicle;

    internal void load() {
        gameObject = GameObject.Find("CORRIS");
        transform = gameObject.transform;
        rb = gameObject.GetComponent<Rigidbody>();
        controller = gameObject.GetComponent<CarController>();
        drivetrain = gameObject.GetComponent<Drivetrain>();

        Transform temp = transform.Find("Simulation/CarTempCorris");
        Transform starter = transform.Find("Simulation/STARTERxCorris");
        Transform functions = transform.Find("Functions");        
        PlayMakerFSM freezing = temp.GetPlayMaker("Freezing");
        PlayMakerFSM frosting = temp.GetPlayMaker("GlassFrosting");
        PlayMakerFSM fuel_door_fsm = transform.Find("FuelFiller/Pivot/Trigger").GetPlayMaker("Use");
        PlayMakerFSM fuel_tank_cap_fsm = transform.Find("FuelFiller/OpenCap").GetPlayMaker("Screw");
        PlayMakerFSM fuel_cell_cap_fsm = transform.Find("Assemblies/FuelSystem/VINP_FuelCell/OpenCap").GetPlayMaker("Screw");

        Transform hood = transform.Find("Assemblies/VINP_Hood/Hood(VINXX)");
        if (hood != null) {
            PlayMakerFSM hood_use_fsm = hood.GetPlayMaker("Use");
            PlayMakerFSM hood_latch_fsm = transform.Find("BODY/HoodLatch/Function").GetPlayMaker("Latch");
            hood_use_fsm.findVar("Open", out hood_open);
            hood_latch_fsm.findVar("Open", out hood_latch);

            bool latch = SaveLoad.load<bool>("corris_latch_hood");
            if (latch) {
                hood_latch_fsm.switchState("Open");
                hood_use_fsm.switchState("State 3");
            }
        }

        Transform bootlid = transform.Find("Assemblies/VINP_Bootlid/Bootlid(VINXX)");
        if (bootlid != null) {
            PlayMakerFSM bootlid_use_fsm = bootlid.GetPlayMaker("Use");
            bootlid_use_fsm.findVar("Open", out bootlid_open);
            bootlid_use_fsm.findVar("Rotation", out bootlid_rot);
            
            bootlid_open.Value = SaveLoad.load<bool>("corris_open_bootlid");
            if (bootlid_open.Value) {
                bootlid_rot.Value = SaveLoad.load<float>("corris_bootlid_rot");
                if (bootlid_rot.Value >= 294) {
                    bootlid_use_fsm.switchState("State 1");
                }
            }
        }

        Transform door_left = transform.Find("Assemblies/VINP_DoorLeft/Door(VINXX)");
        if (door_left != null) {
            PlayMakerFSM door_left_use_fsm = door_left.GetPlayMaker("Use");
            door_left_use_fsm.findVar("Open", out door_left_open);

            door_left_open.Value = SaveLoad.load<bool>("corris_door_left_open");
            if (door_left_open.Value) {
                openDoor(door_left, 0, 80);
                float f = SaveLoad.load<float>("corris_door_left_rot");
                door_left.localEulerAngles = new Vector3(door_left.localEulerAngles.x, door_left.localEulerAngles.y, f);
            }
        }

        Transform door_right = transform.Find("Assemblies/VINP_DoorRight/Door(VINXX)");
        if (door_right != null) {
            PlayMakerFSM door_right_use_fsm = door_right.GetPlayMaker("Use");
            door_right_use_fsm.findVar("Open", out door_right_open);

            door_right_open.Value = SaveLoad.load<bool>("corris_door_right_open");
            if (door_right_open.Value) {
                openDoor(door_right, -80, 0);
                float f = SaveLoad.load<float>("corris_door_right_rot");
                door_right.localEulerAngles = new Vector3(door_right.localEulerAngles.x, door_right.localEulerAngles.y, f);
            }
        }

        starter_fsm = starter.GetPlayMaker("Starter");
        ignition_fsm = transform.Find("Assemblies/VINP_SteeringColumn/Dashboard/IGNITIONxCorris").GetPlayMaker("Use");
        engine_go = transform.Find("Simulation/Engine").gameObject;
        cylinders_fsm = engine_go.transform.Find("Combustion").GetPlayMaker("Cylinders");
        oil_fsm = engine_go.transform.Find("Oil").GetPlayMaker("Oil");
        fuel_fsm = engine_go.transform.Find("Fuel").GetPlayMaker("FuelLine");
        mixture_fsm = engine_go.transform.Find("Fuel").GetPlayMaker("Mixture");
        exhaust_go = transform.Find("Simulation/ExhaustCorris").gameObject;
        exhaust_fsm = exhaust_go.GetPlayMaker("Logic");
        shut_off = starter_fsm.GetVariable<FsmBool>("ShutOff");
        starter_speed = starter_fsm.GetVariable<FsmFloat>("StarterSpeed");
        engine_temp = PlayMakerGlobals.Instance.Variables.GetFsmFloat("EngineTemp");

        /* new update added race variant? Now how to detect which one is in use currently? */
        //dash_light_oil_go = transform.Find("Simulation/Electricity/PowerON/DashLights/DashLightOil").gameObject;

        starter_helper_fsm = starter.GetPlayMaker("StartHelp");
        start_help_state = starter_helper_fsm.GetState("State 1");
        
        starter_fsm.FsmInject("Stall engine", hook_ignition_off, false, 4, true);    /* replace frictionStop = 6 */
        starter_fsm.FsmInject("Wait for start", hook_ignition_off, false, 2, true);  /* replace frictionStop = 6 */
        //starter.FsmInject("Start or not", hook_ignition_on, false, 0, true);         /* replace frictionStop = 0 */
        //starter.FsmInject("Prepare starting", hook_ignition_on, false, 0, true);     /* replace frictionStop = 0 */
        starter_fsm.FsmInject("Start engine", hook_start_engine, false, 6, true);    /* replace drivetrain.canStall = false */
        starter_fsm.FsmInject("Turn key", hook_turn_key, false, 6, true);            /* replace  ?? */
        starter_fsm.FsmInject("Start or not", hook_start_or_not, true, 9, true);     /* replace combustion_ok == true */
        starter_fsm.FsmInject("Stall engine", hook_stall_engine, true, 0, false);
        starter_fsm.FsmInject("Reset timing", hook_reset_timing, false, 2, false);
        starter_fsm.FsmInject("Running", hook_running, true, 0, false);
        starter_fsm.FsmInject("ACC", hook_on_acc, true, 2, false);

        setup_push_vehicle(functions);

        disable_start_help();

        findVar(temp, "Data", "InteriorTemp", out interior_temp);
        fuel_fsm.findVar("CarbReserve", out carb_reserve);
        fuel_fsm.findVar("FuelOK", out fuel_ok);
        starter_fsm.findVar("MotorInstalled", out starter_motor_installed);
        starter_fsm.findVar("CombustionOK", out starter_combustion_ok);
        starter_fsm.findVar("FuelOK", out starter_fuel_ok);
        starter_fsm.findVar("ACC", out acc);
        cylinders_fsm.findVar("CombustionOK", out combustion_ok);
        findVar(gameObject, "Simulation/CarData", "EngineFriction", "FrictionStop", out friction_stop);
        findVar(gameObject, "Simulation/Systems/Cooling", "Cooling", "CoolantTemp", out coolant_temp);
        findVar(gameObject, "MotorPivot/MassCenter/Block/VINP_Block", "Data", "Installed", out motor_installed);
        findVar(starter, "Pushstart", "EngineRunning", out engine_running);        
        frosting.findVar("Frost", out frost);
        frosting.findVar("Temp", out frost_temp);
        freezing.findVar("CutoffDoorleft", out freezing_door_left);
        freezing.findVar("CutoffDoorright", out freezing_door_right);
        freezing.findVar("CutoffRear", out freezing_rear);
        freezing.findVar("CutoffSideLeft", out freezing_side_left);
        freezing.findVar("CutoffSideRight", out freezing_side_right);
        freezing.findVar("CutoffWindshield", out freezing_windshield);
        fuel_door_fsm.findVar("DoorOpen", out fuel_door_open);
        fuel_tank_cap_fsm.findVar("Rot", out fuel_tank_cap_rot);
        fuel_tank_cap_fsm.findVar("ScrewAmount", out FsmFloat fuel_tank_cap_amount);        
        fuel_cell_cap_fsm.findVar("Rot", out fuel_cell_cap_rot);
        fuel_cell_cap_fsm.findVar("ScrewAmount", out FsmFloat fuel_cell_cap_amount);

        frost.Value = SaveLoad.load("corris_frost", 0f, 1f);
        freezing_door_left.Value = SaveLoad.load("corris_freezing_door_left", 0f, 1f);
        freezing_door_right.Value = SaveLoad.load("corris_freezing_door_right", 0f, 1f);
        freezing_rear.Value = SaveLoad.load("corris_freezing_rear", 0f, 1f);
        freezing_side_left.Value = SaveLoad.load("corris_freezing_side_left", 0f, 1f);
        freezing_side_right.Value = SaveLoad.load("corris_freezing_side_right", 0f, 1f);
        freezing_windshield.Value = SaveLoad.load("corris_freezing_windshield", 0f, 1f);

        frost_temp.Value = SaveLoad.load("corris_frost_temp", -200f, 200f);
        interior_temp.Value = SaveLoad.load("corris_interior_temp", -200f, 200f);
        engine_temp.Value = SaveLoad.load("corris_engine_temp", -200f, 200f);
        coolant_temp.Value = SaveLoad.load("corris_coolant_temp", -200f, 200f);

        carb_reserve.Value = SaveLoad.load("corris_carb_reserve", 0f, 1f);

        fuel_tank_cap_rot.Value = SaveLoad.load<float>("corris_fuel_tank_cap_rot");
        if (fuel_tank_cap_rot.Value < 359) {
            fuel_tank_cap_rot.Value += fuel_tank_cap_amount.Value;
            fuel_tank_cap_fsm.switchState("Unscrew");
        }

        fuel_cell_cap_rot.Value = SaveLoad.load<float>("corris_fuel_cell_cap_rot");
        if (fuel_cell_cap_rot.Value < 359) {
            fuel_cell_cap_rot.Value += fuel_cell_cap_amount.Value;
            fuel_cell_cap_fsm.switchState("Unscrew");
        }

        bool fuel_open = SaveLoad.load<bool>("corris_open_door_fuel");
        if (fuel_open) {
            fuel_door_fsm.switchState("Open door");
        }

        bool acc_on = SaveLoad.load<bool>("corris_acc");
        if (acc_on) {
            ignition_fsm.SendEvent("ACC");
        }

        bool engine_on = SaveLoad.load<bool>("corris_engine_on");
        if (engine_on) {
            instant_start();
        }
    }
    internal void save() {
        SaveLoad.save(0, "corris");
        SaveLoad.save(frost, "corris_frost");
        SaveLoad.save(frost_temp, "corris_frost_temp");
        SaveLoad.save(freezing_door_left, "corris_freezing_door_left");
        SaveLoad.save(freezing_door_right, "corris_freezing_door_right");
        SaveLoad.save(freezing_rear, "corris_freezing_rear");
        SaveLoad.save(freezing_side_left, "corris_freezing_side_left");
        SaveLoad.save(freezing_side_right, "corris_freezing_side_right");
        SaveLoad.save(freezing_windshield, "corris_freezing_windshield");
        SaveLoad.save(engine_temp, "corris_engine_temp");
        SaveLoad.save(coolant_temp, "corris_coolant_temp");
        SaveLoad.save(interior_temp,    "corris_interior_temp");
        SaveLoad.save(carb_reserve, "corris_carb_reserve");                
        SaveLoad.save(fuel_door_open, "corris_open_door_fuel");
        SaveLoad.save(fuel_tank_cap_rot, "corris_fuel_tank_cap_rot");
        SaveLoad.save(fuel_cell_cap_rot, "corris_fuel_cell_cap_rot");
        SaveLoad.save(ignitionOn, "corris_acc");
        SaveLoad.save(engineOn, "corris_engine_on");

        Transform hood = transform.Find("Assemblies/VINP_Hood/Hood(VINXX)");
        if (hood != null) {
            PlayMakerFSM hood_use_fsm = hood.GetPlayMaker("Use");
            PlayMakerFSM hood_latch_fsm = transform.Find("BODY/HoodLatch/Function").GetPlayMaker("Latch");
            hood_use_fsm.findVar("Open", out hood_open);
            hood_latch_fsm.findVar("Open", out hood_latch);

            SaveLoad.save(hood_latch, "corris_hood_latch");
            SaveLoad.save(hood_open, "corris_hood_open");
        }
        else {
            SaveLoad.save(false, "corris_hood_latch");
            SaveLoad.save(false, "corris_hood_open");
        }

        Transform bootlid = transform.Find("Assemblies/VINP_Bootlid/Bootlid(VINXX)");
        if (bootlid != null) {
            PlayMakerFSM bootlid_use_fsm = bootlid.GetPlayMaker("Use");
            bootlid_use_fsm.findVar("Open", out bootlid_open);
            bootlid_use_fsm.findVar("Rotation", out bootlid_rot);

            SaveLoad.save(bootlid_open, "corris_bootlid_open");
            SaveLoad.save(bootlid_rot, "corris_bootlid_rot");
        }
        else {
            SaveLoad.save(false, "corris_bootlid_open");
            SaveLoad.save(0f, "corris_bootlid_rot");
        }
        
        Transform door_left = transform.Find("Assemblies/VINP_DoorLeft/Door(VINXX)");
        if (door_left != null) {
            PlayMakerFSM door_left_use_fsm = door_left.GetPlayMaker("Use");
            door_left_use_fsm.findVar("Open", out door_left_open);

            SaveLoad.save(door_left_open, "corris_door_left_open");
            SaveLoad.save(door_left.localEulerAngles.z, "corris_door_left_rot");
        }
        else {
            SaveLoad.save(false, "corris_door_left_open");
            SaveLoad.save(0f, "corris_door_left_rot");
        }

        Transform door_right = transform.Find("Assemblies/VINP_DoorRight/Door(VINXX)");
        if (door_right != null) {
            PlayMakerFSM door_right_use_fsm = door_right.GetPlayMaker("Use");
            door_right_use_fsm.findVar("Open", out door_right_open);

            SaveLoad.save(door_right_open, "corris_door_right_open");
            SaveLoad.save(door_right.localEulerAngles.z, "corris_door_right_rot");
        }
        else {
            SaveLoad.save(false, "corris_door_right_open");
            SaveLoad.save(0f, "corris_door_right_rot");
        }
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

    private bool check_motor_installed() {
        starter_motor_installed.Value = motor_installed.Value;
        if (!starter_motor_installed.Value) {
            starter_fsm.switchState("Wait");
            ModConsole.Log("[CORRIS] motor not installed");
            return false; /* -> Wait */
        }
        return true;
    }
    private bool prepare_starting() {
        //dash_light_oil_go.SetActive(false);
        engine_go.SetActive(true);
        starter_helper_fsm.enabled = true;
        return true;
    }
    private void start_engine() {        
        engine_running.Value = true;
        shut_off.Value = false;
        friction_stop.Value = 0;
        drivetrain.enabled = true;
        drivetrain.ignition = true;
        exhaust_go.SetActive(true);
    }
    
    private IEnumerator check_fuel_mixture_function() {
        float timeout = 3;
        while (true) {
            timeout -= Time.deltaTime;
            if (timeout <= 0) {
                starter_fsm.switchState("Reset timing");
                ModConsole.Log("[CORRIS] timed out on Fuel mixture");
                fuel_failed = true;
                yield break; /* -> Reset timing */
            }
            if (fuel_fsm.ActiveStateName == "Fuel Usage") {
                fuel_failed = false;
                break; /* -> Continue */
            }
            if (fuel_fsm.ActiveStateName == "Not Ok 4") {
                fuel_fsm.switchState("State 2"); /* -> Retry */
            }
            yield return null;
        }
    }
    private IEnumerator check_combustion_function() {
        float timeout = 3;
        while (true) {
            timeout -= Time.deltaTime;
            if (timeout <= 0) {
                starter_fsm.switchState("Reset timing");
                ModConsole.Log("[CORRIS] timed out on Start or not");
                combustion_failed = true;
                yield break; /* -> Reset timing */
            }
            if (cylinders_fsm.ActiveStateName == "Wait") {
                combustion_failed = false;
                break; /* -> Continue */
            }
            if (cylinders_fsm.ActiveStateName == "Not Ok") {
                cylinders_fsm.switchState("Calc timing"); /* -> Retry */
            }
            yield return null;
        }
    }

    private IEnumerator instant_start_function() {
        ignition_fsm.SendEvent("ACC");
        yield return null;

        /* Motor installed */
        if (!check_motor_installed()) {
            yield break; /* -> Wait */
        }

        /* Wiring */
        /* Starter damage */
        /* Check Flywheel */

        /* Prepare starting */
        prepare_starting();

        /* Turn key */

        /* Fuel mixture */
        yield return ignition_fsm.StartCoroutine(check_fuel_mixture_function());
        if (fuel_failed) {
            yield break; /* -> Reset timing */
        }

        /* Start or not */
        yield return ignition_fsm.StartCoroutine(check_combustion_function());
        if (combustion_failed) {
            yield break; /* -> Reset timing */
        }

        /* Start engine */
        start_engine();
        drivetrain.startEngine = true;
        drivetrain.startEngineTorque = starter_torque;
        drivetrain.startEngineRPM = min_rpm;
        drivetrain.stopStartEngine = true;
        while (drivetrain.rpm <= 50) {
            yield return null;
        }

        /* Running */
        starter_fsm.switchState("Running");

        instant_start_routine = null;
    }
    private IEnumerator push_start_function() {
        /* Motor installed */
        if (!check_motor_installed()) {
            yield break; /* -> Wait */
        }

        /* Wiring */
        /* Starter damage */
        /* Check Flywheel */

        /* Prepare starting */
        prepare_starting();

        /* Turn key */

        /* Fuel mixture */
        yield return ignition_fsm.StartCoroutine(check_fuel_mixture_function());
        if (fuel_failed) {
            yield break; /* -> Reset timing */
        }

        /* Start or not */
        yield return ignition_fsm.StartCoroutine(check_combustion_function());
        if (combustion_failed) {
            yield break; /* -> Reset timing */
        }

        /* Start engine */
        start_engine();

        /* Crank up */

        /* Running */
        starter_fsm.switchState("Running");

        push_start_routine = null;
    }

    internal void push_start() {
        /*if (push_start_routine == null) {
            push_start_routine = ignition_fsm.StartCoroutine(push_start_function());
        }*/

        /* Motor installed */
        if (!check_motor_installed()) {
            return;
        }

        /* Wiring */
        /* Starter damage */
        /* Check Flywheel */

        /* Prepare starting */
        prepare_starting();

        /* Turn key */

        /* Fuel mixture */
        if (!fuel_ok.Value) {
            return;
        }

        /* Start or not */
        if (!combustion_ok.Value) {
            return;
        }

        /* Start engine */
        start_engine();

        /* Crank up */

        /* Running */
        starter_fsm.switchState("Running");
    }
    internal void instant_start() {
        if (instant_start_routine == null) {
            instant_start_routine = ignition_fsm.StartCoroutine(instant_start_function());
        }
    }

    private void setup_push_vehicle(Transform functions) {
        GameObject go = new GameObject("PushVehicle");
        go.transform.SetParent(functions, false);

        push_vehicle = go.AddComponent<PushVehicle>();
        push_vehicle.vehicle_name = "Corris";
        
        /* setup enter driving mode fsm */
        push_vehicle.driving_pivot = functions.Find("DriverHeadPivot/CameraPivotPLR/SeatPivot");
        push_vehicle.drive_trigger_fsm = functions.Find("PlayerTrigger/DriveTriggerX").GetPlayMaker("PlayerTrigger");
        push_vehicle.drive_trigger_state = "Check seat";
        
        /* setup player in car fsm */
        push_vehicle.player_in_car = functions.Find("PlayerTrigger").GetPlayMaker("PlayerTrigger").GetVariable<FsmBool>("PlayerInside");
        push_vehicle.player_trigger_fsm = functions.Find("PlayerTrigger").GetPlayMaker("PlayerTrigger");
        push_vehicle.player_trigger_state = "Press return";

        /* setup triggers */
        push_vehicle.set_pushing_collider = PushVehicle.create_interaction_collider(go.transform, new Vector3(-0.34f, 0.45f, 0.3f), 0.05f, "PushTrigger");
        push_vehicle.set_driving_collider = PushVehicle.create_interaction_collider(go.transform, new Vector3(-0.34f, 0.45f, 0f), 0.05f, "DriveTrigger");
    }
    
    private void hook_on_started() {
        drivetrain.startEngine = false;
    }
    private void hook_ignition_off() {
        drivetrain.ignition = false;
        drivetrain.startEngine = false;
    }
    private void hook_ignition_on() {
        drivetrain.ignition = true;
    }
    private void hook_start_engine() {
        drivetrain.ignition = true;
        friction_stop.Value = 0;
    }
    private void hook_turn_key() {
        drivetrain.startEngine = true;
        drivetrain.startEngineTorque = starter_torque;
        drivetrain.startEngineRPM = min_rpm;
        drivetrain.stopStartEngine = false;
        friction_stop.Value = 0;
    }
    private void hook_reset_timing() {
        drivetrain.startEngine = false;
    }
    private void hook_running() {
        if (drivetrain.rpm >= 450) {
            drivetrain.startEngine = false;
        }
    }
    private void hook_stall_engine() {
        if (acc.Value && combustion_ok.Value && fuel_ok.Value && drivetrain.rpm >= 450) {
            drivetrain.ignition = true;
            shut_off.Value = false;
            starter_fsm.switchState("Running");
        }
    }
    private void hook_start_or_not() {
        if (combustion_ok.Value) {
            drivetrain.ignition = true;
            if (drivetrain.rpm >= 450) {
                starter_fsm.SendEvent("RUN");
            }
        }
    }
    private void hook_on_acc() {
        if (acc.Value && combustion_ok.Value && fuel_ok.Value) {
            drivetrain.ignition = true;
        }
        if (controller.clutchInput < 0.5f && drivetrain.gearRatios[drivetrain.gear] != 0f && drivetrain.rpm >= 450) {
            push_start();
        }
    }
}
