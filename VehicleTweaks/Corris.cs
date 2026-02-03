using System.Collections;
using UnityEngine;
using HutongGames.PlayMaker;
using MSCLoader;

using static VehicleTweaks.Extentions;

namespace VehicleTweaks;

public class Corris {
    public FsmFloat friction_stop;
    public FsmFloat carb_reserve;
    public FsmFloat coolant_temp;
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
    public FsmFloat starter_speed;
    public FsmFloat fuel_cap_rot;
    public FsmFloat bootlid_rot;

    internal FsmBool shut_off;
    internal FsmBool acc;
    internal FsmBool fuel_door_open;
    internal FsmBool hood_door_open;
    internal FsmBool hood_latch_open;
    internal FsmBool bootlid_door_open;
    internal FsmBool left_door_open;
    internal FsmBool right_door_open;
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
        PlayMakerFSM fuel_cap_fsm = transform.Find("FuelFiller/OpenCap").GetPlayMaker("Screw");
        PlayMakerFSM hood_latch_fsm = transform.Find("BODY/HoodLatch/Function").GetPlayMaker("Latch");
        PlayMakerFSM hood_use_fsm = transform.Find("Assemblies/VINP_Hood/Hood(VINXX)").GetPlayMaker("Use");
        PlayMakerFSM bootlid_use_fsm = transform.Find("Assemblies/VINP_Bootlid/Bootlid(VINXX)").GetPlayMaker("Use");
        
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
        dash_light_oil_go = transform.Find("Simulation/Electricity/PowerON/DashLights/DashLightOil").gameObject;
        starter_helper_fsm = starter.GetPlayMaker("StartHelp");
        start_help_state = starter_helper_fsm.GetState("State 1");
        
        starter_fsm.FsmInject("Stall engine", hook_ignition_off, false, 4, true);    /* replace frictionStop = 6 */
        starter_fsm.FsmInject("Wait for start", hook_ignition_off, false, 2, true);  /* replace frictionStop = 6 */
        //starter.FsmInject("Start or not", hook_ignition_on, false, 0, true);     /* replace frictionStop = 0 */
        //starter.FsmInject("Prepare starting", hook_ignition_on, false, 0, true); /* replace frictionStop = 0 */
        starter_fsm.FsmInject("Start engine", hook_start_engine, false, 6, true);    /* replace drivetrain.canStall = false */
        starter_fsm.FsmInject("Turn key", hook_turn_key, false, 6, true);            /* replace  ?? */
        starter_fsm.FsmInject("Start or not", hook_start_or_not, true, 9, true);     /* replace combustion_ok == true */
        starter_fsm.FsmInject("Stall engine", hook_stall_engine, true, 0, false);
        starter_fsm.FsmInject("Reset timing", hook_reset_timing, false, 2, false);
        starter_fsm.FsmInject("Running", hook_running, true, 0, false);
        starter_fsm.FsmInject("ACC", hook_on_acc, true, 2, false);

        setup_push_vehicle(functions);

        disable_start_help();

        find_var(temp, "Data", "InteriorTemp", out interior_temp);
        find_var(fuel_fsm, "CarbReserve", out carb_reserve);
        find_var(fuel_fsm, "FuelOK", out fuel_ok);
        find_var(starter_fsm, "MotorInstalled", out starter_motor_installed);
        find_var(starter_fsm, "CombustionOK", out starter_combustion_ok);
        find_var(starter_fsm, "FuelOK", out starter_fuel_ok);
        find_var(starter_fsm, "ACC", out acc);
        find_var(cylinders_fsm, "CombustionOK", out combustion_ok);
        find_var(gameObject, "Simulation/CarData", "EngineFriction", "FrictionStop", out friction_stop);
        find_var(gameObject, "Simulation/Systems/Cooling", "Cooling", "CoolantTemp", out coolant_temp);
        find_var(gameObject, "MotorPivot/MassCenter/Block/VINP_Block", "Data", "Installed", out motor_installed);
        find_var(starter, "Pushstart", "EngineRunning", out engine_running);        
        find_var(frosting, "Frost", out frost);
        find_var(frosting, "Temp", out frost_temp);
        find_var(freezing, "CutoffDoorleft", out freezing_door_left);
        find_var(freezing, "CutoffDoorright", out freezing_door_right);
        find_var(freezing, "CutoffRear", out freezing_rear);
        find_var(freezing, "CutoffSideLeft", out freezing_side_left);
        find_var(freezing, "CutoffSideRight", out freezing_side_right);
        find_var(freezing, "CutoffWindshield", out freezing_windshield);
        find_var(fuel_door_fsm, "DoorOpen", out fuel_door_open);
        find_var(fuel_cap_fsm, "Rot", out fuel_cap_rot);
        find_var(fuel_cap_fsm, "ScrewAmount", out FsmFloat fuel_cap_amount);
        find_var(bootlid_use_fsm, "Open", out bootlid_door_open);
        find_var(bootlid_use_fsm, "Rotation", out bootlid_rot);
        find_var(hood_use_fsm, "Open", out hood_door_open);
        find_var(hood_latch_fsm, "Open", out hood_latch_open);
        find_var(gameObject, "Assemblies/VINP_DoorLeft/Door(VINXX)", "Use", "Open", out left_door_open);
        find_var(gameObject, "Assemblies/VINP_DoorRight/Door(VINXX)", "Use", "Open", out right_door_open);
        
        frost.load("corris_frost");
        frost_temp.load("corris_frost_temp");
        freezing_door_left.load("corris_freezing_door_left");
        freezing_door_right.load("corris_freezing_door_right");
        freezing_rear.load("corris_freezing_rear");
        freezing_side_left.load("corris_freezing_side_left");
        freezing_side_right.load("corris_freezing_side_right");
        freezing_windshield.load("corris_freezing_windshield");
        engine_temp.load("corris_engine_temp");
        interior_temp.load("corris_interior_temp");
        carb_reserve.load("corris_carb_reserve");
        coolant_temp.load("corris_coolant_temp");

        bootlid_door_open.load("corris_open_bootlid");
        if (bootlid_door_open.Value) {
            bootlid_rot.load("corris_bootlid_rot");
            if (bootlid_rot.Value >= 294) {
                bootlid_use_fsm.switchState("State 1");
            }
        }

        fuel_cap_rot.load("corris_fuel_cap_rot");
        if (fuel_cap_rot.Value < 359) {
            fuel_cap_rot.Value += fuel_cap_amount.Value;
            fuel_cap_fsm.switchState("Unscrew");
        }

        load_or_default("corris_open_door_fuel", out bool fuel_open);
        if (fuel_open) {
            fuel_door_fsm.switchState("Open door");
        }

        load_or_default("corris_open_door_left", out bool door_left_open);
        if (door_left_open) {
        }

        load_or_default("corris_open_door_right", out bool door_right_open);
        if (door_right_open) {
        }

        load_or_default("corris_open_hood", out bool hood_open);
        if (hood_open) {
        }

        load_or_default("corris_latch_hood", out bool hood_latch);
        if (hood_latch) {
            hood_latch_fsm.switchState("Open");
            hood_use_fsm.switchState("State 3");
        }
        
        load_or_default("corris_acc", out bool acc_on);
        if (acc_on) {
            ignition_fsm.SendEvent("ACC");
        }
        
        load_or_default("corris_engine_on", out bool engine_on);
        if (engine_on) {
            instant_start();
        }
    }
    internal void save() {
        frost.save("corris_frost");
        frost_temp.save("corris_frost_temp");
        freezing_door_left.save("corris_freezing_door_left");
        freezing_door_right.save("corris_freezing_door_right");
        freezing_rear.save("corris_freezing_rear");
        freezing_side_left.save("corris_freezing_side_left");
        freezing_side_right.save("corris_freezing_side_right");
        freezing_windshield.save("corris_freezing_windshield");
        engine_temp.save("corris_engine_temp");
        coolant_temp.save("corris_coolant_temp");
        interior_temp.save("corris_interior_temp");
        carb_reserve.save("corris_carb_reserve");
        left_door_open.save("corris_open_door_left");
        right_door_open.save("corris_open_door_right");
        hood_door_open.save("corris_open_hood");
        hood_latch_open.save("corris_latch_hood");
        bootlid_door_open.save("corris_open_bootlid");
        bootlid_rot.save("corris_bootlid_rot");
        fuel_door_open.save("corris_open_door_fuel");
        fuel_cap_rot.save("corris_fuel_cap_rot");
        ignitionOn.save("corris_acc");
        engineOn.save("corris_engine_on");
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
        dash_light_oil_go.SetActive(false);
        engine_go.SetActive(true);
        starter_helper_fsm.enabled = true;
        return true;
    }
    private void start_engine() {        
        engine_running.Value = true;
        shut_off.Value = false;
        exhaust_go.SetActive(true);
        drivetrain.enabled = true;
        friction_stop.Value = 0;
        drivetrain.ignition = true;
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
        if (push_start_routine == null) {
            push_start_routine = ignition_fsm.StartCoroutine(push_start_function());
        }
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
        push_vehicle.force = VehicleTweaksMod.player_push_force.GetValue();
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
        if (combustion_ok.Value && drivetrain.rpm >= 450) {
            starter_fsm.SendEvent("RUN");
        }
    }
    private void hook_on_acc() {
        if (controller.clutchInput < 0.5f && drivetrain.gearRatios[drivetrain.gear] != 0f && drivetrain.rpm >= 450) {
            push_start();
        }
    }
}
