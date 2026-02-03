using System.Collections;
using UnityEngine;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MSCLoader;
using static VehicleTweaks.Extentions;

namespace VehicleTweaks;

public class Taxi {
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
    public PlayMakerFSM ignition;
    public PlayMakerFSM starter;
    public GameObject engine;

    internal GameObject gameObject;
    internal Transform transform;

    public bool ignitionOn => acc != null && acc.Value;
    public bool engineOn => engine != null && engine.activeInHierarchy;

    internal void load() {
        gameObject = GameObject.Find("JOBS/TAXIJOB/MACHTWAGEN");
        transform = gameObject.transform;

        Transform temp = transform.Find("Simulation/CarTempTaxi");
        Transform radiator = temp.transform.Find("Radiator");
        PlayMakerFSM cooling = radiator.GetPlayMaker("Cooling");
        PlayMakerFSM freezing = temp.GetPlayMaker("Freezing");
        PlayMakerFSM frosting = temp.GetPlayMaker("GlassFrosting");

        starter = transform.Find("Simulation/STARTERxTaxi").GetPlayMaker("Starter");
        ignition = transform.Find("Functions/Dashboard/Buttons/IGNITIONxTaxi").GetPlayMaker("Use");
        engine = transform.Find("Simulation/Engine").gameObject;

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
        find_var(starter, "ACC", out acc);

        frost.load("taxi_frost");
        frost_temp.load("taxi_frost_temp");
        freezing_door_left.load("taxi_freezing_door_left");
        freezing_door_right.load("taxi_freezing_door_right");
        freezing_rear.load("taxi_freezing_rear");
        freezing_side_left.load("taxi_freezing_side_left");
        freezing_side_right.load("taxi_freezing_side_right");
        freezing_windshield.load("taxi_freezing_windshield");
        engine_temp.load("taxi_engine_temp");
        interior_temp.load("taxi_interior_temp");
        
        load_or_default("taxi_acc", out bool acc_on);
        if (acc_on) {
            ignition.SendEvent("ACC");
        }

        load_or_default("taxi_engine_on", out bool engine_on);
        if (engine_on) {
            ignition.StartCoroutine(instant_start());
        }
    }
    internal void save() {
        frost.save("taxi_frost");
        frost_temp.save("taxi_frost_temp");
        freezing_door_left.save("taxi_freezing_door_left");
        freezing_door_right.save("taxi_freezing_door_right");
        freezing_rear.save("taxi_freezing_rear");
        freezing_side_left.save("taxi_freezing_side_left");
        freezing_side_right.save("taxi_freezing_side_right");
        freezing_windshield.save("taxi_freezing_windshield");
        engine_temp.save("taxi_engine_temp");
        interior_temp.save("taxi_interior_temp");
        ignitionOn.save("taxi_acc");
        engineOn.save("taxi_engine_on");
    }

    internal IEnumerator instant_start() {
        ignition.SendEvent("ACC");
        yield return null;
        starter.switchState("Start engine");
    }
}
