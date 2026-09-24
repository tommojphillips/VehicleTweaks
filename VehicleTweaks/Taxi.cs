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

    public GameObject gameObject;
    public Transform transform;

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
        starter.findVar("ACC", out acc);

        frost.Value = SaveLoad.load("taxi_frost", 0f, 1f);
        freezing_door_left.Value = SaveLoad.load("taxi_freezing_door_left", 0f, 1f);
        freezing_door_right.Value = SaveLoad.load("taxi_freezing_door_right", 0f, 1f);
        freezing_rear.Value = SaveLoad.load("taxi_freezing_rear", 0f, 1f);
        freezing_side_left.Value = SaveLoad.load("taxi_freezing_side_left", 0f, 1f);
        freezing_side_right.Value = SaveLoad.load("taxi_freezing_side_right", 0f, 1f);
        freezing_windshield.Value = SaveLoad.load("taxi_freezing_windshield", 0f, 1f);

        frost_temp.Value = SaveLoad.load("taxi_frost_temp", -200f, 200f);
        interior_temp.Value = SaveLoad.load("taxi_interior_temp", -200f, 200f);
        engine_temp.Value = SaveLoad.load("taxi_engine_temp", -200f, 200f);
        
        bool acc_on = SaveLoad.load<bool>("taxi_acc");
        if (acc_on) {
            ignition.SendEvent("ACC");
        }

        bool engine_on = SaveLoad.load<bool>("taxi_engine_on");
        if (engine_on) {
            ignition.StartCoroutine(instant_start());
        }
    }
    internal void save() {
        SaveLoad.save(0, "taxi");
        SaveLoad.save(frost, "taxi_frost");
        SaveLoad.save(frost_temp, "taxi_frost_temp");
        SaveLoad.save(freezing_door_left, "taxi_freezing_door_left");
        SaveLoad.save(freezing_door_right, "taxi_freezing_door_right");
        SaveLoad.save(freezing_rear, "taxi_freezing_rear");
        SaveLoad.save(freezing_side_left, "taxi_freezing_side_left");
        SaveLoad.save(freezing_side_right, "taxi_freezing_side_right");
        SaveLoad.save(freezing_windshield, "taxi_freezing_windshield");
        SaveLoad.save(engine_temp, "taxi_engine_temp");
        SaveLoad.save(interior_temp, "taxi_interior_temp");
        SaveLoad.save(ignitionOn, "taxi_acc");
        SaveLoad.save(engineOn, "taxi_engine_on");
    }

    public IEnumerator instant_start() {
        ignition.SendEvent("ACC");
        yield return null;
        starter.switchState("Start engine");
    }
}
