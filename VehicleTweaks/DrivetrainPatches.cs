#if false
using System;
using System.Collections.Generic;
using Harmony;

namespace VehicleTweaks;

public class VehicleData {
    //public float engine_friction_torque;
    //public float start_torque;
    //public float start_rpm;
    //public bool start_engine;
    //public bool ignition_on;
    //public Action on_start;

    public VehicleData() {
        //engine_friction_torque = 2;
        //start_torque = 0;
        //start_rpm = 0;
        //start_engine = false;
        //ignition_on = true;
        //on_start = null;
    }
}

public class DrivetrainPatches {
    static HarmonyInstance harmony = null;
    public static Dictionary<Drivetrain, VehicleData> dict;

    public static void load() {
        dict = new Dictionary<Drivetrain, VehicleData>();
        patch();
    }

    public static void patch() {
        if (harmony == null) {
            //harmony = HarmonyInstance.Create("vehicle_tweaks.drivetrain");
            //harmony.Patch(AccessTools.Method(typeof(Drivetrain), "CalcEngineFrictionTorque"), postfix: new HarmonyMethod(typeof(DrivetrainPatches), "Drivetrain_CalcEngineFrictionTorque"));
            //harmony.Patch(AccessTools.Method(typeof(Drivetrain), "CalcEngineTorque"), prefix: new HarmonyMethod(typeof(DrivetrainPatches), "Drivetrain_CalcEngineTorque"));
            //harmony.Patch(AccessTools.Method(typeof(Drivetrain), "FixedUpdate"), prefix: new HarmonyMethod(typeof(DrivetrainPatches), "Drivetrain_FixedUpdate"));
        }
    }
    public static void unpatch() {
        if (harmony != null) {
            harmony.UnpatchAll("vehicle_tweaks.drivetrain");
            harmony = null;
        }
    }
    /* Patches */
    private static void Drivetrain_CalcEngineFrictionTorque(ref float __result, Drivetrain __instance, float rpm) {
        // Default Drivetrain.CalcEngineFrictionTorque calculates a very high torque friction if rpm < minRPM.
        // This fucks with our push start logic; 'fighting' the torque that we are applying to push it. Resulting in
        // the powered wheels visually being rotated back and fourth or not moving out right.
        // We PostFix using Harmony and modify the torque friction by some factor if rpm < minRPM.
        // So the wheels can be turned while the vehicle is in gear with the clutch out with some force to overcome the rotation of the engine.
        if (rpm < __instance.minRPM) {
            if (dict.TryGetValue(__instance, out VehicleData data)) {
                __result = data.engine_friction_torque;
            }
        }
    }
    private static bool Drivetrain_CalcEngineTorque(out float __result, Drivetrain __instance, float factor, float rpm) {
        if (dict.TryGetValue(__instance, out VehicleData data)) {
            if (!data.ignition_on) {
                __result = 0;
                return false; /* skip orignal method */
            }
        }
        __result = 0;
        return true; /* goto orignal method */
    }
    private static void Drivetrain_FixedUpdate(Drivetrain __instance) {
        if (dict.TryGetValue(__instance, out VehicleData data)) {
            if (data.start_engine) {
                if (__instance.rpm >= data.start_rpm * 0.9f) {
                    data?.on_start();
                }
                else {
                    __instance.setIdleNetTorque(data.start_torque);
                    __instance.startEngine = true;
                }
            }
        }
    }
}
#endif
